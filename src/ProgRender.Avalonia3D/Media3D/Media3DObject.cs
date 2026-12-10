using System;
using Avalonia;

namespace ProgRender.Avalonia3D.Media3D
{
    /// <summary>
    /// Defines a source of change notifications for 3D scene objects and collections.
    /// </summary>
    public interface ISceneChangeSource
    {
        /// <summary>
        /// Occurs when the object, or any object nested in it, changes.
        /// </summary>
        event EventHandler? Changed;
    }

    /// <summary>
    /// Serves as the base class for all 3D scene objects: geometries, materials, lights,
    /// cameras, transforms and visuals.
    /// </summary>
    /// <remarks>
    /// A change to any property, nested object or nested collection is propagated upwards
    /// through the <see cref="Changed"/> event, which causes the owning
    /// <see cref="Controls.Viewport3D"/> to redraw.
    /// </remarks>
    public abstract class Media3DObject : StyledElement, ISceneChangeSource
    {
        private readonly EventHandler _childChanged;

        /// <summary>
        /// Initializes a new instance of the <see cref="Media3DObject"/> class.
        /// </summary>
        protected Media3DObject()
        {
            _childChanged = (_, _) => OnChanged();
        }

        /// <inheritdoc/>
        public event EventHandler? Changed;

        /// <summary>
        /// Gets the change counter of the object.
        /// </summary>
        /// <value>
        /// A number that is incremented on every change; useful for caching derived data.
        /// </value>
        public int Version { get; private set; }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.OldValue is ISceneChangeSource oldSource)
                oldSource.Changed -= _childChanged;
            if (change.NewValue is ISceneChangeSource newSource)
                newSource.Changed += _childChanged;

            OnChanged();
        }

        /// <summary>
        /// Increments <see cref="Version"/> and raises the <see cref="Changed"/> event.
        /// </summary>
        protected internal void OnChanged()
        {
            Version++;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
