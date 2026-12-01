using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace BlackThunder.UniTrainCasual
{
    // Pixel-exact drawing helpers on System.Drawing. Magenta (255, 0, 255) is the transparent color.
    public static class Gdi
    {
        // Internal
        private static readonly Color _transparentColor = Color.FromArgb(255, 0, 255);
        private static readonly ImageAttributes _transparentKey = CreateTransparentKey();


        // Content --------------------
        // Loading
        public static Bitmap LoadBitmap(string path)
        {
            var fullPath = Path.Combine(Platform.ResourceDirectory, path.Replace('/', Path.DirectorySeparatorChar));
            using var source = new Bitmap(fullPath);
            var bitmap = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppPArgb);
            using var graphics = Graphics.FromImage(bitmap);
            graphics.CompositingMode = CompositingMode.SourceCopy;
            graphics.DrawImage(source, new Rectangle(0, 0, source.Width, source.Height),
                0, 0, source.Width, source.Height, GraphicsUnit.Pixel);
            return bitmap;
        }

        public static Graphics CreateGraphics(Bitmap bitmap)
        {
            var graphics = Graphics.FromImage(bitmap);
            graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            graphics.PixelOffsetMode = PixelOffsetMode.Half;
            graphics.SmoothingMode = SmoothingMode.None;
            graphics.CompositingQuality = CompositingQuality.HighSpeed;
            return graphics;
        }

        // Drawing
        // Copies an unscaled area; the parts outside the source bitmap are skipped.
        public static void DrawOpaque(Graphics? target, Bitmap? source, Rectangle destination, Point sourceOrigin)
        {
            if (target == null || source == null) return;

            var x = destination.X;
            var y = destination.Y;
            var width = destination.Width;
            var height = destination.Height;
            var sourceX = sourceOrigin.X;
            var sourceY = sourceOrigin.Y;
            if (sourceX < 0)
            {
                x -= sourceX;
                width += sourceX;
                sourceX = 0;
            }

            if (sourceY < 0)
            {
                y -= sourceY;
                height += sourceY;
                sourceY = 0;
            }

            width = Math.Min(width, source.Width - sourceX);
            height = Math.Min(height, source.Height - sourceY);
            if (width <= 0 || height <= 0) return;

            target.CompositingMode = CompositingMode.SourceCopy;
            target.DrawImage(source, new Rectangle(x, y, width, height), sourceX, sourceY, width, height,
                GraphicsUnit.Pixel);
        }

        public static void DrawStretched(Graphics? target, Bitmap? source, Rectangle destination, Rectangle sourceArea)
        {
            if (target == null || source == null) return;

            target.CompositingMode = CompositingMode.SourceCopy;
            target.DrawImage(source, destination, sourceArea.X, sourceArea.Y, sourceArea.Width, sourceArea.Height,
                GraphicsUnit.Pixel);
        }

        public static void DrawTransparent(
            Graphics? target,
            Bitmap? source,
            Rectangle destination,
            Rectangle sourceArea)
        {
            if (target == null || source == null || destination.Width <= 0 || destination.Height <= 0) return;

            target.CompositingMode = CompositingMode.SourceOver;
            target.DrawImage(source, destination, sourceArea.X, sourceArea.Y, sourceArea.Width, sourceArea.Height,
                GraphicsUnit.Pixel, _transparentKey);
        }

        // Draws with a constant alpha; magenta stays transparent.
        public static void DrawBlended(Graphics? target, Bitmap? source, Rectangle destination, Rectangle sourceArea,
            byte alpha)
        {
            if (target == null || source == null || alpha == 0) return;

            if (alpha == 255)
            {
                DrawTransparent(target, source, destination, sourceArea);
                return;
            }

            using var attributes = new ImageAttributes();
            attributes.SetColorKey(_transparentColor, _transparentColor);
            attributes.SetColorMatrix(new ColorMatrix { Matrix33 = alpha / 255f });
            target.CompositingMode = CompositingMode.SourceOver;
            target.DrawImage(source, destination, sourceArea.X, sourceArea.Y, sourceArea.Width, sourceArea.Height,
                GraphicsUnit.Pixel, attributes);
        }

        public static Pen CreateRoundPen(Color color, int width) =>
            new(color, width)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round,
            };

        private static ImageAttributes CreateTransparentKey()
        {
            var attributes = new ImageAttributes();
            attributes.SetColorKey(_transparentColor, _transparentColor);
            return attributes;
        }
    }
}
