using System.Runtime.CompilerServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CScreen (Vice City 1.0 EN). It does not exist as a class in plugin-sdk VC; the resolution lives in
    /// the RenderWare global <c>RsGlobal</c> @ <b>0x9B48D8</b> (<c>RsGlobalType</c>).
    /// Layout (plugin-sdk rw/skeleton.h): <c>appName @0x0</c>, <c>maximumWidth @0x4</c>,
    /// <c>maximumHeight @0x8</c>, <c>screenWidth @0xC</c>, <c>screenHeight @0x10</c>,
    /// <c>maxFPS @0x14</c>, <c>quit @0x18</c>.
    /// </summary>
    public static class CScreen
    {
        public const int RsGlobalAddress = 0x9B48D8;

        public static int MaximumWidth
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(RsGlobalAddress + 0x4);
        }

        public static int MaximumHeight
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(RsGlobalAddress + 0x8);
        }

        public static int Width
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(RsGlobalAddress + 0xC);
        }

        public static int Height
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(RsGlobalAddress + 0x10);
        }

        public static int MaxFPS
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(RsGlobalAddress + 0x14);
        }

        public static float CenterX => Width / 2.0f;
        public static float CenterY => Height / 2.0f;
        public static float MaxX => Width;
        public static float MaxY => Height;
    }
}
