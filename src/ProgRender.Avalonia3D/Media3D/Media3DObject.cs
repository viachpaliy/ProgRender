using System;
using Avalonia;

namespace ProgRender.Avalonia3D.Media3D
{
    /// <summary>Джерело сповіщень про зміну сцени (об'єкти та колекції 3D-сцени).</summary>
    public interface ISceneChangeSource
    {
        /// <summary>Виникає, коли змінився об'єкт або будь-який вкладений у нього об'єкт.</summary>
        event EventHandler? Changed;
    }

    /// <summary>
    /// Базовий клас усіх об'єктів 3D-сцени (геометрії, матеріали, світло, камери, перетворення).
    /// Будь-яка зміна властивості, а також зміна вкладених об'єктів і колекцій,
    /// піднімається вгору подією <see cref="Changed"/>, що змушує Viewport3D перемалюватися.
    /// </summary>
    public abstract class Media3DObject : StyledElement, ISceneChangeSource
    {
        private readonly EventHandler _childChanged;

        protected Media3DObject()
        {
            _childChanged = (_, _) => OnChanged();
        }

        public event EventHandler? Changed;

        /// <summary>Лічильник змін; зручний для кешування похідних даних.</summary>
        public int Version { get; private set; }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.OldValue is ISceneChangeSource oldSource)
                oldSource.Changed -= _childChanged;
            if (change.NewValue is ISceneChangeSource newSource)
                newSource.Changed += _childChanged;

            OnChanged();
        }

        /// <summary>Сигналізує про зміну об'єкта.</summary>
        protected internal void OnChanged()
        {
            Version++;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
