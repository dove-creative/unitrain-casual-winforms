using System.Drawing;
using System.Numerics;

namespace BlackThunder.UniTrainCasual
{
    // A one-frame black scene used to restart a stage.
    public class BlackScene : SceneBase
    {
        // Internal
        private readonly MainResources _resources = MainResources.Instance;


        // Content
        public override void Start()
        {
            Layers.Add(new Layer());
            Layers[0].Add(new Group());
            Layers[0][0].Add(new GameObject("Resources/Common/Fade.bmp",
                new Point(GameScreen.Width / 2, GameScreen.Height / 2), new Size(GameScreen.Width, GameScreen.Height),
                _resources.EngineSurface, Vector2.One, RenderMode.Opaque));
        }

        public override void Update() => _resources.CurrentScene = _resources.RestartScene;
    }
}
