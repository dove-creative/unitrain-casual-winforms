using System.Drawing;
using System.Numerics;

namespace BlackThunder.UniTrainCasual
{
    // Chapter view: the stage card and the button that scrolls down to the diagram and rail panels.
    public partial class Stage2Scene
    {
        // Internal
        private readonly Layer _chapterView = new();

        private GameObject ChapterStartButton => _chapterView[0][2];


        // Content
        private void InitializeChapter()
        {
            var panel = ChapterPanel;
            _chapterView.Add(new Group
            {
                new GameObject(ResourceFolder + "ChapterPanel.bmp", new Point(381, 265), new Size(762, 530),
                    panel.Image, Vector2.One, RenderMode.Opaque, panel),
                new GameObject(ResourceFolder + "ChapterInfo.bmp", new Point(381, 358 / 2), new Size(800, 358),
                    panel.Image, Vector2.One, RenderMode.Opaque, panel),
                new GameObject(ResourceFolder + "ChapterStartButton.bmp", new Point(381, 477), new Size(190, 106),
                    panel.Image, Vector2.One, RenderMode.Opaque, panel),
            });
        }

        private void DrawChapter() => DrawLayer(_chapterView);

        private void UpdateChapterButton()
        {
            if (UpdateButton(ChapterStartButton)) _view = View.ChapterToDiagram;
        }

        // The camera and the panels accelerate together; the move ends when the camera arrives.
        private void MoveToDiagram()
        {
            var camera = _resources.CameraPosition;
            if (!MoveCamera(ref camera, Vector2.Zero))
            {
                ChapterPanel.PullToward(new Vector2(GameScreen.Width / 2, GameScreen.Height / 2 - 500));
                DiagramPanel.PullToward(new Vector2(GameScreen.Width / 2, 620));
                RailPanel.PullToward(new Vector2(GameScreen.Width / 2, 960));
                _resources.CameraPosition = camera;
                return;
            }

            ChapterPanel.ResetPull();
            DiagramPanel.ResetPull();
            RailPanel.ResetPull();
            ChapterStartButton.Frame = 0;
            _view = View.Diagram;
        }

        private void MoveToChapter()
        {
            var camera = _resources.CameraPosition;
            if (!MoveCamera(ref camera, new Vector2(0, _resources.CameraOrigin.Y)))
            {
                ChapterPanel.PullToward(new Vector2(GameScreen.Width / 2, (int)(GameScreen.MapHeight * 0.25)));
                DiagramPanel.PullToward(new Vector2(GameScreen.Width / 2, 1500));
                RailPanel.PullToward(new Vector2(GameScreen.Width / 2, 2000));
                _resources.CameraPosition = camera;
                return;
            }

            ChapterPanel.ResetPull();
            DiagramPanel.ResetPull();
            RailPanel.ResetPull();
            ChapterButton.Frame = 0;
            _view = View.Chapter;
        }
    }
}
