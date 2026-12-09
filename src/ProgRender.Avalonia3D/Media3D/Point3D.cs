using System;
using System.ComponentModel;
using System.Globalization;
using Avalonia;

namespace ProgRender.Avalonia3D.Media3D
{
    /// <summary>Точка у тривимірному просторі.</summary>
    [TypeConverter(typeof(Point3DConverter))]
    public readonly struct Point3D : IEquatable<Point3D>
    {
        public Point3D(double x, double y, double z)
        {
            X = x; Y = y; Z = z;
        }

        public double X { get; }
        public double Y { get; }
        public double Z { get; }

        public static Point3D operator +(Point3D p, Vector3D v) => new Point3D(p.X + v.X, p.Y + v.Y, p.Z + v.Z);
        public static Point3D operator -(Point3D p, Vector3D v) => new Point3D(p.X - v.X, p.Y - v.Y, p.Z - v.Z);
        public static Vector3D operator -(Point3D a, Point3D b) => new Vector3D(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Point3D operator *(Point3D p, Matrix3D m) => m.Transform(p);
        public static bool operator ==(Point3D a, Point3D b) => a.Equals(b);
        public static bool operator !=(Point3D a, Point3D b) => !a.Equals(b);
        public static explicit operator Vector3D(Point3D p) => new Vector3D(p.X, p.Y, p.Z);

        public bool Equals(Point3D other) => X == other.X && Y == other.Y && Z == other.Z;
        public override bool Equals(object? obj) => obj is Point3D p && Equals(p);
        public override int GetHashCode() => unchecked((X.GetHashCode() * 397 ^ Y.GetHashCode()) * 397 ^ Z.GetHashCode());

        public override string ToString() =>
            string.Format(CultureInfo.InvariantCulture, "{0},{1},{2}", X, Y, Z);

        /// <summary>Розбирає рядок "x,y,z" або "x y z".</summary>
        public static Point3D Parse(string s)
        {
            var v = ParseHelper.ParseDoubles(s, 3, nameof(Point3D));
            return new Point3D(v[0], v[1], v[2]);
        }
    }

    public sealed class Point3DConverter : StringTypeConverter<Point3D>
    {
        protected override Point3D Parse(string s) => Point3D.Parse(s);
    }
}
