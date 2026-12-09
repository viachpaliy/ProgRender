using System;
using Avalonia;

namespace ProgRender.Avalonia3D.Media3D
{
    /// <summary>Базовий клас тривимірної геометрії.</summary>
    public abstract class Geometry3D : Media3DObject
    {
        /// <summary>Обмежувальний паралелепіпед геометрії: (Min, Max).</summary>
        public abstract (Point3D Min, Point3D Max)? Bounds { get; }
    }

    /// <summary>
    /// Меш: набір трикутників, заданих вершинами (<see cref="Positions"/>) та
    /// індексами (<see cref="TriangleIndices"/>). Лицьовою вважається сторона,
    /// вершини якої обходяться проти годинникової стрілки.
    /// </summary>
    public sealed class MeshGeometry3D : Geometry3D
    {
        public static readonly DirectProperty<MeshGeometry3D, Point3DCollection> PositionsProperty =
            AvaloniaProperty.RegisterDirect<MeshGeometry3D, Point3DCollection>(
                nameof(Positions), o => o.Positions, (o, v) => o.Positions = v);

        public static readonly DirectProperty<MeshGeometry3D, Int32Collection> TriangleIndicesProperty =
            AvaloniaProperty.RegisterDirect<MeshGeometry3D, Int32Collection>(
                nameof(TriangleIndices), o => o.TriangleIndices, (o, v) => o.TriangleIndices = v);

        public static readonly DirectProperty<MeshGeometry3D, Vector3DCollection> NormalsProperty =
            AvaloniaProperty.RegisterDirect<MeshGeometry3D, Vector3DCollection>(
                nameof(Normals), o => o.Normals, (o, v) => o.Normals = v);

        public static readonly DirectProperty<MeshGeometry3D, TextureCoordinateCollection> TextureCoordinatesProperty =
            AvaloniaProperty.RegisterDirect<MeshGeometry3D, TextureCoordinateCollection>(
                nameof(TextureCoordinates), o => o.TextureCoordinates, (o, v) => o.TextureCoordinates = v);

        private Point3DCollection _positions = null!;
        private Int32Collection _triangleIndices = null!;
        private Vector3DCollection _normals = null!;
        private TextureCoordinateCollection _textureCoordinates = null!;

        public MeshGeometry3D()
        {
            Positions = new Point3DCollection();
            TriangleIndices = new Int32Collection();
            Normals = new Vector3DCollection();
            TextureCoordinates = new TextureCoordinateCollection();
        }

        /// <summary>Координати вершин.</summary>
        public Point3DCollection Positions
        {
            get => _positions;
            set => SetAndRaise(PositionsProperty, ref _positions, value ?? new Point3DCollection());
        }

        /// <summary>
        /// Індекси вершин трикутників (по три на трикутник). Якщо колекція порожня,
        /// трикутниками вважаються послідовні трійки вершин з Positions.
        /// </summary>
        public Int32Collection TriangleIndices
        {
            get => _triangleIndices;
            set => SetAndRaise(TriangleIndicesProperty, ref _triangleIndices, value ?? new Int32Collection());
        }

        /// <summary>
        /// Нормалі вершин (для освітлення). Якщо не задані, обчислюються автоматично
        /// усередненням нормалей суміжних трикутників.
        /// </summary>
        public Vector3DCollection Normals
        {
            get => _normals;
            set => SetAndRaise(NormalsProperty, ref _normals, value ?? new Vector3DCollection());
        }

        /// <summary>Текстурні координати вершин (u, v) для накладання 2D-пензля.</summary>
        public TextureCoordinateCollection TextureCoordinates
        {
            get => _textureCoordinates;
            set => SetAndRaise(TextureCoordinatesProperty, ref _textureCoordinates, value ?? new TextureCoordinateCollection());
        }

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

        // ---- Кеш даних для рендерера ----

        private int _cacheVersion = -1;
        private Point3D[] _cachedPositions = Array.Empty<Point3D>();
        private int[] _cachedIndices = Array.Empty<int>();
        private Vector3D[] _cachedNormals = Array.Empty<Vector3D>();
        private Point[]? _cachedTexCoords;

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

        /// <summary>Обчислює нормалі вершин усередненням (з вагою площі) нормалей трикутників.</summary>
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
