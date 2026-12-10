using Avalonia;
using Avalonia.Metadata;

namespace ProgRender.Avalonia3D.Media3D
{
    /// <summary>
    /// Serves as the base class for visual 3D objects that are added to
    /// <see cref="Controls.Viewport3D.Children"/>.
    /// </summary>
    public abstract class Visual3D : Media3DObject
    {
        /// <summary>
        /// Defines the <see cref="Transform"/> property.
        /// </summary>
        public static readonly StyledProperty<Transform3D?> TransformProperty =
            AvaloniaProperty.Register<Visual3D, Transform3D?>(nameof(Transform));

        /// <summary>
        /// Gets or sets the transform of the visual.
        /// </summary>
        /// <value>
        /// The transform applied to the content and all children, or <see langword="null"/> for none.
        /// </value>
        public Transform3D? Transform { get => GetValue(TransformProperty); set => SetValue(TransformProperty, value); }
    }

    /// <summary>
    /// Represents a rendered 3D object.
    /// </summary>
    /// <remarks>
    /// The rendered content is set by <see cref="Content"/> (a <see cref="GeometryModel3D"/>,
    /// a <see cref="Model3DGroup"/> or a light); nested visuals are added to <see cref="Children"/>,
    /// which is the XAML content property.
    /// </remarks>
    public class ModelVisual3D : Visual3D
    {
        /// <summary>
        /// Defines the <see cref="Content"/> property.
        /// </summary>
        public static readonly StyledProperty<Model3D?> ContentProperty =
            AvaloniaProperty.Register<ModelVisual3D, Model3D?>(nameof(Content));

        /// <summary>
        /// Defines the <see cref="Children"/> property.
        /// </summary>
        public static readonly DirectProperty<ModelVisual3D, Media3DCollection<Visual3D>> ChildrenProperty =
            AvaloniaProperty.RegisterDirect<ModelVisual3D, Media3DCollection<Visual3D>>(
                nameof(Children), o => o.Children, (o, v) => o.Children = v);

        private Media3DCollection<Visual3D> _children = null!;

        /// <summary>
        /// Initializes a new instance of the <see cref="ModelVisual3D"/> class.
        /// </summary>
        public ModelVisual3D() { Children = new Media3DCollection<Visual3D>(); }

        /// <summary>
        /// Initializes a new instance of the <see cref="ModelVisual3D"/> class with the specified content.
        /// </summary>
        /// <param name="content">The model to render.</param>
        public ModelVisual3D(Model3D content) : this() { Content = content; }

        /// <summary>
        /// Gets or sets the model rendered by this visual.
        /// </summary>
        public Model3D? Content { get => GetValue(ContentProperty); set => SetValue(ContentProperty, value); }

        /// <summary>
        /// Gets or sets the child visuals.
        /// </summary>
        /// <value>The child visuals. Setting <see langword="null"/> assigns an empty collection.</value>
        [Content]
        public Media3DCollection<Visual3D> Children
        {
            get => _children;
            set => SetAndRaise(ChildrenProperty, ref _children, value ?? new Media3DCollection<Visual3D>());
        }
    }
}
