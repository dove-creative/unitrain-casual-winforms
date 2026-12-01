using System;
using System.Collections.Generic;
using BlackThunder.UniTest;
using NUnit.Framework;

namespace BlackThunder.UniTrainCasual.Tests
{
    // UniTest/Input: the key state machine of SceneBase.UpdateKeyStates.
    // Tables and plans: UniTest/Input/docs.
    [Category("Input")]
    public class InputProjectTests
    {
        // Internal
        private static readonly string _docs = InputProject.DocsDirectory();

        // Visits every cell of the Input table; the comments name the cell of the acted key.
        private static readonly string[] _fixedPath =
        {
            "Down(Left)", // None + held, first press -> Hit
            "Frame", // Hit + held -> Press
            "Frame", // Press + held -> Press
            "Up(Left)", // Press + released -> None
            "Frame", // None + released within 200 ms -> None, second press pending
            "Down(Left)", // None + held, second press -> DoubleHit
            "Frame", // DoubleHit + held -> Press
            "Up(Left)",
            "Down(Left)", // the press after a DoubleHit is a first press again
            "Up(Left)", // Hit + released -> None
            "Down(Right)", // keys share the press order: DoubleHit
            "Up(Right)", // DoubleHit + released -> None
            "Down(Escape)",
            "Up(Escape)",
            "Pause", // None + released after 200 ms -> first press again
            "Down(Escape)", // Hit after the reset
            "Pause", // Hit + held over a long frame -> Press
            "Up(Escape)",
            "Down(Right)",
            "Down(Left)", // Left DoubleHit while Right turns into Press
            "Up(Right)",
            "Up(Left)",
        };

        private static readonly VirtualKey[] _keys =
        {
            VirtualKey.LeftButton,
            VirtualKey.RightButton,
            VirtualKey.Escape,
        };
        private static readonly string[] _keyNames = { "Left", "Right", "Escape" };


        // Content --------------------
        // Tables: Input, every cell. Plans: fixed path.
        [Test]
        public void FixedInputPath() =>
            UniTestRunner.RunPath(new InputProject(_fixedPath), _fixedPath.Length + 1, "input", _docs);

        // Plans: random continuous run over every operation.
        [Category("RandomContinuous")]
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void RandomInputPath(int seed) =>
            UniTestRunner.RunContinuous(new InputProject(null), seed, UniTestRunner.DefaultDepth, "input", _docs);

        // Model
        // Expected states follow the documented rule, independently of SceneBase.
        private class InputModel : WorldModel
        {
            public BlackScene Scene { get; set; } = null!;
            public KeyState[] States { get; } = new KeyState[3];
            public bool[] Held { get; } = new bool[3];
            public bool IsFirstClick { get; set; } = true;
            public uint ClickStartTick { get; set; }

            public override string ToString() =>
                $"Left={States[0]}, Right={States[1]}, Escape={States[2]}, IsFirstClick={IsFirstClick}";

            // One UpdateKeyStates call: the keys are read in the order Left, Right, Escape.
            public void Expect(uint now)
            {
                for (var i = 0; i < States.Length; i++)
                    States[i] = Next(States[i], Held[i], now);
            }

            private KeyState Next(KeyState state, bool isDown, uint now)
            {
                if (state == KeyState.None && !isDown)
                {
                    if (now - ClickStartTick > 200) IsFirstClick = true;
                    return KeyState.None;
                }

                if (state == KeyState.None)
                {
                    var next = IsFirstClick ? KeyState.Hit : KeyState.DoubleHit;
                    IsFirstClick = !IsFirstClick;
                    ClickStartTick = now;
                    return next;
                }

                return isDown ? KeyState.Press : KeyState.None;
            }
        }

        // Project
        private class InputProject : WorldProject<InputModel>
        {
            private readonly string[]? _path;

            public InputProject(string[]? path) => _path = path;

            protected override IEnumerable<CompactLab<InputModel>> NextLabs(InputModel model)
            {
                if (model.ExecutionCount == 0)
                {
                    yield return Lab("Create", Create);
                    yield break;
                }

                if (_path != null)
                {
                    if (model.ExecutionCount <= _path.Length) yield return Operation(_path[model.ExecutionCount - 1]);
                    yield break;
                }

                foreach (var id in Operations())
                    yield return Operation(id);
            }

            private static IEnumerable<string> Operations()
            {
                foreach (var name in _keyNames)
                {
                    yield return $"Down({name})";
                    yield return $"Up({name})";
                }

                yield return "Frame";
                yield return "Pause";
            }

            private CompactLab<InputModel> Operation(string id)
            {
                if (id == "Frame") return Lab(id, model => Update(model, GameWorld.FrameTime));
                if (id == "Pause") return Lab(id, model => Update(model, GameWorld.ClickPause));

                var isDown = id.StartsWith("Down");
                var key = Array.IndexOf(_keyNames, id.Substring(id.IndexOf('(') + 1).TrimEnd(')'));
                return Lab(id, model =>
                {
                    model.Held[key] = isDown;
                    model.World!.SetKey(_keys[key], isDown);
                    Update(model, GameWorld.FrameTime);
                });
            }

            private static void Create(InputModel model)
            {
                model.World = GameWorld.Create();
                model.Scene = new BlackScene();
            }

            // One frame of input: the clock moves, then the scene reads the keys.
            private static void Update(InputModel model, int milliseconds)
            {
                model.World!.AdvanceClock(milliseconds);
                model.Scene.UpdateKeyStates();
                model.Expect(model.World.Now);
            }

            protected override void AssertState(InputModel model)
            {
                var resources = model.World!.Resources;
                var actual = new[] { resources.LeftButton, resources.RightButton, resources.EscapeKey };
                Assert.That(actual, Is.EqualTo(model.States), model.ToString());
                Assert.That(resources.IsFirstClick, Is.EqualTo(model.IsFirstClick), "IsFirstClick");
                Assert.That(resources.ClickStartTick, Is.EqualTo(model.ClickStartTick), "ClickStartTick");
            }
        }
    }
}
