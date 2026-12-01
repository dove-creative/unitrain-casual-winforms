using Route = BlackThunder.GeoSystem.RouteSystem.Planar.Route;

namespace BlackThunder.UniTrainCasual
{
    // One part of a train's diagram: leave StartNode at ArrivalTime and reach EndNode at DepartureTime.
    public class RunGuide
    {
        public float ArrivalTime { get; set; }
        public float DepartureTime { get; set; }
        public LineObject? StartNode { get; set; }
        public LineObject? EndNode { get; set; }

        // Track between the two nodes; null while the train stops at a station.
        public Route? Route { get; set; }
    }
}
