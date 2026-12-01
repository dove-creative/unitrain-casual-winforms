using System;
using System.Runtime.InteropServices;

namespace BlackThunder.UniTrainCasual
{
    // Clock, key state and resource location. Tests replace the sources to drive the game.
    public static class Platform
    {
        // Front
        public static Func<uint> TickSource { get; set; } = () => unchecked((uint)Environment.TickCount);
        public static Func<VirtualKey, bool> KeyDownSource { get; set; } = IsPhysicalKeyDown;
        public static string ResourceDirectory { get; set; } = AppContext.BaseDirectory;


        // Content
        public static uint GetTickCount() => TickSource();
        public static bool IsKeyDown(VirtualKey key) => KeyDownSource(key);
        public static bool IsPhysicalKeyDown(VirtualKey key) => (GetAsyncKeyState((int)key) & 0x8000) != 0;

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int virtualKey);
    }
}
