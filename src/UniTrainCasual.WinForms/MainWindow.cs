using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using BlackThunder.UniEngine.Core;

namespace BlackThunder.UniTrainCasual
{
    // The game window. While no message is waiting, it runs one frame every 1/60 s and publishes the
    // elapsed time to the UniEngine main EventStream, where the scene manager updates.
    public class MainWindow : Form
    {
        // Internal
        private const double FrameInterval = 1.0 / 60;

        private readonly MainResources _resources = MainResources.Instance;
        private readonly SceneManager _sceneManager = new();
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly IDisposable _frameSubscription;
        private double _previousTime;
        private double _nextFrameTime;
        private bool _isStarted;


        // Content --------------------
        // Construction
        public MainWindow()
        {
            Text = "UniTrain Casual";
            BackColor = Color.White;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(300, 200);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.Opaque, true);
            _sceneManager.ExitRequested += Close;

            // One frame: read the cursor, then update the scene.
            _frameSubscription = EventStream.Main.Subscribe(deltaTime =>
            {
                _resources.SetElapsedTime(deltaTime);
                _resources.MousePosition = _resources.ToEnginePoint(PointToClient(Cursor.Position));
                _sceneManager.Update();
            });

            // Input reaches the game only while this window is active.
            Platform.KeyDownSource = key => ContainsFocus && ActiveForm == this && Platform.IsPhysicalKeyDown(key);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ClientSize = FitToScreen(LogicalToDeviceUnits(new Size(GameScreen.ViewWidth, GameScreen.ViewHeight)));
            UpdateViewport();
            _sceneManager.Start();
            _isStarted = true;
        }

        // Main loop
        public void RunMainLoop(object? sender, EventArgs e)
        {
            while (_isStarted && !IsDisposed && !HasPendingMessage())
            {
                var now = _clock.Elapsed.TotalSeconds;
                if (now < _nextFrameTime)
                {
                    // Waits in 1 ms steps, so a frame may start up to about 1 ms late.
                    Thread.Sleep(1);
                    continue;
                }

                // Keeps the 60 Hz schedule; after a frame slower than one interval, restarts it from now.
                _nextFrameTime = now - _nextFrameTime > FrameInterval
                    ? now + FrameInterval
                    : _nextFrameTime + FrameInterval;
                RunFrame();
            }
        }

        private void RunFrame()
        {
            if (Program.IsFaulted) return;

            var now = _clock.Elapsed.TotalSeconds;
            var deltaTime = (float)(now - _previousTime);
            _previousTime = now;
            EventStream.Main.OnNext(deltaTime);
        }

        // Window events
        // Moving or resizing the window blocks the main loop, so these events keep the game updating.
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (!_isStarted) return;

            UpdateViewport();
            RunFrame();
        }

        protected override void OnMove(EventArgs e)
        {
            base.OnMove(e);
            if (_isStarted) RunFrame();
        }

        // The loop draws every frame, so painting only repeats the last frame.
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Color.Black);
            var windowGraphics = _resources.WindowGraphics;
            _resources.WindowGraphics = e.Graphics;
            _resources.PresentToWindow();
            _resources.WindowGraphics = windowGraphics;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _isStarted = false;
            base.OnFormClosing(e);
        }

        // Layout
        private void UpdateViewport()
        {
            _resources.WindowGraphics?.Dispose();
            _resources.WindowGraphics = null;
            if (ClientSize.Width <= 0 || ClientSize.Height <= 0) return;

            var scale = Math.Min(ClientSize.Width / (float)GameScreen.ViewWidth,
                ClientSize.Height / (float)GameScreen.ViewHeight);
            var width = (int)Math.Round(GameScreen.ViewWidth * scale);
            var height = (int)Math.Round(GameScreen.ViewHeight * scale);
            _resources.Viewport = new Rectangle((ClientSize.Width - width) / 2, (ClientSize.Height - height) / 2,
                width, height);
            _resources.WindowGraphics = CreateGraphics();
            Invalidate();
        }

        private Size FitToScreen(Size size)
        {
            var area = Screen.FromPoint(Location).WorkingArea;
            var frame = SizeFromClientSize(Size.Empty);
            var scale = Math.Min(1f, Math.Min((area.Width - frame.Width) / (float)size.Width,
                (area.Height - frame.Height) / (float)size.Height));
            return new Size((int)(size.Width * scale), (int)(size.Height * scale));
        }

        // Disposal
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _isStarted = false;
                _frameSubscription.Dispose();
                _resources.WindowGraphics?.Dispose();
                _resources.WindowGraphics = null;
                _sceneManager.Dispose();
            }

            base.Dispose(disposing);
        }

        // Native
        [StructLayout(LayoutKind.Sequential)]
        private struct NativeMessage
        {
            public IntPtr Window;
            public uint Id;
            public IntPtr WParam;
            public IntPtr LParam;
            public uint Time;
            public Point Point;
        }

        [DllImport("user32.dll")]
        private static extern bool PeekMessage(out NativeMessage message, IntPtr window, uint filterMin, uint filterMax,
            uint flags);

        private static bool HasPendingMessage() => PeekMessage(out _, IntPtr.Zero, 0, 0, 0);
    }
}
