using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;
using BlackThunder.UniTest;
using NUnit.Framework;

namespace BlackThunder.UniTrainCasual.Tests
{
    // UniTest/Train: run guides on the Stage 1 rail network and GeoSystem routes between their stations.
    // Tables and plans: UniTest/Train/docs.
    [Category("Train")]
    public class TrainProjectTests
    {
        // Internal
        private static readonly string _docs = TrainProject.DocsDirectory();

        // Stage 1 rail nodes, plus node 8 that no track reaches.
        private static readonly Point[] _positions =
        {
            new(44, 60),
            new(362, 60),
            new(444, 60),
            new(536, 60),
            new(844, 60),
            new(402, 100),
            new(444, 100),
            new(490, 100),
            new(600, 140),
        };
        private static readonly (int From, int To)[] _tracks =
        {
            (0, 1),
            (1, 2),
            (2, 3),
            (3, 4),
            (1, 5),
            (5, 6),
            (6, 7),
            (7, 3),
        };

        // Planned out of time order. The unreachable guide is left out by FindRoutes.
        private static readonly (float Arrival, float Departure, int Start, int End)[] _plan =
        {
            (11000, 15000, 2, 4),
            (1000, 6000, 0, 6),
            (15000, 16000, 4, 8),
            (6000, 9000, 6, 6),
            (9500, 11000, 6, 2),
        };

        // Expected guides in time order and the shortest track of each moving guide.
        private static readonly ExpectedGuide[] _guides =
        {
            new(1000, 6000, 0, 6, new[] { 0, 1, 5, 6 }),
            new(6000, 9000, 6, 6, null),
            new(9500, 11000, 6, 2, new[] { 6, 5, 1, 2 }),
            new(11000, 15000, 2, 4, new[] { 2, 3, 4 }),
        };

        private static readonly string[] _fixedPath =
        {
            "Operate(500)", // Planned: no guide yet
            "FindRoutes", // Planned -> Waiting
            "Operate(800)", // Waiting, before the arrival
            "Operate(3500)", // Waiting -> Moving
            "Operate(3500)", // Moving, the same time again
            "Operate(6000)", // the departure finishes the guide and the stop guide starts
            "Operate(7000)", // Stopped
            "Operate(9200)", // Stopped -> Between
            "Operate(9300)", // Between, before the next arrival
            "Operate(10250)", // Between -> Moving on the shorter track through node 5
            "Operate(20000)", // a late frame passes every remaining guide
            "Operate(25000)", // Finished
            "Reset", // Finished -> Planned
            "Reset", // Planned -> Planned
            "FindRoutes",
            "Operate(3500)",
            "Reset", // Moving -> Planned
            "FindRoutes",
            "Operate(16000)", // Waiting -> Finished in one frame
        };


        // Content --------------------
        // Tables: Train, every cell. Plans: fixed path.
        [Test]
        public void FixedTrainPath() =>
            UniTestRunner.RunPath(new TrainProject(_fixedPath), _fixedPath.Length + 1, "train", _docs);

        // Plans: random continuous run.
        [Category("RandomContinuous")]
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void RandomTrainPath(int seed) =>
            UniTestRunner.RunContinuous(new TrainProject(null), seed, UniTestRunner.DefaultDepth, "train", _docs);

        // Expectations
        private sealed class ExpectedGuide
        {
            public ExpectedGuide(float arrival, float departure, int start, int end, int[]? track)
            {
                (Arrival, Departure, Start, End) = (arrival, departure, start, end);
                Track = track?.Select(node => new Vector2(_positions[node].X, _positions[node].Y)).ToArray();
                Length = Track == null ? 0 : Track.Zip(Track.Skip(1), Vector2.Distance).Sum();
            }

            public float Arrival { get; }
            public float Departure { get; }
            public int Start { get; }
            public int End { get; }
            public Vector2[]? Track { get; }
            public float Length { get; }

            // The point at a rate of the track length, walked segment by segment.
            public Vector2 PointAt(float rate)
            {
                var remaining = rate * Length;
                for (var i = 0; i + 1 < Track!.Length; i++)
                {
                    var length = Vector2.Distance(Track[i], Track[i + 1]);
                    if (remaining <= length) return Vector2.Lerp(Track[i], Track[i + 1], remaining / length);

                    remaining -= length;
                }

                return Track[Track.Length - 1];
            }
        }

        // Model
        private class TrainModel : WorldModel
        {
            public List<LineObject> Nodes { get; } = new();
            public List<LineObject> Segments { get; } = new();
            public Train Train { get; set; } = null!;
            public bool IsRouted { get; set; }
            public float Time { get; set; }
            public int GuideIndex { get; set; }
            public Vector2 Position { get; set; }

            public override string ToString() =>
                $"Routed={IsRouted}, Time={Time}, Guide={GuideIndex}, Position={Position}";

            // The documented rule: guides are checked in time order from the current one.
            public void Expect(float time)
            {
                Time = time;
                if (!IsRouted) return;

                while (GuideIndex < _guides.Length)
                {
                    var guide = _guides[GuideIndex];
                    if (time < guide.Arrival) return;

                    if (time >= guide.Departure)
                    {
                        Position = Truncate(_positions[guide.End]);
                        GuideIndex++;
                        continue;
                    }

                    var rate = (time - guide.Arrival) / (guide.Departure - guide.Arrival);
                    Position = guide.Track == null ? Truncate(_positions[guide.Start]) : Truncate(guide.PointAt(rate));
                    return;
                }
            }

            private static Vector2 Truncate(Point point) => new(point.X, point.Y);
            private static Vector2 Truncate(Vector2 point) => new((int)point.X, (int)point.Y);
        }

        // Project
        private class TrainProject : WorldProject<TrainModel>
        {
            private readonly string[]? _path;

            public TrainProject(string[]? path) => _path = path;

            protected override IEnumerable<CompactLab<TrainModel>> NextLabs(TrainModel model)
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

                if (!model.IsRouted) yield return Operation("FindRoutes");
                foreach (var step in new[] { 0, 250, 1000, 3000 })
                    yield return Operation(FormattableString.Invariant($"Operate({model.Time + step})"));
                yield return Operation("Reset");
            }

            private CompactLab<TrainModel> Operation(string id)
            {
                if (id == "FindRoutes") return Lab(id, FindRoutes, AssertRoutes);
                if (id == "Reset") return Lab(id, Reset);

                var time = float.Parse(id.Substring(8).TrimEnd(')'), System.Globalization.CultureInfo.InvariantCulture);
                return Lab(id, model =>
                {
                    model.Train.Operate(time);
                    model.Expect(time);
                });
            }

            private static void Create(TrainModel model)
            {
                model.World = GameWorld.Create();
                foreach (var position in _positions)
                    model.Nodes.Add(new LineObject(null, position, new Size(10, 10), null));
                foreach (var (from, to) in _tracks)
                {
                    var segment = new LineObject(Array.Empty<Point>(), null, 1, Color.Black);
                    segment.Connections.Add(model.Nodes[from]);
                    segment.Connections.Add(model.Nodes[to]);
                    model.Segments.Add(segment);
                }

                LineObject.BuildGeoNetwork(model.Nodes, model.Segments);
                Reset(model);
                model.World.Disposing += () =>
                {
                    model.Train.Dispose();
                    foreach (var segment in model.Segments)
                        segment.Dispose();
                    foreach (var node in model.Nodes)
                        node.Dispose();
                };
            }

            // A new train at node 0 with the plan, as a restarted stage creates its trains.
            private static void Reset(TrainModel model)
            {
                model.Train?.Dispose();
                model.Train = new Train("Resources/Stage1/Train0.bmp", model.Nodes[0], null, null)
                {
                    PlannedGuides = _plan.Select(plan => new RunGuide
                    {
                        ArrivalTime = plan.Arrival,
                        DepartureTime = plan.Departure,
                        StartNode = model.Nodes[plan.Start],
                        EndNode = model.Nodes[plan.End],
                    }).ToList(),
                };
                model.IsRouted = false;
                model.Time = 0;
                model.GuideIndex = 0;
                model.Position = new Vector2(_positions[0].X, _positions[0].Y);
            }

            private static void FindRoutes(TrainModel model)
            {
                model.Train.FindRoutes();
                model.IsRouted = true;
            }

            protected override void AssertState(TrainModel model)
            {
                var position = model.Train.Position;
                Assert.That(Math.Abs(position.X - model.Position.X), Is.LessThanOrEqualTo(1), model.ToString());
                Assert.That(Math.Abs(position.Y - model.Position.Y), Is.LessThanOrEqualTo(1), model.ToString());
                Assert.That(model.Train.Guides.Count, Is.EqualTo(model.IsRouted ? _guides.Length : 0), "Guides");
            }

            // Guides are sorted by arrival, keep their stations, and moving guides take the shortest track.
            private static void AssertRoutes(TrainModel model)
            {
                for (var i = 0; i < _guides.Length; i++)
                {
                    var guide = model.Train.Guides[i];
                    var expected = _guides[i];
                    Assert.That(guide.ArrivalTime, Is.EqualTo(expected.Arrival), $"Guide {i} arrival");
                    Assert.That(guide.DepartureTime, Is.EqualTo(expected.Departure), $"Guide {i} departure");
                    Assert.That(guide.StartNode, Is.SameAs(model.Nodes[expected.Start]), $"Guide {i} start");
                    Assert.That(guide.EndNode, Is.SameAs(model.Nodes[expected.End]), $"Guide {i} end");
                    if (expected.Track == null) Assert.That(guide.Route, Is.Null, $"Guide {i} stops");
                    else
                        Assert.That(guide.Route!.Length, Is.EqualTo(expected.Length).Within(0.01f), $"Guide {i} track");
                }
            }
        }
    }
}
