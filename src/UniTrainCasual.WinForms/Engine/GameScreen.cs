namespace BlackThunder.UniTrainCasual
{
    // Sizes of the engine buffer, the scrolling map and the part of the buffer shown in the window.
    public static class GameScreen
    {
        public const int Width = 1004;
        public const int Height = 728;
        public const int MapWidth = 1004;
        public const int MapHeight = 728 * 2;

        // The window shows the client area of a 1004 x 728 window on Windows 10/11.
        public const int ViewWidth = 988;
        public const int ViewHeight = 689;

        // The map is drawn this many pixels above the camera position to center it in the view.
        public const int MapOffsetY = 15;
    }
}
