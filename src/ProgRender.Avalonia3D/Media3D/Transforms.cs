using Avalonia;
using Avalonia.Metadata;

namespace ProgRender.Avalonia3D.Media3D
{
    /// <summary>Базовий клас тривимірних перетворень.</summary>
    public abstract class Transform3D : Media3DObject
    {
        /// <summary>Матриця перетворення.</summary>
        public abstract Matrix3D Value { get; }

        public static Transform3D Identity => new MatrixTransform3D();

        public Point3D Transform(Point3D p) => Value.Transform(p);
        public Vector3D Transform(Vector3D v) => Value.Transform(v);
    }

    /// <summary>Перетворення, задане довільною матрицею.</summary>
    public sealed class MatrixTransform3D : Transform3D
    {
        public static readonly StyledProperty<Matrix3D> MatrixProperty =
            AvaloniaProperty.Register<MatrixTransform3D, Matrix3D>(nameof(Matrix), Matrix3D.Identity);

        public MatrixTransform3D() { }
        public MatrixTransform3D(Matrix3D matrix) { Matrix = matrix; }

        public Matrix3D Matrix
        {
            get => GetValue(MatrixProperty);
            set => SetValue(MatrixProperty, value);
        }

        public override Matrix3D Value => Matrix;
    }

    /// <summary>Зсув (трансляція).</summary>
    public sealed class TranslateTransform3D : Transform3D
    {
        public static readonly StyledProperty<double> OffsetXProperty =
            AvaloniaProperty.Register<TranslateTransform3D, double>(nameof(OffsetX));
        public static readonly StyledProperty<double> OffsetYProperty =
            AvaloniaProperty.Register<TranslateTransform3D, double>(nameof(OffsetY));
        public static readonly StyledProperty<double> OffsetZProperty =
            AvaloniaProperty.Register<TranslateTransform3D, double>(nameof(OffsetZ));

        public TranslateTransform3D() { }
        public TranslateTransform3D(double x, double y, double z) { OffsetX = x; OffsetY = y; OffsetZ = z; }
        public TranslateTransform3D(Vector3D offset) : this(offset.X, offset.Y, offset.Z) { }

        public double OffsetX { get => GetValue(OffsetXProperty); set => SetValue(OffsetXProperty, value); }
        public double OffsetY { get => GetValue(OffsetYProperty); set => SetValue(OffsetYProperty, value); }
        public double OffsetZ { get => GetValue(OffsetZProperty); set => SetValue(OffsetZProperty, value); }

        public override Matrix3D Value => Matrix3D.CreateTranslation(new Vector3D(OffsetX, OffsetY, OffsetZ));
    }

    /// <summary>Масштабування відносно центру (CenterX, CenterY, CenterZ).</summary>
    public sealed class ScaleTransform3D : Transform3D
    {
        public static readonly StyledProperty<double> ScaleXProperty =
            AvaloniaProperty.Register<ScaleTransform3D, double>(nameof(ScaleX), 1.0);
        public static readonly StyledProperty<double> ScaleYProperty =
            AvaloniaProperty.Register<ScaleTransform3D, double>(nameof(ScaleY), 1.0);
        public static readonly StyledProperty<double> ScaleZProperty =
            AvaloniaProperty.Register<ScaleTransform3D, double>(nameof(ScaleZ), 1.0);
        public static readonly StyledProperty<double> CenterXProperty =
            AvaloniaProperty.Register<ScaleTransform3D, double>(nameof(CenterX));
        public static readonly StyledProperty<double> CenterYProperty =
            AvaloniaProperty.Register<ScaleTransform3D, double>(nameof(CenterY));
        public static readonly StyledProperty<double> CenterZProperty =
            AvaloniaProperty.Register<ScaleTransform3D, double>(nameof(CenterZ));

        public ScaleTransform3D() { }
        public ScaleTransform3D(double sx, double sy, double sz) { ScaleX = sx; ScaleY = sy; ScaleZ = sz; }

        public double ScaleX { get => GetValue(ScaleXProperty); set => SetValue(ScaleXProperty, value); }
        public double ScaleY { get => GetValue(ScaleYProperty); set => SetValue(ScaleYProperty, value); }
        public double ScaleZ { get => GetValue(ScaleZProperty); set => SetValue(ScaleZProperty, value); }
        public double CenterX { get => GetValue(CenterXProperty); set => SetValue(CenterXProperty, value); }
        public double CenterY { get => GetValue(CenterYProperty); set => SetValue(CenterYProperty, value); }
        public double CenterZ { get => GetValue(CenterZProperty); set => SetValue(CenterZProperty, value); }

        public override Matrix3D Value =>
            Matrix3D.CreateScale(ScaleX, ScaleY, ScaleZ, new Point3D(CenterX, CenterY, CenterZ));
    }

    /// <summary>Поворот, заданий об'єктом <see cref="Rotation3D"/>, відносно центру.</summary>
    public sealed class RotateTransform3D : Transform3D
    {
        public static readonly StyledProperty<Rotation3D?> RotationProperty =
            AvaloniaProperty.Register<RotateTransform3D, Rotation3D?>(nameof(Rotation));
        public static readonly StyledProperty<double> CenterXProperty =
            AvaloniaProperty.Register<RotateTransform3D, double>(nameof(CenterX));
        public static readonly StyledProperty<double> CenterYProperty =
            AvaloniaProperty.Register<RotateTransform3D, double>(nameof(CenterY));
        public static readonly StyledProperty<double> CenterZProperty =
            AvaloniaProperty.Register<RotateTransform3D, double>(nameof(CenterZ));

        public RotateTransform3D() { }
        public RotateTransform3D(Rotation3D rotation) { Rotation = rotation; }

        [Content]
        public Rotation3D? Rotation { get => GetValue(RotationProperty); set => SetValue(RotationProperty, value); }
        public double CenterX { get => GetValue(CenterXProperty); set => SetValue(CenterXProperty, value); }
        public double CenterY { get => GetValue(CenterYProperty); set => SetValue(CenterYProperty, value); }
        public double CenterZ { get => GetValue(CenterZProperty); set => SetValue(CenterZProperty, value); }

        public override Matrix3D Value
        {
            get
            {
                if (Rotation == null) return Matrix3D.Identity;
                var r = Rotation.GetMatrix();
                if (CenterX == 0 && CenterY == 0 && CenterZ == 0) return r;
                var c = new Vector3D(CenterX, CenterY, CenterZ);
                return Matrix3D.CreateTranslation(-c) * r * Matrix3D.CreateTranslation(c);
            }
        }
    }

    /// <summary>Група перетворень, що застосовуються послідовно (у порядку Children).</summary>
    public sealed class Transform3DGroup : Transform3D
    {
        public static readonly DirectProperty<Transform3DGroup, Media3DCollection<Transform3D>> ChildrenProperty =
            AvaloniaProperty.RegisterDirect<Transform3DGroup, Media3DCollection<Transform3D>>(
                nameof(Children), o => o.Children, (o, v) => o.Children = v);

        private Media3DCollection<Transform3D> _children = null!;

        public Transform3DGroup() { Children = new Media3DCollection<Transform3D>(); }

        [Content]
        public Media3DCollection<Transform3D> Children
        {
            get => _children;
            set => SetAndRaise(ChildrenProperty, ref _children, value ?? new Media3DCollection<Transform3D>());
        }

        public override Matrix3D Value
        {
            get
            {
                var m = Matrix3D.Identity;
                foreach (var t in Children)
                    if (t != null) m *= t.Value;
                return m;
            }
        }
    }

    /// <summary>Базовий клас поворотів.</summary>
    public abstract class Rotation3D : Media3DObject
    {
        public abstract Matrix3D GetMatrix();
    }

    /// <summary>Поворот навколо осі <see cref="Axis"/> на кут <see cref="Angle"/> (у градусах).</summary>
    public sealed class AxisAngleRotation3D : Rotation3D
    {
        public static readonly StyledProperty<Vector3D> AxisProperty =
            AvaloniaProperty.Register<AxisAngleRotation3D, Vector3D>(nameof(Axis), new Vector3D(0, 1, 0));
        public static readonly StyledProperty<double> AngleProperty =
            AvaloniaProperty.Register<AxisAngleRotation3D, double>(nameof(Angle));

        public AxisAngleRotation3D() { }
        public AxisAngleRotation3D(Vector3D axis, double angle) { Axis = axis; Angle = angle; }

        public Vector3D Axis { get => GetValue(AxisProperty); set => SetValue(AxisProperty, value); }
        public double Angle { get => GetValue(AngleProperty); set => SetValue(AngleProperty, value); }

        public override Matrix3D GetMatrix() => Matrix3D.CreateRotation(Axis, Angle);
    }
}
