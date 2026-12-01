using NUnit.Framework;

namespace BlackThunder.UniTrainCasual.Tests
{
    // UniTest/Scenes: the scene manager, the intro, the stage views, diagram editing, runs and the end menu.
    // Each test runs one fixed path of operations; tables and plans: UniTest/Scenes/docs.
    // "#name" after an operation saves the engine frame for the documents.
    [Category("Scenes")]
    public class SceneProjectTests
    {
        // Internal
        // Replays grow with the square of the depth and every scene frame draws the whole map.
        private const int ContinuousDepth = 12;

        private static readonly string _docs = WorldProject<SceneModel>.DocsDirectory();


        // Content --------------------
        // Tables: Intro. Plans: S1.
        [Test]
        public void IntroPath() => Run("intro",
            "Launch",
            "Hover(0)", // FadeIn: buttons do not answer
            "ClickIntro(1)",
            "IntroFadeIn",
            "Hover(0)#01-intro", // Ready: the hovered button grows
            "HoverEmpty",
            "ClickEmpty",
            "ClickIntro(0)", // Ready -> FadeOut toward Stage 0
            "ClickIntro(2)", // FadeOut: buttons do not answer
            "IntroFadeOut");

        // Tables: View. Plans: S2.
        [Test]
        public void ChapterPath() => Run("chapter",
            "Launch(Stage0)",
            "ClickChapterStart", // FadeIn: the chapter is not ready
            "StageFadeIn#02-chapter",
            "ClickChapterStart",
            "MoveCamera", // ChapterToDiagram -> Diagram
            "ClickChapterButton",
            "MoveCamera"); // DiagramToChapter -> Chapter

        // Tables: Diagram (Standby, Draw). Plans: S3.
        [Test]
        public void DrawPath() => Run("draw",
            "Launch(Stage1)",
            "StageFadeIn",
            "OpenDiagram",
            "SelectTrain(0)",
            "PlaceNode(0,325)",
            "ClickOffRow(2)", // off a station row: not confirmed
            "PlaceNode(5,200)",
            "FinishLine",
            "SelectTrain(1)",
            "PlaceNode(0,75)",
            "FinishLine"); // a single node makes no line

        // Tables: Diagram (Edit), View. Plans: S4.
        [Test]
        public void EditPath() => Run("edit",
            "Launch(Stage1)",
            "StageFadeIn",
            "OpenDiagram",
            "DrawLine(0,0,325,5,200,9,200,15,75)",
            "EnterEdit",
            "DragNode(0,1,5,220)", // 101 -> 101-1 at the same time
            "DragNode(0,2,10,220)", // a node may also move in time
            "ClickChapterButton", // Edit keeps its mode while the camera moves
            "MoveCamera",
            "OpenDiagram",
            "ExitEdit",
            "StartRun"); // the edited line becomes three guides

        // Use case: the tutorial run continues to Stage 1. Tables: GameMode, Scene. Plans: U1.
        [Test]
        public void TutorialPath() => Run("tutorial",
            "Launch(Stage0)",
            "StageFadeIn",
            "OpenDiagram",
            "DrawLine(0,0,325,5,75,8,325)", // 100 at 0 s, 101 at 5 s, 100 at 8 s
            "EnterEdit",
            "DragNode(0,1,6,75)", // 101 at 6 s
            "ExitEdit#03-diagram",
            "StartRun",
            "RunUntil(3000,0,444,60)#04-running", // halfway on the 0-6 s guide
            "RunUntil(9000,0,44,60)", // back at 100 after 8 s
            "RunUntil(11000)", // the run ends after 10 s
            "StageFadeOut");

        // Failure scenario: a head-on collision opens the end menu, and Restart reloads the stage.
        // Tables: GameMode, Menu, Scene. Plans: U2.
        [Test]
        public void CollisionPath() => Run("collision",
            "Launch(Stage1)",
            "StageFadeIn",
            "OpenDiagram",
            "DrawLine(0,0,325,15,75)",
            "DrawLine(1,0,75,15,325)",
            "StartRun",
            "RunUntil(15000)", // stops at the collision
            "MenuFadeIn#06-collision",
            "ClickRestart",
            "StageFadeOut"); // through the black scene to a new Stage 1

        // Use case: red waits on the 101-1 siding while green passes on the main line. Plans: U3.
        [Test]
        public void PassingPath() => Run("passing",
            "Launch(Stage1)",
            "StageFadeIn",
            "OpenDiagram",
            "DrawLine(0,0,325,6,220,10,220,15,75)",
            "DrawLine(1,0,75,7,200,14,325)",
            "StartRun",
            "RunUntil(8000,0,444,100,1,386,60)#05-stage1",
            "RunUntil(16000,0,844,60,1,44,60)", // 15 s without collision
            "StageFadeOut");

        // Use case: Stage 2 rows 305 and 325, then back to the intro. Plans: U4.
        [Test]
        public void Stage2Path() => Run("stage2",
            "Launch(Stage2)",
            "StageFadeIn",
            "OpenDiagram",
            "DrawLine(0,0,305,6,200,11,200,15,75)", // red waits at 101 on the main line
            "DrawLine(1,0,325,3,325,10,220)#07-stage2", // green enters the 101-1 siding
            "StartRun",
            "RunUntil(10500,0,444,60,1,444,100)#08-stage2-running",
            "RunUntil(16000,0,844,60)",
            "StageFadeOut");

        // Tables: Menu, View. Plans: S5.
        [Test]
        public void MenuPath() => Run("menu",
            "Launch(Stage0)",
            "StageFadeIn",
            "Esc", // Chapter + Editing -> Done
            "ClickTitle", // the dimmer is still fading: buttons do not answer
            "MenuFadeIn",
            "Esc", // Done: no change
            "ClickChapterStart", // the chapter view still answers under the menu
            "MoveCamera",
            "ClickTitle",
            "StageFadeOut");

        // Tables: Intro, Scene. Plans: S1.
        [TestCase(1)]
        [TestCase(2)]
        public void IntroStagePath(int button) => Run($"intro-stage{button}",
            "Launch",
            "IntroFadeIn",
            $"ClickIntro({button})",
            "IntroFadeOut");

        // Use case: a run without a diagram still clears the stage. Tables: GameMode. Plans: U6.
        [Test]
        public void EmptyRunPath() => Run("empty-run",
            "Launch(Stage0)",
            "StageFadeIn",
            "OpenDiagram",
            "StartRun",
            "RunUntil(11000,0,44,60)",
            "StageFadeOut");

        // Failure scenario: Esc stops a run, and Quit releases the scenes. Plans: U5.
        [Test]
        public void QuitPath() => Run("quit",
            "Launch(Stage1)",
            "StageFadeIn",
            "OpenDiagram",
            "DrawLine(1,0,75,15,325)",
            "StartRun",
            "RunUntil(4000)",
            "ClickChapterButton", // Running: no change
            "SelectTrain(0)", // Running: the diagram does not answer
            "Esc",
            "MenuFadeIn",
            "ClickQuit");

        // Tables: GameMode, Diagram (Esc while drawing), Menu. Plans: S6.
        [Test]
        public void EscapePath() => Run("escape",
            "Launch(Stage2)",
            "StageFadeIn",
            "OpenDiagram",
            "SelectTrain(0)",
            "PlaceNode(0,95)",
            "Esc", // Draw -> Done; the line stays unfinished
            "MenuFadeIn",
            "ClickRestart",
            "StageFadeOut");

        // Plans: random continuous runs from Stage 1 (depth in 02. Plans.md).
        [Category("RandomContinuous")]
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void RandomScenePath(int seed) =>
            UniTestRunner.RunContinuous(SceneProject.Continuous(SceneId.Stage1, seed), seed, ContinuousDepth, "scenes",
                _docs);

        private static void Run(string name, params string[] path) =>
            UniTestRunner.RunPath(SceneProject.Path(path), path.Length, name, _docs);
    }
}
