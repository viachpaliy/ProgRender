using Avalonia;
using Avalonia.Metadata;

namespace ProgRender.Avalonia3D.Media3D
{
    /// <summary>Базовий клас візуальних 3D-об'єктів, що додаються до Viewport3D.Children.</summary>
    public abstract class Visual3D : Media3DObject
    {
        public static readonly StyledProperty<Transform3D?> TransformProperty =
            AvaloniaProperty.Register<Visual3D, Transform3D?>(nameof(Transform));

        /// <summary>Перетворення візуального об'єкта (діє на Content та всі Children).</summary>
        public Transform3D? Transform { get => GetValue(TransformProperty); set => SetValue(TransformProperty, value); }
    }

    /// <summary>
    /// Візуалізований тривимірний об'єкт. Вміст задається властивістю <see cref="Content"/>
    /// (GeometryModel3D, Model3DGroup або світло); дочірні візуальні об'єкти — у <see cref="Children"/>.
    /// </summary>
    public class ModelVisual3D : Visual3D
    {
        public static readonly StyledProperty<Model3D?> ContentProperty =
            AvaloniaProperty.Register<ModelVisual3D, Model3D?>(nameof(Content));

        public static readonly DirectProperty<ModelVisual3D, Media3DCollection<Visual3D>> ChildrenProperty =
            AvaloniaProperty.RegisterDirect<ModelVisual3D, Media3DCollection<Visual3D>>(
                nameof(Children), o => o.Children, (o, v) => o.Children = v);

        private Media3DCollection<Visual3D> _children = null!;

        public ModelVisual3D() { Children = new Media3DCollection<Visual3D>(); }
        public ModelVisual3D(Model3D content) : this() { Content = content; }

        public Model3D? Content { get => GetValue(ContentProperty); set => SetValue(ContentProperty, value); }

        [Content]
        public Media3DCollection<Visual3D> Children
        {
            get => _children;
            set => SetAndRaise(ChildrenProperty, ref _children, value ?? new Media3DCollection<Visual3D>());
        }
    }
}
