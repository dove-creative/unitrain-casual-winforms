using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using BlackThunder.UniTest;
using NUnit.Framework;

namespace BlackThunder.UniTrainCasual.Tests
{
    // Scene operations as UniTest labs. A fixed path names its operations; a continuous run offers the
    // operations of the Operations table that are stable in the expected state (see docs/02. Plans.md).
    internal sealed class SceneProject : WorldProject<SceneModel>
    {
        // Internal
        private const int SettleLimit = 5000;
        private static readonly Point _emptyIntroPoint = new(150, 150);
        private static readonly int[] _placeSteps = { 1, 2, 3 };

        private readonly string[]? _path;
        private readonly SceneId _launchScene;
        private readonly int _seed;


        // Content --------------------
        // Construction
        private SceneProject(string[]? path, SceneId launchScene, int seed)
        {
            (_path, _launchScene, _seed) = (path, launchScene, seed);
        }

        public static SceneProject Path(params string[] path) => new(path, SceneId.Intro, 0);
        public static SceneProject Continuous(SceneId launchScene, int seed) => new(null, launchScene, seed);

        // Candidates
        protected override IEnumerable<CompactLab<SceneModel>> NextLabs(SceneModel model)
        {
            if (_path != null)
            {
                if (model.ExecutionCount < _path.Length) yield return Operation(_path[model.ExecutionCount]);
                yield break;
            }

            foreach (var id in Candidates(model))
                yield return Operation(id);
        }

        private IEnumerable<string> Candidates(SceneModel model)
        {
            if (model.Scene == null)
            {
                yield return _launchScene == SceneId.Intro ? "Launch" : $"LaunchDiagram({_launchScene})";
                yield break;
            }

            if (model.IsExited) yield break;

            if (model.Scene == SceneId.Intro)
            {
                switch (model.IntroMode)
                {
                    case "FadeIn":
                        yield return "IntroFadeIn";
                        break;
                    case "FadeOut":
                        yield return "IntroFadeOut";
                        break;
                    default:
                        for (var i = 0; i < 3; i++)
                        {
                            if (model.Hovered != i) yield return $"Hover({i})";
                        }

                        if (model.Hovered >= 0) yield return "HoverEmpty";
                        for (var i = 0; i < 3; i++)
                            yield return $"ClickIntro({i})";
                        yield return "ClickEmpty";
                        break;
                }

                yield break;
            }

            switch (model.View)
            {
                case "FadeIn":
                    yield return "StageFadeIn";
                    yield break;
                case "ChapterToDiagram":
                case "DiagramToChapter":
                    yield return "MoveCamera";
                    yield break;
                case "FadeOut":
                    yield return "StageFadeOut";
                    yield break;
            }

            if (model.GameMode == "Done")
            {
                if (model.MenuStep != "Ready")
                {
                    yield return "MenuFadeIn";
                    yield break;
                }

                yield return "ClickTitle";
                yield return "ClickRestart";
                yield return "ClickQuit";
                yield return "Esc";
                yield break;
            }

            // Esc while editing, empty runs, clicks off a row, the camera round trip and a line of one node
            // are covered by the fixed paths, so the random run spends its depth on drawing, editing and running.
            if (model.View == "Chapter")
            {
                yield return "ClickChapterStart";
                yield break;
            }

            if (model.GameMode == "Running")
            {
                yield return "RunFor(5000)";
                yield return "Esc";
                yield break;
            }

            switch (model.DiagramMode)
            {
                case "Standby":
                    for (var i = 0; i < model.Layout.TrainCount; i++)
                    {
                        if (model.Lines[i].Count == 0) yield return $"SelectTrain({i})";
                    }

                    if (model.Lines.Any(line => line.Count > 0))
                    {
                        yield return "EnterEdit";
                        yield return "StartRun";
                    }

                    break;
                case "Draw":
                    var place = NextPlacement(model);
                    if (place != null) yield return place;
                    if (model.Drawing!.Count >= 2) yield return "FinishLine";
                    break;
                case "Edit":
                    var drag = NextDrag(model);
                    if (drag != null) yield return drag;
                    yield return "ExitEdit";
                    break;
            }
        }

        // The next node is later than the last one, on a station row chosen from the history and seed.
        private string? NextPlacement(SceneModel model)
        {
            var layout = model.Layout;
            var last = model.Drawing!.Count == 0 ? -1 : model.Drawing[model.Drawing.Count - 1].Time;
            if (last >= layout.Duration / 1000) return null;

            var time = Math.Min(last + _placeSteps[model.GetDeterministicRandom(_placeSteps.Length, _seed)],
                layout.Duration / 1000);
            if (last < 0) time = 0;
            var row = layout.Rows[model.GetDeterministicRandom(layout.Rows.Length, _seed + 1)];
            return FormattableString.Invariant($"PlaceNode({time},{row})");
        }

        // A finished node moves to another station row at the same time when no other node is near
        // its old or new place.
        private string? NextDrag(SceneModel model)
        {
            var nodes = Enumerable.Range(0, model.Layout.TrainCount)
                .SelectMany(train => model.Lines[train].Select((node, index) => (train, index, node)))
                .ToList();
            if (nodes.Count == 0) return null;

            var choice = nodes[model.GetDeterministicRandom(nodes.Count, _seed)];
            var rows = model.Layout.Rows.Where(row => row != choice.node.Row).ToArray();
            var row = rows[model.GetDeterministicRandom(rows.Length, _seed + 1)];
            var from = model.NodePoint(choice.node);
            var to = model.NodePoint((choice.node.Time, row));
            var isCrowded = nodes.Any(other => (other.train != choice.train || other.index != choice.index)
                && (IsNear(model.NodePoint(other.node), from) || IsNear(model.NodePoint(other.node), to)));
            return isCrowded
                ? null
                : FormattableString.Invariant($"DragNode({choice.train},{choice.index},{choice.node.Time},{row})");
        }

        private static bool IsNear(Point a, Point b) => Math.Abs(a.X - b.X) <= 12 && Math.Abs(a.Y - b.Y) <= 12;

        // Operations
        // An id may end with "#name" to save the engine frame after the operation (UNITRAIN_CAPTURE_DIRECTORY).
        private CompactLab<SceneModel> Operation(string id)
        {
            var capture = id.Contains('#') ? id.Substring(id.IndexOf('#') + 1) : null;
            var operation = capture == null ? id : id.Substring(0, id.IndexOf('#'));
            var lab = Operation(id, operation);
            if (capture == null) return lab;

            var actor = lab.Actor;
            lab.Actor = model =>
            {
                actor(model);
                model.World!.Capture(capture);
            };
            return lab;
        }

        private CompactLab<SceneModel> Operation(string id, string operation)
        {
            var name = operation.Contains('(') ? operation.Substring(0, operation.IndexOf('(')) : operation;
            var text = operation.Contains('(') ? operation.Substring(name.Length + 1).TrimEnd(')') : "";
            var parts = text.Split(',');
            float Number(int index) => float.Parse(parts[index], CultureInfo.InvariantCulture);
            int Argument(int index) => (int)Number(index);

            return name switch
            {
                "Launch" => text.Length == 0
                    ? Lab(id, Launch)
                    : Lab(id, model => LaunchStage(model, (SceneId)Enum.Parse(typeof(SceneId), text))),
                // Arranges a stage in the diagram view; the fixed paths check each of its steps.
                "LaunchDiagram" => Lab(id, model =>
                {
                    LaunchStage(model, (SceneId)Enum.Parse(typeof(SceneId), text));
                    StageFadeIn(model);
                    ClickChapterStart(model);
                    MoveCamera(model);
                }, AssertCamera),
                "IntroFadeIn" => Lab(id, IntroFadeIn, model => Assert.That(model.World!.Scene!.FadeOverlay, Is.Null)),
                "Hover" => Lab(id, model => Hover(model, IntroButton(model, Argument(0)))),
                "HoverEmpty" => Lab(id, model => Hover(model, _emptyIntroPoint)),
                "ClickIntro" => Lab(id, model => ClickIntro(model, Argument(0))),
                "ClickEmpty" => Lab(id, model => ClickIntro(model, -1)),
                "IntroFadeOut" => Lab(id, IntroFadeOut),
                "StageFadeIn" => Lab(id, StageFadeIn, model => Assert.That(model.World!.Scene!.FadeOverlay, Is.Null)),
                "ClickChapterStart" => Lab(id, ClickChapterStart),
                "MoveCamera" => Lab(id, MoveCamera, AssertCamera),
                "OpenDiagram" => Lab(id, model =>
                {
                    ClickChapterStart(model);
                    MoveCamera(model);
                }, AssertCamera),
                "ClickChapterButton" => Lab(id, ClickChapterButton),
                "SelectTrain" => Lab(id, model => SelectTrain(model, Argument(0))),
                "PlaceNode" => Lab(id, model => PlaceNode(model, Number(0), Argument(1))),
                "ClickOffRow" => Lab(id, model => PlaceNode(model, Number(0), 125)),
                "FinishLine" => Lab(id, FinishLine),
                "DrawLine" => Lab(id, model =>
                {
                    SelectTrain(model, Argument(0));
                    for (var i = 1; i + 1 < parts.Length; i += 2)
                        PlaceNode(model, Number(i), Argument(i + 1));
                    FinishLine(model);
                }),
                "EnterEdit" => Lab(id, EnterEdit),
                "DragNode" => Lab(id, model => DragNode(model, Argument(0), Argument(1), Number(2), Argument(3))),
                "ExitEdit" => Lab(id, ExitEdit),
                "StartRun" => Lab(id, StartRun, AssertGuides),
                "RunFor" => Lab(id, model => RunUntil(model, model.World!.Now - model.RunStart + Argument(0))),
                // RunUntil(time, train, x, y, ...) also checks where the trains are at that run time.
                "RunUntil" => Lab(id, model => RunUntil(model, Argument(0)), model =>
                {
                    for (var i = 1; i + 2 < parts.Length; i += 3)
                        AssertTrain(model, Argument(i), Argument(i + 1), Argument(i + 2));
                }),
                "Esc" => Lab(id, Escape),
                "MenuFadeIn" => Lab(id, MenuFadeIn, model =>
                    Assert.That(model.World!.LayerObject(2, 1, 0).Alpha, Is.EqualTo(255))),
                "ClickQuit" => Lab(id, model => ClickMenu(model, 1), toUncontinuable: true),
                "ClickTitle" => Lab(id, model => ClickMenu(model, 2)),
                "ClickRestart" => Lab(id, model => ClickMenu(model, 3)),
                "StageFadeOut" => Lab(id, StageFadeOut),
                _ => throw new ArgumentException($"Unknown scene operation '{id}'."),
            };
        }

        private static void Launch(SceneModel model)
        {
            model.World = GameWorld.StartGame();
            model.EnterIntro();
        }

        private static void LaunchStage(SceneModel model, SceneId stage)
        {
            model.World = GameWorld.StartGame(stage);
            model.EnterStage(stage);
        }

        // Intro
        private static void IntroFadeIn(SceneModel model)
        {
            var world = model.World!;
            world.WaitUntil(() => world.Field("_mode") == "Ready", SettleLimit);
            world.Frame();
            model.IntroMode = "Ready";
            model.UpdateHover(world.Resources.MousePosition);
        }

        private static Point IntroButton(SceneModel model, int button) =>
            GameWorld.Center(SceneModel.IntroButtonArea(button, 0.7f));

        private static void Hover(SceneModel model, Point point)
        {
            model.World!.MoveTo(point);
            model.UpdateHover(point);
        }

        // A click on a button in Ready starts the fade to its stage; other clicks change nothing.
        private static void ClickIntro(SceneModel model, int button)
        {
            var point = button < 0 ? _emptyIntroPoint : IntroButton(model, button);
            var world = model.World!;
            world.MoveTo(point);
            model.UpdateHover(point);
            if (model.IntroMode == "Ready" && button >= 0)
            {
                model.IntroMode = "FadeOut";
                model.Next = SceneId.Stage0 + button;
            }

            world.Press(VirtualKey.LeftButton);
            world.Release(VirtualKey.LeftButton);
            world.Pause();
        }

        private static void IntroFadeOut(SceneModel model)
        {
            WaitForScene(model, model.Next);
            model.EnterStage(model.Next);
        }

        // Stage views
        private static void StageFadeIn(SceneModel model)
        {
            var world = model.World!;
            world.WaitUntil(() => world.Field("_view") == "Chapter", SettleLimit);
            model.View = "Chapter";
            ForgetMenuStep(model);
        }

        private static void ClickChapterStart(SceneModel model)
        {
            var world = model.World!;
            var point = GameWorld.Center(world.ViewObject("_chapterView", 0, 2));
            Click(model, point, () =>
            {
                if (model.View == "Chapter") model.View = "ChapterToDiagram";
            });
            ForgetMenuStep(model);
        }

        private static void MoveCamera(SceneModel model)
        {
            var world = model.World!;
            var target = model.View == "ChapterToDiagram" ? "Diagram" : "Chapter";
            world.WaitUntil(() => world.Field("_view") == target, SettleLimit);
            model.View = target;
            ForgetMenuStep(model);
        }

        private static void AssertCamera(SceneModel model)
        {
            var resources = model.World!.Resources;
            var target = model.View == "Diagram" ? 0 : resources.CameraOrigin.Y;
            Assert.That(Math.Abs(resources.CameraPosition.Y - target), Is.LessThan(1), "Camera");
        }

        // The chapter button returns to the chapter only while the diagram is being edited.
        private static void ClickChapterButton(SceneModel model)
        {
            var world = model.World!;
            var point = GameWorld.Center(world.ViewObject("_diagramView", 0, 1));
            Click(model, point, () =>
            {
                if (model.View == "Diagram" && model.GameMode == "Editing") model.View = "DiagramToChapter";
            });
        }

        // Diagram
        private static void SelectTrain(SceneModel model, int train)
        {
            var world = model.World!;
            var point = GameWorld.Center(world.ViewObject("_diagramView", 2, train));
            Click(model, point, () =>
            {
                if (!IsEditing(model, "Standby")) return;

                model.DiagramMode = "Draw";
                model.SelectedTrain = train;
                model.Drawing = new List<(float Time, int Row)>();
            });
        }

        // A left click confirms the node that follows the cursor when it is on a station row.
        private static void PlaceNode(SceneModel model, float seconds, int row)
        {
            var world = model.World!;
            var point = world.DiagramPoint(seconds, row, model.Layout.Duration / 1000);
            Click(model, point, () =>
            {
                if (IsEditing(model, "Draw") && model.Layout.Rows.Contains(row)) model.Drawing!.Add((seconds, row));
            });
        }

        // A right click removes the node that follows the cursor; a single confirmed node is removed too.
        private static void FinishLine(SceneModel model)
        {
            Tap(model, VirtualKey.RightButton, () =>
            {
                if (!IsEditing(model, "Draw")) return;

                if (model.Drawing!.Count >= 2) model.Lines[model.SelectedTrain].AddRange(model.Drawing);
                model.Drawing = null;
                model.DiagramMode = "Standby";
            });
        }

        private static void EnterEdit(SceneModel model)
        {
            var world = model.World!;
            var point = GameWorld.Center(world.ViewObject("_diagramView", 2, model.Layout.TrainCount));
            Click(model, point, () =>
            {
                if (IsEditing(model, "Standby")) model.DiagramMode = "Edit";
            });
        }

        // Presses a node, moves it to a time and station row, and releases it there.
        private static void DragNode(SceneModel model, int train, int index, float seconds, int row)
        {
            var world = model.World!;
            world.MoveTo(GameWorld.Center(world.Nodes(train)[index]));
            world.Press(VirtualKey.LeftButton);
            world.MoveTo(world.DiagramPoint(seconds, row, model.Layout.Duration / 1000));
            world.Release(VirtualKey.LeftButton);
            model.Lines[train][index] = (seconds, row);
            world.Pause();
        }

        private static void ExitEdit(SceneModel model) => Tap(model, VirtualKey.RightButton, () =>
        {
            if (IsEditing(model, "Edit")) model.DiagramMode = "Standby";
        });

        // The diagram answers only while the game is in editing mode.
        private static bool IsEditing(SceneModel model, string diagramMode) =>
            model.GameMode == "Editing" && model.DiagramMode == diagramMode;

        // Running
        // The press validates the diagram, the next frame plans the runs and the frame after starts the clock.
        private static void StartRun(SceneModel model)
        {
            var world = model.World!;
            world.MoveTo(GameWorld.Center(world.ViewObject("_diagramView", 0, 2)));
            world.Press(VirtualKey.LeftButton);
            model.GameMode = "Validating";
            world.Release(VirtualKey.LeftButton);
            model.GameMode = "Running";
            world.Frame(GameWorld.CatchUpFrameTime);
            model.RunStart = world.Now;
            Observe(model, () => world.Advance(GameWorld.ClickPause - GameWorld.CatchUpFrameTime));
        }

        private static void RunUntil(SceneModel model, long runTime)
        {
            var world = model.World!;
            Observe(model, () =>
            {
                while (model.GameMode == "Running" && !model.HasCrashed && world.Now - model.RunStart < runTime)
                    world.Frame((int)Math.Min(GameWorld.CatchUpFrameTime, runTime - (world.Now - model.RunStart)));
            });
        }

        // Frames while the trains run: the run ends after its duration unless the trains have collided.
        // Overlapping trains make the stage show the end menu within a few frames.
        private static void Observe(SceneModel model, Action frames)
        {
            var world = model.World!;
            world.AfterFrame = () =>
            {
                if (model.GameMode != "Running" || model.HasCrashed) return;

                if (world.Now - model.RunStart > model.Layout.Duration)
                {
                    model.LeaveStage(model.Layout.Completed);
                    return;
                }

                var trains = world.Trains();
                if (trains.Count == 2 && trains[0].Collider.IntersectsWith(trains[1].Collider)) model.HasCrashed = true;
            };
            try
            {
                frames();
                if (model.HasCrashed && model.GameMode == "Running")
                {
                    world.WaitUntil(() => world.Field("_gameMode") == "Done", 1000, GameWorld.FrameTime);
                    model.GameMode = "Done";
                }
            }
            finally
            {
                world.AfterFrame = null;
            }
        }

        private static void AssertGuides(SceneModel model)
        {
            var trains = model.World!.Trains();
            for (var i = 0; i < trains.Count; i++)
            {
                var segments = model.Lines[i].Count >= 2 ? model.Lines[i].Count - 1 : 0;
                Assert.That(trains[i].Guides.Count, Is.EqualTo(segments), $"Train {i} guides");
            }

            var railBoard = model.World.ViewObject("_railView", 0, 0);
            Assert.That(railBoard.AnimationStartTick, Is.EqualTo(model.RunStart), "Run start");
        }

        // Stations are exact; a point on a track may differ by the truncation of the route position.
        private static void AssertTrain(SceneModel model, int train, int x, int y)
        {
            var position = model.World!.Trains()[train].Position;
            var message = $"Train {train} at {model.World.Now - model.RunStart} ms: {position}";
            Assert.That(Math.Abs(position.X - x), Is.LessThanOrEqualTo(1), message);
            Assert.That(Math.Abs(position.Y - y), Is.LessThanOrEqualTo(1), message);
        }

        // End menu
        private static void Escape(SceneModel model)
        {
            // Esc is read before the run updates, so the press frame neither moves the trains nor ends the run.
            var world = model.World!;
            world.Press(VirtualKey.Escape);
            model.GameMode = "Done";
            world.Release(VirtualKey.Escape);
            world.Pause();
        }

        private static void MenuFadeIn(SceneModel model)
        {
            var world = model.World!;
            world.WaitUntil(() => world.Field("_menuStep") == "Ready", SettleLimit);
            model.MenuStep = "Ready";
        }

        // Menu buttons answer once the panel fades in. Quit asks the scene manager to exit on the next frame.
        private static void ClickMenu(SceneModel model, int button)
        {
            var world = model.World!;
            var point = GameWorld.Center(world.LayerObject(2, 1, button));
            var isActive = model.MenuStep == "FadeInPanel" || model.MenuStep == "Ready";
            Click(model, point, () =>
            {
                if (!isActive) return;

                switch (button)
                {
                    case 1:
                        model.IsExited = true;
                        break;
                    case 2:
                        model.LeaveStage(SceneId.Intro);
                        break;
                    default:
                        model.LeaveStage(SceneId.Black);
                        break;
                }
            });
        }

        // Fades out, then waits for the next scene to start. A restart passes through the black scene.
        private static void StageFadeOut(SceneModel model)
        {
            var next = model.Next == SceneId.Black ? model.Scene!.Value : model.Next;
            WaitForScene(model, next);
            if (next == SceneId.Intro) model.EnterIntro();
            else model.EnterStage(next);
        }

        private static void WaitForScene(SceneModel model, SceneId scene)
        {
            var world = model.World!;
            var previous = world.Scene;
            var type = scene switch
            {
                SceneId.Intro => typeof(IntroScene),
                SceneId.Stage0 => typeof(Stage0Scene),
                SceneId.Stage1 => typeof(Stage1Scene),
                _ => typeof(Stage2Scene),
            };
            world.WaitUntil(() => world.Scene != previous && world.Scene?.GetType() == type, SettleLimit);
        }

        // Input
        // A click: the expected change applies on the press frame, then the button is released.
        private static void Click(SceneModel model, Point point, Action onPress)
        {
            var world = model.World!;
            world.MoveTo(point);
            Tap(model, VirtualKey.LeftButton, onPress);
        }

        private static void Tap(SceneModel model, VirtualKey key, Action onPress)
        {
            var world = model.World!;
            if (model.GameMode == "Running")
            {
                Observe(model, () => world.Press(key));
                if (model.GameMode == "Running") onPress();
                Observe(model, () =>
                {
                    world.Release(key);
                    world.Pause();
                });
                return;
            }

            world.Press(key);
            onPress();
            world.Release(key);
            world.Pause();
        }

        // An operation that waits for something else lets a fading menu move on.
        private static void ForgetMenuStep(SceneModel model)
        {
            if (model.GameMode == "Done" && model.MenuStep != "Ready") model.MenuStep = null;
        }

        // Shared check
        protected override void AssertState(SceneModel model)
        {
            var world = model.World!;
            if (model.IsExited)
            {
                Assert.That(world.IsExitRequested, Is.True, "Exit requested");
                Assert.That(world.Scene, Is.Null, "Scenes released");
                return;
            }

            Assert.That(world.Resources.CurrentScene, Is.EqualTo(model.Scene), model.ToString());
            if (model.Scene == SceneId.Intro)
            {
                Assert.That(world.Field("_mode"), Is.EqualTo(model.IntroMode), "Intro mode");
                for (var i = 0; i < 3; i++)
                {
                    var scale = world.LayerObject(0, 1, i).Scale.X;
                    Assert.That(scale, Is.EqualTo(model.Hovered == i ? 0.9f : 0.7f).Within(0.001f), $"Button {i}");
                }

                return;
            }

            Assert.That(world.Field("_view"), Is.EqualTo(model.View), $"View: {model}");
            Assert.That(world.Field("_gameMode"), Is.EqualTo(model.GameMode), $"Game mode: {model}");
            Assert.That(world.Field("_diagramMode"), Is.EqualTo(model.DiagramMode), $"Diagram mode: {model}");
            if (model.MenuStep != null)
                Assert.That(world.Field("_menuStep"), Is.EqualTo(model.MenuStep), $"Menu: {model}");

            for (var train = 0; train < model.Layout.TrainCount; train++)
            {
                var (nodes, segments) = model.Counts(train);
                Assert.That(world.Nodes(train).Count, Is.EqualTo(nodes), $"Train {train} nodes: {model}");
                Assert.That(world.Segments(train).Count, Is.EqualTo(segments), $"Train {train} segments: {model}");
                if (model.Lines[train].Count < 2) continue;

                for (var i = 0; i < model.Lines[train].Count; i++)
                {
                    var node = world.Nodes(train)[i];
                    var expected = model.NodePoint(model.Lines[train][i]);
                    Assert.That(node.Position, Is.EqualTo(new System.Numerics.Vector2(expected.X, expected.Y)),
                        $"Train {train} node {i}");
                    Assert.That(node.Station, Is.Not.Null, $"Train {train} node {i} station");
                    if (i == 0) continue;

                    // Each segment joins two neighbouring nodes and is drawn between their points.
                    var segment = world.Segments(train)[i - 1];
                    var previous = model.NodePoint(model.Lines[train][i - 1]);
                    Assert.That(segment.Connections, Is.EqualTo(new[] { world.Nodes(train)[i - 1], node }),
                        $"Train {train} segment {i - 1}");
                    Assert.That(segment.Points, Is.EqualTo(new[] { previous, expected }),
                        $"Train {train} segment {i - 1} points");
                }
            }
        }
    }
}
