using System;
using System.Drawing;
using System.Numerics;

namespace BlackThunder.UniTrainCasual
{
    // State shared by the window, the scene manager and the scenes: surfaces, camera, input and frames.
    public class MainResources
    {
        // Front
        // Gravity and vibration effects advance in steps of 1 / DesignedFrameRate seconds.
        public const int DesignedFrameRate = 520;

        public static MainResources Instance => _instance ??= new MainResources();

        public Surface MapSurface { get; set; } = new();
        public Surface EngineSurface { get; set; } = new();
        public Vector2 CameraPosition { get; set; }
        public Vector2 CameraOrigin { get; set; }
        public float CameraMoveTime { get; set; }
        public bool IsFirstCameraMove { get; set; } = true;

        public Point MousePosition { get; set; }
        public KeyState LeftButton { get; set; }
        public KeyState RightButton { get; set; }
        public KeyState EscapeKey { get; set; }
        public uint ClickStartTick { get; set; }
        public bool IsFirstClick { get; set; } = true;

        public SceneId CurrentScene { get; set; }
        public SceneId PreviousScene { get; set; }
        public SceneId RestartScene { get; set; }
        public bool IsQuitRequested { get; set; }
        public int FrameRate { get; set; }
        public int DesignedFrameSteps { get; private set; } = 1;

        // Property
        public Graphics? WindowGraphics { get; set; }
        public Rectangle Viewport { get; set; } = new(0, 0, GameScreen.ViewWidth, GameScreen.ViewHeight);
        public bool ShowsFrameRate { get; } = Environment.GetEnvironmentVariable("UNITRAIN_DEBUG") == "1";

        // Internal
        private static MainResources? _instance;
        private float _designedFrameCarry;


        // Content
        private MainResources() { }

        public static void Release()
        {
            if (_instance == null) return;

            _instance.MapSurface.Dispose();
            _instance.EngineSurface.Dispose();
            _instance = null;
        }

        // Converts real time into designed frames; long pauses such as a dragged window count as 0.1 s at most.
        public void SetElapsedTime(float deltaTime)
        {
            _designedFrameCarry += Math.Min(Math.Max(deltaTime, 0), 0.1f) * DesignedFrameRate;
            DesignedFrameSteps = (int)_designedFrameCarry;
            _designedFrameCarry -= DesignedFrameSteps;
        }

        public void PresentToWindow()
        {
            if (WindowGraphics == null) return;

            EngineSurface.CopyToWindow(WindowGraphics, Viewport, new Size(GameScreen.ViewWidth, GameScreen.ViewHeight));
        }

        public Point ToEnginePoint(Point client)
        {
            var scale = Viewport.Width / (float)GameScreen.ViewWidth;
            return new Point(
                (int)Math.Floor((client.X - Viewport.X) / scale),
                (int)Math.Floor((client.Y - Viewport.Y) / scale));
        }
    }
}
