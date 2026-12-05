using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CClouds wrapper (Vice City 1.0 EN). Todo estático (cdecl).
    /// Direcciones verificadas contra plugin-sdk (CClouds.h/.cpp) y el binario.
    /// </summary>
    public static class CClouds
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _SevenShortFn(short a0, short a1, short a2, short a3, short a4, short a5, short a6);

        /// <summary>CClouds::Init — 0x540FB0.</summary>
        public static void Init() => Memory.CallFunction<_VoidFn>(0x540FB0)();

        /// <summary>CClouds::Render — 0x53FC50.</summary>
        public static void Render() => Memory.CallFunction<_VoidFn>(0x53FC50)();

        /// <summary>CClouds::RenderBackground — 0x53F650.</summary>
        public static void RenderBackground(short a0, short a1, short a2, short a3, short a4, short a5, short a6)
            => Memory.CallFunction<_SevenShortFn>(0x53F650)(a0, a1, a2, a3, a4, a5, a6);

        /// <summary>CClouds::RenderHorizon — 0x53F380.</summary>
        public static void RenderHorizon() => Memory.CallFunction<_VoidFn>(0x53F380)();

        /// <summary>CClouds::Shutdown — 0x540F40.</summary>
        public static void Shutdown() => Memory.CallFunction<_VoidFn>(0x540F40)();

        /// <summary>CClouds::Update — 0x540E90.</summary>
        public static void Update() => Memory.CallFunction<_VoidFn>(0x540E90)();
    }
}
