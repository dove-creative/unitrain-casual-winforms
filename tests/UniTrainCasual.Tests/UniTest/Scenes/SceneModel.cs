using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace BlackThunder.UniTrainCasual.Tests
{
    // Stage facts the expectations use: run length, trains and the panel rows that are stations.
    internal sealed class StageLayout
    {
        // Front
        public SceneId Scene { get; }
        public float Duration { get; }
        public int TrainCount { get; }
        public int[] Rows { get; }
        public SceneId Completed { get; }

        // Internal
        private static readonly StageLayout[] _stages =
        {
            new(SceneId.Stage0, 10000, 1, new[] { 75, 325 }, SceneId.Stage1),
            new(SceneId.Stage1, 15000, 2, new[] { 75, 200, 220, 325 }, SceneId.Stage2),
            new(SceneId.Stage2, 15000, 2, new[] { 75, 95, 200, 220, 305, 325 }, SceneId.Intro),
        };


        // Content
        private StageLayout(SceneId scene, float duration, int trainCount, int[] rows, SceneId completed)
        {
            (Scene, Duration, TrainCount, Rows, Completed) = (scene, duration, trainCount, rows, completed);
        }

        public static StageLayout For(SceneId scene) => _stages.First(stage => stage.Scene == scene);

        public static bool IsStage(SceneId? scene) =>
            scene == SceneId.Stage0 || scene == SceneId.Stage1 || scene == SceneId.Stage2;

        // Diagram-box x for a time, snapped to the box edges like the cursor.
        public int BoxX(float seconds)
        {
            var x = (int)Math.Round(800 * seconds * 1000 / Duration);
            if (x < 20) return 0;
            if (800 - x < 20) return 800;
            return x;
        }
    }

    // Expected game state. Operations update it from the documented rules and the test clock;
    // the shared check compares it with the scene's private state.
    internal sealed class SceneModel : WorldModel
    {
        // Front
        public SceneId? Scene { get; set; }
        public bool IsExited { get; set; }

        // Intro
        public string IntroMode { get; set; } = "";
        public int Hovered { get; set; } = -1;

        // Stage
        public string View { get; set; } = "";
        public string GameMode { get; set; } = "";
        public string DiagramMode { get; set; } = "";
        // Null while the menu fades during an operation that waits for something else.
        public string? MenuStep { get; set; }
        public int SelectedTrain { get; set; } = -1;
        public List<(float Time, int Row)>[] Lines { get; } = { new(), new() };
        public List<(float Time, int Row)>? Drawing { get; set; }
        public SceneId Next { get; set; }
        public uint RunStart { get; set; }
        public bool HasCrashed { get; set; }

        public StageLayout Layout => StageLayout.For(Scene!.Value);
        public bool IsStage => !IsExited && StageLayout.IsStage(Scene);


        // Content --------------------
        public void EnterIntro()
        {
            Scene = SceneId.Intro;
            IntroMode = "FadeIn";
            Hovered = -1;
        }

        public void EnterStage(SceneId stage)
        {
            Scene = stage;
            View = "FadeIn";
            GameMode = "Editing";
            DiagramMode = "Standby";
            MenuStep = "FadeInDimmer";
            SelectedTrain = -1;
            Drawing = null;
            HasCrashed = false;
            foreach (var line in Lines)
                line.Clear();
        }

        public void LeaveStage(SceneId next)
        {
            GameMode = "None";
            View = "FadeOut";
            Next = next;
        }

        // Expected node counts of a train: a finished line keeps its nodes when it has a segment,
        // and the line being drawn adds a node that follows the cursor.
        public (int Nodes, int Segments) Counts(int train)
        {
            var line = Lines[train];
            var nodes = line.Count >= 2 ? line.Count : 0;
            var segments = line.Count >= 2 ? line.Count - 1 : 0;
            if (Drawing == null || SelectedTrain != train) return (nodes, segments);

            return (nodes + Drawing.Count + 1, segments + (Drawing.Count == 0 ? 1 : Drawing.Count));
        }

        // Panel point of a confirmed node.
        public Point NodePoint((float Time, int Row) node) => new(100 + Layout.BoxX(node.Time), node.Row);

        // The intro button under the cursor. A hovered button grows, so it stays hovered inside its larger area.
        public void UpdateHover(Point mouse)
        {
            if (IntroMode != "Ready") return;

            for (var i = 0; i < 3; i++)
            {
                var scale = Hovered == i ? 0.9f : 0.7f;
                if (IntroButtonArea(i, scale).Contains(mouse))
                {
                    Hovered = i;
                    return;
                }
            }

            Hovered = -1;
        }

        public static Rectangle IntroButtonArea(int button, float scale)
        {
            var center = new Point(GameScreen.Width / 2, 350 + 100 * button);
            return Rectangle.FromLTRB(
                (int)(center.X - 290 * scale / 2),
                (int)(center.Y - 94 * scale / 2),
                (int)(center.X + 290 * scale / 2),
                (int)(center.Y + 94 * scale / 2));
        }

        public override string ToString()
        {
            if (IsExited) return "Exited";
            if (Scene == SceneId.Intro) return $"Intro {IntroMode}, Hovered={Hovered}";
            if (!IsStage) return Scene?.ToString() ?? "Not started";

            var lines = string.Join(" | ",
                Lines.Select(line => string.Join(" ", line.Select(node => $"{node.Time}s@{node.Row}"))));
            return $"{Scene} View={View}, Game={GameMode}, Diagram={DiagramMode}, Menu={MenuStep ?? "?"}, "
                + $"Lines=[{lines}], Drawing={Drawing?.Count.ToString() ?? "-"}";
        }
    }
}
