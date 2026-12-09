using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using ProgRender.Avalonia3D.Media3D;

namespace ProgRender.Demo
{
    public partial class MainWindow : Window
    {
        private readonly DispatcherTimer _timer;
        private readonly Dictionary<GeometryModel3D, string> _names = new Dictionary<GeometryModel3D, string>();
        private readonly Dictionary<Light, Color> _lightColors = new Dictionary<Light, Color>();
        private readonly OrthographicCamera _orthoCamera = new OrthographicCamera { Width = 14 };
        private AxisAngleRotation3D _cubeRotation = null!;
        private AxisAngleRotation3D _torusRotation = null!;
        private DateTime _lastTick = DateTime.Now;

        public MainWindow()
        {
            InitializeComponent();
            BuildCodeScene();

            foreach (var light in new Light[] { Ambient, Sun, Lamp, Spot })
                _lightColors[light] = light.Color;

            AmbientCheck.IsCheckedChanged += (_, _) => ToggleLight(Ambient, AmbientCheck);
            SunCheck.IsCheckedChanged += (_, _) => ToggleLight(Sun, SunCheck);
            LampCheck.IsCheckedChanged += (_, _) => ToggleLight(Lamp, LampCheck);
            SpotCheck.IsCheckedChanged += (_, _) => ToggleLight(Spot, SpotCheck);

            PerspectiveRadio.IsCheckedChanged += (_, _) => UpdateCamera();
            FovSlider.PropertyChanged += (_, e) => { if (e.Property == Slider.ValueProperty) UpdateCamera(); };
            ParallelCheck.IsCheckedChanged += (_, _) => Viewport.EnableParallelRendering = ParallelCheck.IsChecked == true;
            SsaaCombo.SelectionChanged += (_, _) => Viewport.Supersampling = SsaaCombo.SelectedIndex + 1;
            SaveButton.Click += OnSaveClick;

            Viewport.FrameRendered += (_, s) =>
                StatsText.Text = $"Кадр: {s.FrameTime.TotalMilliseconds:F1} мс\n" +
                                 $"Моделей: {s.Models}\n" +
                                 $"Трикутників: {s.TrianglesRasterized} / {s.TrianglesSubmitted}\n" +
                                 $"Джерел світла: {s.Lights}\n" +
                                 $"Розмір: {Viewport.Bounds.Width:F0}x{Viewport.Bounds.Height:F0} x{Viewport.Supersampling}";

            Viewport.PointerMoved += OnViewportPointerMoved;

            _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, OnTick);
            _timer.Start();
        }

        /// <summary>Частина сцени, побудована з коду за допомогою MeshFactory.</summary>
        private void BuildCodeScene()
        {
            // Підлога з градієнтною текстурою
            var floor = new GeometryModel3D(
                MeshFactory.CreatePlane(new Point3D(0, -0.01, 0), 14, 14, 20, 20),
                new DiffuseMaterial(new LinearGradientBrush
                {
                    StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                    EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                    GradientStops = { new GradientStop(Color.Parse("#3A4250"), 0), new GradientStop(Color.Parse("#20252E"), 1) },
                }));
            Add(floor, "Підлога (LinearGradientBrush як текстура)");

            // Куб із текстурою-шахівницею (ImageBrush з WriteableBitmap)
            _cubeRotation = new AxisAngleRotation3D(new Vector3D(1, 1, 0), 0);
            var cube = new GeometryModel3D(MeshFactory.CreateCube(1.8),
                new DiffuseMaterial(new ImageBrush(CreateCheckerBitmap())))
            {
                Transform = new Transform3DGroup
                {
                    Children =
                    {
                        new RotateTransform3D(_cubeRotation),
                        new TranslateTransform3D(0, 1.4, 0),
                    }
                }
            };
            Add(cube, "Куб (ImageBrush, текстура)");

            // Блискуча сфера
            var sphere = new GeometryModel3D(MeshFactory.CreateSphere(new Point3D(-2.8, 1, 1.8), 1, 48, 24),
                new MaterialGroup
                {
                    Children =
                    {
                        new DiffuseMaterial(new SolidColorBrush(Color.Parse("#B02020"))),
                        new SpecularMaterial(Brushes.White, 80),
                    }
                });
            Add(sphere, "Сфера (Diffuse + Specular)");

            // Тор: Diffuse + Emissive (світиться)
            _torusRotation = new AxisAngleRotation3D(new Vector3D(1, 0, 0), 0);
            var torus = new GeometryModel3D(MeshFactory.CreateTorus(new Point3D(0, 0, 0), 0.9, 0.3),
                new MaterialGroup
                {
                    Children =
                    {
                        new DiffuseMaterial(new SolidColorBrush(Color.Parse("#204060"))),
                        new EmissiveMaterial(new SolidColorBrush(Color.Parse("#0060A0"))),
                        new SpecularMaterial(Brushes.White, 30),
                    }
                })
            {
                Transform = new Transform3DGroup
                {
                    Children =
                    {
                        new RotateTransform3D(_torusRotation),
                        new TranslateTransform3D(2.8, 1.2, 2.2),
                    }
                }
            };
            Add(torus, "Тор (Diffuse + Emissive + Specular)");

            // Конус
            var cone = new GeometryModel3D(MeshFactory.CreateCone(new Point3D(-1.2, 0, -3.5), 0.7, 1.8),
                new DiffuseMaterial(new SolidColorBrush(Color.Parse("#8040C0"))));
            Add(cone, "Конус");

            // Напівпрозорий скляний паралелепіпед (видно з обох боків)
            var glassMaterial = new MaterialGroup
            {
                Children =
                {
                    new DiffuseMaterial(new SolidColorBrush(Color.Parse("#4080FFC0"))),
                    new SpecularMaterial(Brushes.White, 100),
                }
            };
            var glass = new GeometryModel3D(MeshFactory.CreateBox(new Point3D(0.6, 0.6, 4), 3, 1.2, 0.4), glassMaterial)
            {
                BackMaterial = glassMaterial,
            };
            Add(glass, "Скло (прозорість, BackMaterial)");
        }

        private void Add(GeometryModel3D model, string name)
        {
            _names[model] = name;
            CodeScene.Children.Add(new ModelVisual3D(model));
        }

        private static WriteableBitmap CreateCheckerBitmap()
        {
            const int size = 128, cells = 8;
            var bmp = new WriteableBitmap(new PixelSize(size, size), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
            using var fb = bmp.Lock();
            var row = new int[size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool dark = ((x * cells / size) + (y * cells / size)) % 2 == 0;
                    bool border = x < 3 || y < 3 || x >= size - 3 || y >= size - 3;
                    row[x] = border ? unchecked((int)0xFF202020) : dark ? unchecked((int)0xFF2E7D32) : unchecked((int)0xFFF0F0E0);
                }
                System.Runtime.InteropServices.Marshal.Copy(row, 0, fb.Address + y * fb.RowBytes, size);
            }
            return bmp;
        }

        private void ToggleLight(Light light, CheckBox box) =>
            light.Color = box.IsChecked == true ? _lightColors[light] : Colors.Black;

        private void UpdateCamera()
        {
            var source = (ProgRender.Avalonia3D.Media3D.ProjectionCamera?)Viewport.Camera ?? PerspCamera;
            if (PerspectiveRadio.IsChecked == true)
            {
                PerspCamera.Position = source.Position;
                PerspCamera.LookDirection = source.LookDirection;
                PerspCamera.FieldOfView = FovSlider.Value;
                Viewport.Camera = PerspCamera;
            }
            else
            {
                _orthoCamera.Position = source.Position;
                _orthoCamera.LookDirection = source.LookDirection;
                _orthoCamera.UpDirection = source.UpDirection;
                _orthoCamera.Width = FovSlider.Value / 4;
                Viewport.Camera = _orthoCamera;
            }
        }

        private void OnTick(object? sender, EventArgs e)
        {
            var now = DateTime.Now;
            double dt = (now - _lastTick).TotalSeconds;
            _lastTick = now;
            if (AnimateCheck.IsChecked != true) return;

            PyramidRotation.Angle = (PyramidRotation.Angle + 40 * dt) % 360;
            _cubeRotation.Angle = (_cubeRotation.Angle + 25 * dt) % 360;
            _torusRotation.Angle = (_torusRotation.Angle + 60 * dt) % 360;

            double t = now.TimeOfDay.TotalSeconds;
            Lamp.Position = new Point3D(Math.Sin(t) * 3, 2.2, Math.Cos(t) * 3);
        }

        private void OnViewportPointerMoved(object? sender, PointerEventArgs e)
        {
            var hit = Viewport.HitTest(e.GetPosition(Viewport));
            if (hit == null)
                HitText.Text = "Під курсором: —";
            else
                HitText.Text = "Під курсором: " + (_names.TryGetValue(hit.ModelHit, out var name) ? name : "модель з XAML");
        }

        /// <summary>Зберігає кадр 1280x720 у файл і повертає діагностичний рядок.</summary>
        public string SaveSnapshot(string path)
        {
            using (var bmp = Viewport.RenderToBitmap(1280, 720))
                bmp.Save(path);
            var hit = Viewport.HitTest(new Point(Viewport.Bounds.Width / 2, Viewport.Bounds.Height / 2));
            return $"Saved {path}; on-screen frame: {Viewport.LastStatistics}; center hit: " +
                   (hit == null ? "none" : _names.TryGetValue(hit.ModelHit, out var n) ? n : "xaml model");
        }

        private async void OnSaveClick(object? sender, RoutedEventArgs e)
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Зберегти зображення",
                SuggestedFileName = "render.png",
                DefaultExtension = "png",
                FileTypeChoices = new[] { new FilePickerFileType("PNG") { Patterns = new[] { "*.png" } } },
            });
            if (file == null) return;

            using var bmp = Viewport.RenderToBitmap(1920, 1080);
            using var stream = await file.OpenWriteAsync();
            bmp.Save(stream);
        }
    }
}
