using System.Collections.Generic;
using System.Drawing;
using System.Numerics;

namespace BlackThunder.UniTrainCasual
{
    // Rail view: the rail network and the trains that run the diagram for RunDuration milliseconds.
    public partial class Stage2Scene
    {
        // Internal
        private static readonly Point[] _railNodePositions =
        {
            new(44, 60),
            new(44, 100),
            new(84, 100),
            new(124, 60),
            new(362, 60),
            new(402, 100),
            new(444, 100),
            new(490, 100),
            new(444, 60),
            new(531, 60),
            new(760, 60),
            new(844, 60),
            new(800, 100),
            new(844, 100),
        };
        private static readonly (int From, int To)[] _railSegmentNodes =
        {
            (0, 3),
            (1, 2),
            (2, 3),
            (3, 4),
            (4, 5),
            (5, 6),
            (6, 7),
            (7, 9),
            (4, 8),
            (8, 9),
            (9, 10),
            (10, 11),
            (10, 12),
            (12, 13),
        };
        private static readonly (string Image, int StartNode)[] _trainStarts = { ("Train0.bmp", 0), ("Train1.bmp", 1) };

        private readonly Layer _railView = new();
        private readonly List<LineObject> _railNodes = new();
        private readonly List<LineObject> _railSegments = new();
        private readonly List<Train> _trains = new();
        private bool _isRunStarting;
        private bool _canShake = true;
        private bool _hasCrashed;

        private GameObject RailBoard => _railView[0][0];


        // Content --------------------
        // Construction
        private void InitializeRail()
        {
            var panel = RailPanel;
            _railView.Add(new Group
            {
                new GameObject(ResourceFolder + "RailBoard.bmp", new Point(444, 85), new Size(888, 170), panel.Image,
                    Vector2.One, RenderMode.Opaque, panel),
            });

            foreach (var position in _railNodePositions)
            {
                _railNodes.Add(new LineObject(null, position, new Size(10, 10), panel.Image, new Vector2(2, 2),
                    RenderMode.Transparent, panel));
            }

            foreach (var (from, to) in _railSegmentNodes)
            {
                var points = new[] { _railNodePositions[from], _railNodePositions[to] };
                var segment = new LineObject(points, panel.Image, 5, Color.Black, panel);
                segment.Connections.Add(_railNodes[from]);
                segment.Connections.Add(_railNodes[to]);
                _railNodes[from].Connections.Add(segment);
                _railNodes[to].Connections.Add(segment);
                _railSegments.Add(segment);
            }

            LineObject.BuildGeoNetwork(_railNodes, _railSegments);
            foreach (var (image, startNode) in _trainStarts)
                _trains.Add(new Train(ResourceFolder + image, _railNodes[startNode], panel.Image, panel));
        }

        // Frames
        private void UpdateRail()
        {
            UpdateRun();
            CheckCollision();
            DrawLayer(_railView);
            foreach (var segment in _railSegments)
                segment.Draw();
            foreach (var train in _trains)
                train.Draw();
        }

        // Turns each train's diagram segments into run guides with routes.
        private void PlanRuns()
        {
            for (var i = 0; i < _trains.Count; i++)
            {
                var guides = new List<RunGuide>();
                foreach (var segment in _segments[i])
                {
                    // A line still being drawn has an end node without a station.
                    if (segment.Connections.Count < 2
                        || segment.Connections[0].Station == null
                        || segment.Connections[1].Station == null)
                    {
                        continue;
                    }

                    guides.Add(new RunGuide
                    {
                        ArrivalTime = ToRunTime(segment.Connections[0]),
                        DepartureTime = ToRunTime(segment.Connections[1]),
                        StartNode = segment.Connections[0].Station,
                        EndNode = segment.Connections[1].Station,
                    });
                }

                _trains[i].PlannedGuides = guides;
                _trains[i].FindRoutes();
            }

            _gameMode = GameMode.Running;
        }

        private static float ToRunTime(LineObject node) => (node.Position.X - 100) / 800 * RunDuration;

        private void UpdateRun()
        {
            if (_gameMode != GameMode.Running) return;

            if (_isRunStarting)
            {
                RailBoard.AnimationStartTick = Platform.GetTickCount();
                _isRunStarting = false;
            }

            RailBoard.AnimationEndTick = Platform.GetTickCount();
            float runTime = RailBoard.AnimationEndTick - RailBoard.AnimationStartTick;
            if (runTime > RunDuration && !_hasCrashed)
            {
                LeaveStage(CompletedScene);
                return;
            }

            foreach (var train in _trains)
                train.Operate(runTime);
            var x = 100 + (int)(800 * (runTime / RunDuration));
            TimeCursor.IsVisible = true;
            TimeCursor.Points = new List<Point> { new(x, 25), new(x, 375) };
            DrawLayer(_diagramView);
            DrawLines();
        }

        // When the trains overlap, the camera shakes once and then the end menu opens.
        private void CheckCollision()
        {
            if (_trains[0].Collider.IntersectsWith(_trains[1].Collider) && _canShake)
            {
                _canShake = !ShakeCamera();
                _hasCrashed = true;
                return;
            }

            if (!_hasCrashed) return;

            _gameMode = GameMode.Done;
            _hasCrashed = false;
            MenuDimmer.IsVisible = true;
        }
    }
}
