using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;

namespace BlackThunder.UniTrainCasual
{
    // An image or a polyline drawn into a target surface. Children of a panel are positioned in the panel.
    public class GameObject : IDisposable
    {
        // Front
        public Vector2 Position { get; set; }
        public Size Size { get; }
        public Vector2 Scale { get; private set; } = Vector2.One;
        public Rectangle Collider { get; private set; }
        public bool IsVisible { get; set; } = true;
        public int Frame { get; set; }
        public byte Alpha { get; set; } = 255;
        public List<Point> Points { get; set; } = new();

        // Property
        public Surface Image { get; }
        public Surface? Target { get; }
        public GameObject? Parent { get; }
        public RenderMode RenderMode { get; }
        public int Thickness { get; }
        public Color LineColor { get; }
        public uint AnimationStartTick { get; set; }
        public uint AnimationEndTick { get; set; }

        // Internal
        private readonly MainResources _resources = MainResources.Instance;
        private int _pullStep;
        private bool _isFirstPull = true;


        // Content --------------------
        // Construction
        public GameObject(
            string? imagePath,
            Point position,
            Size size,
            Surface? target,
            Vector2? scale = null,
            RenderMode renderMode = RenderMode.Transparent,
            GameObject? parent = null)
        {
            Size = size;
            Target = target;
            Scale = scale ?? Vector2.One;
            RenderMode = renderMode;
            Parent = parent;
            MoveTo(position);
            Image = Surface.Load(imagePath);
        }

        public GameObject(
            IEnumerable<Point> points,
            Surface? target,
            int thickness,
            Color color,
            GameObject? parent = null)
        {
            Image = new Surface();
            Target = target;
            RenderMode = RenderMode.Line;
            Points = points.ToList();
            Thickness = thickness;
            LineColor = color;
            Parent = parent;
        }

        // Placement
        public void MoveTo(Point position)
        {
            Position = new Vector2(position.X, position.Y);
            UpdateCollider();
        }

        public void Resize(Vector2 scale)
        {
            Scale = scale;
            UpdateCollider();
        }

        // Accelerates toward the target in designed frames. Returns true when the object had already
        // arrived at the start of the call.
        public bool PullToward(Vector2 target)
        {
            for (var step = 0; step < _resources.DesignedFrameSteps; step++)
            {
                if (Math.Abs(Position.X - target.X) < 1 && Math.Abs(Position.Y - target.Y) < 1)
                {
                    if (step > 0) break;

                    ResetPull();
                    return true;
                }

                if (_isFirstPull)
                {
                    _pullStep = 0;
                    _isFirstPull = false;
                }

                var pull = (float)Math.Pow(_pullStep * 0.0008, 2);
                var x = Position.X;
                var y = Position.Y;
                if (x != target.X) x += (x - target.X) * pull;
                if (y != target.Y) y -= (y - target.Y) * pull;
                Position = new Vector2(x, y);
                _pullStep++;
            }

            return false;
        }

        public void ResetPull()
        {
            _pullStep = 0;
            _isFirstPull = true;
        }

        // The collider is in window coordinates: a child adds its parent's top-left corner,
        // and a panel on the map also follows the camera.
        public void UpdateCollider()
        {
            var left = (int)(Position.X - Size.Width * Scale.X / 2);
            var top = (int)(Position.Y - Size.Height * Scale.Y / 2);
            var right = (int)(Position.X + Size.Width * Scale.X / 2);
            var bottom = (int)(Position.Y + Size.Height * Scale.Y / 2);
            if (Parent != null)
            {
                var parentLeft = Parent.Position.X - Parent.Size.Width * Parent.Scale.X / 2;
                var parentTop = Parent.Position.Y - Parent.Size.Height * Parent.Scale.Y / 2 - GameScreen.MapOffsetY;
                left = (int)(left + parentLeft);
                top = (int)(top + parentTop);
                right = (int)(right + parentLeft);
                bottom = (int)(bottom + parentTop);
                if (Parent.Target == _resources.MapSurface)
                {
                    var cameraOffset = _resources.CameraOrigin - _resources.CameraPosition;
                    left = (int)(left - cameraOffset.X);
                    top = (int)(top - cameraOffset.Y);
                    right = (int)(right - cameraOffset.X);
                    bottom = (int)(bottom - cameraOffset.Y);
                }
            }

            Collider = Rectangle.FromLTRB(left, top, right, bottom);
        }

        // Drawing
        public void Draw()
        {
            if (!IsVisible || Target == null) return;

            var left = (int)Position.X - (int)(Size.Width * Scale.X / 2);
            var top = (int)Position.Y - (int)(Size.Height * Scale.Y / 2);
            var scaled = new Rectangle(left, top, (int)(Size.Width * Scale.X), (int)(Size.Height * Scale.Y));
            var frameArea = new Rectangle(Frame * Size.Width, 0, Size.Width, Size.Height);
            switch (RenderMode)
            {
                case RenderMode.Transparent:
                    Gdi.DrawTransparent(Target.Graphics, Image.Bitmap, scaled, frameArea);
                    break;
                case RenderMode.Alpha:
                    Gdi.DrawBlended(Target.Graphics, Image.Bitmap, scaled, frameArea, Alpha);
                    break;
                case RenderMode.Line:
                    DrawLine();
                    break;
                default:
                    Gdi.DrawOpaque(Target.Graphics, Image.Bitmap, new Rectangle(left, top, Size.Width, Size.Height),
                        frameArea.Location);
                    break;
            }
        }

        private void DrawLine()
        {
            if (Target?.Graphics == null || Points.Count < 2) return;

            using var pen = Gdi.CreateRoundPen(LineColor, Thickness);
            Target.Graphics.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceOver;
            Target.Graphics.DrawLines(pen, Points.ToArray());
        }

        // Disposal
        public virtual void Dispose() => Image.Dispose();
    }
}
