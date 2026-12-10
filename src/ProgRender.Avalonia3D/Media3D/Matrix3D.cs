using System;
using System.ComponentModel;
using System.Globalization;
using Avalonia;

namespace ProgRender.Avalonia3D.Media3D
{
    /// <summary>
    /// Represents a 4 × 4 matrix used for transformations in 3D space.
    /// </summary>
    /// <remarks>
    /// The matrix uses the row-vector convention, as in WPF: a point is transformed as
    /// p' = p * M, and the translation is stored in the fourth row
    /// (<see cref="OffsetX"/>, <see cref="OffsetY"/>, <see cref="OffsetZ"/>).
    /// Consequently, in the product A * B the transform A is applied first.
    /// </remarks>
    [TypeConverter(typeof(Matrix3DConverter))]
    public readonly struct Matrix3D : IEquatable<Matrix3D>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Matrix3D"/> structure.
        /// </summary>
        /// <param name="m11">The value in row 1, column 1.</param>
        /// <param name="m12">The value in row 1, column 2.</param>
        /// <param name="m13">The value in row 1, column 3.</param>
        /// <param name="m14">The value in row 1, column 4.</param>
        /// <param name="m21">The value in row 2, column 1.</param>
        /// <param name="m22">The value in row 2, column 2.</param>
        /// <param name="m23">The value in row 2, column 3.</param>
        /// <param name="m24">The value in row 2, column 4.</param>
        /// <param name="m31">The value in row 3, column 1.</param>
        /// <param name="m32">The value in row 3, column 2.</param>
        /// <param name="m33">The value in row 3, column 3.</param>
        /// <param name="m34">The value in row 3, column 4.</param>
        /// <param name="offsetX">The x-translation (row 4, column 1).</param>
        /// <param name="offsetY">The y-translation (row 4, column 2).</param>
        /// <param name="offsetZ">The z-translation (row 4, column 3).</param>
        /// <param name="m44">The value in row 4, column 4.</param>
        public Matrix3D(
            double m11, double m12, double m13, double m14,
            double m21, double m22, double m23, double m24,
            double m31, double m32, double m33, double m34,
            double offsetX, double offsetY, double offsetZ, double m44)
        {
            M11 = m11; M12 = m12; M13 = m13; M14 = m14;
            M21 = m21; M22 = m22; M23 = m23; M24 = m24;
            M31 = m31; M32 = m32; M33 = m33; M34 = m34;
            OffsetX = offsetX; OffsetY = offsetY; OffsetZ = offsetZ; M44 = m44;
        }

        /// <summary>Gets the value in row 1, column 1.</summary>
        public double M11 { get; }

        /// <summary>Gets the value in row 1, column 2.</summary>
        public double M12 { get; }

        /// <summary>Gets the value in row 1, column 3.</summary>
        public double M13 { get; }

        /// <summary>Gets the value in row 1, column 4.</summary>
        public double M14 { get; }

        /// <summary>Gets the value in row 2, column 1.</summary>
        public double M21 { get; }

        /// <summary>Gets the value in row 2, column 2.</summary>
        public double M22 { get; }

        /// <summary>Gets the value in row 2, column 3.</summary>
        public double M23 { get; }

        /// <summary>Gets the value in row 2, column 4.</summary>
        public double M24 { get; }

        /// <summary>Gets the value in row 3, column 1.</summary>
        public double M31 { get; }

        /// <summary>Gets the value in row 3, column 2.</summary>
        public double M32 { get; }

        /// <summary>Gets the value in row 3, column 3.</summary>
        public double M33 { get; }

        /// <summary>Gets the value in row 3, column 4.</summary>
        public double M34 { get; }

        /// <summary>Gets the x-translation (row 4, column 1).</summary>
        public double OffsetX { get; }

        /// <summary>Gets the y-translation (row 4, column 2).</summary>
        public double OffsetY { get; }

        /// <summary>Gets the z-translation (row 4, column 3).</summary>
        public double OffsetZ { get; }

        /// <summary>Gets the value in row 4, column 4.</summary>
        public double M44 { get; }

        /// <summary>Gets the identity matrix.</summary>
        public static Matrix3D Identity { get; } = new Matrix3D(1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1);

        /// <summary>Gets a value indicating whether this matrix is the identity matrix.</summary>
        public bool IsIdentity => Equals(Identity);

        /// <summary>
        /// Gets a value indicating whether this matrix is affine, that is, has no perspective component.
        /// </summary>
        public bool IsAffine => M14 == 0 && M24 == 0 && M34 == 0 && M44 == 1;

        /// <summary>Gets the determinant of the matrix.</summary>
        public double Determinant
        {
            get
            {
                double a = M33 * M44 - M34 * OffsetZ, b = M32 * M44 - M34 * OffsetY, c = M32 * OffsetZ - M33 * OffsetY;
                double d = M31 * M44 - M34 * OffsetX, e = M31 * OffsetZ - M33 * OffsetX, f = M31 * OffsetY - M32 * OffsetX;
                return M11 * (M22 * a - M23 * b + M24 * c)
                     - M12 * (M21 * a - M23 * d + M24 * e)
                     + M13 * (M21 * b - M22 * d + M24 * f)
                     - M14 * (M21 * c - M22 * e + M23 * f);
            }
        }

        /// <summary>Gets a value indicating whether the matrix can be inverted.</summary>
        public bool HasInverse => Math.Abs(Determinant) > 1e-15;

        /// <summary>Multiplies two matrices.</summary>
        /// <param name="a">The first matrix (applied first).</param>
        /// <param name="b">The second matrix (applied second).</param>
        /// <returns>The product of <paramref name="a"/> and <paramref name="b"/>.</returns>
        public static Matrix3D operator *(Matrix3D a, Matrix3D b) => Multiply(a, b);

        /// <summary>Transforms a vector by a matrix, ignoring the translation.</summary>
        /// <param name="v">The vector to transform.</param>
        /// <param name="m">The transformation matrix.</param>
        /// <returns>The transformed vector.</returns>
        public static Vector3D operator *(Vector3D v, Matrix3D m) => m.Transform(v);

        /// <summary>Determines whether two matrices are equal.</summary>
        /// <param name="a">The first matrix.</param>
        /// <param name="b">The second matrix.</param>
        /// <returns><see langword="true"/> if all elements are equal; otherwise, <see langword="false"/>.</returns>
        public static bool operator ==(Matrix3D a, Matrix3D b) => a.Equals(b);

        /// <summary>Determines whether two matrices are not equal.</summary>
        /// <param name="a">The first matrix.</param>
        /// <param name="b">The second matrix.</param>
        /// <returns><see langword="true"/> if any element differs; otherwise, <see langword="false"/>.</returns>
        public static bool operator !=(Matrix3D a, Matrix3D b) => !a.Equals(b);

        /// <summary>Multiplies two matrices.</summary>
        /// <param name="a">The first matrix (applied first).</param>
        /// <param name="b">The second matrix (applied second).</param>
        /// <returns>The product of <paramref name="a"/> and <paramref name="b"/>.</returns>
        public static Matrix3D Multiply(Matrix3D a, Matrix3D b) => new Matrix3D(
            a.M11 * b.M11 + a.M12 * b.M21 + a.M13 * b.M31 + a.M14 * b.OffsetX,
            a.M11 * b.M12 + a.M12 * b.M22 + a.M13 * b.M32 + a.M14 * b.OffsetY,
            a.M11 * b.M13 + a.M12 * b.M23 + a.M13 * b.M33 + a.M14 * b.OffsetZ,
            a.M11 * b.M14 + a.M12 * b.M24 + a.M13 * b.M34 + a.M14 * b.M44,
            a.M21 * b.M11 + a.M22 * b.M21 + a.M23 * b.M31 + a.M24 * b.OffsetX,
            a.M21 * b.M12 + a.M22 * b.M22 + a.M23 * b.M32 + a.M24 * b.OffsetY,
            a.M21 * b.M13 + a.M22 * b.M23 + a.M23 * b.M33 + a.M24 * b.OffsetZ,
            a.M21 * b.M14 + a.M22 * b.M24 + a.M23 * b.M34 + a.M24 * b.M44,
            a.M31 * b.M11 + a.M32 * b.M21 + a.M33 * b.M31 + a.M34 * b.OffsetX,
            a.M31 * b.M12 + a.M32 * b.M22 + a.M33 * b.M32 + a.M34 * b.OffsetY,
            a.M31 * b.M13 + a.M32 * b.M23 + a.M33 * b.M33 + a.M34 * b.OffsetZ,
            a.M31 * b.M14 + a.M32 * b.M24 + a.M33 * b.M34 + a.M34 * b.M44,
            a.OffsetX * b.M11 + a.OffsetY * b.M21 + a.OffsetZ * b.M31 + a.M44 * b.OffsetX,
            a.OffsetX * b.M12 + a.OffsetY * b.M22 + a.OffsetZ * b.M32 + a.M44 * b.OffsetY,
            a.OffsetX * b.M13 + a.OffsetY * b.M23 + a.OffsetZ * b.M33 + a.M44 * b.OffsetZ,
            a.OffsetX * b.M14 + a.OffsetY * b.M24 + a.OffsetZ * b.M34 + a.M44 * b.M44);

        /// <summary>Transforms a point, applying the translation and the perspective divide.</summary>
        /// <param name="p">The point to transform.</param>
        /// <returns>The transformed point.</returns>
        public Point3D Transform(Point3D p)
        {
            double x = p.X * M11 + p.Y * M21 + p.Z * M31 + OffsetX;
            double y = p.X * M12 + p.Y * M22 + p.Z * M32 + OffsetY;
            double z = p.X * M13 + p.Y * M23 + p.Z * M33 + OffsetZ;
            if (!IsAffine)
            {
                double w = p.X * M14 + p.Y * M24 + p.Z * M34 + M44;
                if (w != 0) { x /= w; y /= w; z /= w; }
            }
            return new Point3D(x, y, z);
        }

        /// <summary>Transforms a vector, ignoring the translation.</summary>
        /// <param name="v">The vector to transform.</param>
        /// <returns>The transformed vector.</returns>
        public Vector3D Transform(Vector3D v) => new Vector3D(
            v.X * M11 + v.Y * M21 + v.Z * M31,
            v.X * M12 + v.Y * M22 + v.Z * M32,
            v.X * M13 + v.Y * M23 + v.Z * M33);

        /// <summary>Returns the transpose of this matrix.</summary>
        /// <returns>A matrix whose rows are the columns of this matrix.</returns>
        public Matrix3D Transpose() => new Matrix3D(
            M11, M21, M31, OffsetX,
            M12, M22, M32, OffsetY,
            M13, M23, M33, OffsetZ,
            M14, M24, M34, M44);

        /// <summary>Returns the inverse of this matrix.</summary>
        /// <returns>The inverted matrix.</returns>
        /// <exception cref="InvalidOperationException">The matrix is not invertible.</exception>
        public Matrix3D Invert()
        {
            if (!TryInvert(out var r))
                throw new InvalidOperationException("Matrix3D is not invertible.");
            return r;
        }

        /// <summary>Attempts to invert this matrix.</summary>
        /// <param name="result">
        /// When this method returns, contains the inverted matrix if the inversion succeeded,
        /// or <see cref="Identity"/> if it failed.
        /// </param>
        /// <returns><see langword="true"/> if the matrix was inverted; otherwise, <see langword="false"/>.</returns>
        public bool TryInvert(out Matrix3D result)
        {
            double[] m =
            {
                M11, M12, M13, M14, M21, M22, M23, M24,
                M31, M32, M33, M34, OffsetX, OffsetY, OffsetZ, M44
            };
            var inv = new double[16];
            inv[0] = m[5] * m[10] * m[15] - m[5] * m[11] * m[14] - m[9] * m[6] * m[15] + m[9] * m[7] * m[14] + m[13] * m[6] * m[11] - m[13] * m[7] * m[10];
            inv[4] = -m[4] * m[10] * m[15] + m[4] * m[11] * m[14] + m[8] * m[6] * m[15] - m[8] * m[7] * m[14] - m[12] * m[6] * m[11] + m[12] * m[7] * m[10];
            inv[8] = m[4] * m[9] * m[15] - m[4] * m[11] * m[13] - m[8] * m[5] * m[15] + m[8] * m[7] * m[13] + m[12] * m[5] * m[11] - m[12] * m[7] * m[9];
            inv[12] = -m[4] * m[9] * m[14] + m[4] * m[10] * m[13] + m[8] * m[5] * m[14] - m[8] * m[6] * m[13] - m[12] * m[5] * m[10] + m[12] * m[6] * m[9];
            inv[1] = -m[1] * m[10] * m[15] + m[1] * m[11] * m[14] + m[9] * m[2] * m[15] - m[9] * m[3] * m[14] - m[13] * m[2] * m[11] + m[13] * m[3] * m[10];
            inv[5] = m[0] * m[10] * m[15] - m[0] * m[11] * m[14] - m[8] * m[2] * m[15] + m[8] * m[3] * m[14] + m[12] * m[2] * m[11] - m[12] * m[3] * m[10];
            inv[9] = -m[0] * m[9] * m[15] + m[0] * m[11] * m[13] + m[8] * m[1] * m[15] - m[8] * m[3] * m[13] - m[12] * m[1] * m[11] + m[12] * m[3] * m[9];
            inv[13] = m[0] * m[9] * m[14] - m[0] * m[10] * m[13] - m[8] * m[1] * m[14] + m[8] * m[2] * m[13] + m[12] * m[1] * m[10] - m[12] * m[2] * m[9];
            inv[2] = m[1] * m[6] * m[15] - m[1] * m[7] * m[14] - m[5] * m[2] * m[15] + m[5] * m[3] * m[14] + m[13] * m[2] * m[7] - m[13] * m[3] * m[6];
            inv[6] = -m[0] * m[6] * m[15] + m[0] * m[7] * m[14] + m[4] * m[2] * m[15] - m[4] * m[3] * m[14] - m[12] * m[2] * m[7] + m[12] * m[3] * m[6];
            inv[10] = m[0] * m[5] * m[15] - m[0] * m[7] * m[13] - m[4] * m[1] * m[15] + m[4] * m[3] * m[13] + m[12] * m[1] * m[7] - m[12] * m[3] * m[5];
            inv[14] = -m[0] * m[5] * m[14] + m[0] * m[6] * m[13] + m[4] * m[1] * m[14] - m[4] * m[2] * m[13] - m[12] * m[1] * m[6] + m[12] * m[2] * m[5];
            inv[3] = -m[1] * m[6] * m[11] + m[1] * m[7] * m[10] + m[5] * m[2] * m[11] - m[5] * m[3] * m[10] - m[9] * m[2] * m[7] + m[9] * m[3] * m[6];
            inv[7] = m[0] * m[6] * m[11] - m[0] * m[7] * m[10] - m[4] * m[2] * m[11] + m[4] * m[3] * m[10] + m[8] * m[2] * m[7] - m[8] * m[3] * m[6];
            inv[11] = -m[0] * m[5] * m[11] + m[0] * m[7] * m[9] + m[4] * m[1] * m[11] - m[4] * m[3] * m[9] - m[8] * m[1] * m[7] + m[8] * m[3] * m[5];
            inv[15] = m[0] * m[5] * m[10] - m[0] * m[6] * m[9] - m[4] * m[1] * m[10] + m[4] * m[2] * m[9] + m[8] * m[1] * m[6] - m[8] * m[2] * m[5];

            double det = m[0] * inv[0] + m[1] * inv[4] + m[2] * inv[8] + m[3] * inv[12];
            if (Math.Abs(det) < 1e-15)
            {
                result = Identity;
                return false;
            }
            det = 1.0 / det;
            for (int i = 0; i < 16; i++) inv[i] *= det;
            result = new Matrix3D(inv[0], inv[1], inv[2], inv[3], inv[4], inv[5], inv[6], inv[7],
                inv[8], inv[9], inv[10], inv[11], inv[12], inv[13], inv[14], inv[15]);
            return true;
        }

        /// <summary>Creates a translation matrix.</summary>
        /// <param name="offset">The translation along each axis.</param>
        /// <returns>The translation matrix.</returns>
        public static Matrix3D CreateTranslation(Vector3D offset) =>
            new Matrix3D(1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, offset.X, offset.Y, offset.Z, 1);

        /// <summary>Creates a scale matrix relative to the origin.</summary>
        /// <param name="sx">The scale factor along the x-axis.</param>
        /// <param name="sy">The scale factor along the y-axis.</param>
        /// <param name="sz">The scale factor along the z-axis.</param>
        /// <returns>The scale matrix.</returns>
        public static Matrix3D CreateScale(double sx, double sy, double sz) =>
            new Matrix3D(sx, 0, 0, 0, 0, sy, 0, 0, 0, 0, sz, 0, 0, 0, 0, 1);

        /// <summary>Creates a scale matrix relative to the specified center point.</summary>
        /// <param name="sx">The scale factor along the x-axis.</param>
        /// <param name="sy">The scale factor along the y-axis.</param>
        /// <param name="sz">The scale factor along the z-axis.</param>
        /// <param name="center">The point that stays fixed during scaling.</param>
        /// <returns>The scale matrix.</returns>
        public static Matrix3D CreateScale(double sx, double sy, double sz, Point3D center) =>
            new Matrix3D(sx, 0, 0, 0, 0, sy, 0, 0, 0, 0, sz, 0,
                center.X - sx * center.X, center.Y - sy * center.Y, center.Z - sz * center.Z, 1);

        /// <summary>Creates a rotation matrix around an axis through the origin.</summary>
        /// <param name="axis">The axis of rotation. It does not need to be normalized.</param>
        /// <param name="angleDegrees">The rotation angle, in degrees (right-hand rule).</param>
        /// <returns>The rotation matrix, or <see cref="Identity"/> if <paramref name="axis"/> is a zero vector.</returns>
        public static Matrix3D CreateRotation(Vector3D axis, double angleDegrees)
        {
            var a = axis.Normalized();
            if (a.LengthSquared() < 1e-24) return Identity;
            double rad = angleDegrees * Math.PI / 180.0;
            double c = Math.Cos(rad), s = Math.Sin(rad), t = 1 - c;
            double x = a.X, y = a.Y, z = a.Z;
            return new Matrix3D(
                t * x * x + c, t * x * y + s * z, t * x * z - s * y, 0,
                t * x * y - s * z, t * y * y + c, t * y * z + s * x, 0,
                t * x * z + s * y, t * y * z - s * x, t * z * z + c, 0,
                0, 0, 0, 1);
        }

        /// <summary>Creates a rotation matrix around an axis through the specified center point.</summary>
        /// <param name="axis">The axis of rotation. It does not need to be normalized.</param>
        /// <param name="angleDegrees">The rotation angle, in degrees (right-hand rule).</param>
        /// <param name="center">A point on the axis of rotation.</param>
        /// <returns>The rotation matrix.</returns>
        public static Matrix3D CreateRotation(Vector3D axis, double angleDegrees, Point3D center)
        {
            var c = (Vector3D)center;
            return CreateTranslation(-c) * CreateRotation(axis, angleDegrees) * CreateTranslation(c);
        }

        /// <inheritdoc/>
        public bool Equals(Matrix3D o) =>
            M11 == o.M11 && M12 == o.M12 && M13 == o.M13 && M14 == o.M14 &&
            M21 == o.M21 && M22 == o.M22 && M23 == o.M23 && M24 == o.M24 &&
            M31 == o.M31 && M32 == o.M32 && M33 == o.M33 && M34 == o.M34 &&
            OffsetX == o.OffsetX && OffsetY == o.OffsetY && OffsetZ == o.OffsetZ && M44 == o.M44;

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is Matrix3D m && Equals(m);

        /// <inheritdoc/>
        public override int GetHashCode() => unchecked(
            (((M11.GetHashCode() * 397 ^ M22.GetHashCode()) * 397 ^ M33.GetHashCode()) * 397 ^ OffsetX.GetHashCode()) * 397
            ^ OffsetY.GetHashCode() ^ OffsetZ.GetHashCode());

        /// <summary>Returns the 16 matrix elements, row by row, separated by commas.</summary>
        /// <returns>The matrix formatted with the invariant culture.</returns>
        public override string ToString() => string.Format(CultureInfo.InvariantCulture,
            "{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},{12},{13},{14},{15}",
            M11, M12, M13, M14, M21, M22, M23, M24, M31, M32, M33, M34, OffsetX, OffsetY, OffsetZ, M44);

        /// <summary>
        /// Converts a string of 16 numbers (row by row) or the word "Identity" to a <see cref="Matrix3D"/>.
        /// </summary>
        /// <param name="s">The string to parse.</param>
        /// <returns>The parsed matrix.</returns>
        /// <exception cref="FormatException">
        /// <paramref name="s"/> is not "Identity" and does not contain exactly 16 numbers.
        /// </exception>
        public static Matrix3D Parse(string s)
        {
            if (string.Equals(s?.Trim(), "Identity", StringComparison.OrdinalIgnoreCase))
                return Identity;
            var v = ParseHelper.ParseDoubles(s!, 16, nameof(Matrix3D));
            return new Matrix3D(v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7],
                v[8], v[9], v[10], v[11], v[12], v[13], v[14], v[15]);
        }
    }

    /// <summary>
    /// Converts strings to <see cref="Matrix3D"/> values.
    /// </summary>
    public sealed class Matrix3DConverter : StringTypeConverter<Matrix3D>
    {
        /// <inheritdoc/>
        protected override Matrix3D Parse(string s) => Matrix3D.Parse(s);
    }
}
