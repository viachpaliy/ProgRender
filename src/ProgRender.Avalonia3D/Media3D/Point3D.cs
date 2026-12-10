using System;
using System.ComponentModel;
using System.Globalization;
using Avalonia;

namespace ProgRender.Avalonia3D.Media3D
{
    /// <summary>
    /// Represents an x-, y- and z-coordinate point in 3D space.
    /// </summary>
    [TypeConverter(typeof(Point3DConverter))]
    public readonly struct Point3D : IEquatable<Point3D>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Point3D"/> structure.
        /// </summary>
        /// <param name="x">The x-coordinate.</param>
        /// <param name="y">The y-coordinate.</param>
        /// <param name="z">The z-coordinate.</param>
        public Point3D(double x, double y, double z)
        {
            X = x; Y = y; Z = z;
        }

        /// <summary>Gets the x-coordinate of the point.</summary>
        public double X { get; }

        /// <summary>Gets the y-coordinate of the point.</summary>
        public double Y { get; }

        /// <summary>Gets the z-coordinate of the point.</summary>
        public double Z { get; }

        /// <summary>Translates a point by a vector.</summary>
        /// <param name="p">The point to translate.</param>
        /// <param name="v">The offset.</param>
        /// <returns>The translated point.</returns>
        public static Point3D operator +(Point3D p, Vector3D v) => new Point3D(p.X + v.X, p.Y + v.Y, p.Z + v.Z);

        /// <summary>Translates a point by the negation of a vector.</summary>
        /// <param name="p">The point to translate.</param>
        /// <param name="v">The offset to subtract.</param>
        /// <returns>The translated point.</returns>
        public static Point3D operator -(Point3D p, Vector3D v) => new Point3D(p.X - v.X, p.Y - v.Y, p.Z - v.Z);

        /// <summary>Returns the vector from one point to another.</summary>
        /// <param name="a">The end point.</param>
        /// <param name="b">The start point.</param>
        /// <returns>The vector from <paramref name="b"/> to <paramref name="a"/>.</returns>
        public static Vector3D operator -(Point3D a, Point3D b) => new Vector3D(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

        /// <summary>Transforms a point by a matrix.</summary>
        /// <param name="p">The point to transform.</param>
        /// <param name="m">The transformation matrix.</param>
        /// <returns>The transformed point.</returns>
        public static Point3D operator *(Point3D p, Matrix3D m) => m.Transform(p);

        /// <summary>Determines whether two points are equal.</summary>
        /// <param name="a">The first point.</param>
        /// <param name="b">The second point.</param>
        /// <returns><see langword="true"/> if the points are equal; otherwise, <see langword="false"/>.</returns>
        public static bool operator ==(Point3D a, Point3D b) => a.Equals(b);

        /// <summary>Determines whether two points are not equal.</summary>
        /// <param name="a">The first point.</param>
        /// <param name="b">The second point.</param>
        /// <returns><see langword="true"/> if the points differ; otherwise, <see langword="false"/>.</returns>
        public static bool operator !=(Point3D a, Point3D b) => !a.Equals(b);

        /// <summary>Converts a point to a vector with the same coordinates.</summary>
        /// <param name="p">The point to convert.</param>
        /// <returns>The vector from the origin to <paramref name="p"/>.</returns>
        public static explicit operator Vector3D(Point3D p) => new Vector3D(p.X, p.Y, p.Z);

        /// <inheritdoc/>
        public bool Equals(Point3D other) => X == other.X && Y == other.Y && Z == other.Z;

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is Point3D p && Equals(p);

        /// <inheritdoc/>
        public override int GetHashCode() => unchecked((X.GetHashCode() * 397 ^ Y.GetHashCode()) * 397 ^ Z.GetHashCode());

        /// <summary>Returns the string representation of the point in the form "x,y,z".</summary>
        /// <returns>The point formatted with the invariant culture.</returns>
        public override string ToString() =>
            string.Format(CultureInfo.InvariantCulture, "{0},{1},{2}", X, Y, Z);

        /// <summary>
        /// Converts a string in the form "x,y,z" or "x y z" to a <see cref="Point3D"/>.
        /// </summary>
        /// <param name="s">The string to parse.</param>
        /// <returns>The parsed point.</returns>
        /// <exception cref="FormatException"><paramref name="s"/> does not contain exactly three numbers.</exception>
        public static Point3D Parse(string s)
        {
            var v = ParseHelper.ParseDoubles(s, 3, nameof(Point3D));
            return new Point3D(v[0], v[1], v[2]);
        }
    }

    /// <summary>
    /// Converts strings to <see cref="Point3D"/> values.
    /// </summary>
    public sealed class Point3DConverter : StringTypeConverter<Point3D>
    {
        /// <inheritdoc/>
        protected override Point3D Parse(string s) => Point3D.Parse(s);
    }
}
