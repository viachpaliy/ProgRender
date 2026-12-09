using System;
using Avalonia;

namespace ProgRender.Avalonia3D.Media3D
{
    /// <summary>
    /// Операції над <see cref="Avalonia.Vector3D"/>, яких немає в самому типі
    /// (векторний добуток, кут між векторами, безпечна нормалізація тощо).
    /// </summary>
    public static class Vector3DMath
    {
        /// <summary>Векторний добуток a × b.</summary>
        public static Vector3D CrossProduct(Vector3D a, Vector3D b) =>
            new Vector3D(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

        /// <summary>Векторний добуток a × b.</summary>
        public static Vector3D Cross(this Vector3D a, Vector3D b) => CrossProduct(a, b);

        /// <summary>Скалярний добуток.</summary>
        public static double DotProduct(Vector3D a, Vector3D b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        /// <summary>Квадрат довжини.</summary>
        public static double LengthSquared(this Vector3D v) => v.X * v.X + v.Y * v.Y + v.Z * v.Z;

        /// <summary>Одиничний вектор того ж напрямку; нульовий вектор повертається без змін.</summary>
        public static Vector3D Normalized(this Vector3D v)
        {
            var len = v.Length;
            return len > 1e-12 ? new Vector3D(v.X / len, v.Y / len, v.Z / len) : v;
        }

        /// <summary>Кут між векторами у градусах.</summary>
        public static double AngleBetween(Vector3D a, Vector3D b)
        {
            var d = DotProduct(a.Normalized(), b.Normalized());
            d = d < -1 ? -1 : d > 1 ? 1 : d;
            return Math.Acos(d) * 180.0 / Math.PI;
        }

        /// <summary>Кут до іншого вектора у градусах.</summary>
        public static double AngleTo(this Vector3D a, Vector3D b) => AngleBetween(a, b);

        /// <summary>Перетворює вектор на точку з тими ж координатами.</summary>
        public static Point3D ToPoint3D(this Vector3D v) => new Point3D(v.X, v.Y, v.Z);
    }
}
