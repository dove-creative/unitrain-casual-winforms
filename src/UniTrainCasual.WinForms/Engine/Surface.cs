using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace BlackThunder.UniTrainCasual
{
    // A bitmap with its drawing context. The engine surface also keeps a GDI copy for window output.
    public class Surface : IDisposable
    {
        // Front
        public Bitmap? Bitmap { get; private set; }
        public Graphics? Graphics { get; private set; }

        // Internal
        private const int SourceCopy = 0x00CC0020;
        private const int Halftone = 4;
        private IntPtr _windowBitmap;
        private IntPtr _windowBits;
        private IntPtr _memoryContext;
        private IntPtr _previousBitmap;


        // Content --------------------
        // Construction
        public Surface() { }

        public Surface(Bitmap bitmap)
        {
            Bitmap = bitmap;
            Graphics = Gdi.CreateGraphics(bitmap);
        }

        public static Surface Load(string? path) => path == null ? new Surface() : new Surface(Gdi.LoadBitmap(path));

        // Window output
        // Creates a DIB section in a memory DC; GDI+ keeps drawing into Bitmap.
        public void EnableWindowOutput()
        {
            if (Bitmap == null || _memoryContext != IntPtr.Zero) return;

            var header = new BitmapInfoHeader
            {
                Size = Marshal.SizeOf<BitmapInfoHeader>(),
                Width = Bitmap.Width,
                Height = -Bitmap.Height,
                Planes = 1,
                BitCount = 32,
            };
            _windowBitmap = CreateDIBSection(IntPtr.Zero, ref header, 0, out _windowBits, IntPtr.Zero, 0);
            if (_windowBitmap == IntPtr.Zero) return;

            _memoryContext = CreateCompatibleDC(IntPtr.Zero);
            _previousBitmap = SelectObject(_memoryContext, _windowBitmap);
        }

        // Copies the top-left area of Bitmap to the window with BitBlt, or StretchBlt when scaled.
        public void CopyToWindow(Graphics window, Rectangle destination, Size area)
        {
            if (_memoryContext == IntPtr.Zero || Bitmap == null) return;

            var data = Bitmap.LockBits(new Rectangle(Point.Empty, area), ImageLockMode.ReadOnly,
                PixelFormat.Format32bppPArgb);
            try
            {
                var row = new byte[area.Width * 4];
                var windowStride = Bitmap.Width * 4;
                for (var y = 0; y < area.Height; y++)
                {
                    Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, row.Length);
                    Marshal.Copy(row, 0, _windowBits + y * windowStride, row.Length);
                }
            }
            finally
            {
                Bitmap.UnlockBits(data);
            }

            GdiFlush();
            var windowContext = window.GetHdc();
            try
            {
                if (destination.Size == area)
                {
                    BitBlt(windowContext, destination.X, destination.Y, area.Width, area.Height,
                        _memoryContext, 0, 0, SourceCopy);
                }
                else
                {
                    SetStretchBltMode(windowContext, Halftone);
                    SetBrushOrgEx(windowContext, 0, 0, IntPtr.Zero);
                    StretchBlt(windowContext, destination.X, destination.Y, destination.Width, destination.Height,
                        _memoryContext, 0, 0, area.Width, area.Height, SourceCopy);
                }
            }
            finally
            {
                window.ReleaseHdc(windowContext);
            }
        }

        // Disposal
        public void Dispose()
        {
            Graphics?.Dispose();
            Bitmap?.Dispose();
            Graphics = null;
            Bitmap = null;
            if (_memoryContext != IntPtr.Zero)
            {
                SelectObject(_memoryContext, _previousBitmap);
                DeleteDC(_memoryContext);
            }

            if (_windowBitmap != IntPtr.Zero) DeleteObject(_windowBitmap);
            _memoryContext = IntPtr.Zero;
            _windowBitmap = IntPtr.Zero;
            _previousBitmap = IntPtr.Zero;
            _windowBits = IntPtr.Zero;
        }

        // Native
        [StructLayout(LayoutKind.Sequential)]
        private struct BitmapInfoHeader
        {
            public int Size;
            public int Width;
            public int Height;
            public short Planes;
            public short BitCount;
            public int Compression;
            public int SizeImage;
            public int XPelsPerMeter;
            public int YPelsPerMeter;
            public int ClrUsed;
            public int ClrImportant;
        }

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateDIBSection(IntPtr context, ref BitmapInfoHeader header, uint usage,
            out IntPtr bits, IntPtr section, uint offset);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr context);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr context, IntPtr gdiObject);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr context);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr gdiObject);

        [DllImport("gdi32.dll")]
        private static extern bool BitBlt(IntPtr context, int x, int y, int width, int height,
            IntPtr source, int sourceX, int sourceY, int operation);

        [DllImport("gdi32.dll")]
        private static extern bool StretchBlt(IntPtr context, int x, int y, int width, int height,
            IntPtr source, int sourceX, int sourceY, int sourceWidth, int sourceHeight, int operation);

        [DllImport("gdi32.dll")]
        private static extern int SetStretchBltMode(IntPtr context, int mode);

        [DllImport("gdi32.dll")]
        private static extern bool SetBrushOrgEx(IntPtr context, int x, int y, IntPtr point);

        [DllImport("gdi32.dll")]
        private static extern bool GdiFlush();
    }
}
