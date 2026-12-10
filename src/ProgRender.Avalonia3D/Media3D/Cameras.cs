using System;
using Avalonia;

namespace ProgRender.Avalonia3D.Media3D
{
    /// <summary>
    /// Serves as the base class for cameras.
    /// </summary>
    /// <remarks>
    /// A camera provides the view matrix (world space to camera space) and the projection matrix
    /// (camera space to homogeneous clip space with z/w in the range [0, 1]).
    /// </remarks>
    public abstract class Camera : Media3DObject
    {
        /// <summary>
        /// Defines the <see cref="Transform"/> property.
        /// </summary>
        public static readonly StyledProperty<Transform3D?> TransformProperty =
            AvaloniaProperty.Register<Camera, Transform3D?>(nameof(Transform));

        /// <summary>
        /// Gets or sets the transform applied to the camera.
        /// </summary>
        /// <value>The camera transform, or <see langword="null"/> for none.</value>
        public Transform3D? Transform { get => GetValue(TransformProperty); set => SetValue(TransformProperty, value); }

        /// <summary>
        /// When overridden in a derived class, returns the view matrix.
        /// </summary>
        /// <returns>
        /// The matrix that converts world coordinates to camera coordinates; the camera looks along -Z.
        /// </returns>
        public abstract Matrix3D GetViewMatrix();

        /// <summary>
        /// When overridden in a derived class, returns the projection matrix.
        /// </summary>
        /// <param name="aspectRatio">The width-to-height ratio of the output area.</param>
        /// <param name="sceneDepth">
        /// The maximum depth of the scene in camera space; it is used instead of an infinite
        /// far plane distance to improve depth-buffer precision.
        /// </param>
        /// <returns>The matrix that converts camera coordinates to clip coordinates.</returns>
        public abstract Matrix3D GetProjectionMatrix(double aspectRatio, double sceneDepth);

        /// <summary>
        /// Combines the specified view matrix with the inverse of <see cref="Transform"/>.
        /// </summary>
        /// <param name="view">The view matrix of the untransformed camera.</param>
        /// <returns>The view matrix of the transformed camera.</returns>
        protected Matrix3D ApplyCameraTransform(Matrix3D view)
        {
            var t = Transform;
            if (t == null) return view;
            var m = t.Value;
            if (m.IsIdentity || !m.TryInvert(out var inv)) return view;
            return inv * view;
        }
    }

    /// <summary>
    /// Serves as the base class for cameras defined by a position and a look direction.
    /// </summary>
    public abstract class ProjectionCamera : Camera
    {
        /// <summary>
        /// Defines the <see cref="Position"/> property.
        /// </summary>
        public static readonly StyledProperty<Point3D> PositionProperty =
            AvaloniaProperty.Register<ProjectionCamera, Point3D>(nameof(Position));

        /// <summary>
        /// Defines the <see cref="LookDirection"/> property.
        /// </summary>
        public static readonly StyledProperty<Vector3D> LookDirectionProperty =
            AvaloniaProperty.Register<ProjectionCamera, Vector3D>(nameof(LookDirection), new Vector3D(0, 0, -1));

        /// <summary>
        /// Defines the <see cref="UpDirection"/> property.
        /// </summary>
        public static readonly StyledProperty<Vector3D> UpDirectionProperty =
            AvaloniaProperty.Register<ProjectionCamera, Vector3D>(nameof(UpDirection), new Vector3D(0, 1, 0));

        /// <summary>
        /// Defines the <see cref="NearPlaneDistance"/> property.
        /// </summary>
        public static readonly StyledProperty<double> NearPlaneDistanceProperty =
            AvaloniaProperty.Register<ProjectionCamera, double>(nameof(NearPlaneDistance), 0.125);

        /// <summary>
        /// Defines the <see cref="FarPlaneDistance"/> property.
        /// </summary>
        public static readonly StyledProperty<double> FarPlaneDistanceProperty =
            AvaloniaProperty.Register<ProjectionCamera, double>(nameof(FarPlaneDistance), double.PositiveInfinity);

        /// <summary>
        /// Gets or sets the position of the camera in world coordinates.
        /// </summary>
        public Point3D Position { get => GetValue(PositionProperty); set => SetValue(PositionProperty, value); }

        /// <summary>
        /// Gets or sets the direction in which the camera looks.
        /// </summary>
        /// <value>
        /// The look direction: the target point minus <see cref="Position"/>. The default is (0, 0, -1).
        /// </value>
        public Vector3D LookDirection { get => GetValue(LookDirectionProperty); set => SetValue(LookDirectionProperty, value); }

        /// <summary>
        /// Gets or sets the vertical orientation (tilt) of the camera.
        /// </summary>
        /// <value>The up direction. The default is (0, 1, 0).</value>
        public Vector3D UpDirection { get => GetValue(UpDirectionProperty); set => SetValue(UpDirectionProperty, value); }

        /// <summary>
        /// Gets or sets the distance to the near clipping plane.
        /// </summary>
        /// <value>
        /// The distance; geometry closer to the camera is not rendered. The default is 0.125.
        /// </value>
        public double NearPlaneDistance { get => GetValue(NearPlaneDistanceProperty); set => SetValue(NearPlaneDistanceProperty, value); }

        /// <summary>
        /// Gets or sets the distance to the far clipping plane.
        /// </summary>
        /// <value>
        /// The distance; geometry farther from the camera is not rendered.
        /// The default is <see cref="double.PositiveInfinity"/>.
        /// </value>
        public double FarPlaneDistance { get => GetValue(FarPlaneDistanceProperty); set => SetValue(FarPlaneDistanceProperty, value); }

        /// <inheritdoc/>
        public override Matrix3D GetViewMatrix()
        {
            var zAxis = (-LookDirection).Normalized();
            if (zAxis.LengthSquared() < 1e-24) zAxis = new Vector3D(0, 0, 1);
            var xAxis = Vector3DMath.CrossProduct(UpDirection, zAxis);
            if (xAxis.LengthSquared() < 1e-24)
            {
                // UpDirection is parallel to LookDirection: take any perpendicular axis.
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

        /// <summary>
        /// Calculates the effective near and far plane distances.
        /// </summary>
        /// <param name="sceneDepth">The maximum depth of the scene, used when the far plane is infinite.</param>
        /// <param name="minNear">The smallest allowed near plane distance.</param>
        /// <param name="near">When this method returns, contains the near plane distance.</param>
        /// <param name="far">When this method returns, contains the far plane distance, greater than <paramref name="near"/>.</param>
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

    /// <summary>
    /// Represents a camera with a perspective projection: distant objects appear smaller.
    /// </summary>
    public sealed class PerspectiveCamera : ProjectionCamera
    {
        /// <summary>
        /// Defines the <see cref="FieldOfView"/> property.
        /// </summary>
        public static readonly StyledProperty<double> FieldOfViewProperty =
            AvaloniaProperty.Register<PerspectiveCamera, double>(nameof(FieldOfView), 45.0);

        /// <summary>
        /// Initializes a new instance of the <see cref="PerspectiveCamera"/> class.
        /// </summary>
        public PerspectiveCamera() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="PerspectiveCamera"/> class with the specified parameters.
        /// </summary>
        /// <param name="position">The position of the camera.</param>
        /// <param name="lookDirection">The direction in which the camera looks.</param>
        /// <param name="upDirection">The up direction of the camera.</param>
        /// <param name="fieldOfView">The horizontal field of view, in degrees.</param>
        public PerspectiveCamera(Point3D position, Vector3D lookDirection, Vector3D upDirection, double fieldOfView)
        {
            Position = position; LookDirection = lookDirection; UpDirection = upDirection; FieldOfView = fieldOfView;
        }

        /// <summary>
        /// Gets or sets the horizontal field of view.
        /// </summary>
        /// <value>The angle, in degrees. The default is 45.</value>
        public double FieldOfView { get => GetValue(FieldOfViewProperty); set => SetValue(FieldOfViewProperty, value); }

        /// <inheritdoc/>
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

    /// <summary>
    /// Represents a camera with an orthographic projection: objects keep their size regardless of distance.
    /// </summary>
    public sealed class OrthographicCamera : ProjectionCamera
    {
        /// <summary>
        /// Defines the <see cref="Width"/> property.
        /// </summary>
        public static readonly StyledProperty<double> WidthProperty =
            AvaloniaProperty.Register<OrthographicCamera, double>(nameof(Width), 2.0);

        /// <summary>
        /// Initializes a new instance of the <see cref="OrthographicCamera"/> class.
        /// </summary>
        public OrthographicCamera() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="OrthographicCamera"/> class with the specified parameters.
        /// </summary>
        /// <param name="position">The position of the camera.</param>
        /// <param name="lookDirection">The direction in which the camera looks.</param>
        /// <param name="upDirection">The up direction of the camera.</param>
        /// <param name="width">The width of the visible area, in world units.</param>
        public OrthographicCamera(Point3D position, Vector3D lookDirection, Vector3D upDirection, double width)
        {
            Position = position; LookDirection = lookDirection; UpDirection = upDirection; Width = width;
        }

        /// <summary>
        /// Gets or sets the width of the visible area.
        /// </summary>
        /// <value>The width, in world units. The default is 2.</value>
        public double Width { get => GetValue(WidthProperty); set => SetValue(WidthProperty, value); }

        /// <inheritdoc/>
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

    /// <summary>
    /// Represents a camera defined directly by a view matrix and a projection matrix.
    /// </summary>
    public sealed class MatrixCamera : Camera
    {
        /// <summary>
        /// Defines the <see cref="ViewMatrix"/> property.
        /// </summary>
        public static readonly StyledProperty<Matrix3D> ViewMatrixProperty =
            AvaloniaProperty.Register<MatrixCamera, Matrix3D>(nameof(ViewMatrix), Matrix3D.Identity);

        /// <summary>
        /// Defines the <see cref="ProjectionMatrix"/> property.
        /// </summary>
        public static readonly StyledProperty<Matrix3D> ProjectionMatrixProperty =
            AvaloniaProperty.Register<MatrixCamera, Matrix3D>(nameof(ProjectionMatrix), Matrix3D.Identity);

        /// <summary>
        /// Initializes a new instance of the <see cref="MatrixCamera"/> class with identity matrices.
        /// </summary>
        public MatrixCamera() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="MatrixCamera"/> class with the specified matrices.
        /// </summary>
        /// <param name="viewMatrix">The view matrix.</param>
        /// <param name="projectionMatrix">The projection matrix.</param>
        public MatrixCamera(Matrix3D viewMatrix, Matrix3D projectionMatrix) { ViewMatrix = viewMatrix; ProjectionMatrix = projectionMatrix; }

        /// <summary>
        /// Gets or sets the view matrix that converts world coordinates to camera coordinates.
        /// </summary>
        public Matrix3D ViewMatrix { get => GetValue(ViewMatrixProperty); set => SetValue(ViewMatrixProperty, value); }

        /// <summary>
        /// Gets or sets the projection matrix that converts camera coordinates to clip coordinates.
        /// </summary>
        /// <value>
        /// The projection matrix; visible points satisfy -w ≤ x, y ≤ w and 0 ≤ z ≤ w.
        /// </value>
        public Matrix3D ProjectionMatrix { get => GetValue(ProjectionMatrixProperty); set => SetValue(ProjectionMatrixProperty, value); }

        /// <inheritdoc/>
        public override Matrix3D GetViewMatrix() => ApplyCameraTransform(ViewMatrix);

        /// <inheritdoc/>
        public override Matrix3D GetProjectionMatrix(double aspectRatio, double sceneDepth) => ProjectionMatrix;
    }
}
