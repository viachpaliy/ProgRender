using System;
using Avalonia;
using Avalonia.Input;
using ProgRender.Avalonia3D.Media3D;

namespace ProgRender.Avalonia3D.Controls
{
    /// <summary>
    /// Керування камерою мишею: ліва кнопка — обертання навколо цілі, права/середня — зсув,
    /// коліщатко — наближення. Працює з PerspectiveCamera та OrthographicCamera.
    /// Використання: <c>var orbit = new OrbitCameraController(viewport);</c>
    /// або у XAML: <c>p3d:OrbitCameraController.IsEnabled="True"</c>.
    /// </summary>
    public sealed class OrbitCameraController : IDisposable
    {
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

        public static bool GetIsEnabled(Viewport3D element) => element.GetValue(IsEnabledProperty);
        public static void SetIsEnabled(Viewport3D element, bool value) => element.SetValue(IsEnabledProperty, value);

        private readonly Viewport3D _viewport;
        private Point _last;
        private bool _rotating, _panning;

        public OrbitCameraController(Viewport3D viewport)
        {
            _viewport = viewport;
            viewport.PointerPressed += OnPressed;
            viewport.PointerMoved += OnMoved;
            viewport.PointerReleased += OnReleased;
            viewport.PointerWheelChanged += OnWheel;
        }

        /// <summary>Точка, навколо якої обертається камера.</summary>
        public Point3D Target { get; set; } = new Point3D(0, 0, 0);

        /// <summary>Градусів обертання на піксель руху миші.</summary>
        public double RotationSensitivity { get; set; } = 0.4;

        /// <summary>Множник наближення на один крок коліщатка.</summary>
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

            // Не допускаємо перевороту через полюс.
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

        public void Dispose()
        {
            _viewport.PointerPressed -= OnPressed;
            _viewport.PointerMoved -= OnMoved;
            _viewport.PointerReleased -= OnReleased;
            _viewport.PointerWheelChanged -= OnWheel;
        }
    }
}
