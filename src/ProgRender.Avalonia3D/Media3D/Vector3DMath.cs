using System;
using Avalonia;

namespace ProgRender.Avalonia3D.Media3D
{
    /// <summary>
    /// Provides operations on <see cref="Vector3D"/> that the type itself does not offer,
    /// such as the cross product, the angle between vectors and safe normalization.
    /// </summary>
    public static class Vector3DMath
    {
        /// <summary>Calculates the cross product of two vectors.</summary>
        /// <param name="a">The first vector.</param>
        /// <param name="b">The second vector.</param>
        /// <returns>The vector <paramref name="a"/> × <paramref name="b"/>.</returns>
        public static Vector3D CrossProduct(Vector3D a, Vector3D b) =>
            new Vector3D(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

        /// <summary>Calculates the cross product of this vector and another vector.</summary>
        /// <param name="a">The first vector.</param>
        /// <param name="b">The second vector.</param>
        /// <returns>The vector <paramref name="a"/> × <paramref name="b"/>.</returns>
        public static Vector3D Cross(this Vector3D a, Vector3D b) => CrossProduct(a, b);

        /// <summary>Calculates the dot product of two vectors.</summary>
        /// <param name="a">The first vector.</param>
        /// <param name="b">The second vector.</param>
        /// <returns>The scalar <paramref name="a"/> · <paramref name="b"/>.</returns>
        public static double DotProduct(Vector3D a, Vector3D b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        /// <summary>Calculates the squared length of a vector.</summary>
        /// <param name="v">The vector.</param>
        /// <returns>The squared length of <paramref name="v"/>.</returns>
        public static double LengthSquared(this Vector3D v) => v.X * v.X + v.Y * v.Y + v.Z * v.Z;

        /// <summary>Returns a unit vector with the same direction.</summary>
        /// <param name="v">The vector to normalize.</param>
        /// <returns>
        /// The normalized vector, or <paramref name="v"/> unchanged if its length is (close to) zero.
        /// </returns>
        public static Vector3D Normalized(this Vector3D v)
        {
            var len = v.Length;
            return len > 1e-12 ? new Vector3D(v.X / len, v.Y / len, v.Z / len) : v;
        }

        /// <summary>Calculates the angle between two vectors.</summary>
        /// <param name="a">The first vector.</param>
        /// <param name="b">The second vector.</param>
        /// <returns>The angle, in degrees, in the range [0, 180].</returns>
        public static double AngleBetween(Vector3D a, Vector3D b)
        {
            var d = DotProduct(a.Normalized(), b.Normalized());
            d = d < -1 ? -1 : d > 1 ? 1 : d;
            return Math.Acos(d) * 180.0 / Math.PI;
        }

        /// <summary>Calculates the angle between this vector and another vector.</summary>
        /// <param name="a">The first vector.</param>
        /// <param name="b">The second vector.</param>
        /// <returns>The angle, in degrees, in the range [0, 180].</returns>
        public static double AngleTo(this Vector3D a, Vector3D b) => AngleBetween(a, b);

        /// <summary>Converts a vector to a point with the same coordinates.</summary>
        /// <param name="v">The vector to convert.</param>
        /// <returns>The point at the end of <paramref name="v"/> drawn from the origin.</returns>
        public static Point3D ToPoint3D(this Vector3D v) => new Point3D(v.X, v.Y, v.Z);
    }
}
