using Avalonia;
using Avalonia.Media;
using Avalonia.Metadata;

namespace ProgRender.Avalonia3D.Media3D
{
    /// <summary>
    /// Serves as the base class for materials applied to the surface of a <see cref="GeometryModel3D"/>.
    /// </summary>
    public abstract class Material : Media3DObject
    {
    }

    /// <summary>
    /// Serves as the base class for materials defined by a brush and a color multiplier.
    /// </summary>
    public abstract class BrushMaterial : Material
    {
        /// <summary>
        /// Defines the <see cref="Brush"/> property.
        /// </summary>
        public static readonly StyledProperty<IBrush?> BrushProperty =
            AvaloniaProperty.Register<BrushMaterial, IBrush?>(nameof(Brush));

        /// <summary>
        /// Defines the <see cref="Color"/> property.
        /// </summary>
        public static readonly StyledProperty<Color> ColorProperty =
            AvaloniaProperty.Register<BrushMaterial, Color>(nameof(Color), Colors.White);

        /// <summary>
        /// Gets or sets the brush of the surface.
        /// </summary>
        /// <value>
        /// The brush, or <see langword="null"/> if the material contributes nothing.
        /// </value>
        /// <remarks>
        /// A <see cref="SolidColorBrush"/> produces a solid color. Any other brush
        /// (<see cref="ImageBrush"/>, gradients, <see cref="VisualBrush"/>) is applied as a texture
        /// according to <see cref="MeshGeometry3D.TextureCoordinates"/>.
        /// </remarks>
        public IBrush? Brush { get => GetValue(BrushProperty); set => SetValue(BrushProperty, value); }

        /// <summary>
        /// Gets or sets the color by which the brush color is multiplied.
        /// </summary>
        /// <value>The color multiplier. The default is <see cref="Colors.White"/>.</value>
        public Color Color { get => GetValue(ColorProperty); set => SetValue(ColorProperty, value); }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            // Changes of a mutable brush (for example, SolidColorBrush.Color) also redraw the scene.
            if (change.Property == BrushProperty)
            {
                if (change.OldValue is AvaloniaObject oldBrush) oldBrush.PropertyChanged -= OnBrushPropertyChanged;
                if (change.NewValue is AvaloniaObject newBrush) newBrush.PropertyChanged += OnBrushPropertyChanged;
            }
            base.OnPropertyChanged(change);
        }

        private void OnBrushPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e) => OnChanged();
    }

    /// <summary>
    /// Represents a matte material that scatters light evenly; its brightness depends on the
    /// angle of incidence.
    /// </summary>
    public sealed class DiffuseMaterial : BrushMaterial
    {
        /// <summary>
        /// Defines the <see cref="AmbientColor"/> property.
        /// </summary>
        public static readonly StyledProperty<Color> AmbientColorProperty =
            AvaloniaProperty.Register<DiffuseMaterial, Color>(nameof(AmbientColor), Colors.White);

        /// <summary>
        /// Initializes a new instance of the <see cref="DiffuseMaterial"/> class.
        /// </summary>
        public DiffuseMaterial() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="DiffuseMaterial"/> class with the specified brush.
        /// </summary>
        /// <param name="brush">The brush of the surface.</param>
        public DiffuseMaterial(IBrush brush) { Brush = brush; }

        /// <summary>
        /// Gets or sets the color that determines how the material responds to an <see cref="AmbientLight"/>.
        /// </summary>
        /// <value>The ambient color. The default is <see cref="Colors.White"/>.</value>
        public Color AmbientColor { get => GetValue(AmbientColorProperty); set => SetValue(AmbientColorProperty, value); }
    }

    /// <summary>
    /// Represents a shiny material that produces specular highlights.
    /// </summary>
    /// <remarks>
    /// A specular material is usually combined with a <see cref="DiffuseMaterial"/> in a
    /// <see cref="MaterialGroup"/>.
    /// </remarks>
    public sealed class SpecularMaterial : BrushMaterial
    {
        /// <summary>
        /// Defines the <see cref="SpecularPower"/> property.
        /// </summary>
        public static readonly StyledProperty<double> SpecularPowerProperty =
            AvaloniaProperty.Register<SpecularMaterial, double>(nameof(SpecularPower), 40.0);

        /// <summary>
        /// Initializes a new instance of the <see cref="SpecularMaterial"/> class.
        /// </summary>
        public SpecularMaterial() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="SpecularMaterial"/> class with the specified
        /// brush and specular power.
        /// </summary>
        /// <param name="brush">The brush of the highlights.</param>
        /// <param name="specularPower">The specular exponent.</param>
        public SpecularMaterial(IBrush brush, double specularPower) { Brush = brush; SpecularPower = specularPower; }

        /// <summary>
        /// Gets or sets the specular exponent.
        /// </summary>
        /// <value>
        /// The exponent: a larger value gives a smaller, sharper highlight. The default is 40.
        /// </value>
        public double SpecularPower { get => GetValue(SpecularPowerProperty); set => SetValue(SpecularPowerProperty, value); }
    }

    /// <summary>
    /// Represents a material that emits light by itself, independently of the scene lights.
    /// </summary>
    public sealed class EmissiveMaterial : BrushMaterial
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="EmissiveMaterial"/> class.
        /// </summary>
        public EmissiveMaterial() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="EmissiveMaterial"/> class with the specified brush.
        /// </summary>
        /// <param name="brush">The brush of the emitted light.</param>
        public EmissiveMaterial(IBrush brush) { Brush = brush; }
    }

    /// <summary>
    /// Represents a combination of several materials whose contributions are added together.
    /// </summary>
    public sealed class MaterialGroup : Material
    {
        /// <summary>
        /// Defines the <see cref="Children"/> property.
        /// </summary>
        public static readonly DirectProperty<MaterialGroup, Media3DCollection<Material>> ChildrenProperty =
            AvaloniaProperty.RegisterDirect<MaterialGroup, Media3DCollection<Material>>(
                nameof(Children), o => o.Children, (o, v) => o.Children = v);

        private Media3DCollection<Material> _children = null!;

        /// <summary>
        /// Initializes a new instance of the <see cref="MaterialGroup"/> class.
        /// </summary>
        public MaterialGroup() { Children = new Media3DCollection<Material>(); }

        /// <summary>
        /// Gets or sets the materials of the group.
        /// </summary>
        /// <value>The materials. Setting <see langword="null"/> assigns an empty collection.</value>
        [Content]
        public Media3DCollection<Material> Children
        {
            get => _children;
            set => SetAndRaise(ChildrenProperty, ref _children, value ?? new Media3DCollection<Material>());
        }
    }
}
