using System;
using Avalonia;
using Avalonia.Input;
using ProgRender.Avalonia3D.Media3D;

namespace ProgRender.Avalonia3D.Controls
{
    /// <summary>
    /// Provides mouse control of the camera of a <see cref="Viewport3D"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The left button orbits the camera around <see cref="Target"/>, the right or middle button
    /// pans, and the mouse wheel zooms. The controller works with <see cref="PerspectiveCamera"/>
    /// and <see cref="OrthographicCamera"/>; other cameras are ignored.
    /// </para>
    /// <para>
    /// Create the controller in code (<c>var orbit = new OrbitCameraController(viewport);</c>) or
    /// enable it in XAML with the <see cref="IsEnabledProperty"/> attached property
    /// (<c>p3d:OrbitCameraController.IsEnabled="True"</c>).
    /// </para>
    /// </remarks>
    public sealed class OrbitCameraController : IDisposable
    {
        /// <summary>
        /// Defines the IsEnabled attached property, which attaches a controller to a <see cref="Viewport3D"/>.
        /// </summary>
        public static readonly AttachedProperty<bool> IsEnabledProperty =
            AvaloniaProperty.RegisterAttached<OrbitCameraController, Viewport3D, bool>("IsEnabled");

        private static readonly AttachedProperty<OrbitCameraController?> ControllerProperty =
            AvaloniaProperty.RegisterAttached<OrbitCameraController, Viewport3D, OrbitCameraController?>("Controller");

        static OrbitCameraController()
        {
            IsEnabledProperty.Changed.AddClassHandler<Viewport3D>((vp, e) =>
            {
                vp.GetValue(ControllerProperty)?.Dispose();
                vp.SetValue(ControllerProperty, e.NewValue is true ? new OrbitCameraController(vp) : null);
            });
        }

        /// <summary>
        /// Gets a value indicating whether mouse camera control is enabled for the specified viewport.
        /// </summary>
        /// <param name="element">The viewport.</param>
        /// <returns><see langword="true"/> if the control is enabled; otherwise, <see langword="false"/>.</returns>
        public static bool GetIsEnabled(Viewport3D element) => element.GetValue(IsEnabledProperty);

        /// <summary>
        /// Enables or disables mouse camera control for the specified viewport.
        /// </summary>
        /// <param name="element">The viewport.</param>
        /// <param name="value"><see langword="true"/> to enable the control; <see langword="false"/> to disable it.</param>
        public static void SetIsEnabled(Viewport3D element, bool value) => element.SetValue(IsEnabledProperty, value);

        private readonly Viewport3D _viewport;
        private Point _last;
        private bool _rotating, _panning;

        /// <summary>
        /// Initializes a new instance of the <see cref="OrbitCameraController"/> class and attaches it
        /// to the specified viewport.
        /// </summary>
        /// <param name="viewport">The viewport whose camera is controlled.</param>
        public OrbitCameraController(Viewport3D viewport)
        {
            _viewport = viewport;
            viewport.PointerPressed += OnPressed;
            viewport.PointerMoved += OnMoved;
            viewport.PointerReleased += OnReleased;
            viewport.PointerWheelChanged += OnWheel;
        }

        /// <summary>
        /// Gets or sets the point around which the camera orbits.
        /// </summary>
        /// <value>The target point. The default is the origin; panning moves it together with the camera.</value>
        public Point3D Target { get; set; } = new Point3D(0, 0, 0);

        /// <summary>
        /// Gets or sets the rotation speed.
        /// </summary>
        /// <value>The rotation, in degrees, per pixel of mouse movement. The default is 0.4.</value>
        public double RotationSensitivity { get; set; } = 0.4;

        /// <summary>
        /// Gets or sets the zoom factor applied per mouse wheel step.
        /// </summary>
        /// <value>A value greater than 1. The default is 1.1.</value>
        public double ZoomFactor { get; set; } = 1.1;

        private ProjectionCamera? Camera => _viewport.Camera as ProjectionCamera;

        private void OnPressed(object? sender, PointerPressedEventArgs e)
        {
            var props = e.GetCurrentPoint(_viewport).Properties;
            _last = e.GetPosition(_viewport);
            _rotating = props.IsLeftButtonPressed;
            _panning = props.IsRightButtonPressed || props.IsMiddleButtonPressed;
            if (_rotating || _panning) e.Pointer.Capture(_viewport);
        }

        private void OnReleased(object? sender, PointerReleasedEventArgs e)
        {
            _rotating = _panning = false;
            e.Pointer.Capture(null);
        }

        private void OnMoved(object? sender, PointerEventArgs e)
        {
            var cam = Camera;
            if (cam == null || (!_rotating && !_panning)) return;
            var p = e.GetPosition(_viewport);
            var d = p - _last;
            _last = p;
            if (_rotating) Rotate(cam, d.X, d.Y);
            else Pan(cam, d.X, d.Y);
        }

        private void OnWheel(object? sender, PointerWheelEventArgs e)
        {
            var cam = Camera;
            if (cam == null) return;
            double f = Math.Pow(ZoomFactor, -e.Delta.Y);
            if (cam is OrthographicCamera ortho)
            {
                ortho.Width *= f;
            }
            else
            {
                var offset = cam.Position - Target;
                var newOffset = offset * f;
                if (newOffset.Length < 1e-3) return;
                cam.Position = Target + newOffset;
            }
            e.Handled = true;
        }

        private void Rotate(ProjectionCamera cam, double dx, double dy)
        {
            var up = cam.UpDirection.Normalized();
            var offset = cam.Position - Target;
            var look = (-offset).Normalized();
            var right = Vector3DMath.CrossProduct(look, up).Normalized();

            var m = Matrix3D.CreateRotation(up, -dx * RotationSensitivity) *
                    Matrix3D.CreateRotation(right, -dy * RotationSensitivity);
            var newOffset = m.Transform(offset);

            // Do not let the camera flip over the pole.
            if (Vector3DMath.AngleBetween(newOffset, up) < 2 || Vector3DMath.AngleBetween(newOffset, up) > 178)
                newOffset = Matrix3D.CreateRotation(up, -dx * RotationSensitivity).Transform(offset);

            cam.Position = Target + newOffset;
            cam.LookDirection = -newOffset;
        }

        private void Pan(ProjectionCamera cam, double dx, double dy)
        {
            var look = cam.LookDirection.Normalized();
            var right = Vector3DMath.CrossProduct(look, cam.UpDirection).Normalized();
            var up = Vector3DMath.CrossProduct(right, look);
            double h = Math.Max(1, _viewport.Bounds.Width);
            double scale = cam is OrthographicCamera o
                ? o.Width / h
                : (cam.Position - Target).Length * 2 * Math.Tan(((cam as PerspectiveCamera)?.FieldOfView ?? 45) * Math.PI / 360) / h;
            var move = right * (-dx * scale) + up * (dy * scale);
            Target += move;
            cam.Position += move;
        }

        /// <summary>
        /// Detaches the controller from the viewport by unsubscribing from its pointer events.
        /// </summary>
        public void Dispose()
        {
            _viewport.PointerPressed -= OnPressed;
            _viewport.PointerMoved -= OnMoved;
            _viewport.PointerReleased -= OnReleased;
            _viewport.PointerWheelChanged -= OnWheel;
        }
    }
}
