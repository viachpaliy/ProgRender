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
    /// Represents the top-level container of a 3D scene.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <see cref="Viewport3D"/> is an ordinary Avalonia control that can be placed in any layout.
    /// To display a scene, set <see cref="Camera"/> and add one or more <see cref="ModelVisual3D"/>
    /// objects to <see cref="Children"/>.
    /// </para>
    /// <para>
    /// The scene is rasterized in software (on the CPU) by a <see cref="SoftwareRenderer"/> and is
    /// redrawn automatically whenever any object of the scene changes.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code language="xml">
    /// &lt;p3d:Viewport3D Background="Black"&gt;
    ///   &lt;p3d:Viewport3D.Camera&gt;
    ///     &lt;p3d:PerspectiveCamera Position="0,0,4" LookDirection="0,0,-1" /&gt;
    ///   &lt;/p3d:Viewport3D.Camera&gt;
    ///   &lt;p3d:ModelVisual3D&gt;
    ///     ...
    ///   &lt;/p3d:ModelVisual3D&gt;
    /// &lt;/p3d:Viewport3D&gt;
    /// </code>
    /// </example>
    public class Viewport3D : Control
    {
        /// <summary>
        /// Defines the <see cref="Camera"/> property.
        /// </summary>
        public static readonly StyledProperty<Camera?> CameraProperty =
            AvaloniaProperty.Register<Viewport3D, Camera?>(nameof(Camera));

        /// <summary>
        /// Defines the <see cref="Background"/> property.
        /// </summary>
        public static readonly StyledProperty<IBrush?> BackgroundProperty =
            Avalonia.Controls.Primitives.TemplatedControl.BackgroundProperty.AddOwner<Viewport3D>();

        /// <summary>
        /// Defines the <see cref="Supersampling"/> property.
        /// </summary>
        public static readonly StyledProperty<int> SupersamplingProperty =
            AvaloniaProperty.Register<Viewport3D, int>(nameof(Supersampling), 1,
                coerce: (_, v) => Math.Max(1, Math.Min(4, v)));

        /// <summary>
        /// Defines the <see cref="EnableParallelRendering"/> property.
        /// </summary>
        public static readonly StyledProperty<bool> EnableParallelRenderingProperty =
            AvaloniaProperty.Register<Viewport3D, bool>(nameof(EnableParallelRendering), true);

        /// <summary>
        /// Defines the <see cref="Children"/> property.
        /// </summary>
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

        /// <summary>
        /// Initializes a new instance of the <see cref="Viewport3D"/> class.
        /// </summary>
        public Viewport3D()
        {
            _sceneChanged = (_, _) => InvalidateVisual();
            Children = new Media3DCollection<Visual3D>();
        }

        /// <summary>
        /// Gets or sets the camera through which the scene is viewed.
        /// </summary>
        /// <value>The camera, or <see langword="null"/>; without a camera nothing is rendered.</value>
        public Camera? Camera { get => GetValue(CameraProperty); set => SetValue(CameraProperty, value); }

        /// <summary>
        /// Gets or sets the brush that fills the background of the control.
        /// </summary>
        public IBrush? Background { get => GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }

        /// <summary>
        /// Gets or sets the supersampling anti-aliasing factor.
        /// </summary>
        /// <value>
        /// A value from 1 (anti-aliasing off) to 4 (16 samples per pixel); other values are clamped.
        /// The default is 1. Rendering time grows with the square of the factor.
        /// </value>
        public int Supersampling { get => GetValue(SupersamplingProperty); set => SetValue(SupersamplingProperty, value); }

        /// <summary>
        /// Gets or sets a value indicating whether the scene is rasterized on several threads.
        /// </summary>
        /// <value><see langword="true"/> to use multithreaded rasterization; otherwise, <see langword="false"/>. The default is <see langword="true"/>.</value>
        public bool EnableParallelRendering { get => GetValue(EnableParallelRenderingProperty); set => SetValue(EnableParallelRenderingProperty, value); }

        /// <summary>
        /// Gets or sets the visual objects of the scene.
        /// </summary>
        /// <value>The visuals, usually <see cref="ModelVisual3D"/> objects. Setting <see langword="null"/> assigns an empty collection.</value>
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

        /// <summary>
        /// Gets the statistics of the last rendered frame.
        /// </summary>
        public RenderStatistics LastStatistics => _renderer.LastStatistics;

        /// <summary>
        /// Occurs after each frame has been rendered.
        /// </summary>
        /// <remarks>
        /// The event is raised asynchronously on the UI thread, after the render pass, so its handlers
        /// may safely change other controls.
        /// </remarks>
        public event EventHandler<RenderStatistics>? FrameRendered;

        /// <summary>
        /// Returns the model at the specified point of the control.
        /// </summary>
        /// <param name="point">The point, in control coordinates.</param>
        /// <returns>
        /// The hit result, or <see langword="null"/> if no model is rendered at <paramref name="point"/>
        /// or the control has not been rendered yet.
        /// </returns>
        /// <remarks>The result reflects the last rendered frame.</remarks>
        public RayHitResult? HitTest(Point point)
        {
            if (!_hasRendered || Bounds.Width <= 0 || Bounds.Height <= 0) return null;
            int x = (int)(point.X / Bounds.Width * _renderer.Width);
            int y = (int)(point.Y / Bounds.Height * _renderer.Height);
            return _renderer.HitTest(x, y);
        }

        /// <summary>
        /// Renders the scene off-screen into a bitmap of the specified size.
        /// </summary>
        /// <param name="pixelWidth">The width of the bitmap, in pixels.</param>
        /// <param name="pixelHeight">The height of the bitmap, in pixels.</param>
        /// <param name="includeBackground">
        /// <see langword="true"/> to fill the bitmap with <see cref="Background"/> first;
        /// <see langword="false"/> to leave the background transparent.
        /// </param>
        /// <returns>The rendered bitmap; the caller owns it and should dispose of it.</returns>
        /// <remarks>
        /// Use this method, for example, to save the scene to a file with <see cref="Bitmap.Save(System.IO.Stream, int?)"/>.
        /// Call it on the UI thread.
        /// </remarks>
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

        /// <inheritdoc/>
        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == CameraProperty)
            {
                if (change.OldValue is Camera oldCam) oldCam.Changed -= _sceneChanged;
                if (change.NewValue is Camera newCam) newCam.Changed += _sceneChanged;
            }
        }

        /// <summary>
        /// Rasterizes the scene at the current size and DPI scaling and draws the result.
        /// </summary>
        /// <param name="context">The drawing context.</param>
        public override void Render(DrawingContext context)
        {
            var size = Bounds.Size;
            var rect = new Rect(size);
            // A transparent fill makes the whole control sensitive to the pointer.
            context.FillRectangle(Background ?? Brushes.Transparent, rect);

            if (size.Width < 1 || size.Height < 1) return;

            double scaling = VisualRoot?.RenderScaling ?? 1.0;
            int pw = Math.Max(1, (int)Math.Ceiling(size.Width * scaling));
            int ph = Math.Max(1, (int)Math.Ceiling(size.Height * scaling));

            _renderer.Supersampling = Supersampling;
            _renderer.EnableParallel = EnableParallelRendering;
            _renderer.Render(Children, Camera, pw, ph);
            _hasRendered = true;

            // Double buffering: do not modify a bitmap that the compositor may still be using.
            _currentBitmap ^= 1;
            var bmp = _bitmaps[_currentBitmap];
            if (bmp == null || bmp.PixelSize.Width != pw || bmp.PixelSize.Height != ph)
            {
                bmp?.Dispose();
                bmp = _bitmaps[_currentBitmap] = CreateBitmap(pw, ph, scaling);
            }
            CopyToBitmap(_renderer, bmp);

            context.DrawImage(bmp, new Rect(0, 0, pw, ph), rect);
            // Handlers may change other controls, which is not allowed during the render pass.
            if (FrameRendered != null)
            {
                var stats = _renderer.LastStatistics;
                Dispatcher.UIThread.Post(() => FrameRendered?.Invoke(this, stats), DispatcherPriority.Background);
            }
        }

        /// <inheritdoc/>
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
