using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using ProgRender.Avalonia3D.Media3D;

namespace ProgRender.Avalonia3D.Rendering
{
    /// <summary>
    /// Represents the statistics of a rendered frame.
    /// </summary>
    public readonly struct RenderStatistics
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="RenderStatistics"/> structure.
        /// </summary>
        /// <param name="models">The number of geometry models in the scene.</param>
        /// <param name="trianglesSubmitted">The number of triangles in the scene.</param>
        /// <param name="trianglesRasterized">The number of triangles that passed culling and clipping.</param>
        /// <param name="lights">The number of lights in the scene.</param>
        /// <param name="frameTime">The time spent rendering the frame.</param>
        public RenderStatistics(int models, int trianglesSubmitted, int trianglesRasterized, int lights, TimeSpan frameTime)
        {
            Models = models;
            TrianglesSubmitted = trianglesSubmitted;
            TrianglesRasterized = trianglesRasterized;
            Lights = lights;
            FrameTime = frameTime;
        }

        /// <summary>Gets the number of geometry models in the scene.</summary>
        public int Models { get; }

        /// <summary>Gets the number of triangles in the scene.</summary>
        public int TrianglesSubmitted { get; }

        /// <summary>
        /// Gets the number of triangles that were rasterized after back-face culling, frustum
        /// rejection and clipping.
        /// </summary>
        public int TrianglesRasterized { get; }

        /// <summary>Gets the number of lights in the scene.</summary>
        public int Lights { get; }

        /// <summary>Gets the time spent rendering the frame.</summary>
        public TimeSpan FrameTime { get; }

        /// <summary>Returns a short human-readable summary of the statistics.</summary>
        /// <returns>A string such as "12.3 ms, models: 8, triangles: 2795/5439, lights: 4".</returns>
        public override string ToString() =>
            $"{FrameTime.TotalMilliseconds:F1} ms, models: {Models}, triangles: {TrianglesRasterized}/{TrianglesSubmitted}, lights: {Lights}";
    }

    /// <summary>
    /// Represents the result of a hit test in a <see cref="Controls.Viewport3D"/>.
    /// </summary>
    public sealed class RayHitResult
    {
        internal RayHitResult(Visual3D visual, GeometryModel3D model, double depth)
        {
            VisualHit = visual;
            ModelHit = model;
            Depth = depth;
        }

        /// <summary>Gets the top-level visual that contains the hit model.</summary>
        public Visual3D VisualHit { get; }

        /// <summary>Gets the model that was hit.</summary>
        public GeometryModel3D ModelHit { get; }

        /// <summary>Gets the normalized depth (z/w) at the hit point.</summary>
        /// <value>A value from 0 (near plane) to 1 (far plane).</value>
        public double Depth { get; }
    }

    /// <summary>
    /// Provides a software (CPU) rasterizer for 3D scenes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The renderer implements a z-buffer, near-plane clipping, perspective-correct interpolation,
    /// per-pixel lighting (ambient, directional, point and spot lights), diffuse, specular and
    /// emissive materials, textures, transparency and supersampling anti-aliasing. The result is a
    /// buffer of BGRA pixels with premultiplied alpha.
    /// </para>
    /// <para>
    /// The scene is collected on the calling (UI) thread; rasterization runs in parallel by bands of
    /// rows. The renderer can be used without <see cref="Controls.Viewport3D"/>, for example, to
    /// render into a custom buffer.
    /// </para>
    /// </remarks>
    public sealed class SoftwareRenderer
    {
        // ------------------------------------------------------------ Public state

        /// <summary>Gets the width of the result, in pixels.</summary>
        public int Width { get; private set; }

        /// <summary>Gets the height of the result, in pixels.</summary>
        public int Height { get; private set; }

        /// <summary>Gets the pixels of the result.</summary>
        /// <value>
        /// <see cref="Width"/> × <see cref="Height"/> pixels, row by row, as 0xAARRGGBB values
        /// (BGRA byte order in memory) with premultiplied alpha.
        /// </value>
        public int[] Pixels { get; private set; } = Array.Empty<int>();

        /// <summary>Gets or sets a value indicating whether rasterization uses several threads.</summary>
        /// <value><see langword="true"/> to rasterize in parallel; otherwise, <see langword="false"/>. The default is <see langword="true"/>.</value>
        public bool EnableParallel { get; set; } = true;

        /// <summary>Gets or sets the supersampling anti-aliasing factor.</summary>
        /// <value>A value from 1 (no anti-aliasing) to 4; other values are clamped. The default is 1.</value>
        public int Supersampling { get; set; } = 1;

        /// <summary>Gets the statistics of the last rendered frame.</summary>
        public RenderStatistics LastStatistics { get; private set; }

        // ------------------------------------------------------------ Internal types

        private enum LayerKind { Diffuse, Specular, Emissive }

        private sealed class ShadeLayer
        {
            public LayerKind Kind;
            public double R, G, B, A;          // color multiplier (Color * solid brush color * Opacity)
            public double AmbR, AmbG, AmbB;    // AmbientColor (Diffuse)
            public double Power;               // SpecularPower
            public Texture? Texture;
        }

        private sealed class ShadeMaterial
        {
            public ShadeLayer[] Layers = Array.Empty<ShadeLayer>();
            public bool Transparent;
            public bool HasSpecular;
            public bool HasDiffuse;
        }

        private enum LightKind { Ambient, Directional, Point, Spot }

        private struct LightData
        {
            public LightKind Kind;
            public double R, G, B;
            public double Px, Py, Pz;
            public double Dx, Dy, Dz;
            public double Range, C, L, Q;
            public double CosInner, CosOuter;
        }

        private struct ModelItem
        {
            public GeometryModel3D Model;
            public MeshGeometry3D Mesh;
            public Visual3D Owner;
            public Matrix3D World;
        }

        private struct ClipVertex
        {
            public double X, Y, Z, W;     // clip coordinates
            public double Px, Py, Pz;     // world position
            public double Nx, Ny, Nz;     // world normal
            public double U, V;           // texture coordinates
        }

        private sealed class Tri
        {
            public double X0, Y0, X1, Y1, X2, Y2;          // screen coordinates
            public double Z0, Z1, Z2;                      // z/w
            public double Iw0, Iw1, Iw2;                   // 1/w
            // attributes multiplied by 1/w
            public double Px0, Py0, Pz0, Px1, Py1, Pz1, Px2, Py2, Pz2;
            public double Nx0, Ny0, Nz0, Nx1, Ny1, Nz1, Nx2, Ny2, Nz2;
            public double U0, V0, U1, V1, U2, V2;
            public double InvArea;
            public int MinX, MaxX, MinY, MaxY;
            public bool Back;
            public int Id;
            public double SortKey;                         // average depth z/w
            public ShadeMaterial Material = null!;
        }

        private static readonly Comparison<Tri> FrontToBack = (a, b) => a.SortKey.CompareTo(b.SortKey);
        private static readonly Comparison<Tri> BackToFront = (a, b) => b.SortKey.CompareTo(a.SortKey);

        // ------------------------------------------------------------ Buffers

        private int _rw, _rh;                 // internal size (including supersampling)
        private int[] _color = Array.Empty<int>();
        private float[] _depth = Array.Empty<float>();
        private int[] _ids = Array.Empty<int>();
        private int _ss = 1;

        private readonly List<ModelItem> _items = new List<ModelItem>();
        private readonly List<LightData> _lightList = new List<LightData>();
        private LightData[] _lights = Array.Empty<LightData>();
        private readonly List<Tri> _opaque = new List<Tri>();
        private readonly List<Tri> _transparent = new List<Tri>();
        private readonly Dictionary<Material, ShadeMaterial> _materials = new Dictionary<Material, ShadeMaterial>();
        private readonly List<(Visual3D Visual, GeometryModel3D Model)> _idMap = new List<(Visual3D, GeometryModel3D)>();

        // Camera parameters for lighting
        private bool _orthographic;
        private double _eyeX, _eyeY, _eyeZ;   // camera position in world space (perspective)
        private double _vdX, _vdY, _vdZ;      // direction to the camera (orthographic)

        // ------------------------------------------------------------ Rendering

        /// <summary>
        /// Renders the scene into <see cref="Pixels"/>.
        /// </summary>
        /// <param name="visuals">The visuals of the scene.</param>
        /// <param name="camera">The camera; if <see langword="null"/>, the result is fully transparent.</param>
        /// <param name="width">The width of the result, in pixels; values below 1 are treated as 1.</param>
        /// <param name="height">The height of the result, in pixels; values below 1 are treated as 1.</param>
        /// <remarks>
        /// Call this method on the UI thread, because it reads the properties of the scene objects.
        /// After it returns, <see cref="Width"/>, <see cref="Height"/>, <see cref="Pixels"/> and
        /// <see cref="LastStatistics"/> describe the new frame.
        /// </remarks>
        public void Render(IEnumerable<Visual3D> visuals, Camera? camera, int width, int height)
        {
            var sw = Stopwatch.StartNew();
            width = Math.Max(1, width);
            height = Math.Max(1, height);
            _ss = Math.Max(1, Math.Min(4, Supersampling));
            EnsureBuffers(width, height);

            _items.Clear();
            _lightList.Clear();
            _opaque.Clear();
            _transparent.Clear();
            _materials.Clear();
            _idMap.Clear();

            Array.Clear(_color, 0, _color.Length);
            Array.Clear(_ids, 0, _ids.Length);
            for (int i = 0; i < _depth.Length; i++) _depth[i] = float.MaxValue;

            int submitted = 0;
            if (camera != null)
            {
                foreach (var v in visuals)
                    if (v != null) CollectVisual(v, v, Matrix3D.Identity);
                _lights = _lightList.ToArray();
                submitted = BuildTriangles(camera);
                Rasterize();
            }

            Resolve();
            sw.Stop();
            LastStatistics = new RenderStatistics(_items.Count, submitted, _opaque.Count + _transparent.Count, _lights.Length, sw.Elapsed);
        }

        /// <summary>
        /// Returns the model rendered at the specified pixel of the last frame.
        /// </summary>
        /// <param name="x">The x-coordinate of the pixel.</param>
        /// <param name="y">The y-coordinate of the pixel.</param>
        /// <returns>
        /// The hit result, or <see langword="null"/> if the pixel is outside the result or shows no model.
        /// </returns>
        public RayHitResult? HitTest(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height || _ids.Length == 0) return null;
            int sx = Math.Min(_rw - 1, x * _ss + _ss / 2);
            int sy = Math.Min(_rh - 1, y * _ss + _ss / 2);
            int idx = sy * _rw + sx;
            int id = _ids[idx];
            if (id <= 0 || id > _idMap.Count) return null;
            var (visual, model) = _idMap[id - 1];
            return new RayHitResult(visual, model, _depth[idx]);
        }

        private void EnsureBuffers(int width, int height)
        {
            Width = width;
            Height = height;
            _rw = width * _ss;
            _rh = height * _ss;
            int n = _rw * _rh;
            if (_color.Length != n)
            {
                _color = new int[n];
                _depth = new float[n];
                _ids = new int[n];
            }
            if (_ss == 1) Pixels = _color;
            else if (Pixels.Length != width * height || ReferenceEquals(Pixels, _color)) Pixels = new int[width * height];
        }

        // ------------------------------------------------------------ Scene traversal

        private static Matrix3D Combine(Transform3D? local, Matrix3D parent)
        {
            if (local == null) return parent;
            var m = local.Value;
            return m.IsIdentity ? parent : m * parent;
        }

        private void CollectVisual(Visual3D visual, Visual3D root, Matrix3D parent)
        {
            var m = Combine(visual.Transform, parent);
            if (visual is ModelVisual3D mv)
            {
                if (mv.Content != null) CollectModel(mv.Content, root, m);
                foreach (var child in mv.Children)
                    if (child != null) CollectVisual(child, root, m);
            }
        }

        private void CollectModel(Model3D model, Visual3D owner, Matrix3D parent)
        {
            var m = Combine(model.Transform, parent);
            switch (model)
            {
                case Model3DGroup group:
                    foreach (var child in group.Children)
                        if (child != null) CollectModel(child, owner, m);
                    break;
                case GeometryModel3D gm when gm.Geometry is MeshGeometry3D mesh:
                    _items.Add(new ModelItem { Model = gm, Mesh = mesh, Owner = owner, World = m });
                    break;
                case Light light:
                    CollectLight(light, m);
                    break;
            }
        }

        private void CollectLight(Light light, Matrix3D m)
        {
            var c = light.Color;
            var ld = new LightData { R = c.R / 255.0 * (c.A / 255.0), G = c.G / 255.0 * (c.A / 255.0), B = c.B / 255.0 * (c.A / 255.0) };
            switch (light)
            {
                case AmbientLight _:
                    ld.Kind = LightKind.Ambient;
                    break;
                case DirectionalLight dl:
                {
                    ld.Kind = LightKind.Directional;
                    var d = m.Transform(dl.Direction).Normalized();
                    ld.Dx = d.X; ld.Dy = d.Y; ld.Dz = d.Z;
                    break;
                }
                case PointLightBase pl:
                {
                    var p = m.Transform(pl.Position);
                    ld.Px = p.X; ld.Py = p.Y; ld.Pz = p.Z;
                    ld.Range = pl.Range;
                    ld.C = pl.ConstantAttenuation; ld.L = pl.LinearAttenuation; ld.Q = pl.QuadraticAttenuation;
                    if (ld.C == 0 && ld.L == 0 && ld.Q == 0) ld.C = 1;
                    if (pl is SpotLight sl)
                    {
                        ld.Kind = LightKind.Spot;
                        var d = m.Transform(sl.Direction).Normalized();
                        ld.Dx = d.X; ld.Dy = d.Y; ld.Dz = d.Z;
                        double outer = Math.Max(0, Math.Min(180, sl.OuterConeAngle));
                        double inner = Math.Max(0, Math.Min(outer, sl.InnerConeAngle));
                        ld.CosOuter = Math.Cos(outer * Math.PI / 360.0);
                        ld.CosInner = Math.Cos(inner * Math.PI / 360.0);
                    }
                    else
                    {
                        ld.Kind = LightKind.Point;
                    }
                    break;
                }
                default:
                    return;
            }
            _lightList.Add(ld);
        }

        // ------------------------------------------------------------ Materials

        private ShadeMaterial? GetMaterial(Material? material)
        {
            if (material == null) return null;
            if (_materials.TryGetValue(material, out var sm)) return sm;

            var layers = new List<ShadeLayer>();
            Flatten(material, layers);
            sm = layers.Count == 0 ? null : new ShadeMaterial { Layers = layers.ToArray() };
            if (sm != null)
            {
                foreach (var l in sm.Layers)
                {
                    if (l.Kind == LayerKind.Specular) sm.HasSpecular = true;
                    if (l.Kind == LayerKind.Diffuse)
                    {
                        sm.HasDiffuse = true;
                        if (l.A < 0.999 || (l.Texture?.HasTransparency ?? false)) sm.Transparent = true;
                    }
                }
            }
            _materials[material] = sm!;
            return sm;
        }

        private static void Flatten(Material material, List<ShadeLayer> layers)
        {
            if (material is MaterialGroup group)
            {
                foreach (var child in group.Children)
                    if (child != null) Flatten(child, layers);
                return;
            }
            if (!(material is BrushMaterial bm) || bm.Brush == null) return;

            var brush = bm.Brush;
            var mul = bm.Color;
            var layer = new ShadeLayer
            {
                Kind = material is SpecularMaterial ? LayerKind.Specular
                     : material is EmissiveMaterial ? LayerKind.Emissive
                     : LayerKind.Diffuse,
                R = mul.R / 255.0, G = mul.G / 255.0, B = mul.B / 255.0, A = mul.A / 255.0,
                AmbR = 1, AmbG = 1, AmbB = 1,
            };

            if (brush is ISolidColorBrush solid)
            {
                var c = solid.Color;
                layer.R *= c.R / 255.0; layer.G *= c.G / 255.0; layer.B *= c.B / 255.0;
                layer.A *= c.A / 255.0 * solid.Opacity;
            }
            else
            {
                layer.Texture = TextureCache.Get(brush);
                if (layer.Texture == null) return;
            }

            if (material is DiffuseMaterial dm)
            {
                var a = dm.AmbientColor;
                layer.AmbR = a.R / 255.0; layer.AmbG = a.G / 255.0; layer.AmbB = a.B / 255.0;
            }
            else if (material is SpecularMaterial spm)
            {
                layer.Power = Math.Max(0, spm.SpecularPower);
            }

            if (layer.A <= 0 && layer.Kind == LayerKind.Diffuse && layer.Texture == null) return;
            layers.Add(layer);
        }

        // ------------------------------------------------------------ Geometry

        private int BuildTriangles(Camera camera)
        {
            var view = camera.GetViewMatrix();
            if (!view.TryInvert(out var invView)) return 0;

            // Compute view-space coordinates and the scene depth.
            var viewPositions = new Point3D[_items.Count][];
            double sceneDepth = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                _items[i].Mesh.GetRenderData(out var pos, out _, out _, out _);
                var wv = _items[i].World * view;
                var vp = new Point3D[pos.Length];
                for (int k = 0; k < pos.Length; k++)
                {
                    var p = wv.Transform(pos[k]);
                    vp[k] = p;
                    if (-p.Z > sceneDepth) sceneDepth = -p.Z;
                }
                viewPositions[i] = vp;
            }

            double aspect = (double)_rw / _rh;
            var proj = camera.GetProjectionMatrix(aspect, sceneDepth);

            _orthographic = proj.M14 == 0 && proj.M24 == 0 && proj.M34 == 0;
            var eye = invView.Transform(new Point3D(0, 0, 0));
            _eyeX = eye.X; _eyeY = eye.Y; _eyeZ = eye.Z;
            var vd = invView.Transform(new Vector3D(0, 0, 1)).Normalized();
            _vdX = vd.X; _vdY = vd.Y; _vdZ = vd.Z;

            int submitted = 0;
            var poly = new ClipVertex[8];
            var tmp = new ClipVertex[8];
            var input = new ClipVertex[3];

            for (int i = 0; i < _items.Count; i++)
            {
                var item = _items[i];
                var front = GetMaterial(item.Model.Material);
                var back = GetMaterial(item.Model.BackMaterial);
                if (front == null && back == null) continue;

                item.Mesh.GetRenderData(out var pos, out var indices, out var normals, out var tex);
                submitted += indices.Length / 3;
                if (indices.Length == 0) continue;

                _idMap.Add((item.Owner, item.Model));
                int id = _idMap.Count;

                var world = item.World;
                var normalMatrix = world.TryInvert(out var invWorld) ? invWorld.Transpose() : world;
                var vp = viewPositions[i];

                // Vertices in world space and clip space
                int n = pos.Length;
                var verts = new ClipVertex[n];
                for (int k = 0; k < n; k++)
                {
                    var wp = world.Transform(pos[k]);
                    var wn = normalMatrix.Transform(normals[k]).Normalized();
                    var v = vp[k];
                    ref var cv = ref verts[k];
                    cv.X = v.X * proj.M11 + v.Y * proj.M21 + v.Z * proj.M31 + proj.OffsetX;
                    cv.Y = v.X * proj.M12 + v.Y * proj.M22 + v.Z * proj.M32 + proj.OffsetY;
                    cv.Z = v.X * proj.M13 + v.Y * proj.M23 + v.Z * proj.M33 + proj.OffsetZ;
                    cv.W = v.X * proj.M14 + v.Y * proj.M24 + v.Z * proj.M34 + proj.M44;
                    cv.Px = wp.X; cv.Py = wp.Y; cv.Pz = wp.Z;
                    cv.Nx = wn.X; cv.Ny = wn.Y; cv.Nz = wn.Z;
                    if (tex != null) { cv.U = tex[k].X; cv.V = tex[k].Y; }
                }

                for (int t = 0; t + 2 < indices.Length; t += 3)
                {
                    ref var a = ref verts[indices[t]];
                    ref var b = ref verts[indices[t + 1]];
                    ref var c = ref verts[indices[t + 2]];

                    // Trivial rejection
                    if ((a.X > a.W && b.X > b.W && c.X > c.W) || (a.X < -a.W && b.X < -b.W && c.X < -c.W) ||
                        (a.Y > a.W && b.Y > b.W && c.Y > c.W) || (a.Y < -a.W && b.Y < -b.W && c.Y < -c.W) ||
                        (a.Z > a.W && b.Z > b.W && c.Z > c.W))
                        continue;

                    int count;
                    if (a.Z >= 0 && b.Z >= 0 && c.Z >= 0 && a.W > 1e-12 && b.W > 1e-12 && c.W > 1e-12)
                    {
                        poly[0] = a; poly[1] = b; poly[2] = c;
                        count = 3;
                    }
                    else
                    {
                        input[0] = a; input[1] = b; input[2] = c;
                        count = ClipPolygon(input, 3, tmp, poly);
                        if (count < 3) continue;
                    }

                    for (int k = 1; k + 1 < count; k++)
                        EmitTriangle(ref poly[0], ref poly[k], ref poly[k + 1], front, back, id);
                }
            }
            return submitted;
        }

        /// <summary>Clips a polygon against the planes z ≥ 0 and w ≥ ε (Sutherland–Hodgman).</summary>
        private static int ClipPolygon(ClipVertex[] input, int count, ClipVertex[] tmp, ClipVertex[] output)
        {
            count = ClipAgainst(input, count, tmp, 0);
            if (count < 3) return 0;
            return ClipAgainst(tmp, count, output, 1);
        }

        private static double PlaneDist(ref ClipVertex v, int plane) => plane == 0 ? v.Z : v.W - 1e-9;

        private static int ClipAgainst(ClipVertex[] src, int count, ClipVertex[] dst, int plane)
        {
            int outCount = 0;
            for (int i = 0; i < count; i++)
            {
                ref var cur = ref src[i];
                ref var next = ref src[(i + 1) % count];
                double dc = PlaneDist(ref cur, plane), dn = PlaneDist(ref next, plane);
                if (dc >= 0 && outCount < dst.Length) dst[outCount++] = cur;
                if ((dc >= 0) != (dn >= 0) && outCount < dst.Length)
                {
                    double t = dc / (dc - dn);
                    dst[outCount++] = Lerp(ref cur, ref next, t);
                }
            }
            return outCount;
        }

        private static ClipVertex Lerp(ref ClipVertex a, ref ClipVertex b, double t) => new ClipVertex
        {
            X = a.X + (b.X - a.X) * t, Y = a.Y + (b.Y - a.Y) * t, Z = a.Z + (b.Z - a.Z) * t, W = a.W + (b.W - a.W) * t,
            Px = a.Px + (b.Px - a.Px) * t, Py = a.Py + (b.Py - a.Py) * t, Pz = a.Pz + (b.Pz - a.Pz) * t,
            Nx = a.Nx + (b.Nx - a.Nx) * t, Ny = a.Ny + (b.Ny - a.Ny) * t, Nz = a.Nz + (b.Nz - a.Nz) * t,
            U = a.U + (b.U - a.U) * t, V = a.V + (b.V - a.V) * t,
        };

        private void EmitTriangle(ref ClipVertex a, ref ClipVertex b, ref ClipVertex c,
            ShadeMaterial? front, ShadeMaterial? back, int id)
        {
            double iwa = 1.0 / a.W, iwb = 1.0 / b.W, iwc = 1.0 / c.W;
            double xa = (a.X * iwa * 0.5 + 0.5) * _rw, ya = (0.5 - a.Y * iwa * 0.5) * _rh;
            double xb = (b.X * iwb * 0.5 + 0.5) * _rw, yb = (0.5 - b.Y * iwb * 0.5) * _rh;
            double xc = (c.X * iwc * 0.5 + 0.5) * _rw, yc = (0.5 - c.Y * iwc * 0.5) * _rh;

            double area = (xb - xa) * (yc - ya) - (xc - xa) * (yb - ya);
            if (Math.Abs(area) < 1e-12 || double.IsNaN(area)) return;

            // Counter-clockwise with y up (front face) => area < 0 in screen coordinates (y down).
            bool isBack = area > 0;
            var mat = isBack ? back : front;
            if (mat == null) return;

            double minX = Math.Min(xa, Math.Min(xb, xc)), maxX = Math.Max(xa, Math.Max(xb, xc));
            double minY = Math.Min(ya, Math.Min(yb, yc)), maxY = Math.Max(ya, Math.Max(yb, yc));
            if (maxX < 0 || maxY < 0 || minX > _rw || minY > _rh) return;

            var tri = new Tri { Back = isBack, Id = id, Material = mat };
            tri.MinX = Math.Max(0, (int)Math.Floor(minX));
            tri.MaxX = Math.Min(_rw - 1, (int)Math.Ceiling(maxX));
            tri.MinY = Math.Max(0, (int)Math.Floor(minY));
            tri.MaxY = Math.Min(_rh - 1, (int)Math.Ceiling(maxY));

            // Order the vertices so that the area is positive.
            if (area < 0)
            {
                SetVertex(tri, 0, ref a, xa, ya, iwa);
                SetVertex(tri, 1, ref c, xc, yc, iwc);
                SetVertex(tri, 2, ref b, xb, yb, iwb);
                area = -area;
            }
            else
            {
                SetVertex(tri, 0, ref a, xa, ya, iwa);
                SetVertex(tri, 1, ref b, xb, yb, iwb);
                SetVertex(tri, 2, ref c, xc, yc, iwc);
            }
            tri.InvArea = 1.0 / area;
            tri.SortKey = tri.Z0 + tri.Z1 + tri.Z2;

            (mat.Transparent ? _transparent : _opaque).Add(tri);
        }

        private static void SetVertex(Tri t, int i, ref ClipVertex v, double x, double y, double iw)
        {
            double z = v.Z * iw;
            switch (i)
            {
                case 0:
                    t.X0 = x; t.Y0 = y; t.Z0 = z; t.Iw0 = iw;
                    t.Px0 = v.Px * iw; t.Py0 = v.Py * iw; t.Pz0 = v.Pz * iw;
                    t.Nx0 = v.Nx * iw; t.Ny0 = v.Ny * iw; t.Nz0 = v.Nz * iw;
                    t.U0 = v.U * iw; t.V0 = v.V * iw;
                    break;
                case 1:
                    t.X1 = x; t.Y1 = y; t.Z1 = z; t.Iw1 = iw;
                    t.Px1 = v.Px * iw; t.Py1 = v.Py * iw; t.Pz1 = v.Pz * iw;
                    t.Nx1 = v.Nx * iw; t.Ny1 = v.Ny * iw; t.Nz1 = v.Nz * iw;
                    t.U1 = v.U * iw; t.V1 = v.V * iw;
                    break;
                default:
                    t.X2 = x; t.Y2 = y; t.Z2 = z; t.Iw2 = iw;
                    t.Px2 = v.Px * iw; t.Py2 = v.Py * iw; t.Pz2 = v.Pz * iw;
                    t.Nx2 = v.Nx * iw; t.Ny2 = v.Ny * iw; t.Nz2 = v.Nz * iw;
                    t.U2 = v.U * iw; t.V2 = v.V * iw;
                    break;
            }
        }

        // ------------------------------------------------------------ Rasterization

        private sealed class ShadeContext
        {
            public double[] Lx = Array.Empty<double>(), Ly = Array.Empty<double>(), Lz = Array.Empty<double>();
            public double[] Atten = Array.Empty<double>(), NdL = Array.Empty<double>();

            public void Ensure(int n)
            {
                if (Lx.Length >= n) return;
                Lx = new double[n]; Ly = new double[n]; Lz = new double[n];
                Atten = new double[n]; NdL = new double[n];
            }
        }

        private void Rasterize()
        {
            if (_opaque.Count == 0 && _transparent.Count == 0) return;

            // Opaque triangles front to back (the z-test rejects hidden pixels before shading),
            // transparent triangles back to front (correct blending).
            _opaque.Sort(FrontToBack);
            _transparent.Sort(BackToFront);

            int bands = EnableParallel ? Math.Max(1, Math.Min(_rh / 8, Environment.ProcessorCount * 4)) : 1;
            int bandHeight = (_rh + bands - 1) / bands;

            void RenderBand(int band)
            {
                int y0 = band * bandHeight;
                int y1 = Math.Min(_rh - 1, y0 + bandHeight - 1);
                if (y0 > y1) return;
                var ctx = new ShadeContext();
                ctx.Ensure(_lights.Length);
                foreach (var t in _opaque)
                    if (t.MaxY >= y0 && t.MinY <= y1) RasterTriangle(t, y0, y1, false, ctx);
                foreach (var t in _transparent)
                    if (t.MaxY >= y0 && t.MinY <= y1) RasterTriangle(t, y0, y1, true, ctx);
            }

            if (bands == 1) RenderBand(0);
            else Parallel.For(0, bands, RenderBand);
        }

        private void RasterTriangle(Tri t, int bandY0, int bandY1, bool blend, ShadeContext ctx)
        {
            int minY = Math.Max(t.MinY, bandY0), maxY = Math.Min(t.MaxY, bandY1);
            int minX = t.MinX, maxX = t.MaxX;

            // Edge functions: E12 -> weight of v0, E20 -> weight of v1, E01 -> weight of v2
            double a12 = t.Y1 - t.Y2, b12 = t.X2 - t.X1;
            double a20 = t.Y2 - t.Y0, b20 = t.X0 - t.X2;
            double a01 = t.Y0 - t.Y1, b01 = t.X1 - t.X0;

            for (int y = minY; y <= maxY; y++)
            {
                double py = y + 0.5;
                double px = minX + 0.5;
                double e12 = (px - t.X1) * a12 + (py - t.Y1) * b12;
                double e20 = (px - t.X2) * a20 + (py - t.Y2) * b20;
                double e01 = (px - t.X0) * a01 + (py - t.Y0) * b01;
                int row = y * _rw;

                // With a positive area all edge functions are non-negative inside the triangle.
                for (int x = minX; x <= maxX; x++, e12 += a12, e20 += a20, e01 += a01)
                {
                    if (e12 < 0 || e20 < 0 || e01 < 0) continue;

                    double w0 = e12 * t.InvArea, w1 = e20 * t.InvArea, w2 = e01 * t.InvArea;
                    double z = w0 * t.Z0 + w1 * t.Z1 + w2 * t.Z2;
                    if (z < 0 || z > 1) continue;
                    int idx = row + x;
                    float zf = (float)z;
                    if (zf >= _depth[idx]) continue;

                    Shade(t, w0, w1, w2, ctx, out double r, out double g, out double b, out double a);
                    if (a <= 0 && r <= 0 && g <= 0 && b <= 0) continue;

                    if (blend)
                    {
                        int dst = _color[idx];
                        double inv = 1 - a;
                        double dr = ((dst >> 16) & 0xFF) / 255.0, dg = ((dst >> 8) & 0xFF) / 255.0;
                        double db = (dst & 0xFF) / 255.0, da = ((dst >> 24) & 0xFF) / 255.0;
                        r += dr * inv; g += dg * inv; b += db * inv; a += da * inv;
                        _color[idx] = Pack(r, g, b, a);
                        _ids[idx] = t.Id;
                    }
                    else
                    {
                        _color[idx] = Pack(r, g, b, a);
                        _depth[idx] = zf;
                        _ids[idx] = t.Id;
                    }
                }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int Pack(double r, double g, double b, double a)
        {
            if (a > 1) a = 1; else if (a < 0) a = 0;
            if (r > a) r = a; else if (r < 0) r = 0;
            if (g > a) g = a; else if (g < 0) g = 0;
            if (b > a) b = a; else if (b < 0) b = 0;
            return (int)((uint)(a * 255 + 0.5) << 24 | (uint)(r * 255 + 0.5) << 16 | (uint)(g * 255 + 0.5) << 8 | (uint)(b * 255 + 0.5));
        }

        /// <summary>Calculates the color of a pixel (premultiplied alpha).</summary>
        private void Shade(Tri t, double w0, double w1, double w2, ShadeContext ctx,
            out double outR, out double outG, out double outB, out double outA)
        {
            double iw = w0 * t.Iw0 + w1 * t.Iw1 + w2 * t.Iw2;
            double k = 1.0 / iw;
            double px = (w0 * t.Px0 + w1 * t.Px1 + w2 * t.Px2) * k;
            double py = (w0 * t.Py0 + w1 * t.Py1 + w2 * t.Py2) * k;
            double pz = (w0 * t.Pz0 + w1 * t.Pz1 + w2 * t.Pz2) * k;
            double nx = (w0 * t.Nx0 + w1 * t.Nx1 + w2 * t.Nx2) * k;
            double ny = (w0 * t.Ny0 + w1 * t.Ny1 + w2 * t.Ny2) * k;
            double nz = (w0 * t.Nz0 + w1 * t.Nz1 + w2 * t.Nz2) * k;
            double u = (w0 * t.U0 + w1 * t.U1 + w2 * t.U2) * k;
            double v = (w0 * t.V0 + w1 * t.V1 + w2 * t.V2) * k;

            double nl = Math.Sqrt(nx * nx + ny * ny + nz * nz);
            if (nl > 1e-12) { nx /= nl; ny /= nl; nz /= nl; }
            if (t.Back) { nx = -nx; ny = -ny; nz = -nz; }

            // Lighting
            double ar = 0, ag = 0, ab = 0, dr = 0, dg = 0, db = 0;
            var lights = _lights;
            for (int i = 0; i < lights.Length; i++)
            {
                ref var L = ref lights[i];
                ctx.NdL[i] = 0;
                if (L.Kind == LightKind.Ambient)
                {
                    ar += L.R; ag += L.G; ab += L.B;
                    continue;
                }

                double lx, ly, lz, atten = 1;
                if (L.Kind == LightKind.Directional)
                {
                    lx = -L.Dx; ly = -L.Dy; lz = -L.Dz;
                }
                else
                {
                    lx = L.Px - px; ly = L.Py - py; lz = L.Pz - pz;
                    double d = Math.Sqrt(lx * lx + ly * ly + lz * lz);
                    if (d > L.Range) continue;
                    if (d > 1e-12) { lx /= d; ly /= d; lz /= d; }
                    atten = 1.0 / (L.C + L.L * d + L.Q * d * d);
                    if (L.Kind == LightKind.Spot)
                    {
                        double cosA = -(lx * L.Dx + ly * L.Dy + lz * L.Dz);
                        if (cosA <= L.CosOuter) continue;
                        if (cosA < L.CosInner)
                            atten *= (cosA - L.CosOuter) / (L.CosInner - L.CosOuter);
                    }
                }

                double ndl = nx * lx + ny * ly + nz * lz;
                if (ndl <= 0) continue;
                ctx.Lx[i] = lx; ctx.Ly[i] = ly; ctx.Lz[i] = lz;
                ctx.Atten[i] = atten; ctx.NdL[i] = ndl;
                double f = atten * ndl;
                dr += L.R * f; dg += L.G * f; db += L.B * f;
            }

            // Direction to the viewer (for highlights)
            double vx = 0, vy = 0, vz = 0;
            if (t.Material.HasSpecular)
            {
                if (_orthographic) { vx = _vdX; vy = _vdY; vz = _vdZ; }
                else
                {
                    vx = _eyeX - px; vy = _eyeY - py; vz = _eyeZ - pz;
                    double vl = Math.Sqrt(vx * vx + vy * vy + vz * vz);
                    if (vl > 1e-12) { vx /= vl; vy /= vl; vz /= vl; }
                }
            }

            double r = 0, g = 0, b = 0, alpha = 0, maxOther = 0;
            var layers = t.Material.Layers;
            for (int li = 0; li < layers.Length; li++)
            {
                var layer = layers[li];
                double cr = layer.R, cg = layer.G, cb = layer.B, ca = layer.A;
                if (layer.Texture != null)
                {
                    layer.Texture.Sample(u, v, out var tr, out var tg, out var tb, out var ta);
                    cr *= tr; cg *= tg; cb *= tb; ca *= ta;
                }

                switch (layer.Kind)
                {
                    case LayerKind.Diffuse:
                        r += cr * ca * (ar * layer.AmbR + dr);
                        g += cg * ca * (ag * layer.AmbG + dg);
                        b += cb * ca * (ab * layer.AmbB + db);
                        if (ca > alpha) alpha = ca;
                        break;

                    case LayerKind.Specular:
                    {
                        double sr = 0, sg = 0, sb = 0;
                        for (int i = 0; i < lights.Length; i++)
                        {
                            if (ctx.NdL[i] <= 0) continue;
                            double hx = ctx.Lx[i] + vx, hy = ctx.Ly[i] + vy, hz = ctx.Lz[i] + vz;
                            double hl = Math.Sqrt(hx * hx + hy * hy + hz * hz);
                            if (hl < 1e-12) continue;
                            double ndh = (nx * hx + ny * hy + nz * hz) / hl;
                            if (ndh <= 0) continue;
                            double s = Math.Pow(ndh, layer.Power) * ctx.Atten[i];
                            ref var L = ref lights[i];
                            sr += L.R * s; sg += L.G * s; sb += L.B * s;
                        }
                        r += cr * ca * sr; g += cg * ca * sg; b += cb * ca * sb;
                        if (ca > maxOther) maxOther = ca;
                        break;
                    }

                    default: // Emissive
                        r += cr * ca; g += cg * ca; b += cb * ca;
                        if (ca > maxOther) maxOther = ca;
                        break;
                }
            }

            if (!t.Material.HasDiffuse) alpha = maxOther;
            outR = r; outG = g; outB = b; outA = alpha;
        }

        // ------------------------------------------------------------ Anti-aliasing

        private void Resolve()
        {
            if (_ss == 1) return;
            int s = _ss, s2 = s * s;
            var dst = Pixels;
            void Row(int y)
            {
                for (int x = 0; x < Width; x++)
                {
                    int sa = 0, sr = 0, sg = 0, sb = 0;
                    for (int dy = 0; dy < s; dy++)
                    {
                        int row = (y * s + dy) * _rw + x * s;
                        for (int dx = 0; dx < s; dx++)
                        {
                            int c = _color[row + dx];
                            sa += (c >> 24) & 0xFF; sr += (c >> 16) & 0xFF; sg += (c >> 8) & 0xFF; sb += c & 0xFF;
                        }
                    }
                    dst[y * Width + x] = (sa / s2) << 24 | (sr / s2) << 16 | (sg / s2) << 8 | (sb / s2);
                }
            }
            if (EnableParallel) Parallel.For(0, Height, Row);
            else for (int y = 0; y < Height; y++) Row(y);
        }
    }
}
