using System.Drawing;
using System.Numerics;

namespace BlackThunder.UniTrainCasual
{
    // Title image with one button per stage. A hovered button grows; a click fades into its stage.
    public class IntroScene : SceneBase
    {
        // Internal
        private static readonly Vector2 _buttonScale = new(0.7f, 0.7f);
        private static readonly Vector2 _hoveredButtonScale = new(0.9f, 0.9f);
        private static readonly (string Image, int Y, SceneId Scene)[] _stageButtons =
        {
            ("Resources/Intro/TutorialButton.bmp", 350, SceneId.Stage0),
            ("Resources/Intro/Stage1Button.bmp", 450, SceneId.Stage1),
            ("Resources/Intro/Stage2Button.bmp", 550, SceneId.Stage2),
        };

        private readonly MainResources _resources = MainResources.Instance;
        private Mode _mode;

        private Group Buttons => Layers[0][1];


        // Content
        public override void Start()
        {
            _mode = Mode.FadeIn;
            IsFadingIn = true;
            FadeOverlay = CreateFadeOverlay(255);

            Layers.Add(new Layer());
            Layers[0].Add(new Group
            {
                new GameObject("Resources/Intro/Intro.bmp", new Point(GameScreen.Width / 2, GameScreen.Height / 2),
                    new Size(GameScreen.Width, GameScreen.Height), _resources.EngineSurface, Vector2.One,
                    RenderMode.Opaque),
            });

            Layers[0].Add(new Group());
            foreach (var button in _stageButtons)
            {
                Buttons.Add(new GameObject(button.Image, new Point(GameScreen.Width / 2, button.Y), new Size(290, 94),
                    _resources.EngineSurface, _buttonScale));
            }
        }

        public override void Update()
        {
            switch (_mode)
            {
                case Mode.FadeIn:
                    UpdateFadeIn();
                    if (!IsFadingIn) _mode = Mode.Ready;
                    break;
                case Mode.Ready:
                    UpdateKeyStates();
                    UpdateButtons();
                    break;
                case Mode.FadeOut:
                    UpdateFadeOut();
                    break;
            }
        }

        private void UpdateButtons()
        {
            for (var i = 0; i < Buttons.Count; i++)
            {
                if (!Buttons[i].Collider.Contains(_resources.MousePosition))
                {
                    Buttons[i].Resize(_buttonScale);
                    continue;
                }

                Buttons[i].Resize(_hoveredButtonScale);
                if (_resources.LeftButton != KeyState.Hit) continue;

                FadeOverlay = CreateFadeOverlay(0);
                NextScene = _stageButtons[i].Scene;
                _mode = Mode.FadeOut;
                return;
            }
        }

        // Types
        private enum Mode
        {
            FadeIn,
            Ready,
            FadeOut,
        }
    }
}
