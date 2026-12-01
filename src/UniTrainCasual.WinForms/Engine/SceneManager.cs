using System;
using System.Linq;
using BlackThunder.UniEngine.StateMachines.Usm;
using BlackThunder.UniEngine.StateMachines.Usm.Core;
using UsmNode = BlackThunder.UniEngine.StateMachines.Usm.Node;

namespace BlackThunder.UniTrainCasual
{
    // Runs the current scene once per frame. Scene switching runs on a UniEngine USM node tree:
    // each SceneId is a child node whose Work starts, updates and releases the matching scene.
    public class SceneManager : IDisposable
    {
        // Front
        public SceneBase? CurrentScene => _scenes[(int)_resources.CurrentScene];

        // Control
        public event Action? ExitRequested;

        // Internal
        private readonly MainResources _resources = MainResources.Instance;
        private readonly SceneBase?[] _scenes = new SceneBase?[Enum.GetValues(typeof(SceneId)).Length];
        private readonly DirectTransitioner _sceneTransitioner = new();
        private readonly UsmNode _sceneMachine;
        private int _frameCount;
        private uint _frameCountStartTick;
        private bool _isExited;


        // Content --------------------
        // Construction
        public SceneManager()
        {
            var sceneNodes = Enum.GetValues(typeof(SceneId)).Cast<SceneId>()
                .Select(scene => new UsmNode(scene.ToString(), new Work()
                    .OnStart(() => StartScene(scene))
                    .OnUpdate(() => UpdateScene(scene))
                    .OnStopped(_ => RemoveScene(scene))))
                .ToArray();
            _sceneMachine = new UsmNode("SceneManager", new Work(), _sceneTransitioner, sceneNodes);
            _sceneMachine.Initialize(this);
        }

        public void Start()
        {
            _resources.MapSurface = Surface.Load("Resources/Common/Background.bmp");
            _resources.EngineSurface = new Surface(new System.Drawing.Bitmap(GameScreen.Width, GameScreen.Height,
                System.Drawing.Imaging.PixelFormat.Format32bppPArgb));
            _resources.EngineSurface.EnableWindowOutput();
            _resources.CurrentScene = SceneId.Intro;
            _resources.PreviousScene = SceneId.Intro;
            _sceneTransitioner.SetNext(SceneId.Intro.ToString());
        }

        // Frames
        public void Update()
        {
            if (_isExited) return;

            if (_resources.IsQuitRequested)
            {
                Exit();
                return;
            }

            CountFrame();
            if (_resources.PreviousScene != _resources.CurrentScene)
            {
                _sceneTransitioner.SetNext(_resources.CurrentScene.ToString());
                _resources.PreviousScene = _resources.CurrentScene;
            }

            // Stops the previous scene, starts a new one, then draws and updates the current scene.
            _sceneMachine.Update(new FrameContext());
        }

        private void CountFrame()
        {
            var now = Platform.GetTickCount();
            if (now - _frameCountStartTick > 1000)
            {
                _frameCountStartTick = now;
                _resources.FrameRate = _frameCount;
                _frameCount = 0;
            }

            _frameCount++;
        }

        // Scenes
        private void StartScene(SceneId scene)
        {
            SceneBase? created = scene switch
            {
                SceneId.Black => new BlackScene(),
                SceneId.Intro => new IntroScene(),
                SceneId.Stage0 => new Stage0Scene(),
                SceneId.Stage1 => new Stage1Scene(),
                SceneId.Stage2 => new Stage2Scene(),
                _ => null,
            };
            _scenes[(int)scene] = created;
            created?.Start();
        }

        private void UpdateScene(SceneId scene)
        {
            var sceneBase = _scenes[(int)scene];
            if (sceneBase == null) return;

            sceneBase.Draw();
            sceneBase.Update();
        }

        // Exit() is safe to repeat and releases what the stopped scene still holds.
        private void RemoveScene(SceneId scene)
        {
            _scenes[(int)scene]?.Exit();
            _scenes[(int)scene] = null;
        }

        // Exit
        public void Exit()
        {
            Dispose();
            ExitRequested?.Invoke();
        }

        public void Dispose()
        {
            if (_isExited) return;
            _isExited = true;

            if (_sceneMachine.IsActive) _sceneMachine.Stop(new FrameContext());
            for (var i = 0; i < _scenes.Length; i++)
            {
                _scenes[i]?.Exit();
                _scenes[i] = null;
            }

            MainResources.Release();
        }
    }
}
