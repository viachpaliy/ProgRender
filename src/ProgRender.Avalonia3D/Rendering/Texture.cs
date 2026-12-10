using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace ProgRender.Avalonia3D.Rendering
{
    /// <summary>
    /// Represents an in-memory texture with straight (non-premultiplied) RGBA pixels that is
    /// sampled with wrapping.
    /// </summary>
    public sealed class Texture
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Texture"/> class.
        /// </summary>
        /// <param name="width">The width, in pixels.</param>
        /// <param name="height">The height, in pixels.</param>
        /// <param name="rgba">The pixels, row by row, in the format described by <see cref="Pixels"/>.</param>
        /// <param name="hasTransparency">
        /// <see langword="true"/> if any pixel is not fully opaque; otherwise, <see langword="false"/>.
        /// </param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="width"/> or <paramref name="height"/> is not positive.</exception>
        /// <exception cref="ArgumentException"><paramref name="rgba"/> contains fewer than <paramref name="width"/> × <paramref name="height"/> pixels.</exception>
        public Texture(int width, int height, uint[] rgba, bool hasTransparency)
        {
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (rgba.Length < width * height) throw new ArgumentException("Pixel buffer is too small.", nameof(rgba));
            Width = width;
            Height = height;
            Pixels = rgba;
            HasTransparency = hasTransparency;
        }

        /// <summary>Gets the width of the texture, in pixels.</summary>
        public int Width { get; }

        /// <summary>Gets the height of the texture, in pixels.</summary>
        public int Height { get; }

        /// <summary>Gets the pixels of the texture.</summary>
        /// <value>
        /// The pixels, row by row, in the format 0xAABBGGRR (red is the least significant byte)
        /// with straight alpha.
        /// </value>
        public uint[] Pixels { get; }

        /// <summary>Gets a value indicating whether any pixel of the texture is not fully opaque.</summary>
        public bool HasTransparency { get; }

        /// <summary>Samples the texture with bilinear filtering and wrapping.</summary>
        /// <param name="u">The horizontal texture coordinate; 0 is the left edge and 1 the right edge.</param>
        /// <param name="v">The vertical texture coordinate; 0 is the top edge and 1 the bottom edge.</param>
        /// <param name="r">When this method returns, contains the red component in the range [0, 1].</param>
        /// <param name="g">When this method returns, contains the green component in the range [0, 1].</param>
        /// <param name="b">When this method returns, contains the blue component in the range [0, 1].</param>
        /// <param name="a">When this method returns, contains the alpha component in the range [0, 1].</param>
        public void Sample(double u, double v, out double r, out double g, out double b, out double a)
        {
            double x = u * Width - 0.5;
            double y = v * Height - 0.5;
            if (double.IsNaN(x) || double.IsNaN(y) || double.IsInfinity(x) || double.IsInfinity(y)) { r = g = b = a = 0; return; }
            double fx = Math.Floor(x), fy = Math.Floor(y);
            double tx = x - fx, ty = y - fy;
            int x0 = Wrap((long)fx, Width), y0 = Wrap((long)fy, Height);
            int x1 = x0 + 1 == Width ? 0 : x0 + 1;
            int y1 = y0 + 1 == Height ? 0 : y0 + 1;

            uint c00 = Pixels[y0 * Width + x0], c10 = Pixels[y0 * Width + x1];
            uint c01 = Pixels[y1 * Width + x0], c11 = Pixels[y1 * Width + x1];

            double w00 = (1 - tx) * (1 - ty), w10 = tx * (1 - ty), w01 = (1 - tx) * ty, w11 = tx * ty;
            const double k = 1.0 / 255.0;
            r = (w00 * (c00 & 0xFF) + w10 * (c10 & 0xFF) + w01 * (c01 & 0xFF) + w11 * (c11 & 0xFF)) * k;
            g = (w00 * ((c00 >> 8) & 0xFF) + w10 * ((c10 >> 8) & 0xFF) + w01 * ((c01 >> 8) & 0xFF) + w11 * ((c11 >> 8) & 0xFF)) * k;
            b = (w00 * ((c00 >> 16) & 0xFF) + w10 * ((c10 >> 16) & 0xFF) + w01 * ((c01 >> 16) & 0xFF) + w11 * ((c11 >> 16) & 0xFF)) * k;
            a = (w00 * (c00 >> 24) + w10 * (c10 >> 24) + w01 * (c01 >> 24) + w11 * (c11 >> 24)) * k;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int Wrap(long v, int size)
        {
            long m = v % size;
            return (int)(m < 0 ? m + size : m);
        }

        /// <summary>
        /// Creates a texture from any Avalonia brush by rendering the brush into a bitmap.
        /// </summary>
        /// <param name="brush">The brush to render.</param>
        /// <param name="defaultSize">The width and height, in pixels, used for brushes without a natural size.</param>
        /// <param name="maxSize">The maximum width or height, in pixels; larger images are scaled down.</param>
        /// <returns>The texture, or <see langword="null"/> if the image of the brush is empty.</returns>
        /// <remarks>
        /// For an <see cref="ImageBrush"/> with a <see cref="Bitmap"/> source, the texture has the size of
        /// the image (limited by <paramref name="maxSize"/>). Call this method on the UI thread.
        /// </remarks>
        public static Texture? FromBrush(IBrush brush, int defaultSize = 256, int maxSize = 1024)
        {
            int w = defaultSize, h = defaultSize;
            if (brush is IImageBrush ib && ib.Source is Bitmap bmp)
            {
                w = bmp.PixelSize.Width; h = bmp.PixelSize.Height;
            }
            if (w <= 0 || h <= 0) return null;
            double scale = Math.Min(1.0, (double)maxSize / Math.Max(w, h));
            w = Math.Max(1, (int)(w * scale));
            h = Math.Max(1, (int)(h * scale));

            using var rtb = new RenderTargetBitmap(new PixelSize(w, h), new Vector(96, 96));
            using (var ctx = rtb.CreateDrawingContext())
            {
                ctx.FillRectangle(brush, new Rect(0, 0, w, h));
            }
            return FromBitmap(rtb);
        }

        /// <summary>Creates a texture from an Avalonia bitmap.</summary>
        /// <param name="bitmap">The bitmap to copy; both BGRA and RGBA, premultiplied or straight, formats are supported.</param>
        /// <returns>The texture with a copy of the bitmap pixels.</returns>
        public static Texture FromBitmap(Bitmap bitmap)
        {
            int w = bitmap.PixelSize.Width, h = bitmap.PixelSize.Height;
            int stride = w * 4;
            var raw = new byte[stride * h];
            var handle = GCHandle.Alloc(raw, GCHandleType.Pinned);
            try
            {
                bitmap.CopyPixels(new PixelRect(0, 0, w, h), handle.AddrOfPinnedObject(), raw.Length, stride);
            }
            finally
            {
                handle.Free();
            }

            var format = bitmap.Format ?? PixelFormat.Bgra8888;
            bool rgbaOrder = format == PixelFormat.Rgba8888;
            bool premul = bitmap.AlphaFormat != AlphaFormat.Unpremul;

            var px = new uint[w * h];
            bool transparent = false;
            for (int i = 0, o = 0; i < px.Length; i++, o += 4)
            {
                byte c0 = raw[o], c1 = raw[o + 1], c2 = raw[o + 2], a = raw[o + 3];
                byte r = rgbaOrder ? c0 : c2, g = c1, b = rgbaOrder ? c2 : c0;
                if (a < 255)
                {
                    transparent = true;
                    if (premul && a > 0)
                    {
                        r = (byte)Math.Min(255, r * 255 / a);
                        g = (byte)Math.Min(255, g * 255 / a);
                        b = (byte)Math.Min(255, b * 255 / a);
                    }
                }
                px[i] = r | (uint)g << 8 | (uint)b << 16 | (uint)a << 24;
            }
            return new Texture(w, h, px, transparent);
        }
    }
}
