using System.Collections.Generic;
using System.Drawing;
using System.Numerics;
using BlackThunder.GeoSystem.Geometry.Planar;
using PlanarNode = BlackThunder.GeoSystem.Geometry.Planar.Node;

namespace BlackThunder.UniTrainCasual
{
    // A node or segment of a diagram line or the rail network. Rail objects are mirrored in GeoSystem.
    public class LineObject : GameObject
    {
        // Front
        public List<LineObject> Connections { get; } = new();
        public LineObject? Station { get; set; }

        // Property
        public PlanarNode? GeoNode { get; private set; }
        public LinearSegment? GeoSegment { get; private set; }


        // Content --------------------
        // Construction
        public LineObject(
            string? imagePath,
            Point position,
            Size size,
            Surface? target,
            Vector2? scale = null,
            RenderMode renderMode = RenderMode.Transparent,
            GameObject? parent = null)
            : base(imagePath, position, size, target, scale, renderMode, parent)
        {
        }

        public LineObject(
            IEnumerable<Point> points,
            Surface? target,
            int thickness,
            Color color,
            GameObject? parent = null)
            : base(points, target, thickness, color, parent)
        {
        }

        // Points
        // A segment follows its connected nodes; with one node it is a single point.
        public void UpdatePoints()
        {
            if (Connections.Count == 0) return;

            var from = Connections[0];
            var to = Connections.Count == 2 ? Connections[1] : from;
            Points = new List<Point>
            {
                new((int)from.Position.X, (int)from.Position.Y),
                new((int)to.Position.X, (int)to.Position.Y),
            };
        }

        // Rail network
        public static void BuildGeoNetwork(List<LineObject> nodes, List<LineObject> segments)
        {
            foreach (var node in nodes)
                node.GeoNode = new PlanarNode(node.Position);
            foreach (var segment in segments)
                segment.GeoSegment = new LinearSegment(segment.Connections[0].GeoNode, segment.Connections[1].GeoNode);
        }

        // Disposal
        public override void Dispose()
        {
            GeoSegment?.Dispose();
            GeoNode?.Dispose();
            GeoSegment = null;
            GeoNode = null;
            base.Dispose();
        }
    }
}
