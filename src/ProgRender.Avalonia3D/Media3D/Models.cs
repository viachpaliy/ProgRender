using System;
using Avalonia;
using Avalonia.Media;
using Avalonia.Metadata;

namespace ProgRender.Avalonia3D.Media3D
{
    /// <summary>
    /// Serves as the base class for 3D models: geometry models, model groups and lights.
    /// </summary>
    public abstract class Model3D : Media3DObject
    {
        /// <summary>
        /// Defines the <see cref="Transform"/> property.
        /// </summary>
        public static readonly StyledProperty<Transform3D?> TransformProperty =
            AvaloniaProperty.Register<Model3D, Transform3D?>(nameof(Transform));

        /// <summary>
        /// Gets or sets the transform of the model.
        /// </summary>
        /// <value>The transform, or <see langword="null"/> for none.</value>
        public Transform3D? Transform { get => GetValue(TransformProperty); set => SetValue(TransformProperty, value); }
    }

    /// <summary>
    /// Represents a model that combines a geometry (<see cref="Geometry"/>) with a material
    /// (<see cref="Material"/>).
    /// </summary>
    public sealed class GeometryModel3D : Model3D
    {
        /// <summary>
        /// Defines the <see cref="Geometry"/> property.
        /// </summary>
        public static readonly StyledProperty<Geometry3D?> GeometryProperty =
            AvaloniaProperty.Register<GeometryModel3D, Geometry3D?>(nameof(Geometry));

        /// <summary>
        /// Defines the <see cref="Material"/> property.
        /// </summary>
        public static readonly StyledProperty<Material?> MaterialProperty =
            AvaloniaProperty.Register<GeometryModel3D, Material?>(nameof(Material));

        /// <summary>
        /// Defines the <see cref="BackMaterial"/> property.
        /// </summary>
        public static readonly StyledProperty<Material?> BackMaterialProperty =
            AvaloniaProperty.Register<GeometryModel3D, Material?>(nameof(BackMaterial));

        /// <summary>
        /// Initializes a new instance of the <see cref="GeometryModel3D"/> class.
        /// </summary>
        public GeometryModel3D() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="GeometryModel3D"/> class with the specified
        /// geometry and material.
        /// </summary>
        /// <param name="geometry">The geometry of the model.</param>
        /// <param name="material">The material of the front faces.</param>
        public GeometryModel3D(Geometry3D geometry, Material material) { Geometry = geometry; Material = material; }

        /// <summary>
        /// Gets or sets the geometry of the model.
        /// </summary>
        public Geometry3D? Geometry { get => GetValue(GeometryProperty); set => SetValue(GeometryProperty, value); }

        /// <summary>
        /// Gets or sets the material of the front faces of the triangles.
        /// </summary>
        public Material? Material { get => GetValue(MaterialProperty); set => SetValue(MaterialProperty, value); }

        /// <summary>
        /// Gets or sets the material of the back faces of the triangles.
        /// </summary>
        /// <value>The back material, or <see langword="null"/> to not draw back faces.</value>
        public Material? BackMaterial { get => GetValue(BackMaterialProperty); set => SetValue(BackMaterialProperty, value); }
    }

    /// <summary>
    /// Represents a group of models that are rendered and transformed together.
    /// </summary>
    public sealed class Model3DGroup : Model3D
    {
        /// <summary>
        /// Defines the <see cref="Children"/> property.
        /// </summary>
        public static readonly DirectProperty<Model3DGroup, Media3DCollection<Model3D>> ChildrenProperty =
            AvaloniaProperty.RegisterDirect<Model3DGroup, Media3DCollection<Model3D>>(
                nameof(Children), o => o.Children, (o, v) => o.Children = v);

        private Media3DCollection<Model3D> _children = null!;

        /// <summary>
        /// Initializes a new instance of the <see cref="Model3DGroup"/> class.
        /// </summary>
        public Model3DGroup() { Children = new Media3DCollection<Model3D>(); }

        /// <summary>
        /// Gets or sets the models of the group.
        /// </summary>
        /// <value>The models. Setting <see langword="null"/> assigns an empty collection.</value>
        [Content]
        public Media3DCollection<Model3D> Children
        {
            get => _children;
            set => SetAndRaise(ChildrenProperty, ref _children, value ?? new Media3DCollection<Model3D>());
        }
    }

    // ------------------------------------------------------------------ Lights

    /// <summary>
    /// Serves as the base class for light sources.
    /// </summary>
    public abstract class Light : Model3D
    {
        /// <summary>
        /// Defines the <see cref="Color"/> property.
        /// </summary>
        public static readonly StyledProperty<Color> ColorProperty =
            AvaloniaProperty.Register<Light, Color>(nameof(Color), Colors.White);

        /// <summary>
        /// Gets or sets the color of the light.
        /// </summary>
        /// <value>The light color. The default is <see cref="Colors.White"/>.</value>
        public Color Color { get => GetValue(ColorProperty); set => SetValue(ColorProperty, value); }
    }

    /// <summary>
    /// Represents an ambient light that illuminates all surfaces evenly from every direction.
    /// </summary>
    public sealed class AmbientLight : Light
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="AmbientLight"/> class.
        /// </summary>
        public AmbientLight() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="AmbientLight"/> class with the specified color.
        /// </summary>
        /// <param name="color">The color of the light.</param>
        public AmbientLight(Color color) { Color = color; }
    }

    /// <summary>
    /// Represents a directional light that casts parallel rays in <see cref="Direction"/>, like the sun.
    /// </summary>
    public sealed class DirectionalLight : Light
    {
        /// <summary>
        /// Defines the <see cref="Direction"/> property.
        /// </summary>
        public static readonly StyledProperty<Vector3D> DirectionProperty =
            AvaloniaProperty.Register<DirectionalLight, Vector3D>(nameof(Direction), new Vector3D(0, 0, -1));

        /// <summary>
        /// Initializes a new instance of the <see cref="DirectionalLight"/> class.
        /// </summary>
        public DirectionalLight() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="DirectionalLight"/> class with the specified
        /// color and direction.
        /// </summary>
        /// <param name="color">The color of the light.</param>
        /// <param name="direction">The direction in which the light travels.</param>
        public DirectionalLight(Color color, Vector3D direction) { Color = color; Direction = direction; }

        /// <summary>
        /// Gets or sets the direction in which the light travels.
        /// </summary>
        /// <value>The direction vector. The default is (0, 0, -1).</value>
        public Vector3D Direction { get => GetValue(DirectionProperty); set => SetValue(DirectionProperty, value); }
    }

    /// <summary>
    /// Serves as the base class for positional lights whose intensity attenuates with distance.
    /// </summary>
    public abstract class PointLightBase : Light
    {
        /// <summary>
        /// Defines the <see cref="Position"/> property.
        /// </summary>
        public static readonly StyledProperty<Point3D> PositionProperty =
            AvaloniaProperty.Register<PointLightBase, Point3D>(nameof(Position));

        /// <summary>
        /// Defines the <see cref="Range"/> property.
        /// </summary>
        public static readonly StyledProperty<double> RangeProperty =
            AvaloniaProperty.Register<PointLightBase, double>(nameof(Range), double.PositiveInfinity);

        /// <summary>
        /// Defines the <see cref="ConstantAttenuation"/> property.
        /// </summary>
        public static readonly StyledProperty<double> ConstantAttenuationProperty =
            AvaloniaProperty.Register<PointLightBase, double>(nameof(ConstantAttenuation), 1.0);

        /// <summary>
        /// Defines the <see cref="LinearAttenuation"/> property.
        /// </summary>
        public static readonly StyledProperty<double> LinearAttenuationProperty =
            AvaloniaProperty.Register<PointLightBase, double>(nameof(LinearAttenuation));

        /// <summary>
        /// Defines the <see cref="QuadraticAttenuation"/> property.
        /// </summary>
        public static readonly StyledProperty<double> QuadraticAttenuationProperty =
            AvaloniaProperty.Register<PointLightBase, double>(nameof(QuadraticAttenuation));

        /// <summary>
        /// Gets or sets the position of the light source.
        /// </summary>
        public Point3D Position { get => GetValue(PositionProperty); set => SetValue(PositionProperty, value); }

        /// <summary>
        /// Gets or sets the distance beyond which the light has no effect.
        /// </summary>
        /// <value>The range. The default is <see cref="double.PositiveInfinity"/>.</value>
        public double Range { get => GetValue(RangeProperty); set => SetValue(RangeProperty, value); }

        /// <summary>
        /// Gets or sets the constant attenuation factor.
        /// </summary>
        /// <value>The factor C in 1 / (C + L·d + Q·d²). The default is 1.</value>
        public double ConstantAttenuation { get => GetValue(ConstantAttenuationProperty); set => SetValue(ConstantAttenuationProperty, value); }

        /// <summary>
        /// Gets or sets the linear attenuation factor.
        /// </summary>
        /// <value>The factor L in 1 / (C + L·d + Q·d²). The default is 0.</value>
        public double LinearAttenuation { get => GetValue(LinearAttenuationProperty); set => SetValue(LinearAttenuationProperty, value); }

        /// <summary>
        /// Gets or sets the quadratic attenuation factor.
        /// </summary>
        /// <value>The factor Q in 1 / (C + L·d + Q·d²). The default is 0.</value>
        public double QuadraticAttenuation { get => GetValue(QuadraticAttenuationProperty); set => SetValue(QuadraticAttenuationProperty, value); }
    }

    /// <summary>
    /// Represents a point light that shines in all directions from <see cref="PointLightBase.Position"/>.
    /// </summary>
    public sealed class PointLight : PointLightBase
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PointLight"/> class.
        /// </summary>
        public PointLight() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="PointLight"/> class with the specified
        /// color and position.
        /// </summary>
        /// <param name="color">The color of the light.</param>
        /// <param name="position">The position of the light source.</param>
        public PointLight(Color color, Point3D position) { Color = color; Position = position; }
    }

    /// <summary>
    /// Represents a spot light that shines in a cone in <see cref="Direction"/>.
    /// </summary>
    /// <remarks>
    /// The light has full intensity inside <see cref="InnerConeAngle"/>, fades out between the
    /// inner and the outer cone, and has no effect outside <see cref="OuterConeAngle"/>.
    /// </remarks>
    public sealed class SpotLight : PointLightBase
    {
        /// <summary>
        /// Defines the <see cref="Direction"/> property.
        /// </summary>
        public static readonly StyledProperty<Vector3D> DirectionProperty =
            AvaloniaProperty.Register<SpotLight, Vector3D>(nameof(Direction), new Vector3D(0, 0, -1));

        /// <summary>
        /// Defines the <see cref="InnerConeAngle"/> property.
        /// </summary>
        public static readonly StyledProperty<double> InnerConeAngleProperty =
            AvaloniaProperty.Register<SpotLight, double>(nameof(InnerConeAngle), 180.0);

        /// <summary>
        /// Defines the <see cref="OuterConeAngle"/> property.
        /// </summary>
        public static readonly StyledProperty<double> OuterConeAngleProperty =
            AvaloniaProperty.Register<SpotLight, double>(nameof(OuterConeAngle), 90.0);

        /// <summary>
        /// Initializes a new instance of the <see cref="SpotLight"/> class.
        /// </summary>
        public SpotLight() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="SpotLight"/> class with the specified parameters.
        /// </summary>
        /// <param name="color">The color of the light.</param>
        /// <param name="position">The position of the light source.</param>
        /// <param name="direction">The direction of the cone axis.</param>
        /// <param name="outerConeAngle">The angle of the outer cone, in degrees.</param>
        /// <param name="innerConeAngle">The angle of the inner cone, in degrees.</param>
        public SpotLight(Color color, Point3D position, Vector3D direction, double outerConeAngle, double innerConeAngle)
        {
            Color = color; Position = position; Direction = direction;
            OuterConeAngle = outerConeAngle; InnerConeAngle = innerConeAngle;
        }

        /// <summary>
        /// Gets or sets the direction of the cone axis.
        /// </summary>
        /// <value>The direction vector. The default is (0, 0, -1).</value>
        public Vector3D Direction { get => GetValue(DirectionProperty); set => SetValue(DirectionProperty, value); }

        /// <summary>
        /// Gets or sets the angle of the cone in which the light has full intensity.
        /// </summary>
        /// <value>The angle, in degrees. The default is 180; the value is limited to <see cref="OuterConeAngle"/>.</value>
        public double InnerConeAngle { get => GetValue(InnerConeAngleProperty); set => SetValue(InnerConeAngleProperty, value); }

        /// <summary>
        /// Gets or sets the angle of the cone outside of which there is no light.
        /// </summary>
        /// <value>The angle, in degrees. The default is 90.</value>
        public double OuterConeAngle { get => GetValue(OuterConeAngleProperty); set => SetValue(OuterConeAngleProperty, value); }
    }
}
