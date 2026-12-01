using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Numerics;

namespace BlackThunder.UniTrainCasual
{
    // A scene draws its layers every frame. Groups whose first object targets the map are drawn into the
    // map surface, which is copied to the engine surface at the camera position before the other groups.
    public abstract class SceneBase
    {
        // Front
        public GameObject? FadeOverlay { get; protected set; }

        // Property
        protected class Group : List<GameObject> { }
        protected class Layer : List<Group> { }

        protected List<Layer> Layers { get; } = new();
        protected SceneId NextScene { get; set; }
        protected bool IsFadingIn { get; set; }

        // Internal
        private readonly MainResources _resources = MainResources.Instance;
        private Vector2 _shakeSpeed;
        private Vector2 _shakeDirection;
        private Vector2 _shakeOrigin;


        // Content --------------------
        // Lifecycle
        public abstract void Start();
        public abstract void Update();

        public virtual void Exit()
        {
            FadeOverlay?.Dispose();
            FadeOverlay = null;
            foreach (var layer in Layers)
                foreach (var group in layer)
                    foreach (var gameObject in group)
                        gameObject.Dispose();
        }

        // Drawing
        public void Draw()
        {
            DrawGroups(_resources.MapSurface);
            Gdi.DrawStretched(
                _resources.EngineSurface.Graphics,
                _resources.MapSurface.Bitmap,
                new Rectangle(
                    (int)(GameScreen.Width / 2 - GameScreen.MapWidth / 2 + _resources.CameraPosition.X),
                    (int)(GameScreen.Height / 2 - GameScreen.MapHeight / 2 + _resources.CameraPosition.Y
                        - GameScreen.MapOffsetY),
                    GameScreen.MapWidth,
                    GameScreen.MapHeight),
                new Rectangle(0, 0, GameScreen.MapWidth, GameScreen.MapHeight));
            DrawGroups(_resources.EngineSurface);
            FadeOverlay?.Draw();
            if (_resources.ShowsFrameRate) DrawFrameRate();
            _resources.PresentToWindow();
        }

        protected void DrawLayer(Layer layer)
        {
            foreach (var group in layer)
            {
                foreach (var gameObject in group)
                {
                    gameObject.Draw();
                    if (gameObject.RenderMode != RenderMode.Line) gameObject.UpdateCollider();
                }
            }
        }

        private void DrawGroups(Surface target)
        {
            foreach (var layer in Layers)
            {
                foreach (var group in layer)
                {
                    if (group.Count == 0 || group[0].Target != target) continue;

                    foreach (var gameObject in group)
                        gameObject.Draw();
                }
            }
        }

        // Shows the updates per second counted by the scene manager (UNITRAIN_DEBUG=1).
        private void DrawFrameRate()
        {
            var graphics = _resources.EngineSurface.Graphics;
            if (graphics == null) return;

            using var font = new Font("Segoe UI", 9);
            graphics.DrawString("FPS : " + _resources.FrameRate, font, Brushes.Black, 10, 10);
        }

        // Camera
        // Accelerates the position toward the target in designed frames. Returns true when the position
        // had already arrived at the start of the call.
        protected bool MoveCamera(ref Vector2 position, Vector2 target)
        {
            for (var step = 0; step < _resources.DesignedFrameSteps; step++)
            {
                if (Math.Abs(position.X - target.X) < 1 && Math.Abs(position.Y - target.Y) < 1)
                {
                    if (step > 0) break;

                    _resources.CameraMoveTime = 0;
                    _resources.IsFirstCameraMove = true;
                    return true;
                }

                if (_resources.IsFirstCameraMove)
                {
                    _resources.CameraMoveTime = 0;
                    _resources.IsFirstCameraMove = false;
                }

                var pull = (float)Math.Pow(_resources.CameraMoveTime, 2);
                if (position.X != target.X) position.X += (position.X - target.X) * pull;
                if (position.Y != target.Y) position.Y -= (position.Y - target.Y) * pull;
                _resources.CameraMoveTime += 0.0008f;
            }

            return false;
        }

        // Shakes the camera in designed frames. Returns true when the shake has finished.
        protected bool ShakeCamera()
        {
            for (var step = 0; step < _resources.DesignedFrameSteps; step++)
            {
                if (_resources.IsFirstCameraMove)
                {
                    _resources.CameraMoveTime = 0;
                    _resources.IsFirstCameraMove = false;
                    _shakeOrigin = _resources.CameraPosition;
                    _shakeSpeed = new Vector2(5.3f, 2.1f);
                    _shakeDirection = new Vector2(1, -1);
                }

                if (Math.Abs(_shakeSpeed.X) < 1)
                {
                    _resources.CameraMoveTime = 0;
                    _resources.IsFirstCameraMove = true;
                    _resources.CameraPosition = _shakeOrigin;
                    return true;
                }

                _shakeDirection = -_shakeDirection;
                _resources.CameraPosition += _shakeSpeed * _shakeDirection * 5;
                _shakeSpeed -= new Vector2(0.1f, 0.1f);
            }

            return false;
        }

        // Input
        public void UpdateKeyStates()
        {
            _resources.LeftButton = NextKeyState(_resources.LeftButton, Platform.IsKeyDown(VirtualKey.LeftButton));
            _resources.RightButton = NextKeyState(_resources.RightButton, Platform.IsKeyDown(VirtualKey.RightButton));
            _resources.EscapeKey = NextKeyState(_resources.EscapeKey, Platform.IsKeyDown(VirtualKey.Escape));
        }

        // A press within 200 ms of the previous one becomes DoubleHit instead of Hit.
        private KeyState NextKeyState(KeyState state, bool isDown)
        {
            if (state == KeyState.None && !isDown)
            {
                if (Platform.GetTickCount() - _resources.ClickStartTick > 200) _resources.IsFirstClick = true;
                return KeyState.None;
            }

            if (state == KeyState.None)
            {
                var next = _resources.IsFirstClick ? KeyState.Hit : KeyState.DoubleHit;
                _resources.IsFirstClick = !_resources.IsFirstClick;
                _resources.ClickStartTick = Platform.GetTickCount();
                return next;
            }

            return isDown ? KeyState.Press : KeyState.None;
        }

        // Fading
        // Tick-based animations advance one step per GetTickCount resolution step (15.6 ms).
        // A slower frame applies the steps it covered.
        protected static int GetTickSteps(uint startTick, uint endTick) =>
            startTick == 0 ? 1 : Math.Min(8, Math.Max(1, (int)Math.Round((endTick - startTick) / 15.625)));

        protected void UpdateFadeIn(int speed = 4)
        {
            var overlay = FadeOverlay!;
            if (overlay.Alpha > 0)
            {
                overlay.AnimationEndTick = Platform.GetTickCount();
                if (overlay.AnimationEndTick - overlay.AnimationStartTick <= 1) return;

                var amount = speed * GetTickSteps(overlay.AnimationStartTick, overlay.AnimationEndTick);
                overlay.AnimationStartTick = overlay.AnimationEndTick;
                overlay.Alpha = (byte)Math.Max(0, overlay.Alpha - amount);
                return;
            }

            Layers[0][0][0].AnimationStartTick = Platform.GetTickCount();
            overlay.Dispose();
            FadeOverlay = null;
            IsFadingIn = false;
        }

        protected void UpdateFadeOut(int speed = 4)
        {
            var overlay = FadeOverlay!;
            overlay.AnimationEndTick = Platform.GetTickCount();
            if (overlay.Alpha < 255)
            {
                if (overlay.AnimationEndTick - overlay.AnimationStartTick <= 1) return;

                var amount = speed * GetTickSteps(overlay.AnimationStartTick, overlay.AnimationEndTick);
                overlay.AnimationStartTick = overlay.AnimationEndTick;
                overlay.Alpha = (byte)Math.Min(255, overlay.Alpha + amount);
                return;
            }

            if (overlay.AnimationEndTick - overlay.AnimationStartTick <= 600) return;

            _resources.CurrentScene = NextScene;
            Exit();
        }

        protected GameObject CreateFadeOverlay(byte alpha) =>
            new("Resources/Common/Fade.bmp", new Point(GameScreen.Width / 2, GameScreen.Height / 2),
                new Size(GameScreen.Width, GameScreen.Height), _resources.EngineSurface, Vector2.One, RenderMode.Alpha)
            {
                Alpha = alpha,
            };

        // Shows the hovered frame of a button and returns whether it was clicked.
        protected bool UpdateButton(GameObject button)
        {
            var isHovered = button.Collider.Contains(_resources.MousePosition);
            button.Frame = isHovered ? 1 : 0;
            return isHovered && _resources.LeftButton == KeyState.Hit;
        }

        // Lists
        protected static void RemoveLast<T>(List<T> list) => list.RemoveAt(list.Count - 1);

        // Releases GameObjects held outside the layers, including nested lists.
        protected static void ReleaseObjects(params IList[] lists)
        {
            foreach (var list in lists)
            {
                foreach (var item in list)
                {
                    if (item is GameObject gameObject) gameObject.Dispose();
                    else if (item is IList nested) ReleaseObjects(nested);
                }

                list.Clear();
            }
        }
    }
}
