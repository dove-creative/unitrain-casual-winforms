using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;

namespace BlackThunder.UniTrainCasual.Tests
{
    // One game instance with its own clock, keys and MainResources for a UniTest model.
    // Platform and MainResources are global, so every lab callback activates its world before it touches the game.
    internal sealed class GameWorld : IDisposable
    {
        // Front
        // Input frames follow the 60 Hz loop.
        public const int FrameTime = 16;
        // Waits use the longest frame the game converts in full (SetElapsedTime caps at 100 ms).
        public const int CatchUpFrameTime = 100;
        // A pause after each click keeps the next press out of the 200 ms double-hit window.
        public const int ClickPause = 250;

        public uint Now { get; private set; } = 100000;
        public MainResources Resources { get; }
        public SceneManager? Manager { get; private set; }
        public SceneBase? Scene => Manager?.CurrentScene;
        public bool IsExitRequested { get; private set; }

        // Called after every frame, for observations that must not miss a frame.
        public Action? AfterFrame { get; set; }

        // Releases objects the model created outside the scenes.
        public event Action? Disposing;

        // Internal
        private const BindingFlags MemberFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        // Bounds memory when UniTest keeps finished models: the oldest worlds are released first.
        private const int LiveWorldLimit = 16;
        private const string CaptureVariable = "UNITRAIN_CAPTURE_DIRECTORY";

        private static readonly FieldInfo _instanceField =
            typeof(MainResources).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic)!;
        private static readonly List<GameWorld> _liveWorlds = new();

        private readonly HashSet<VirtualKey> _pressedKeys = new();
        private bool _isDisposed;


        // Content --------------------
        // Construction
        private GameWorld(MainResources resources) => Resources = resources;

        // A world without a scene manager, for objects that only need MainResources and the platform.
        public static GameWorld Create()
        {
            while (_liveWorlds.Count >= LiveWorldLimit)
                _liveWorlds[0].Dispose();

            _instanceField.SetValue(null, null);
            var world = new GameWorld(MainResources.Instance);
            _liveWorlds.Add(world);
            world.Activate();
            return world;
        }

        // Starts the game and runs its first frame. A first scene other than the intro is requested before
        // that frame, the same way a scene requests the next one.
        public static GameWorld StartGame(SceneId firstScene = SceneId.Intro)
        {
            var world = Create();
            var manager = new SceneManager();
            manager.ExitRequested += () => world.IsExitRequested = true;
            world.Manager = manager;
            manager.Start();
            world.Resources.CurrentScene = firstScene;
            world.Frame();
            return world;
        }

        public void Activate()
        {
            if (_isDisposed) throw new ObjectDisposedException(nameof(GameWorld));

            _instanceField.SetValue(null, Resources);
            Platform.TickSource = () => Now;
            Platform.KeyDownSource = key => _pressedKeys.Contains(key);
            Platform.ResourceDirectory = AppContext.BaseDirectory;
        }

        // Frames
        public void Frame(int milliseconds = FrameTime)
        {
            Now += (uint)milliseconds;
            Resources.SetElapsedTime(milliseconds / 1000f);
            Manager!.Update();
            AfterFrame?.Invoke();
        }

        public void Advance(int milliseconds, int frameTime = CatchUpFrameTime)
        {
            for (var elapsed = 0; elapsed < milliseconds; elapsed += frameTime)
                Frame(Math.Min(frameTime, milliseconds - elapsed));
        }

        // Runs frames until the condition holds and returns the elapsed time, or -1 after the limit.
        public int WaitUntil(Func<bool> condition, int limit, int frameTime = CatchUpFrameTime)
        {
            for (var elapsed = 0; elapsed <= limit; elapsed += frameTime)
            {
                if (condition()) return elapsed;

                Frame(frameTime);
            }

            return condition() ? limit : -1;
        }

        // Moves the clock without a frame, for objects driven outside the scene manager.
        public void AdvanceClock(int milliseconds) => Now += (uint)milliseconds;

        // Input
        public void MoveTo(Point point)
        {
            Resources.MousePosition = point;
            Frame();
        }

        public void Press(VirtualKey key)
        {
            _pressedKeys.Add(key);
            Frame();
        }

        public void Release(VirtualKey key)
        {
            _pressedKeys.Remove(key);
            Frame();
        }

        public void SetKey(VirtualKey key, bool isDown)
        {
            if (isDown) _pressedKeys.Add(key);
            else _pressedKeys.Remove(key);
        }

        public void Pause() => Advance(ClickPause);

        public void Click(Point point, VirtualKey key = VirtualKey.LeftButton)
        {
            MoveTo(point);
            Press(key);
            Release(key);
            Pause();
        }

        public void Tap(VirtualKey key)
        {
            Press(key);
            Release(key);
            Pause();
        }

        // Scene inspection
        public string Field(string name) => Field(Scene!, name);

        public static string Field(object owner, string name) => Member(owner, name)?.ToString() ?? "";

        public static object? Member(object owner, string name)
        {
            for (var type = owner.GetType(); type != null; type = type.BaseType)
            {
                var field = type.GetField(name, MemberFlags);
                if (field != null) return field.GetValue(owner);

                var property = type.GetProperty(name, MemberFlags);
                if (property != null) return property.GetValue(owner);
            }

            throw new MissingMemberException(owner.GetType().Name, name);
        }

        public GameObject ViewObject(string view, int group, int index) =>
            (GameObject)((IList)((IList)Member(Scene!, view)!)[group]!)[index]!;

        public GameObject LayerObject(int layer, int group, int index) =>
            (GameObject)((IList)((IList)((IList)Member(Scene!, "Layers")!)[layer]!)[group]!)[index]!;

        public List<LineObject> Segments(int train) => ((List<LineObject>[])Member(Scene!, "_segments")!)[train];
        public List<LineObject> Nodes(int train) => ((List<LineObject>[])Member(Scene!, "_nodes")!)[train];
        public List<Train> Trains() => (List<Train>)Member(Scene!, "_trains")!;

        public static Point Center(GameObject gameObject) => Center(gameObject.Collider);
        public static Point Center(Rectangle rectangle) =>
            new((rectangle.Left + rectangle.Right) / 2, (rectangle.Top + rectangle.Bottom) / 2);

        // Window point for a diagram time and a panel row, through the diagram box collider.
        public Point DiagramPoint(float seconds, int row, float duration)
        {
            var box = ViewObject("_diagramView", 3, 0).Collider;
            return new Point(box.Left + (int)Math.Round(800 * seconds / duration), box.Top + row - 25);
        }

        // Saves the visible engine area when UNITRAIN_CAPTURE_DIRECTORY is set.
        public void Capture(string name)
        {
            var directory = Environment.GetEnvironmentVariable(CaptureVariable);
            var bitmap = Resources.EngineSurface.Bitmap;
            if (string.IsNullOrEmpty(directory) || bitmap == null) return;

            Directory.CreateDirectory(directory);
            using var frame = bitmap.Clone(new Rectangle(0, 0, GameScreen.ViewWidth, GameScreen.ViewHeight),
                PixelFormat.Format24bppRgb);
            frame.Save(Path.Combine(directory, name + ".png"), ImageFormat.Png);
        }

        // Disposal
        // Releases the scenes and surfaces of this world. Release() acts on the active instance,
        // so the world is activated first.
        public void Dispose()
        {
            if (_isDisposed) return;

            Activate();
            Disposing?.Invoke();
            if (Manager != null) Manager.Dispose();
            else MainResources.Release();
            _instanceField.SetValue(null, null);
            _isDisposed = true;
            _liveWorlds.Remove(this);
        }

        public static void DisposeAll()
        {
            while (_liveWorlds.Count > 0)
                _liveWorlds[_liveWorlds.Count - 1].Dispose();
        }
    }
}
