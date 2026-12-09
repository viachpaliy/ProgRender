using System;
using Avalonia;
using Avalonia.Media;
using Avalonia.Metadata;

namespace ProgRender.Avalonia3D.Media3D
{
    /// <summary>Базовий клас тривимірних моделей (геометрія, групи, світло).</summary>
    public abstract class Model3D : Media3DObject
    {
        public static readonly StyledProperty<Transform3D?> TransformProperty =
            AvaloniaProperty.Register<Model3D, Transform3D?>(nameof(Transform));

        /// <summary>Перетворення моделі.</summary>
        public Transform3D? Transform { get => GetValue(TransformProperty); set => SetValue(TransformProperty, value); }
    }

    /// <summary>Модель, що поєднує геометрію (<see cref="Geometry"/>) і матеріал (<see cref="Material"/>).</summary>
    public sealed class GeometryModel3D : Model3D
    {
        public static readonly StyledProperty<Geometry3D?> GeometryProperty =
            AvaloniaProperty.Register<GeometryModel3D, Geometry3D?>(nameof(Geometry));
        public static readonly StyledProperty<Material?> MaterialProperty =
            AvaloniaProperty.Register<GeometryModel3D, Material?>(nameof(Material));
        public static readonly StyledProperty<Material?> BackMaterialProperty =
            AvaloniaProperty.Register<GeometryModel3D, Material?>(nameof(BackMaterial));

        public GeometryModel3D() { }
        public GeometryModel3D(Geometry3D geometry, Material material) { Geometry = geometry; Material = material; }

        public Geometry3D? Geometry { get => GetValue(GeometryProperty); set => SetValue(GeometryProperty, value); }

        /// <summary>Матеріал лицьової сторони трикутників.</summary>
        public Material? Material { get => GetValue(MaterialProperty); set => SetValue(MaterialProperty, value); }

        /// <summary>Матеріал зворотної сторони. Якщо не задано, зворотні сторони не малюються.</summary>
        public Material? BackMaterial { get => GetValue(BackMaterialProperty); set => SetValue(BackMaterialProperty, value); }
    }

    /// <summary>Група моделей.</summary>
    public sealed class Model3DGroup : Model3D
    {
        public static readonly DirectProperty<Model3DGroup, Media3DCollection<Model3D>> ChildrenProperty =
            AvaloniaProperty.RegisterDirect<Model3DGroup, Media3DCollection<Model3D>>(
                nameof(Children), o => o.Children, (o, v) => o.Children = v);

        private Media3DCollection<Model3D> _children = null!;

        public Model3DGroup() { Children = new Media3DCollection<Model3D>(); }

        [Content]
        public Media3DCollection<Model3D> Children
        {
            get => _children;
            set => SetAndRaise(ChildrenProperty, ref _children, value ?? new Media3DCollection<Model3D>());
        }
    }

    // ------------------------------------------------------------------ Світло

    /// <summary>Базовий клас джерел світла.</summary>
    public abstract class Light : Model3D
    {
        public static readonly StyledProperty<Color> ColorProperty =
            AvaloniaProperty.Register<Light, Color>(nameof(Color), Colors.White);

        public Color Color { get => GetValue(ColorProperty); set => SetValue(ColorProperty, value); }
    }

    /// <summary>Розсіяне світло: рівномірно освітлює всі поверхні з усіх боків.</summary>
    public sealed class AmbientLight : Light
    {
        public AmbientLight() { }
        public AmbientLight(Color color) { Color = color; }
    }

    /// <summary>Спрямоване світло: паралельні промені у напрямку <see cref="Direction"/> (як сонце).</summary>
    public sealed class DirectionalLight : Light
    {
        public static readonly StyledProperty<Vector3D> DirectionProperty =
            AvaloniaProperty.Register<DirectionalLight, Vector3D>(nameof(Direction), new Vector3D(0, 0, -1));

        public DirectionalLight() { }
        public DirectionalLight(Color color, Vector3D direction) { Color = color; Direction = direction; }

        public Vector3D Direction { get => GetValue(DirectionProperty); set => SetValue(DirectionProperty, value); }
    }

    /// <summary>Базовий клас точкових джерел із загасанням.</summary>
    public abstract class PointLightBase : Light
    {
        public static readonly StyledProperty<Point3D> PositionProperty =
            AvaloniaProperty.Register<PointLightBase, Point3D>(nameof(Position));
        public static readonly StyledProperty<double> RangeProperty =
            AvaloniaProperty.Register<PointLightBase, double>(nameof(Range), double.PositiveInfinity);
        public static readonly StyledProperty<double> ConstantAttenuationProperty =
            AvaloniaProperty.Register<PointLightBase, double>(nameof(ConstantAttenuation), 1.0);
        public static readonly StyledProperty<double> LinearAttenuationProperty =
            AvaloniaProperty.Register<PointLightBase, double>(nameof(LinearAttenuation));
        public static readonly StyledProperty<double> QuadraticAttenuationProperty =
            AvaloniaProperty.Register<PointLightBase, double>(nameof(QuadraticAttenuation));

        public Point3D Position { get => GetValue(PositionProperty); set => SetValue(PositionProperty, value); }

        /// <summary>Відстань, далі якої світло не діє.</summary>
        public double Range { get => GetValue(RangeProperty); set => SetValue(RangeProperty, value); }

        /// <summary>Загасання: інтенсивність = 1 / (C + L*d + Q*d²).</summary>
        public double ConstantAttenuation { get => GetValue(ConstantAttenuationProperty); set => SetValue(ConstantAttenuationProperty, value); }
        public double LinearAttenuation { get => GetValue(LinearAttenuationProperty); set => SetValue(LinearAttenuationProperty, value); }
        public double QuadraticAttenuation { get => GetValue(QuadraticAttenuationProperty); set => SetValue(QuadraticAttenuationProperty, value); }
    }

    /// <summary>Точкове джерело світла, що світить в усі боки.</summary>
    public sealed class PointLight : PointLightBase
    {
        public PointLight() { }
        public PointLight(Color color, Point3D position) { Color = color; Position = position; }
    }

    /// <summary>Прожектор: світить конусом у напрямку <see cref="Direction"/>.</summary>
    public sealed class SpotLight : PointLightBase
    {
        public static readonly StyledProperty<Vector3D> DirectionProperty =
            AvaloniaProperty.Register<SpotLight, Vector3D>(nameof(Direction), new Vector3D(0, 0, -1));
        public static readonly StyledProperty<double> InnerConeAngleProperty =
            AvaloniaProperty.Register<SpotLight, double>(nameof(InnerConeAngle), 180.0);
        public static readonly StyledProperty<double> OuterConeAngleProperty =
            AvaloniaProperty.Register<SpotLight, double>(nameof(OuterConeAngle), 90.0);

        public SpotLight() { }

        public SpotLight(Color color, Point3D position, Vector3D direction, double outerConeAngle, double innerConeAngle)
        {
            Color = color; Position = position; Direction = direction;
            OuterConeAngle = outerConeAngle; InnerConeAngle = innerConeAngle;
        }

        public Vector3D Direction { get => GetValue(DirectionProperty); set => SetValue(DirectionProperty, value); }

        /// <summary>Кут (у градусах) конуса повної інтенсивності.</summary>
        public double InnerConeAngle { get => GetValue(InnerConeAngleProperty); set => SetValue(InnerConeAngleProperty, value); }

        /// <summary>Кут (у градусах) конуса, за межами якого світла немає.</summary>
        public double OuterConeAngle { get => GetValue(OuterConeAngleProperty); set => SetValue(OuterConeAngleProperty, value); }
    }
}
