using Avalonia;
using Avalonia.Media;
using Avalonia.Metadata;

namespace ProgRender.Avalonia3D.Media3D
{
    /// <summary>Базовий клас матеріалів.</summary>
    public abstract class Material : Media3DObject
    {
    }

    /// <summary>Матеріал з пензлем (колір/текстура) та кольором-множником.</summary>
    public abstract class BrushMaterial : Material
    {
        public static readonly StyledProperty<IBrush?> BrushProperty =
            AvaloniaProperty.Register<BrushMaterial, IBrush?>(nameof(Brush));

        public static readonly StyledProperty<Color> ColorProperty =
            AvaloniaProperty.Register<BrushMaterial, Color>(nameof(Color), Colors.White);

        /// <summary>
        /// Пензель поверхні. SolidColorBrush дає суцільний колір; будь-який інший пензель
        /// (ImageBrush, градієнти, VisualBrush) накладається як текстура згідно з TextureCoordinates меша.
        /// Якщо пензель не задано, матеріал не дає внеску.
        /// </summary>
        public IBrush? Brush { get => GetValue(BrushProperty); set => SetValue(BrushProperty, value); }

        /// <summary>Колір, на який множиться колір пензля (за замовчуванням білий).</summary>
        public Color Color { get => GetValue(ColorProperty); set => SetValue(ColorProperty, value); }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            // Зміна властивостей мутабельного пензля (напр. SolidColorBrush.Color) теж перемальовує сцену.
            if (change.Property == BrushProperty)
            {
                if (change.OldValue is AvaloniaObject oldBrush) oldBrush.PropertyChanged -= OnBrushPropertyChanged;
                if (change.NewValue is AvaloniaObject newBrush) newBrush.PropertyChanged += OnBrushPropertyChanged;
            }
            base.OnPropertyChanged(change);
        }

        private void OnBrushPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e) => OnChanged();
    }

    /// <summary>Матовий матеріал: світло розсіюється рівномірно, яскравість залежить від кута падіння.</summary>
    public sealed class DiffuseMaterial : BrushMaterial
    {
        public static readonly StyledProperty<Color> AmbientColorProperty =
            AvaloniaProperty.Register<DiffuseMaterial, Color>(nameof(AmbientColor), Colors.White);

        public DiffuseMaterial() { }
        public DiffuseMaterial(IBrush brush) { Brush = brush; }

        /// <summary>Колір, що визначає реакцію матеріалу на AmbientLight.</summary>
        public Color AmbientColor { get => GetValue(AmbientColorProperty); set => SetValue(AmbientColorProperty, value); }
    }

    /// <summary>Блискучий матеріал: дзеркальні відблиски.</summary>
    public sealed class SpecularMaterial : BrushMaterial
    {
        public static readonly StyledProperty<double> SpecularPowerProperty =
            AvaloniaProperty.Register<SpecularMaterial, double>(nameof(SpecularPower), 40.0);

        public SpecularMaterial() { }
        public SpecularMaterial(IBrush brush, double specularPower) { Brush = brush; SpecularPower = specularPower; }

        /// <summary>Степінь дзеркального відбиття: більше значення — менший і чіткіший відблиск.</summary>
        public double SpecularPower { get => GetValue(SpecularPowerProperty); set => SetValue(SpecularPowerProperty, value); }
    }

    /// <summary>Матеріал, що світиться сам (не залежить від освітлення).</summary>
    public sealed class EmissiveMaterial : BrushMaterial
    {
        public EmissiveMaterial() { }
        public EmissiveMaterial(IBrush brush) { Brush = brush; }
    }

    /// <summary>Комбінація кількох матеріалів (їхні внески додаються).</summary>
    public sealed class MaterialGroup : Material
    {
        public static readonly DirectProperty<MaterialGroup, Media3DCollection<Material>> ChildrenProperty =
            AvaloniaProperty.RegisterDirect<MaterialGroup, Media3DCollection<Material>>(
                nameof(Children), o => o.Children, (o, v) => o.Children = v);

        private Media3DCollection<Material> _children = null!;

        public MaterialGroup() { Children = new Media3DCollection<Material>(); }

        [Content]
        public Media3DCollection<Material> Children
        {
            get => _children;
            set => SetAndRaise(ChildrenProperty, ref _children, value ?? new Media3DCollection<Material>());
        }
    }
}
