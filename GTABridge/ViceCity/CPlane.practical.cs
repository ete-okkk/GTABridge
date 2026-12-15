using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Practical <see cref="CPlane"/> methods (Vice City 1.0 EN, plugin-sdk <c>CPlane.cpp</c>
    /// commit 15f15b6).
    /// </summary>
    public partial class CPlane
    {
        private const int LoadPathAddr = 0x5B1FF0;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _LoadPathFn([MarshalAs(UnmanagedType.LPStr)] string name,
            ref int pathId, ref float speed, [MarshalAs(UnmanagedType.U1)] bool loop);

        private static _LoadPathFn _LoadPathStorage;
        private static _LoadPathFn _LoadPath =>
            _LoadPathStorage ?? (_LoadPathStorage = Memory.CallFunction<_LoadPathFn>(LoadPathAddr));

        /// <summary>
        /// <c>CPlane::LoadPath</c> (0x5B1FF0, cdecl). The path file must already be available
        /// and the caller must keep valid references to the path id and speed.
        /// </summary>
        public static void LoadPath(string name, ref int pathId, ref float speed, bool loop)
        {
            if (string.IsNullOrEmpty(name) || float.IsNaN(speed) || float.IsInfinity(speed))
                return;
            _LoadPath(name, ref pathId, ref speed, loop);
        }
    }
}
