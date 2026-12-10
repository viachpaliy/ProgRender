using System;
using Avalonia;

namespace ProgRender.Avalonia3D.Media3D
{
    /// <summary>
    /// Serves as the base class for 3D geometries.
    /// </summary>
    public abstract class Geometry3D : Media3DObject
    {
        /// <summary>
        /// Gets the axis-aligned bounding box of the geometry.
        /// </summary>
        /// <value>
        /// The minimum and maximum corners of the box, or <see langword="null"/> if the geometry is empty.
        /// </value>
        public abstract (Point3D Min, Point3D Max)? Bounds { get; }
    }

    /// <summary>
    /// Represents a triangle mesh defined by vertex positions (<see cref="Positions"/>) and
    /// triangle indices (<see cref="TriangleIndices"/>).
    /// </summary>
    /// <remarks>
    /// The front face of a triangle is the side from which its vertices appear in
    /// counter-clockwise order.
    /// </remarks>
    /// <example>
    /// The following XAML defines a single triangle:
    /// <code language="xml">
    /// &lt;p3d:MeshGeometry3D Positions="0,0,0 1,0,0 0,1,0" TriangleIndices="0,1,2" /&gt;
    /// </code>
    /// </example>
    public sealed class MeshGeometry3D : Geometry3D
    {
        /// <summary>
        /// Defines the <see cref="Positions"/> property.
        /// </summary>
        public static readonly DirectProperty<MeshGeometry3D, Point3DCollection> PositionsProperty =
            AvaloniaProperty.RegisterDirect<MeshGeometry3D, Point3DCollection>(
                nameof(Positions), o => o.Positions, (o, v) => o.Positions = v);

        /// <summary>
        /// Defines the <see cref="TriangleIndices"/> property.
        /// </summary>
        public static readonly DirectProperty<MeshGeometry3D, Int32Collection> TriangleIndicesProperty =
            AvaloniaProperty.RegisterDirect<MeshGeometry3D, Int32Collection>(
                nameof(TriangleIndices), o => o.TriangleIndices, (o, v) => o.TriangleIndices = v);

        /// <summary>
        /// Defines the <see cref="Normals"/> property.
        /// </summary>
        public static readonly DirectProperty<MeshGeometry3D, Vector3DCollection> NormalsProperty =
            AvaloniaProperty.RegisterDirect<MeshGeometry3D, Vector3DCollection>(
                nameof(Normals), o => o.Normals, (o, v) => o.Normals = v);

        /// <summary>
        /// Defines the <see cref="TextureCoordinates"/> property.
        /// </summary>
        public static readonly DirectProperty<MeshGeometry3D, TextureCoordinateCollection> TextureCoordinatesProperty =
            AvaloniaProperty.RegisterDirect<MeshGeometry3D, TextureCoordinateCollection>(
                nameof(TextureCoordinates), o => o.TextureCoordinates, (o, v) => o.TextureCoordinates = v);

        private Point3DCollection _positions = null!;
        private Int32Collection _triangleIndices = null!;
        private Vector3DCollection _normals = null!;
        private TextureCoordinateCollection _textureCoordinates = null!;

        /// <summary>
        /// Initializes a new instance of the <see cref="MeshGeometry3D"/> class with empty collections.
        /// </summary>
        public MeshGeometry3D()
        {
            Positions = new Point3DCollection();
            TriangleIndices = new Int32Collection();
            Normals = new Vector3DCollection();
            TextureCoordinates = new TextureCoordinateCollection();
        }

        /// <summary>
        /// Gets or sets the vertex positions.
        /// </summary>
        /// <value>The vertex positions. Setting <see langword="null"/> assigns an empty collection.</value>
        public Point3DCollection Positions
        {
            get => _positions;
            set => SetAndRaise(PositionsProperty, ref _positions, value ?? new Point3DCollection());
        }

        /// <summary>
        /// Gets or sets the vertex indices of the triangles, three per triangle.
        /// </summary>
        /// <value>
        /// The triangle indices. If the collection is empty, consecutive triples of
        /// <see cref="Positions"/> form the triangles. Triangles that reference a missing vertex
        /// are ignored.
        /// </value>
        public Int32Collection TriangleIndices
        {
            get => _triangleIndices;
            set => SetAndRaise(TriangleIndicesProperty, ref _triangleIndices, value ?? new Int32Collection());
        }

        /// <summary>
        /// Gets or sets the vertex normals used for lighting.
        /// </summary>
        /// <value>
        /// The normals, one per vertex. If the count does not match <see cref="Positions"/>, the
        /// normals are calculated automatically by <see cref="ComputeNormals"/>.
        /// </value>
        public Vector3DCollection Normals
        {
            get => _normals;
            set => SetAndRaise(NormalsProperty, ref _normals, value ?? new Vector3DCollection());
        }

        /// <summary>
        /// Gets or sets the texture coordinates (u, v) used to map a 2D brush onto the mesh.
        /// </summary>
        /// <value>
        /// The texture coordinates, one per vertex: (0,0) is the top-left corner of the brush and
        /// (1,1) the bottom-right corner; outside that range the texture repeats. Ignored if the
        /// count does not match <see cref="Positions"/>.
        /// </value>
        public TextureCoordinateCollection TextureCoordinates
        {
            get => _textureCoordinates;
            set => SetAndRaise(TextureCoordinatesProperty, ref _textureCoordinates, value ?? new TextureCoordinateCollection());
        }

        /// <inheritdoc/>
        public override (Point3D Min, Point3D Max)? Bounds
        {
            get
            {
                if (Positions.Count == 0) return null;
                double minX = double.MaxValue, minY = double.MaxValue, minZ = double.MaxValue;
                double maxX = double.MinValue, maxY = double.MinValue, maxZ = double.MinValue;
                foreach (var p in Positions)
                {
                    minX = Math.Min(minX, p.X); minY = Math.Min(minY, p.Y); minZ = Math.Min(minZ, p.Z);
                    maxX = Math.Max(maxX, p.X); maxY = Math.Max(maxY, p.Y); maxZ = Math.Max(maxZ, p.Z);
                }
                return (new Point3D(minX, minY, minZ), new Point3D(maxX, maxY, maxZ));
            }
        }

        // ---- Data cache for the renderer ----

        private int _cacheVersion = -1;
        private Point3D[] _cachedPositions = Array.Empty<Point3D>();
        private int[] _cachedIndices = Array.Empty<int>();
        private Vector3D[] _cachedNormals = Array.Empty<Vector3D>();
        private Point[]? _cachedTexCoords;

        /// <summary>
        /// Returns validated arrays of the mesh data, rebuilding them only after a change.
        /// </summary>
        /// <param name="positions">When this method returns, contains the vertex positions.</param>
        /// <param name="indices">When this method returns, contains the valid triangle indices.</param>
        /// <param name="normals">When this method returns, contains the normalized vertex normals.</param>
        /// <param name="texCoords">
        /// When this method returns, contains the texture coordinates, or <see langword="null"/> if not set.
        /// </param>
        internal void GetRenderData(out Point3D[] positions, out int[] indices, out Vector3D[] normals, out Point[]? texCoords)
        {
            if (_cacheVersion != Version)
                BuildCache();
            positions = _cachedPositions;
            indices = _cachedIndices;
            normals = _cachedNormals;
            texCoords = _cachedTexCoords;
        }

        private void BuildCache()
        {
            var pos = new Point3D[Positions.Count];
            Positions.CopyTo(pos, 0);

            int[] idx;
            if (TriangleIndices.Count > 0)
            {
                int n = TriangleIndices.Count / 3 * 3;
                var list = new System.Collections.Generic.List<int>(n);
                for (int i = 0; i < n; i += 3)
                {
                    int a = TriangleIndices[i], b = TriangleIndices[i + 1], c = TriangleIndices[i + 2];
                    if ((uint)a < (uint)pos.Length && (uint)b < (uint)pos.Length && (uint)c < (uint)pos.Length)
                    {
                        list.Add(a); list.Add(b); list.Add(c);
                    }
                }
                idx = list.ToArray();
            }
            else
            {
                int n = pos.Length / 3 * 3;
                idx = new int[n];
                for (int i = 0; i < n; i++) idx[i] = i;
            }

            Vector3D[] normals;
            if (Normals.Count == pos.Length && pos.Length > 0)
            {
                normals = new Vector3D[pos.Length];
                for (int i = 0; i < normals.Length; i++) normals[i] = Normals[i].Normalized();
            }
            else
            {
                normals = ComputeNormals(pos, idx);
            }

            Point[]? tex = null;
            if (TextureCoordinates.Count == pos.Length && pos.Length > 0)
            {
                tex = new Point[pos.Length];
                TextureCoordinates.CopyTo(tex, 0);
            }

            _cachedPositions = pos;
            _cachedIndices = idx;
            _cachedNormals = normals;
            _cachedTexCoords = tex;
            _cacheVersion = Version;
        }

        /// <summary>
        /// Calculates smooth vertex normals by averaging the area-weighted normals of adjacent triangles.
        /// </summary>
        /// <param name="positions">The vertex positions.</param>
        /// <param name="indices">The triangle indices, three per triangle.</param>
        /// <returns>The normalized vertex normals, one per element of <paramref name="positions"/>.</returns>
        public static Vector3D[] ComputeNormals(Point3D[] positions, int[] indices)
        {
            var normals = new Vector3D[positions.Length];
            for (int i = 0; i + 2 < indices.Length; i += 3)
            {
                int a = indices[i], b = indices[i + 1], c = indices[i + 2];
                var n = Vector3DMath.CrossProduct(positions[b] - positions[a], positions[c] - positions[a]);
                normals[a] += n; normals[b] += n; normals[c] += n;
            }
            for (int i = 0; i < normals.Length; i++) normals[i] = normals[i].Normalized();
            return normals;
        }
    }
}
