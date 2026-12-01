using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;
using BlackThunder.GeoSystem.Geometry;
using BlackThunder.GeoSystem.Navigation;
using Route = BlackThunder.GeoSystem.RouteSystem.Planar.Route;

namespace BlackThunder.UniTrainCasual
{
    // A train that follows its run guides along GeoSystem routes of the rail network.
    public class Train : GameObject
    {
        // Front
        public static readonly Size TrainSize = new(50, 20);

        public List<RunGuide> PlannedGuides { get; set; } = new();
        public IReadOnlyList<RunGuide> Guides => _guides;

        // Internal
        private readonly List<RunGuide> _guides = new();
        private int _guideIndex;


        // Content --------------------
        // Construction
        public Train(string imagePath, LineObject startNode, Surface? target, GameObject? parent)
            : base(imagePath, new Point((int)startNode.Position.X, (int)startNode.Position.Y), TrainSize, target,
                Vector2.One, RenderMode.Opaque, parent)
        {
        }

        // Routes
        // Connects the stations of each moving guide through the shortest track (A*).
        public void FindRoutes()
        {
            foreach (var planned in PlannedGuides.OrderBy(guide => guide.ArrivalTime))
            {
                var guide = new RunGuide
                {
                    ArrivalTime = planned.ArrivalTime,
                    DepartureTime = planned.DepartureTime,
                    StartNode = planned.StartNode,
                    EndNode = planned.EndNode,
                };

                if (guide.StartNode != guide.EndNode)
                {
                    var route = new Route();
                    route.ConnectNode(ConnectionSide.From, guide.StartNode!.GeoNode);
                    if (!route.TryConnectNode(ConnectionSide.To, guide.EndNode!.GeoNode))
                    {
                        route.Dispose();
                        continue;
                    }

                    guide.Route = route;
                }

                _guides.Add(guide);
            }
        }

        // Operation
        // Guides are checked in time order, so the position does not depend on the frame interval.
        public void Operate(float time)
        {
            while (_guideIndex < _guides.Count)
            {
                var guide = _guides[_guideIndex];
                if (time < guide.ArrivalTime) return;

                if (time >= guide.DepartureTime)
                {
                    MoveTo(ToPoint(guide.EndNode!.Position));
                    _guideIndex++;
                    continue;
                }

                if (guide.Route == null)
                {
                    MoveTo(ToPoint(guide.StartNode!.Position));
                    return;
                }

                var rate = (time - guide.ArrivalTime) / (guide.DepartureTime - guide.ArrivalTime);
                if (guide.Route.TryGetTransform(new Location(rate, DistanceType.Rate), out var transform))
                    MoveTo(ToPoint(transform.Position));
                return;
            }
        }

        private static Point ToPoint(Vector2 position) => new((int)position.X, (int)position.Y);

        // Disposal
        public override void Dispose()
        {
            foreach (var guide in _guides)
                guide.Route?.Dispose();
            base.Dispose();
        }
    }
}
