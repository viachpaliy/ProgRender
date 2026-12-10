using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using Avalonia;

namespace ProgRender.Avalonia3D.Media3D
{
    /// <summary>
    /// Represents an observable collection that raises <see cref="Changed"/> on any modification.
    /// </summary>
    /// <typeparam name="T">The type of elements in the collection.</typeparam>
    public abstract class SceneCollection<T> : ObservableCollection<T>, ISceneChangeSource
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="SceneCollection{T}"/> class that is empty.
        /// </summary>
        protected SceneCollection() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="SceneCollection{T}"/> class that contains
        /// the elements copied from the specified collection.
        /// </summary>
        /// <param name="items">The elements to copy.</param>
        protected SceneCollection(IEnumerable<T> items) : base(items) { }

        /// <inheritdoc/>
        public event EventHandler? Changed;

        /// <inheritdoc/>
        protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
        {
            base.OnCollectionChanged(e);
            RaiseChanged();
        }

        /// <summary>
        /// Raises the <see cref="Changed"/> event.
        /// </summary>
        protected void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);

        /// <summary>
        /// Replaces the whole content of the collection with a single change notification.
        /// </summary>
        /// <param name="items">The new elements.</param>
        /// <remarks>
        /// Use this method instead of <see cref="Collection{T}.Clear"/> followed by many
        /// <see cref="Collection{T}.Add"/> calls to avoid redrawing the scene for every element.
        /// </remarks>
        public void ReplaceAll(IEnumerable<T> items)
        {
            CheckReentrancy();
            Items.Clear();
            foreach (var item in items)
                Items.Add(item);
            OnPropertyChanged(new PropertyChangedEventArgs("Count"));
            OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }
    }

    /// <summary>
    /// Represents a collection of nested scene objects that also tracks changes of its elements.
    /// </summary>
    /// <typeparam name="T">The type of elements in the collection.</typeparam>
    public class Media3DCollection<T> : SceneCollection<T> where T : class, ISceneChangeSource
    {
        private readonly HashSet<T> _hooked = new HashSet<T>();

        /// <summary>
        /// Initializes a new instance of the <see cref="Media3DCollection{T}"/> class that is empty.
        /// </summary>
        public Media3DCollection() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="Media3DCollection{T}"/> class that contains
        /// the specified elements.
        /// </summary>
        /// <param name="items">The elements to add.</param>
        public Media3DCollection(IEnumerable<T> items)
        {
            foreach (var item in items) Add(item);
        }

        /// <inheritdoc/>
        protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
        {
            // Synchronize subscriptions with the actual content (this also handles Reset).
            var current = new HashSet<T>(Items.Where(i => i != null));
            foreach (var old in _hooked.Where(h => !current.Contains(h)).ToList())
            {
                old.Changed -= OnItemChanged;
                _hooked.Remove(old);
            }
            foreach (var item in current)
            {
                if (_hooked.Add(item))
                    item.Changed += OnItemChanged;
            }
            base.OnCollectionChanged(e);
        }

        private void OnItemChanged(object? sender, EventArgs e) => RaiseChanged();
    }

    /// <summary>
    /// Represents a collection of <see cref="Point3D"/> values, such as mesh vertex positions.
    /// </summary>
    /// <remarks>In XAML the collection is written as "x,y,z x,y,z ...".</remarks>
    [TypeConverter(typeof(Point3DCollectionConverter))]
    public sealed class Point3DCollection : SceneCollection<Point3D>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Point3DCollection"/> class that is empty.
        /// </summary>
        public Point3DCollection() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="Point3DCollection"/> class that contains
        /// the specified points.
        /// </summary>
        /// <param name="items">The points to copy.</param>
        public Point3DCollection(IEnumerable<Point3D> items) : base(items) { }

        /// <summary>
        /// Converts a string of coordinate triples to a <see cref="Point3DCollection"/>.
        /// </summary>
        /// <param name="s">The string to parse, for example "0,0,0 1,0,0 0,1,0".</param>
        /// <returns>The parsed collection.</returns>
        /// <exception cref="FormatException">
        /// <paramref name="s"/> contains an invalid number or a number count that is not a multiple of 3.
        /// </exception>
        public static Point3DCollection Parse(string s)
        {
            var d = ParseHelper.ParseDoubleList(s);
            ParseHelper.EnsureMultiple(d, 3, s, nameof(Point3DCollection));
            var list = new List<Point3D>(d.Count / 3);
            for (int i = 0; i < d.Count; i += 3) list.Add(new Point3D(d[i], d[i + 1], d[i + 2]));
            return new Point3DCollection(list);
        }

        /// <summary>Returns the points separated by spaces.</summary>
        /// <returns>The string representation of the collection.</returns>
        public override string ToString() => string.Join(" ", this.Select(p => p.ToString()));
    }

    /// <summary>
    /// Represents a collection of <see cref="Vector3D"/> values, such as mesh vertex normals.
    /// </summary>
    /// <remarks>In XAML the collection is written as "x,y,z x,y,z ...".</remarks>
    [TypeConverter(typeof(Vector3DCollectionConverter))]
    public sealed class Vector3DCollection : SceneCollection<Vector3D>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Vector3DCollection"/> class that is empty.
        /// </summary>
        public Vector3DCollection() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="Vector3DCollection"/> class that contains
        /// the specified vectors.
        /// </summary>
        /// <param name="items">The vectors to copy.</param>
        public Vector3DCollection(IEnumerable<Vector3D> items) : base(items) { }

        /// <summary>
        /// Converts a string of coordinate triples to a <see cref="Vector3DCollection"/>.
        /// </summary>
        /// <param name="s">The string to parse, for example "0,0,1 0,0,1 0,0,1".</param>
        /// <returns>The parsed collection.</returns>
        /// <exception cref="FormatException">
        /// <paramref name="s"/> contains an invalid number or a number count that is not a multiple of 3.
        /// </exception>
        public static Vector3DCollection Parse(string s)
        {
            var d = ParseHelper.ParseDoubleList(s);
            ParseHelper.EnsureMultiple(d, 3, s, nameof(Vector3DCollection));
            var list = new List<Vector3D>(d.Count / 3);
            for (int i = 0; i < d.Count; i += 3) list.Add(new Vector3D(d[i], d[i + 1], d[i + 2]));
            return new Vector3DCollection(list);
        }

        /// <summary>Returns the vectors separated by spaces.</summary>
        /// <returns>The string representation of the collection.</returns>
        public override string ToString() => string.Join(" ", this.Select(p => p.ToString()));
    }

    /// <summary>
    /// Represents a collection of 2D points used as texture coordinates.
    /// </summary>
    /// <remarks>In XAML the collection is written as "u,v u,v ...".</remarks>
    [TypeConverter(typeof(TextureCoordinateCollectionConverter))]
    public sealed class TextureCoordinateCollection : SceneCollection<Point>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="TextureCoordinateCollection"/> class that is empty.
        /// </summary>
        public TextureCoordinateCollection() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="TextureCoordinateCollection"/> class that
        /// contains the specified points.
        /// </summary>
        /// <param name="items">The texture coordinates to copy.</param>
        public TextureCoordinateCollection(IEnumerable<Point> items) : base(items) { }

        /// <summary>
        /// Converts a string of coordinate pairs to a <see cref="TextureCoordinateCollection"/>.
        /// </summary>
        /// <param name="s">The string to parse, for example "0,1 1,1 1,0".</param>
        /// <returns>The parsed collection.</returns>
        /// <exception cref="FormatException">
        /// <paramref name="s"/> contains an invalid number or an odd number count.
        /// </exception>
        public static TextureCoordinateCollection Parse(string s)
        {
            var d = ParseHelper.ParseDoubleList(s);
            ParseHelper.EnsureMultiple(d, 2, s, nameof(TextureCoordinateCollection));
            var list = new List<Point>(d.Count / 2);
            for (int i = 0; i < d.Count; i += 2) list.Add(new Point(d[i], d[i + 1]));
            return new TextureCoordinateCollection(list);
        }

        /// <summary>Returns the coordinates separated by spaces.</summary>
        /// <returns>The string representation of the collection.</returns>
        public override string ToString() => string.Join(" ",
            this.Select(p => string.Format(CultureInfo.InvariantCulture, "{0},{1}", p.X, p.Y)));
    }

    /// <summary>
    /// Represents a collection of integers, such as triangle indices.
    /// </summary>
    /// <remarks>
    /// In XAML separate the values with commas, for example "0,1,2, 2,3,0": the Avalonia XAML
    /// compiler splits integer collections on commas only.
    /// </remarks>
    [TypeConverter(typeof(Int32CollectionConverter))]
    public sealed class Int32Collection : SceneCollection<int>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Int32Collection"/> class that is empty.
        /// </summary>
        public Int32Collection() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="Int32Collection"/> class that contains
        /// the specified values.
        /// </summary>
        /// <param name="items">The values to copy.</param>
        public Int32Collection(IEnumerable<int> items) : base(items) { }

        /// <summary>
        /// Converts a string of integers to an <see cref="Int32Collection"/>.
        /// </summary>
        /// <param name="s">The string to parse, for example "0,1,2 2,3,0".</param>
        /// <returns>The parsed collection.</returns>
        /// <exception cref="FormatException"><paramref name="s"/> contains an invalid number.</exception>
        public static Int32Collection Parse(string s)
        {
            var d = ParseHelper.ParseDoubleList(s);
            return new Int32Collection(d.Select(v => (int)v));
        }

        /// <summary>Returns the values separated by commas.</summary>
        /// <returns>The string representation of the collection.</returns>
        public override string ToString() => string.Join(",", this.Select(i => i.ToString(CultureInfo.InvariantCulture)));
    }

    /// <summary>
    /// Converts strings to <see cref="Point3DCollection"/> instances.
    /// </summary>
    public sealed class Point3DCollectionConverter : StringTypeConverter<Point3DCollection>
    {
        /// <inheritdoc/>
        protected override Point3DCollection Parse(string s) => Point3DCollection.Parse(s);
    }

    /// <summary>
    /// Converts strings to <see cref="Vector3DCollection"/> instances.
    /// </summary>
    public sealed class Vector3DCollectionConverter : StringTypeConverter<Vector3DCollection>
    {
        /// <inheritdoc/>
        protected override Vector3DCollection Parse(string s) => Vector3DCollection.Parse(s);
    }

    /// <summary>
    /// Converts strings to <see cref="TextureCoordinateCollection"/> instances.
    /// </summary>
    public sealed class TextureCoordinateCollectionConverter : StringTypeConverter<TextureCoordinateCollection>
    {
        /// <inheritdoc/>
        protected override TextureCoordinateCollection Parse(string s) => TextureCoordinateCollection.Parse(s);
    }

    /// <summary>
    /// Converts strings to <see cref="Int32Collection"/> instances.
    /// </summary>
    public sealed class Int32CollectionConverter : StringTypeConverter<Int32Collection>
    {
        /// <inheritdoc/>
        protected override Int32Collection Parse(string s) => Int32Collection.Parse(s);
    }
}
