using Avalonia;
using Avalonia.Metadata;

namespace ProgRender.Avalonia3D.Media3D
{
    /// <summary>
    /// Serves as the base class for 3D transforms.
    /// </summary>
    public abstract class Transform3D : Media3DObject
    {
        /// <summary>
        /// Gets the matrix that represents this transform.
        /// </summary>
        public abstract Matrix3D Value { get; }

        /// <summary>
        /// Gets a new identity transform.
        /// </summary>
        public static Transform3D Identity => new MatrixTransform3D();

        /// <summary>Transforms the specified point.</summary>
        /// <param name="p">The point to transform.</param>
        /// <returns>The transformed point.</returns>
        public Point3D Transform(Point3D p) => Value.Transform(p);

        /// <summary>Transforms the specified vector, ignoring the translation.</summary>
        /// <param name="v">The vector to transform.</param>
        /// <returns>The transformed vector.</returns>
        public Vector3D Transform(Vector3D v) => Value.Transform(v);
    }

    /// <summary>
    /// Represents a transform defined by an arbitrary <see cref="Matrix3D"/>.
    /// </summary>
    public sealed class MatrixTransform3D : Transform3D
    {
        /// <summary>
        /// Defines the <see cref="Matrix"/> property.
        /// </summary>
        public static readonly StyledProperty<Matrix3D> MatrixProperty =
            AvaloniaProperty.Register<MatrixTransform3D, Matrix3D>(nameof(Matrix), Matrix3D.Identity);

        /// <summary>
        /// Initializes a new instance of the <see cref="MatrixTransform3D"/> class with the identity matrix.
        /// </summary>
        public MatrixTransform3D() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="MatrixTransform3D"/> class with the specified matrix.
        /// </summary>
        /// <param name="matrix">The transformation matrix.</param>
        public MatrixTransform3D(Matrix3D matrix) { Matrix = matrix; }

        /// <summary>
        /// Gets or sets the transformation matrix.
        /// </summary>
        /// <value>The matrix. The default is <see cref="Matrix3D.Identity"/>.</value>
        public Matrix3D Matrix
        {
            get => GetValue(MatrixProperty);
            set => SetValue(MatrixProperty, value);
        }

        /// <inheritdoc/>
        public override Matrix3D Value => Matrix;
    }

    /// <summary>
    /// Represents a translation (offset) along the x-, y- and z-axes.
    /// </summary>
    public sealed class TranslateTransform3D : Transform3D
    {
        /// <summary>
        /// Defines the <see cref="OffsetX"/> property.
        /// </summary>
        public static readonly StyledProperty<double> OffsetXProperty =
            AvaloniaProperty.Register<TranslateTransform3D, double>(nameof(OffsetX));

        /// <summary>
        /// Defines the <see cref="OffsetY"/> property.
        /// </summary>
        public static readonly StyledProperty<double> OffsetYProperty =
            AvaloniaProperty.Register<TranslateTransform3D, double>(nameof(OffsetY));

        /// <summary>
        /// Defines the <see cref="OffsetZ"/> property.
        /// </summary>
        public static readonly StyledProperty<double> OffsetZProperty =
            AvaloniaProperty.Register<TranslateTransform3D, double>(nameof(OffsetZ));

        /// <summary>
        /// Initializes a new instance of the <see cref="TranslateTransform3D"/> class with a zero offset.
        /// </summary>
        public TranslateTransform3D() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="TranslateTransform3D"/> class with the specified offsets.
        /// </summary>
        /// <param name="x">The offset along the x-axis.</param>
        /// <param name="y">The offset along the y-axis.</param>
        /// <param name="z">The offset along the z-axis.</param>
        public TranslateTransform3D(double x, double y, double z) { OffsetX = x; OffsetY = y; OffsetZ = z; }

        /// <summary>
        /// Initializes a new instance of the <see cref="TranslateTransform3D"/> class with the specified offset vector.
        /// </summary>
        /// <param name="offset">The offset along each axis.</param>
        public TranslateTransform3D(Vector3D offset) : this(offset.X, offset.Y, offset.Z) { }

        /// <summary>Gets or sets the offset along the x-axis.</summary>
        public double OffsetX { get => GetValue(OffsetXProperty); set => SetValue(OffsetXProperty, value); }

        /// <summary>Gets or sets the offset along the y-axis.</summary>
        public double OffsetY { get => GetValue(OffsetYProperty); set => SetValue(OffsetYProperty, value); }

        /// <summary>Gets or sets the offset along the z-axis.</summary>
        public double OffsetZ { get => GetValue(OffsetZProperty); set => SetValue(OffsetZProperty, value); }

        /// <inheritdoc/>
        public override Matrix3D Value => Matrix3D.CreateTranslation(new Vector3D(OffsetX, OffsetY, OffsetZ));
    }

    /// <summary>
    /// Represents a scale relative to a center point (<see cref="CenterX"/>, <see cref="CenterY"/>,
    /// <see cref="CenterZ"/>).
    /// </summary>
    public sealed class ScaleTransform3D : Transform3D
    {
        /// <summary>
        /// Defines the <see cref="ScaleX"/> property.
        /// </summary>
        public static readonly StyledProperty<double> ScaleXProperty =
            AvaloniaProperty.Register<ScaleTransform3D, double>(nameof(ScaleX), 1.0);

        /// <summary>
        /// Defines the <see cref="ScaleY"/> property.
        /// </summary>
        public static readonly StyledProperty<double> ScaleYProperty =
            AvaloniaProperty.Register<ScaleTransform3D, double>(nameof(ScaleY), 1.0);

        /// <summary>
        /// Defines the <see cref="ScaleZ"/> property.
        /// </summary>
        public static readonly StyledProperty<double> ScaleZProperty =
            AvaloniaProperty.Register<ScaleTransform3D, double>(nameof(ScaleZ), 1.0);

        /// <summary>
        /// Defines the <see cref="CenterX"/> property.
        /// </summary>
        public static readonly StyledProperty<double> CenterXProperty =
            AvaloniaProperty.Register<ScaleTransform3D, double>(nameof(CenterX));

        /// <summary>
        /// Defines the <see cref="CenterY"/> property.
        /// </summary>
        public static readonly StyledProperty<double> CenterYProperty =
            AvaloniaProperty.Register<ScaleTransform3D, double>(nameof(CenterY));

        /// <summary>
        /// Defines the <see cref="CenterZ"/> property.
        /// </summary>
        public static readonly StyledProperty<double> CenterZProperty =
            AvaloniaProperty.Register<ScaleTransform3D, double>(nameof(CenterZ));

        /// <summary>
        /// Initializes a new instance of the <see cref="ScaleTransform3D"/> class with unit scale.
        /// </summary>
        public ScaleTransform3D() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="ScaleTransform3D"/> class with the specified
        /// scale factors relative to the origin.
        /// </summary>
        /// <param name="sx">The scale factor along the x-axis.</param>
        /// <param name="sy">The scale factor along the y-axis.</param>
        /// <param name="sz">The scale factor along the z-axis.</param>
        public ScaleTransform3D(double sx, double sy, double sz) { ScaleX = sx; ScaleY = sy; ScaleZ = sz; }

        /// <summary>Gets or sets the scale factor along the x-axis.</summary>
        /// <value>The scale factor. The default is 1.</value>
        public double ScaleX { get => GetValue(ScaleXProperty); set => SetValue(ScaleXProperty, value); }

        /// <summary>Gets or sets the scale factor along the y-axis.</summary>
        /// <value>The scale factor. The default is 1.</value>
        public double ScaleY { get => GetValue(ScaleYProperty); set => SetValue(ScaleYProperty, value); }

        /// <summary>Gets or sets the scale factor along the z-axis.</summary>
        /// <value>The scale factor. The default is 1.</value>
        public double ScaleZ { get => GetValue(ScaleZProperty); set => SetValue(ScaleZProperty, value); }

        /// <summary>Gets or sets the x-coordinate of the scale center.</summary>
        public double CenterX { get => GetValue(CenterXProperty); set => SetValue(CenterXProperty, value); }

        /// <summary>Gets or sets the y-coordinate of the scale center.</summary>
        public double CenterY { get => GetValue(CenterYProperty); set => SetValue(CenterYProperty, value); }

        /// <summary>Gets or sets the z-coordinate of the scale center.</summary>
        public double CenterZ { get => GetValue(CenterZProperty); set => SetValue(CenterZProperty, value); }

        /// <inheritdoc/>
        public override Matrix3D Value =>
            Matrix3D.CreateScale(ScaleX, ScaleY, ScaleZ, new Point3D(CenterX, CenterY, CenterZ));
    }

    /// <summary>
    /// Represents a rotation, defined by a <see cref="Rotation3D"/>, around a center point.
    /// </summary>
    public sealed class RotateTransform3D : Transform3D
    {
        /// <summary>
        /// Defines the <see cref="Rotation"/> property.
        /// </summary>
        public static readonly StyledProperty<Rotation3D?> RotationProperty =
            AvaloniaProperty.Register<RotateTransform3D, Rotation3D?>(nameof(Rotation));

        /// <summary>
        /// Defines the <see cref="CenterX"/> property.
        /// </summary>
        public static readonly StyledProperty<double> CenterXProperty =
            AvaloniaProperty.Register<RotateTransform3D, double>(nameof(CenterX));

        /// <summary>
        /// Defines the <see cref="CenterY"/> property.
        /// </summary>
        public static readonly StyledProperty<double> CenterYProperty =
            AvaloniaProperty.Register<RotateTransform3D, double>(nameof(CenterY));

        /// <summary>
        /// Defines the <see cref="CenterZ"/> property.
        /// </summary>
        public static readonly StyledProperty<double> CenterZProperty =
            AvaloniaProperty.Register<RotateTransform3D, double>(nameof(CenterZ));

        /// <summary>
        /// Initializes a new instance of the <see cref="RotateTransform3D"/> class without a rotation.
        /// </summary>
        public RotateTransform3D() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="RotateTransform3D"/> class with the specified rotation.
        /// </summary>
        /// <param name="rotation">The rotation to apply.</param>
        public RotateTransform3D(Rotation3D rotation) { Rotation = rotation; }

        /// <summary>
        /// Gets or sets the rotation.
        /// </summary>
        /// <value>The rotation, or <see langword="null"/> for the identity transform.</value>
        [Content]
        public Rotation3D? Rotation { get => GetValue(RotationProperty); set => SetValue(RotationProperty, value); }

        /// <summary>Gets or sets the x-coordinate of the rotation center.</summary>
        public double CenterX { get => GetValue(CenterXProperty); set => SetValue(CenterXProperty, value); }

        /// <summary>Gets or sets the y-coordinate of the rotation center.</summary>
        public double CenterY { get => GetValue(CenterYProperty); set => SetValue(CenterYProperty, value); }

        /// <summary>Gets or sets the z-coordinate of the rotation center.</summary>
        public double CenterZ { get => GetValue(CenterZProperty); set => SetValue(CenterZProperty, value); }

        /// <inheritdoc/>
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

    /// <summary>
    /// Represents a composite transform made of several transforms applied in the order of
    /// <see cref="Children"/>.
    /// </summary>
    public sealed class Transform3DGroup : Transform3D
    {
        /// <summary>
        /// Defines the <see cref="Children"/> property.
        /// </summary>
        public static readonly DirectProperty<Transform3DGroup, Media3DCollection<Transform3D>> ChildrenProperty =
            AvaloniaProperty.RegisterDirect<Transform3DGroup, Media3DCollection<Transform3D>>(
                nameof(Children), o => o.Children, (o, v) => o.Children = v);

        private Media3DCollection<Transform3D> _children = null!;

        /// <summary>
        /// Initializes a new instance of the <see cref="Transform3DGroup"/> class.
        /// </summary>
        public Transform3DGroup() { Children = new Media3DCollection<Transform3D>(); }

        /// <summary>
        /// Gets or sets the transforms of the group.
        /// </summary>
        /// <value>The transforms, applied first to last. Setting <see langword="null"/> assigns an empty collection.</value>
        [Content]
        public Media3DCollection<Transform3D> Children
        {
            get => _children;
            set => SetAndRaise(ChildrenProperty, ref _children, value ?? new Media3DCollection<Transform3D>());
        }

        /// <inheritdoc/>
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

    /// <summary>
    /// Serves as the base class for 3D rotations.
    /// </summary>
    public abstract class Rotation3D : Media3DObject
    {
        /// <summary>
        /// When overridden in a derived class, returns the matrix of the rotation.
        /// </summary>
        /// <returns>The rotation matrix.</returns>
        public abstract Matrix3D GetMatrix();
    }

    /// <summary>
    /// Represents a rotation by <see cref="Angle"/> degrees around <see cref="Axis"/>.
    /// </summary>
    public sealed class AxisAngleRotation3D : Rotation3D
    {
        /// <summary>
        /// Defines the <see cref="Axis"/> property.
        /// </summary>
        public static readonly StyledProperty<Vector3D> AxisProperty =
            AvaloniaProperty.Register<AxisAngleRotation3D, Vector3D>(nameof(Axis), new Vector3D(0, 1, 0));

        /// <summary>
        /// Defines the <see cref="Angle"/> property.
        /// </summary>
        public static readonly StyledProperty<double> AngleProperty =
            AvaloniaProperty.Register<AxisAngleRotation3D, double>(nameof(Angle));

        /// <summary>
        /// Initializes a new instance of the <see cref="AxisAngleRotation3D"/> class with a zero angle
        /// around the y-axis.
        /// </summary>
        public AxisAngleRotation3D() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="AxisAngleRotation3D"/> class with the specified
        /// axis and angle.
        /// </summary>
        /// <param name="axis">The axis of rotation.</param>
        /// <param name="angle">The rotation angle, in degrees.</param>
        public AxisAngleRotation3D(Vector3D axis, double angle) { Axis = axis; Angle = angle; }

        /// <summary>Gets or sets the axis of rotation.</summary>
        /// <value>The axis; it does not need to be normalized. The default is (0, 1, 0).</value>
        public Vector3D Axis { get => GetValue(AxisProperty); set => SetValue(AxisProperty, value); }

        /// <summary>Gets or sets the rotation angle, in degrees (right-hand rule).</summary>
        public double Angle { get => GetValue(AngleProperty); set => SetValue(AngleProperty, value); }

        /// <inheritdoc/>
        public override Matrix3D GetMatrix() => Matrix3D.CreateRotation(Axis, Angle);
    }
}
