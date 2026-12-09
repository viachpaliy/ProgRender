using System;
using Avalonia;

namespace ProgRender.Avalonia3D.Media3D
{
    /// <summary>
    /// Базовий клас камер. Камера задає видову матрицю (світ → простір камери) та
    /// матрицю проєкції (простір камери → однорідні координати відсікання, z/w ∈ [0,1]).
    /// </summary>
    public abstract class Camera : Media3DObject
    {
        public static readonly StyledProperty<Transform3D?> TransformProperty =
            AvaloniaProperty.Register<Camera, Transform3D?>(nameof(Transform));

        /// <summary>Перетворення, застосоване до камери.</summary>
        public Transform3D? Transform { get => GetValue(TransformProperty); set => SetValue(TransformProperty, value); }

        /// <summary>Видова матриця (світ → простір камери, камера дивиться вздовж -Z).</summary>
        public abstract Matrix3D GetViewMatrix();

        /// <summary>
        /// Матриця проєкції.
        /// </summary>
        /// <param name="aspectRatio">Співвідношення ширина/висота області виводу.</param>
        /// <param name="sceneDepth">
        /// Максимальна глибина сцени у просторі камери; використовується замість
        /// нескінченної FarPlaneDistance для кращої точності буфера глибини.
        /// </param>
        public abstract Matrix3D GetProjectionMatrix(double aspectRatio, double sceneDepth);

        protected Matrix3D ApplyCameraTransform(Matrix3D view)
        {
            var t = Transform;
            if (t == null) return view;
            var m = t.Value;
            if (m.IsIdentity || !m.TryInvert(out var inv)) return view;
            return inv * view;
        }
    }

    /// <summary>Базовий клас камер, що задаються положенням і напрямком.</summary>
    public abstract class ProjectionCamera : Camera
    {
        public static readonly StyledProperty<Point3D> PositionProperty =
            AvaloniaProperty.Register<ProjectionCamera, Point3D>(nameof(Position));
        public static readonly StyledProperty<Vector3D> LookDirectionProperty =
            AvaloniaProperty.Register<ProjectionCamera, Vector3D>(nameof(LookDirection), new Vector3D(0, 0, -1));
        public static readonly StyledProperty<Vector3D> UpDirectionProperty =
            AvaloniaProperty.Register<ProjectionCamera, Vector3D>(nameof(UpDirection), new Vector3D(0, 1, 0));
        public static readonly StyledProperty<double> NearPlaneDistanceProperty =
            AvaloniaProperty.Register<ProjectionCamera, double>(nameof(NearPlaneDistance), 0.125);
        public static readonly StyledProperty<double> FarPlaneDistanceProperty =
            AvaloniaProperty.Register<ProjectionCamera, double>(nameof(FarPlaneDistance), double.PositiveInfinity);

        /// <summary>Точка простору, де знаходиться камера.</summary>
        public Point3D Position { get => GetValue(PositionProperty); set => SetValue(PositionProperty, value); }

        /// <summary>Напрямок погляду (ціль мінус Position).</summary>
        public Vector3D LookDirection { get => GetValue(LookDirectionProperty); set => SetValue(LookDirectionProperty, value); }

        /// <summary>Вертикальна орієнтація (нахил) камери.</summary>
        public Vector3D UpDirection { get => GetValue(UpDirectionProperty); set => SetValue(UpDirectionProperty, value); }

        /// <summary>Передня площина відсікання (за замовчуванням 0.125).</summary>
        public double NearPlaneDistance { get => GetValue(NearPlaneDistanceProperty); set => SetValue(NearPlaneDistanceProperty, value); }

        /// <summary>Задня площина відсікання (за замовчуванням +∞).</summary>
        public double FarPlaneDistance { get => GetValue(FarPlaneDistanceProperty); set => SetValue(FarPlaneDistanceProperty, value); }

        public override Matrix3D GetViewMatrix()
        {
            var zAxis = (-LookDirection).Normalized();
            if (zAxis.LengthSquared() < 1e-24) zAxis = new Vector3D(0, 0, 1);
            var xAxis = Vector3DMath.CrossProduct(UpDirection, zAxis);
            if (xAxis.LengthSquared() < 1e-24)
            {
                // UpDirection паралельний LookDirection: беремо будь-яку перпендикулярну вісь.
                xAxis = Vector3DMath.CrossProduct(Math.Abs(zAxis.Y) < 0.99 ? new Vector3D(0, 1, 0) : new Vector3D(1, 0, 0), zAxis);
            }
            xAxis = xAxis.Normalized();
            var yAxis = Vector3DMath.CrossProduct(zAxis, xAxis);
            var p = (Vector3D)Position;

            var view = new Matrix3D(
                xAxis.X, yAxis.X, zAxis.X, 0,
                xAxis.Y, yAxis.Y, zAxis.Y, 0,
                xAxis.Z, yAxis.Z, zAxis.Z, 0,
                -Vector3DMath.DotProduct(xAxis, p), -Vector3DMath.DotProduct(yAxis, p), -Vector3DMath.DotProduct(zAxis, p), 1);

            return ApplyCameraTransform(view);
        }

        protected void GetNearFar(double sceneDepth, double minNear, out double near, out double far)
        {
            near = NearPlaneDistance;
            if (double.IsNaN(near)) near = 0.125;
            if (near < minNear) near = minNear;
            far = FarPlaneDistance;
            if (double.IsInfinity(far) || double.IsNaN(far))
                far = Math.Max(sceneDepth * 1.01 + 1, near + 1);
            if (far <= near) far = near + 1e-3;
        }
    }

    /// <summary>Перспективна камера: далекі предмети виглядають меншими.</summary>
    public sealed class PerspectiveCamera : ProjectionCamera
    {
        public static readonly StyledProperty<double> FieldOfViewProperty =
            AvaloniaProperty.Register<PerspectiveCamera, double>(nameof(FieldOfView), 45.0);

        public PerspectiveCamera() { }

        public PerspectiveCamera(Point3D position, Vector3D lookDirection, Vector3D upDirection, double fieldOfView)
        {
            Position = position; LookDirection = lookDirection; UpDirection = upDirection; FieldOfView = fieldOfView;
        }

        /// <summary>Горизонтальний кут огляду у градусах.</summary>
        public double FieldOfView { get => GetValue(FieldOfViewProperty); set => SetValue(FieldOfViewProperty, value); }

        public override Matrix3D GetProjectionMatrix(double aspectRatio, double sceneDepth)
        {
            GetNearFar(sceneDepth, 1e-6, out var n, out var f);
            var fov = Math.Max(0.01, Math.Min(179.9, FieldOfView));
            double xs = 1.0 / Math.Tan(fov * Math.PI / 360.0);
            double ys = xs * aspectRatio;
            return new Matrix3D(
                xs, 0, 0, 0,
                0, ys, 0, 0,
                0, 0, f / (n - f), -1,
                0, 0, n * f / (n - f), 0);
        }
    }

    /// <summary>Ортографічна камера: без перспективи, предмети зберігають розміри.</summary>
    public sealed class OrthographicCamera : ProjectionCamera
    {
        public static readonly StyledProperty<double> WidthProperty =
            AvaloniaProperty.Register<OrthographicCamera, double>(nameof(Width), 2.0);

        public OrthographicCamera() { }

        public OrthographicCamera(Point3D position, Vector3D lookDirection, Vector3D upDirection, double width)
        {
            Position = position; LookDirection = lookDirection; UpDirection = upDirection; Width = width;
        }

        /// <summary>Ширина видимої області у світових одиницях.</summary>
        public double Width { get => GetValue(WidthProperty); set => SetValue(WidthProperty, value); }

        public override Matrix3D GetProjectionMatrix(double aspectRatio, double sceneDepth)
        {
            GetNearFar(sceneDepth, double.NegativeInfinity, out var n, out var f);
            double w = Math.Max(1e-9, Width);
            double h = w / aspectRatio;
            return new Matrix3D(
                2 / w, 0, 0, 0,
                0, 2 / h, 0, 0,
                0, 0, 1 / (n - f), 0,
                0, 0, n / (n - f), 1);
        }
    }

    /// <summary>Камера, задана безпосередньо видовою матрицею та матрицею проєкції.</summary>
    public sealed class MatrixCamera : Camera
    {
        public static readonly StyledProperty<Matrix3D> ViewMatrixProperty =
            AvaloniaProperty.Register<MatrixCamera, Matrix3D>(nameof(ViewMatrix), Matrix3D.Identity);
        public static readonly StyledProperty<Matrix3D> ProjectionMatrixProperty =
            AvaloniaProperty.Register<MatrixCamera, Matrix3D>(nameof(ProjectionMatrix), Matrix3D.Identity);

        public MatrixCamera() { }
        public MatrixCamera(Matrix3D viewMatrix, Matrix3D projectionMatrix) { ViewMatrix = viewMatrix; ProjectionMatrix = projectionMatrix; }

        public Matrix3D ViewMatrix { get => GetValue(ViewMatrixProperty); set => SetValue(ViewMatrixProperty, value); }

        /// <summary>Матриця проєкції у координати відсікання (x,y ∈ [-w,w], z ∈ [0,w]).</summary>
        public Matrix3D ProjectionMatrix { get => GetValue(ProjectionMatrixProperty); set => SetValue(ProjectionMatrixProperty, value); }

        public override Matrix3D GetViewMatrix() => ApplyCameraTransform(ViewMatrix);

        public override Matrix3D GetProjectionMatrix(double aspectRatio, double sceneDepth) => ProjectionMatrix;
    }
}
