using System;
using System.Collections.Generic;
using Avalonia;

namespace ProgRender.Avalonia3D.Media3D
{
    /// <summary>
    /// Provides methods that create meshes of standard primitives with normals and texture coordinates.
    /// </summary>
    /// <remarks>All created triangles use counter-clockwise winding when viewed from outside.</remarks>
    public static class MeshFactory
    {
        private sealed class Builder
        {
            public readonly List<Point3D> Positions = new List<Point3D>();
            public readonly List<Vector3D> Normals = new List<Vector3D>();
            public readonly List<Point> Tex = new List<Point>();
            public readonly List<int> Indices = new List<int>();

            public int Add(Point3D p, Vector3D n, Point uv)
            {
                Positions.Add(p); Normals.Add(n); Tex.Add(uv);
                return Positions.Count - 1;
            }

            public void Tri(int a, int b, int c) { Indices.Add(a); Indices.Add(b); Indices.Add(c); }

            public MeshGeometry3D Build() => new MeshGeometry3D
            {
                Positions = new Point3DCollection(Positions),
                Normals = new Vector3DCollection(Normals),
                TextureCoordinates = new TextureCoordinateCollection(Tex),
                TriangleIndices = new Int32Collection(Indices),
            };
        }

        /// <summary>Creates a box with flat-shaded faces.</summary>
        /// <param name="center">The center of the box.</param>
        /// <param name="sx">The size along the x-axis.</param>
        /// <param name="sy">The size along the y-axis.</param>
        /// <param name="sz">The size along the z-axis.</param>
        /// <returns>A mesh of 24 vertices and 12 triangles; each face is textured with the whole brush.</returns>
        public static MeshGeometry3D CreateBox(Point3D center, double sx, double sy, double sz)
        {
            var b = new Builder();
            double hx = sx / 2, hy = sy / 2, hz = sz / 2;
            void Face(Vector3D n, Vector3D u, Vector3D v)
            {
                // Face vertices: center + n*h ± u ± v; counter-clockwise when viewed from outside.
                var c = center + new Vector3D(n.X * hx, n.Y * hy, n.Z * hz);
                var du = new Vector3D(u.X * hx, u.Y * hy, u.Z * hz);
                var dv = new Vector3D(v.X * hx, v.Y * hy, v.Z * hz);
                int i0 = b.Add(c - du - dv, n, new Point(0, 1));
                int i1 = b.Add(c + du - dv, n, new Point(1, 1));
                int i2 = b.Add(c + du + dv, n, new Point(1, 0));
                int i3 = b.Add(c - du + dv, n, new Point(0, 0));
                b.Tri(i0, i1, i2); b.Tri(i2, i3, i0);
            }
            Face(new Vector3D(0, 0, 1), new Vector3D(1, 0, 0), new Vector3D(0, 1, 0));    // front
            Face(new Vector3D(0, 0, -1), new Vector3D(-1, 0, 0), new Vector3D(0, 1, 0));  // back
            Face(new Vector3D(1, 0, 0), new Vector3D(0, 0, -1), new Vector3D(0, 1, 0));   // right
            Face(new Vector3D(-1, 0, 0), new Vector3D(0, 0, 1), new Vector3D(0, 1, 0));   // left
            Face(new Vector3D(0, 1, 0), new Vector3D(1, 0, 0), new Vector3D(0, 0, -1));   // top
            Face(new Vector3D(0, -1, 0), new Vector3D(1, 0, 0), new Vector3D(0, 0, 1));   // bottom
            return b.Build();
        }

        /// <summary>Creates a cube centered at the origin.</summary>
        /// <param name="size">The edge length.</param>
        /// <returns>The cube mesh.</returns>
        public static MeshGeometry3D CreateCube(double size = 1) => CreateBox(new Point3D(0, 0, 0), size, size, size);

        /// <summary>Creates a UV sphere.</summary>
        /// <param name="center">The center of the sphere.</param>
        /// <param name="radius">The radius.</param>
        /// <param name="slices">The number of segments around the y-axis (at least 3).</param>
        /// <param name="stacks">The number of segments from pole to pole (at least 2).</param>
        /// <returns>The sphere mesh; u runs around the y-axis and v from the top pole to the bottom pole.</returns>
        public static MeshGeometry3D CreateSphere(Point3D center, double radius, int slices = 32, int stacks = 16)
        {
            slices = Math.Max(3, slices); stacks = Math.Max(2, stacks);
            var b = new Builder();
            for (int i = 0; i <= stacks; i++)
            {
                double phi = Math.PI * i / stacks;          // 0 (top) .. PI (bottom)
                double y = Math.Cos(phi), r = Math.Sin(phi);
                for (int j = 0; j <= slices; j++)
                {
                    double theta = 2 * Math.PI * j / slices;
                    var n = new Vector3D(r * Math.Sin(theta), y, r * Math.Cos(theta));
                    b.Add(center + n * radius, n, new Point((double)j / slices, (double)i / stacks));
                }
            }
            int row = slices + 1;
            for (int i = 0; i < stacks; i++)
                for (int j = 0; j < slices; j++)
                {
                    int a = i * row + j, c = a + row;
                    if (i != 0) b.Tri(a, c, a + 1);
                    if (i != stacks - 1) b.Tri(a + 1, c, c + 1);
                }
            return b.Build();
        }

        /// <summary>Creates a cylinder or a truncated cone along the y-axis.</summary>
        /// <param name="center">The center of the bottom base.</param>
        /// <param name="bottomRadius">The radius of the bottom base.</param>
        /// <param name="topRadius">The radius of the top base.</param>
        /// <param name="height">The height along the y-axis.</param>
        /// <param name="slices">The number of segments around the axis (at least 3).</param>
        /// <param name="caps"><see langword="true"/> to close the bases; otherwise, <see langword="false"/>.</param>
        /// <returns>The cylinder mesh.</returns>
        public static MeshGeometry3D CreateCylinder(Point3D center, double bottomRadius, double topRadius, double height,
            int slices = 32, bool caps = true)
        {
            slices = Math.Max(3, slices);
            var b = new Builder();
            double slope = (bottomRadius - topRadius) / height;
            for (int j = 0; j <= slices; j++)
            {
                double t = 2 * Math.PI * j / slices;
                double sx = Math.Sin(t), cz = Math.Cos(t);
                var n = new Vector3D(sx, slope, cz).Normalized();
                b.Add(center + new Vector3D(sx * bottomRadius, 0, cz * bottomRadius), n, new Point((double)j / slices, 1));
                b.Add(center + new Vector3D(sx * topRadius, height, cz * topRadius), n, new Point((double)j / slices, 0));
            }
            for (int j = 0; j < slices; j++)
            {
                int i0 = j * 2, i1 = i0 + 1, i2 = i0 + 2, i3 = i0 + 3;
                b.Tri(i0, i2, i1); b.Tri(i1, i2, i3);
            }
            if (caps)
            {
                void Cap(double y, double radius, Vector3D n, bool top)
                {
                    if (radius <= 0) return;
                    int c = b.Add(center + new Vector3D(0, y, 0), n, new Point(0.5, 0.5));
                    int first = b.Positions.Count;
                    for (int j = 0; j <= slices; j++)
                    {
                        double t = 2 * Math.PI * j / slices;
                        double sx = Math.Sin(t), cz = Math.Cos(t);
                        b.Add(center + new Vector3D(sx * radius, y, cz * radius), n, new Point(0.5 + sx / 2, 0.5 - cz / 2));
                    }
                    for (int j = 0; j < slices; j++)
                    {
                        if (top) b.Tri(c, first + j, first + j + 1);
                        else b.Tri(c, first + j + 1, first + j);
                    }
                }
                Cap(0, bottomRadius, new Vector3D(0, -1, 0), false);
                Cap(height, topRadius, new Vector3D(0, 1, 0), true);
            }
            return b.Build();
        }

        /// <summary>Creates a cone along the y-axis.</summary>
        /// <param name="center">The center of the base.</param>
        /// <param name="radius">The radius of the base.</param>
        /// <param name="height">The height along the y-axis.</param>
        /// <param name="slices">The number of segments around the axis (at least 3).</param>
        /// <returns>The cone mesh.</returns>
        public static MeshGeometry3D CreateCone(Point3D center, double radius, double height, int slices = 32) =>
            CreateCylinder(center, radius, 0, height, slices);

        /// <summary>Creates a torus in the xz-plane.</summary>
        /// <param name="center">The center of the torus.</param>
        /// <param name="majorRadius">The distance from the center to the center of the tube.</param>
        /// <param name="minorRadius">The radius of the tube.</param>
        /// <param name="majorSegments">The number of segments around the center.</param>
        /// <param name="minorSegments">The number of segments around the tube.</param>
        /// <returns>The torus mesh.</returns>
        public static MeshGeometry3D CreateTorus(Point3D center, double majorRadius, double minorRadius, int majorSegments = 48, int minorSegments = 24)
        {
            var b = new Builder();
            for (int i = 0; i <= majorSegments; i++)
            {
                double u = 2 * Math.PI * i / majorSegments;
                var dir = new Vector3D(Math.Cos(u), 0, -Math.Sin(u));
                for (int j = 0; j <= minorSegments; j++)
                {
                    double v = 2 * Math.PI * j / minorSegments;
                    var n = dir * Math.Cos(v) + new Vector3D(0, Math.Sin(v), 0);
                    var p = center + dir * majorRadius + n * minorRadius;
                    b.Add(p, n, new Point((double)i / majorSegments, (double)j / minorSegments));
                }
            }
            int row = minorSegments + 1;
            for (int i = 0; i < majorSegments; i++)
                for (int j = 0; j < minorSegments; j++)
                {
                    int a = i * row + j, c = a + row;
                    b.Tri(a, c, a + 1); b.Tri(a + 1, c, c + 1);
                }
            return b.Build();
        }

        /// <summary>Creates a rectangular plane in the xz-plane facing +Y, divided into a grid.</summary>
        /// <param name="center">The center of the plane.</param>
        /// <param name="width">The size along the x-axis.</param>
        /// <param name="depth">The size along the z-axis.</param>
        /// <param name="divX">The number of grid cells along the x-axis (at least 1).</param>
        /// <param name="divZ">The number of grid cells along the z-axis (at least 1).</param>
        /// <returns>The plane mesh; the texture covers the whole plane once.</returns>
        public static MeshGeometry3D CreatePlane(Point3D center, double width, double depth, int divX = 1, int divZ = 1)
        {
            divX = Math.Max(1, divX); divZ = Math.Max(1, divZ);
            var b = new Builder();
            var n = new Vector3D(0, 1, 0);
            for (int i = 0; i <= divZ; i++)
                for (int j = 0; j <= divX; j++)
                {
                    double u = (double)j / divX, v = (double)i / divZ;
                    b.Add(center + new Vector3D((u - 0.5) * width, 0, (v - 0.5) * depth), n, new Point(u, v));
                }
            int row = divX + 1;
            for (int i = 0; i < divZ; i++)
                for (int j = 0; j < divX; j++)
                {
                    int a = i * row + j, c = a + row;
                    b.Tri(a, c, a + 1); b.Tri(a + 1, c, c + 1);
                }
            return b.Build();
        }

        /// <summary>Creates the surface y = f(x, z) over a rectangular region.</summary>
        /// <param name="f">The function that returns the height y for the coordinates x and z.</param>
        /// <param name="xMin">The minimum x-coordinate.</param>
        /// <param name="xMax">The maximum x-coordinate.</param>
        /// <param name="zMin">The minimum z-coordinate.</param>
        /// <param name="zMax">The maximum z-coordinate.</param>
        /// <param name="divX">The number of grid cells along the x-axis (at least 1).</param>
        /// <param name="divZ">The number of grid cells along the z-axis (at least 1).</param>
        /// <returns>The surface mesh with smooth normals.</returns>
        public static MeshGeometry3D CreateSurface(Func<double, double, double> f,
            double xMin, double xMax, double zMin, double zMax, int divX = 64, int divZ = 64)
        {
            divX = Math.Max(1, divX); divZ = Math.Max(1, divZ);
            var b = new Builder();
            for (int i = 0; i <= divZ; i++)
                for (int j = 0; j <= divX; j++)
                {
                    double u = (double)j / divX, v = (double)i / divZ;
                    double x = xMin + (xMax - xMin) * u, z = zMin + (zMax - zMin) * v;
                    b.Add(new Point3D(x, f(x, z), z), default, new Point(u, v));
                }
            int row = divX + 1;
            for (int i = 0; i < divZ; i++)
                for (int j = 0; j < divX; j++)
                {
                    int a = i * row + j, c = a + row;
                    b.Tri(a, c, a + 1); b.Tri(a + 1, c, c + 1);
                }
            var normals = MeshGeometry3D.ComputeNormals(b.Positions.ToArray(), b.Indices.ToArray());
            b.Normals.Clear();
            b.Normals.AddRange(normals);
            return b.Build();
        }
    }
}
