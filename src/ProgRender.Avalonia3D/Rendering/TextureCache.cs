using System;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Media;

namespace ProgRender.Avalonia3D.Rendering
{
    /// <summary>
    /// Provides a cache of textures created from brushes.
    /// </summary>
    /// <remarks>
    /// Entries are held weakly by brush. An entry is invalidated automatically when any property
    /// of a mutable brush changes. Changes that the brush does not report, such as new pixels in a
    /// <see cref="Avalonia.Media.Imaging.WriteableBitmap"/>, require a call to <see cref="Invalidate"/>.
    /// </remarks>
    public static class TextureCache
    {
        private sealed class Entry
        {
            public Texture? Texture;
            public bool Valid;
        }

        private static readonly ConditionalWeakTable<IBrush, Entry> Cache = new ConditionalWeakTable<IBrush, Entry>();

        /// <summary>
        /// Returns the texture for the specified brush, creating it if needed.
        /// </summary>
        /// <param name="brush">The brush to convert to a texture.</param>
        /// <returns>
        /// The texture, or <see langword="null"/> if the brush cannot be rendered on the current platform.
        /// </returns>
        /// <remarks>Call this method on the UI thread.</remarks>
        public static Texture? Get(IBrush brush)
        {
            if (!Cache.TryGetValue(brush, out var entry))
            {
                entry = new Entry();
                Cache.Add(brush, entry);
                if (brush is AvaloniaObject ao)
                {
                    var weak = new WeakReference<Entry>(entry);
                    ao.PropertyChanged += (_, _) =>
                    {
                        if (weak.TryGetTarget(out var e)) e.Valid = false;
                    };
                }
            }

            if (!entry.Valid)
            {
                try
                {
                    entry.Texture = Texture.FromBrush(brush);
                }
                catch (Exception)
                {
                    // The platform does not support RenderTargetBitmap etc.: render without a texture.
                    entry.Texture = null;
                }
                entry.Valid = true;
            }
            return entry.Texture;
        }

        /// <summary>
        /// Invalidates the cached texture of the specified brush so that it is recreated on next use.
        /// </summary>
        /// <param name="brush">The brush whose texture is outdated, for example, after the pixels of its
        /// <see cref="Avalonia.Media.Imaging.WriteableBitmap"/> have changed.</param>
        public static void Invalidate(IBrush brush)
        {
            if (Cache.TryGetValue(brush, out var entry)) entry.Valid = false;
        }
    }
}
