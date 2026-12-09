using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Avalonia;

namespace ProgRender.Avalonia3D.Media3D
{
    /// <summary>
    /// Мінімальний завантажувач формату Wavefront OBJ: v, vt, vn, f (багатокутники тріангулюються віялом).
    /// Матеріали (mtl) ігноруються.
    /// </summary>
    public static class ObjReader
    {
        public static MeshGeometry3D Load(string path)
        {
            using var stream = File.OpenRead(path);
            return Load(stream);
        }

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
                        vt.Add(new Point(D(parts, 1), 1 - D(parts, 2)));   // OBJ: v вгору; текстури: v вниз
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
