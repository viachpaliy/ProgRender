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
    /// <summary>Спостережувана колекція, що піднімає <see cref="Changed"/> при будь-якій зміні.</summary>
    public abstract class SceneCollection<T> : ObservableCollection<T>, ISceneChangeSource
    {
        protected SceneCollection() { }
        protected SceneCollection(IEnumerable<T> items) : base(items) { }

        public event EventHandler? Changed;

        protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
        {
            base.OnCollectionChanged(e);
            RaiseChanged();
        }

        protected void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);

        /// <summary>Замінює вміст однією операцією (одне сповіщення замість багатьох).</summary>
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
    /// Колекція вкладених об'єктів сцени: стежить також за змінами самих елементів.
    /// </summary>
    public class Media3DCollection<T> : SceneCollection<T> where T : class, ISceneChangeSource
    {
        private readonly HashSet<T> _hooked = new HashSet<T>();

        public Media3DCollection() { }

        public Media3DCollection(IEnumerable<T> items)
        {
            foreach (var item in items) Add(item);
        }

        protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
        {
            // Синхронізуємо підписки з фактичним вмістом (працює і для Reset).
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

    /// <summary>Колекція точок 3D (вершини меша). У XAML: "x,y,z x,y,z ...".</summary>
    [TypeConverter(typeof(Point3DCollectionConverter))]
    public sealed class Point3DCollection : SceneCollection<Point3D>
    {
        public Point3DCollection() { }
        public Point3DCollection(IEnumerable<Point3D> items) : base(items) { }

        public static Point3DCollection Parse(string s)
        {
            var d = ParseHelper.ParseDoubleList(s);
            ParseHelper.EnsureMultiple(d, 3, s, nameof(Point3DCollection));
            var list = new List<Point3D>(d.Count / 3);
            for (int i = 0; i < d.Count; i += 3) list.Add(new Point3D(d[i], d[i + 1], d[i + 2]));
            return new Point3DCollection(list);
        }

        public override string ToString() => string.Join(" ", this.Select(p => p.ToString()));
    }

    /// <summary>Колекція векторів 3D (нормалі меша). У XAML: "x,y,z x,y,z ...".</summary>
    [TypeConverter(typeof(Vector3DCollectionConverter))]
    public sealed class Vector3DCollection : SceneCollection<Vector3D>
    {
        public Vector3DCollection() { }
        public Vector3DCollection(IEnumerable<Vector3D> items) : base(items) { }

        public static Vector3DCollection Parse(string s)
        {
            var d = ParseHelper.ParseDoubleList(s);
            ParseHelper.EnsureMultiple(d, 3, s, nameof(Vector3DCollection));
            var list = new List<Vector3D>(d.Count / 3);
            for (int i = 0; i < d.Count; i += 3) list.Add(new Vector3D(d[i], d[i + 1], d[i + 2]));
            return new Vector3DCollection(list);
        }

        public override string ToString() => string.Join(" ", this.Select(p => p.ToString()));
    }

    /// <summary>Колекція 2D-точок (текстурні координати). У XAML: "u,v u,v ...".</summary>
    [TypeConverter(typeof(TextureCoordinateCollectionConverter))]
    public sealed class TextureCoordinateCollection : SceneCollection<Point>
    {
        public TextureCoordinateCollection() { }
        public TextureCoordinateCollection(IEnumerable<Point> items) : base(items) { }

        public static TextureCoordinateCollection Parse(string s)
        {
            var d = ParseHelper.ParseDoubleList(s);
            ParseHelper.EnsureMultiple(d, 2, s, nameof(TextureCoordinateCollection));
            var list = new List<Point>(d.Count / 2);
            for (int i = 0; i < d.Count; i += 2) list.Add(new Point(d[i], d[i + 1]));
            return new TextureCoordinateCollection(list);
        }

        public override string ToString() => string.Join(" ",
            this.Select(p => string.Format(CultureInfo.InvariantCulture, "{0},{1}", p.X, p.Y)));
    }

    /// <summary>Колекція цілих чисел (індекси трикутників). У XAML: "0,1,2 2,3,0".</summary>
    [TypeConverter(typeof(Int32CollectionConverter))]
    public sealed class Int32Collection : SceneCollection<int>
    {
        public Int32Collection() { }
        public Int32Collection(IEnumerable<int> items) : base(items) { }

        public static Int32Collection Parse(string s)
        {
            var d = ParseHelper.ParseDoubleList(s);
            return new Int32Collection(d.Select(v => (int)v));
        }

        public override string ToString() => string.Join(",", this.Select(i => i.ToString(CultureInfo.InvariantCulture)));
    }

    public sealed class Point3DCollectionConverter : StringTypeConverter<Point3DCollection>
    {
        protected override Point3DCollection Parse(string s) => Point3DCollection.Parse(s);
    }

    public sealed class Vector3DCollectionConverter : StringTypeConverter<Vector3DCollection>
    {
        protected override Vector3DCollection Parse(string s) => Vector3DCollection.Parse(s);
    }

    public sealed class TextureCoordinateCollectionConverter : StringTypeConverter<TextureCoordinateCollection>
    {
        protected override TextureCoordinateCollection Parse(string s) => TextureCoordinateCollection.Parse(s);
    }

    public sealed class Int32CollectionConverter : StringTypeConverter<Int32Collection>
    {
        protected override Int32Collection Parse(string s) => Int32Collection.Parse(s);
    }
}
