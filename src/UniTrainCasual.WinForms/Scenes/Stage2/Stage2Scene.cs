using System;
using System.Drawing;
using System.Numerics;

namespace BlackThunder.UniTrainCasual
{
    // Stage 2: two trains start from the same side; the sidings let one train overtake the other.
    // The map holds the chapter, diagram and rail panels; the end menu is drawn over the window.
    public partial class Stage2Scene : SceneBase
    {
        // Internal
        private const string ResourceFolder = "Resources/Stage2/";
        private const float RunDuration = 15000;
        private const SceneId CompletedScene = SceneId.Intro;

        private readonly MainResources _resources = MainResources.Instance;
        private View _view;
        private GameMode _gameMode;
        private MenuStep _menuStep;

        private GameObject ChapterPanel => Layers[1][0][0];
        private GameObject DiagramPanel => Layers[1][0][1];
        private GameObject RailPanel => Layers[1][0][2];
        private GameObject MenuDimmer => Layers[2][0][0];
        private GameObject MenuPanel => Layers[2][1][0];
        private GameObject QuitButton => Layers[2][1][1];
        private GameObject TitleButton => Layers[2][1][2];
        private GameObject RestartButton => Layers[2][1][3];


        // Content --------------------
        // Lifecycle
        public override void Start()
        {
            _view = View.FadeIn;
            _gameMode = GameMode.Editing;
            IsFadingIn = true;
            FadeOverlay = CreateFadeOverlay(255);
            _resources.CameraOrigin = new Vector2(0, GameScreen.MapHeight / 4);
            _resources.CameraPosition = _resources.CameraOrigin;

            // Background
            Layers.Add(new Layer
            {
                new Group
                {
                    new GameObject("Resources/Common/Background.bmp",
                        new Point(GameScreen.MapWidth / 2, GameScreen.MapHeight / 2),
                        new Size(GameScreen.Width, GameScreen.MapHeight), _resources.MapSurface, Vector2.One,
                        RenderMode.Opaque),
                },
            });

            // Panels
            Layers.Add(new Layer { new Group() });
            Layers[1][0].Add(new GameObject(ResourceFolder + "ChapterPanel.bmp",
                new Point(GameScreen.Width / 2, (int)(GameScreen.MapHeight * 0.25)), new Size(762, 530),
                _resources.MapSurface));
            InitializeChapter();
            DrawChapter();
            Layers[1][0].Add(new GameObject(ResourceFolder + "DiagramPanel.bmp", new Point(GameScreen.Width / 2, 1500),
                new Size(928, 450), _resources.MapSurface));
            InitializeDiagram();
            UpdateDiagram();
            Layers[1][0].Add(new GameObject(ResourceFolder + "RailPanel.bmp", new Point(GameScreen.Width / 2, 2000),
                new Size(888, 170), _resources.MapSurface));
            InitializeRail();
            UpdateRail();

            // End menu
            Layers.Add(new Layer());
            Layers[2].Add(new Group { CreateFadeOverlay(0) });
            MenuDimmer.IsVisible = false;
            Layers[2].Add(new Group
            {
                new GameObject("Resources/Common/MenuPanel.bmp", new Point(GameScreen.Width / 2, GameScreen.Height / 2),
                    new Size(GameScreen.Width, GameScreen.Height), _resources.EngineSurface, Vector2.One,
                    RenderMode.Alpha)
                {
                    Alpha = 0,
                    IsVisible = false,
                },
            });
            AddMenuButton("Resources/Menu/QuitButton.bmp", -200);
            AddMenuButton("Resources/Menu/TitleButton.bmp", -50);
            AddMenuButton("Resources/Menu/RestartButton.bmp", 100);
        }

        public override void Update()
        {
            UpdateKeyStates();
            if (_resources.EscapeKey == KeyState.Hit)
            {
                _resources.EscapeKey = KeyState.None;
                _gameMode = GameMode.Done;
                MenuDimmer.IsVisible = true;
            }

            switch (_gameMode)
            {
                case GameMode.Editing:
                    DrawChapter();
                    UpdateDiagram();
                    break;
                case GameMode.Validating:
                    PlanRuns();
                    break;
                case GameMode.Running:
                    UpdateRail();
                    UpdateRun();
                    break;
                case GameMode.Done:
                    UpdateMenu();
                    break;
            }

            switch (_view)
            {
                case View.FadeIn:
                    UpdateFadeIn();
                    if (!IsFadingIn) _view = View.Chapter;
                    break;
                case View.Chapter:
                    UpdateChapterButton();
                    break;
                case View.ChapterToDiagram:
                    MoveToDiagram();
                    break;
                case View.DiagramToChapter:
                    MoveToChapter();
                    break;
                case View.Diagram:
                    UpdateViewButton();
                    break;
                case View.FadeOut:
                    UpdateFadeOut();
                    break;
            }
        }

        public override void Exit()
        {
            base.Exit();
            ReleaseObjects(_chapterView, _diagramView, _railView);
            ReleaseObjects(_trains, _railSegments, _railNodes, _segments[0], _segments[1], _nodes[0], _nodes[1]);
        }

        // End menu
        private void AddMenuButton(string image, int offsetY) =>
            Layers[2][1].Add(new GameObject(image, new Point(GameScreen.Width / 2, GameScreen.Height / 2 + offsetY),
                new Size(500, 200), MenuPanel.Image, new Vector2(0.5f, 0.5f)));

        private void UpdateMenu()
        {
            switch (_menuStep)
            {
                case MenuStep.FadeInDimmer:
                    FadeInDimmer();
                    break;
                case MenuStep.FadeInPanel:
                    FadeInMenuPanel();
                    UpdateMenuButtons();
                    break;
                case MenuStep.Ready:
                    UpdateMenuButtons();
                    break;
            }
        }

        private void FadeInDimmer()
        {
            var now = Platform.GetTickCount();
            if (now - MenuDimmer.AnimationStartTick <= 10) return;

            var steps = GetTickSteps(MenuDimmer.AnimationStartTick, now);
            MenuDimmer.AnimationStartTick = now;
            if (MenuDimmer.Alpha < 200)
            {
                MenuDimmer.Alpha = (byte)Math.Min(255, MenuDimmer.Alpha + 3 * steps);
                return;
            }

            MenuPanel.IsVisible = true;
            _menuStep = MenuStep.FadeInPanel;
        }

        private void FadeInMenuPanel()
        {
            var now = Platform.GetTickCount();
            if (now - MenuPanel.AnimationStartTick <= 10) return;

            var steps = GetTickSteps(MenuPanel.AnimationStartTick, now);
            MenuPanel.AnimationStartTick = now;
            if (MenuPanel.Alpha + 2 < 255)
            {
                MenuPanel.Alpha = (byte)Math.Min(255, MenuPanel.Alpha + 2 * steps);
                return;
            }

            MenuPanel.Alpha = 255;
            _menuStep = MenuStep.Ready;
        }

        private void UpdateMenuButtons()
        {
            if (UpdateButton(QuitButton)) _resources.IsQuitRequested = true;

            if (UpdateButton(TitleButton))
            {
                LeaveStage(SceneId.Intro);
                return;
            }

            if (UpdateButton(RestartButton))
            {
                _resources.RestartScene = SceneId.Stage2;
                LeaveStage(SceneId.Black);
            }
        }

        private void LeaveStage(SceneId nextScene)
        {
            FadeOverlay = CreateFadeOverlay(0);
            NextScene = nextScene;
            _gameMode = GameMode.None;
            _view = View.FadeOut;
        }

        // Types
        private enum View
        {
            FadeIn,
            Chapter,
            ChapterToDiagram,
            DiagramToChapter,
            Diagram,
            FadeOut,
        }

        private enum GameMode
        {
            None,
            Editing,
            Validating,
            Running,
            Done,
        }

        private enum MenuStep
        {
            FadeInDimmer,
            FadeInPanel,
            Ready,
        }
    }
}
