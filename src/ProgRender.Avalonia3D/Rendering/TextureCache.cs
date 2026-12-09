using System;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Media;

namespace ProgRender.Avalonia3D.Rendering
{
    /// <summary>
    /// Кеш текстур, отриманих із пензлів. Запис автоматично скидається,
    /// коли змінюється будь-яка властивість мутабельного пензля.
    /// </summary>
    public static class TextureCache
    {
        private sealed class Entry
        {
            public Texture? Texture;
            public bool Valid;
        }

        private static readonly ConditionalWeakTable<IBrush, Entry> Cache = new ConditionalWeakTable<IBrush, Entry>();

        /// <summary>Повертає (за потреби створює) текстуру для пензля. Викликати в UI-потоці.</summary>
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
                    // Платформа без підтримки RenderTargetBitmap тощо: малюємо без текстури.
                    entry.Texture = null;
                }
                entry.Valid = true;
            }
            return entry.Texture;
        }

        /// <summary>Примусово скидає кешовану текстуру пензля (напр., після зміни пікселів WriteableBitmap).</summary>
        public static void Invalidate(IBrush brush)
        {
            if (Cache.TryGetValue(brush, out var entry)) entry.Valid = false;
        }
    }
}
