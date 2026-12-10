using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Avalonia;

namespace ProgRender.Avalonia3D.Media3D
{
    /// <summary>
    /// Provides a minimal reader for Wavefront OBJ files.
    /// </summary>
    /// <remarks>
    /// The reader supports the <c>v</c>, <c>vt</c>, <c>vn</c> and <c>f</c> statements, including
    /// negative (relative) indices. Polygons are triangulated as fans. Materials (<c>mtl</c>),
    /// groups and other statements are ignored.
    /// </remarks>
    public static class ObjReader
    {
        /// <summary>
        /// Loads a mesh from the specified OBJ file.
        /// </summary>
        /// <param name="path">The path of the file.</param>
        /// <returns>The loaded mesh.</returns>
        /// <exception cref="IOException">The file cannot be opened or read.</exception>
        /// <exception cref="FormatException">A coordinate in the file is not a valid number.</exception>
        public static MeshGeometry3D Load(string path)
        {
            using var stream = File.OpenRead(path);
            return Load(stream);
        }

        /// <summary>
        /// Loads a mesh from a stream that contains OBJ data.
        /// </summary>
        /// <param name="stream">The stream to read. It is closed when the method returns.</param>
        /// <returns>
        /// The loaded mesh. <see cref="MeshGeometry3D.TextureCoordinates"/> and
        /// <see cref="MeshGeometry3D.Normals"/> are set only if the file defines them.
        /// </returns>
        /// <exception cref="FormatException">A coordinate in the data is not a valid number.</exception>
        public static MeshGeometry3D Load(Stream stream)
        {
            var v = new List<Point3D>();
            var vt = new List<Point>();
            var vn = new List<Vector3D>();

            var positions = new List<Point3D>();
            var tex = new List<Point>();
            var normals = new List<Vector3D>();
            var indices = new List<int>();
            var cache = new Dictionary<(int, int, int), int>();
            bool anyTex = false, anyNormal = false;

            using var reader = new StreamReader(stream);
            string? line;
            var face = new List<int>();
            while ((line = reader.ReadLine()) != null)
            {
                line = line.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                switch (parts[0])
                {
                    case "v":
                        v.Add(new Point3D(D(parts, 1), D(parts, 2), D(parts, 3)));
                        break;
                    case "vt":
                        vt.Add(new Point(D(parts, 1), 1 - D(parts, 2)));   // OBJ: v points up; textures: v points down
                        break;
                    case "vn":
                        vn.Add(new Vector3D(D(parts, 1), D(parts, 2), D(parts, 3)));
                        break;
                    case "f":
                        face.Clear();
                        for (int i = 1; i < parts.Length; i++)
                        {
                            var refs = parts[i].Split('/');
                            int pi = Resolve(refs[0], v.Count);
                            int ti = refs.Length > 1 && refs[1].Length > 0 ? Resolve(refs[1], vt.Count) : -1;
                            int ni = refs.Length > 2 && refs[2].Length > 0 ? Resolve(refs[2], vn.Count) : -1;
                            if (pi < 0) continue;
                            var key = (pi, ti, ni);
                            if (!cache.TryGetValue(key, out int index))
                            {
                                index = positions.Count;
                                positions.Add(v[pi]);
                                tex.Add(ti >= 0 ? vt[ti] : default);
                                normals.Add(ni >= 0 ? vn[ni] : default);
                                anyTex |= ti >= 0;
                                anyNormal |= ni >= 0;
                                cache[key] = index;
                            }
                            face.Add(index);
                        }
                        for (int i = 1; i + 1 < face.Count; i++)
                        {
                            indices.Add(face[0]); indices.Add(face[i]); indices.Add(face[i + 1]);
                        }
                        break;
                }
            }

            var mesh = new MeshGeometry3D
            {
                Positions = new Point3DCollection(positions),
                TriangleIndices = new Int32Collection(indices),
            };
            if (anyTex) mesh.TextureCoordinates = new TextureCoordinateCollection(tex);
            if (anyNormal) mesh.Normals = new Vector3DCollection(normals);
            return mesh;
        }

        private static double D(string[] parts, int i) =>
            i < parts.Length ? double.Parse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture) : 0;

        private static int Resolve(string s, int count)
        {
            if (!int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int i)) return -1;
            int r = i > 0 ? i - 1 : count + i;
            return r >= 0 && r < count ? r : -1;
        }
    }
}
