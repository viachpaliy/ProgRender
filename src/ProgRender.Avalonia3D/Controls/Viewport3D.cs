using System;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Metadata;
using Avalonia.Platform;
using Avalonia.Threading;
using ProgRender.Avalonia3D.Media3D;
using ProgRender.Avalonia3D.Rendering;

namespace ProgRender.Avalonia3D.Controls
{
    /// <summary>
    /// Контейнер верхнього рівня для тривимірної сцени. Звичайний контрол Avalonia, який можна
    /// розміщувати у будь-якій розмітці. Для відображення сцени потрібні камера (<see cref="Camera"/>)
    /// та об'єкти (<see cref="Children"/>). Сцена рендериться програмно (на CPU).
    /// </summary>
    public class Viewport3D : Control
    {
        public static readonly StyledProperty<Camera?> CameraProperty =
            AvaloniaProperty.Register<Viewport3D, Camera?>(nameof(Camera));

        public static readonly StyledProperty<IBrush?> BackgroundProperty =
            Avalonia.Controls.Primitives.TemplatedControl.BackgroundProperty.AddOwner<Viewport3D>();

        public static readonly StyledProperty<int> SupersamplingProperty =
            AvaloniaProperty.Register<Viewport3D, int>(nameof(Supersampling), 1,
                coerce: (_, v) => Math.Max(1, Math.Min(4, v)));

        public static readonly StyledProperty<bool> EnableParallelRenderingProperty =
            AvaloniaProperty.Register<Viewport3D, bool>(nameof(EnableParallelRendering), true);

        public static readonly DirectProperty<Viewport3D, Media3DCollection<Visual3D>> ChildrenProperty =
            AvaloniaProperty.RegisterDirect<Viewport3D, Media3DCollection<Visual3D>>(
                nameof(Children), o => o.Children, (o, v) => o.Children = v);

        private readonly SoftwareRenderer _renderer = new SoftwareRenderer();
        private readonly EventHandler _sceneChanged;
        private readonly WriteableBitmap?[] _bitmaps = new WriteableBitmap?[2];
        private int _currentBitmap;
        private Media3DCollection<Visual3D> _children = null!;
        private bool _hasRendered;

        static Viewport3D()
        {
            AffectsRender<Viewport3D>(CameraProperty, BackgroundProperty, SupersamplingProperty, EnableParallelRenderingProperty);
            ClipToBoundsProperty.OverrideDefaultValue<Viewport3D>(true);
        }

        public Viewport3D()
        {
            _sceneChanged = (_, _) => InvalidateVisual();
            Children = new Media3DCollection<Visual3D>();
        }

        /// <summary>Камера, через яку відображається сцена. Без камери нічого не відображається.</summary>
        public Camera? Camera { get => GetValue(CameraProperty); set => SetValue(CameraProperty, value); }

        /// <summary>Тло області виводу.</summary>
        public IBrush? Background { get => GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }

        /// <summary>Згладжування суперсемплінгом: 1 (вимкнено) … 4 (16 вибірок на піксель).</summary>
        public int Supersampling { get => GetValue(SupersamplingProperty); set => SetValue(SupersamplingProperty, value); }

        /// <summary>Багатопотокова растеризація.</summary>
        public bool EnableParallelRendering { get => GetValue(EnableParallelRenderingProperty); set => SetValue(EnableParallelRenderingProperty, value); }

        /// <summary>Тривимірні об'єкти сцени (ModelVisual3D).</summary>
        [Content]
        public Media3DCollection<Visual3D> Children
        {
            get => _children;
            set
            {
                var old = _children;
                if (SetAndRaise(ChildrenProperty, ref _children, value ?? new Media3DCollection<Visual3D>()))
                {
                    if (old != null) old.Changed -= _sceneChanged;
                    _children.Changed += _sceneChanged;
                    InvalidateVisual();
                }
            }
        }

        /// <summary>Статистика останнього відрендереного кадру.</summary>
        public RenderStatistics LastStatistics => _renderer.LastStatistics;

        /// <summary>Виникає після рендерингу кожного кадру.</summary>
        public event EventHandler<RenderStatistics>? FrameRendered;

        /// <summary>Повертає модель під точкою (у координатах контрола) або null.</summary>
        public RayHitResult? HitTest(Point point)
        {
            if (!_hasRendered || Bounds.Width <= 0 || Bounds.Height <= 0) return null;
            int x = (int)(point.X / Bounds.Width * _renderer.Width);
            int y = (int)(point.Y / Bounds.Height * _renderer.Height);
            return _renderer.HitTest(x, y);
        }

        /// <summary>
        /// Рендерить сцену у растрове зображення заданого розміру (поза екраном),
        /// напр. для збереження у файл (<c>bitmap.Save(stream)</c>). Тло <see cref="Background"/>
        /// враховується, якщо includeBackground = true. Викликати в UI-потоці.
        /// </summary>
        public Bitmap RenderToBitmap(int pixelWidth, int pixelHeight, bool includeBackground = true)
        {
            var renderer = new SoftwareRenderer { Supersampling = Supersampling, EnableParallel = EnableParallelRendering };
            renderer.Render(Children, Camera, pixelWidth, pixelHeight);
            var scene = CreateBitmap(pixelWidth, pixelHeight, 1);
            CopyToBitmap(renderer, scene);
            if (!includeBackground || Background == null)
                return scene;

            using (scene)
            {
                var rtb = new RenderTargetBitmap(new PixelSize(pixelWidth, pixelHeight), new Vector(96, 96));
                var rect = new Rect(0, 0, pixelWidth, pixelHeight);
                using (var ctx = rtb.CreateDrawingContext())
                {
                    ctx.FillRectangle(Background, rect);
                    ctx.DrawImage(scene, rect, rect);
                }
                return rtb;
            }
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == CameraProperty)
            {
                if (change.OldValue is Camera oldCam) oldCam.Changed -= _sceneChanged;
                if (change.NewValue is Camera newCam) newCam.Changed += _sceneChanged;
            }
        }

        public override void Render(DrawingContext context)
        {
            var size = Bounds.Size;
            var rect = new Rect(size);
            // Прозора заливка робить увесь контрол чутливим до вказівника.
            context.FillRectangle(Background ?? Brushes.Transparent, rect);

            if (size.Width < 1 || size.Height < 1) return;

            double scaling = VisualRoot?.RenderScaling ?? 1.0;
            int pw = Math.Max(1, (int)Math.Ceiling(size.Width * scaling));
            int ph = Math.Max(1, (int)Math.Ceiling(size.Height * scaling));

            _renderer.Supersampling = Supersampling;
            _renderer.EnableParallel = EnableParallelRendering;
            _renderer.Render(Children, Camera, pw, ph);
            _hasRendered = true;

            // Подвійна буферизація: не змінюємо растр, який ще може використовувати компонувальник.
            _currentBitmap ^= 1;
            var bmp = _bitmaps[_currentBitmap];
            if (bmp == null || bmp.PixelSize.Width != pw || bmp.PixelSize.Height != ph)
            {
                bmp?.Dispose();
                bmp = _bitmaps[_currentBitmap] = CreateBitmap(pw, ph, scaling);
            }
            CopyToBitmap(_renderer, bmp);

            context.DrawImage(bmp, new Rect(0, 0, pw, ph), rect);
            // Обробники можуть змінювати інші контроли, а це заборонено під час проходу рендерингу.
            if (FrameRendered != null)
            {
                var stats = _renderer.LastStatistics;
                Dispatcher.UIThread.Post(() => FrameRendered?.Invoke(this, stats), DispatcherPriority.Background);
            }
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            for (int i = 0; i < _bitmaps.Length; i++)
            {
                _bitmaps[i]?.Dispose();
                _bitmaps[i] = null;
            }
        }

        private static WriteableBitmap CreateBitmap(int w, int h, double scaling) =>
            new WriteableBitmap(new PixelSize(w, h), new Vector(96 * scaling, 96 * scaling),
                PixelFormat.Bgra8888, AlphaFormat.Premul);

        private static void CopyToBitmap(SoftwareRenderer renderer, WriteableBitmap bmp)
        {
            using var fb = bmp.Lock();
            int w = Math.Min(renderer.Width, fb.Size.Width);
            int h = Math.Min(renderer.Height, fb.Size.Height);
            var src = renderer.Pixels;
            for (int y = 0; y < h; y++)
                Marshal.Copy(src, y * renderer.Width, fb.Address + y * fb.RowBytes, w);
        }
    }
}
