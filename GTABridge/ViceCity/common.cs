using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Funciones "common" de plugin-sdk VC (Vice City 1.0 EN): buscadores del jugador, helpers de
    /// RenderWare y luz ambiental, y helpers de animación. Todo cdecl.
    /// <para>Direcciones verificadas contra plugin-sdk (common.h/.cpp) y el binario. <b>No</b> se expone
    /// <c>common.cpp GetD3DDevice</c> (0x662EF0): está obsoleto para 1.0 EN — usar <see cref="D3D8Overlay"/>.</para>
    /// </summary>
    public static class Common
    {
        // ---- Buscadores del jugador ----
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate float _FloatFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _VoidPtrFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _IntPtrFn(int playerId);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _CoorOutFn(IntPtr ret);

        /// <summary>FindPlayerHeading — 0x4BBF70.</summary>
        public static float FindPlayerHeading() => Memory.CallFunction<_FloatFn>(0x4BBF70)();
        /// <summary>FindPlayerCentreOfWorld_NoSniperShift — 0x4BC020 (devuelve puntero a CVector).</summary>
        public static IntPtr FindPlayerCentreOfWorld_NoSniperShift() => Memory.CallFunction<_VoidPtrFn>(0x4BC020)();
        /// <summary>FindPlayerCentreOfWorld — 0x4BC0A0 (devuelve puntero a CVector).</summary>
        public static IntPtr FindPlayerCentreOfWorld(int playerId) => Memory.CallFunction<_IntPtrFn>(0x4BC0A0)(playerId);
        /// <summary>FindPlayerPed — 0x4BC120.</summary>
        public static CPlayerPed FindPlayerPed() { IntPtr p = Memory.CallFunction<_VoidPtrFn>(0x4BC120)(); return p != IntPtr.Zero ? new CPlayerPed(p) : null; }
        /// <summary>FindPlayerTrain — 0x4BC140.</summary>
        public static CTrain FindPlayerTrain() { IntPtr p = Memory.CallFunction<_VoidPtrFn>(0x4BC140)(); return p != IntPtr.Zero ? new CTrain(p) : null; }
        /// <summary>FindPlayerEntity — 0x4BC1B0.</summary>
        public static CEntity FindPlayerEntity() { IntPtr p = Memory.CallFunction<_VoidPtrFn>(0x4BC1B0)(); return p != IntPtr.Zero ? new CEntity(p) : null; }
        /// <summary>FindPlayerVehicle — 0x4BC1E0.</summary>
        public static CVehicle FindPlayerVehicle() { IntPtr p = Memory.CallFunction<_VoidPtrFn>(0x4BC1E0)(); return p != IntPtr.Zero ? new CVehicle(p) : null; }
        /// <summary>FindPlayerSpeed — 0x4BC210 (devuelve puntero a CVector).</summary>
        public static IntPtr FindPlayerSpeed() => Memory.CallFunction<_VoidPtrFn>(0x4BC210)();
        /// <summary>FindPlayerCoors — 0x4BC240 (retorno oculto por puntero).</summary>
        private static IntPtr _coorsBuffer = IntPtr.Zero;
        public static CVector FindPlayerCoors()
        {
            if (_coorsBuffer == IntPtr.Zero) _coorsBuffer = Memory.Allocate(0xC);
            Memory.CallFunction<_CoorOutFn>(0x4BC240)(_coorsBuffer);
            return Memory.ReadVector(_coorsBuffer.ToInt32());
        }

        // ---- RenderWare ----
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _PtrFn(IntPtr p);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrVoidFn(IntPtr p);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();

        /// <summary>GetFirstTexture — 0x57F900.</summary>
        public static IntPtr GetFirstTexture(IntPtr texDictionary) => Memory.CallFunction<_PtrFn>(0x57F900)(texDictionary);
        /// <summary>GetFirstObject — 0x57F940.</summary>
        public static IntPtr GetFirstObject(IntPtr frame) => Memory.CallFunction<_PtrFn>(0x57F940)(frame);
        /// <summary>GetFirstAtomic — 0x57F980.</summary>
        public static IntPtr GetFirstAtomic(IntPtr clump) => Memory.CallFunction<_PtrFn>(0x57F980)(clump);

        // ---- Luz ambiental/direccional ----
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _FloatVoidFn(float f);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _SixFloatFn(IntPtr world, float x, float y, float z, float r, float g, float b);

        /// <summary>SetAmbientColours — 0x57FAD0 (RwRGBAReal*).</summary>
        public static void SetAmbientColours(IntPtr colours) => Memory.CallFunction<_PtrVoidFn>(0x57FAD0)(colours);
        /// <summary>SetAmbientColoursForPedsCarsAndObjects — 0x57FAF0.</summary>
        public static void SetAmbientColoursForPedsCarsAndObjects() => Memory.CallFunction<_VoidFn>(0x57FAF0)();
        /// <summary>SetAmbientColours — 0x57FB10.</summary>
        public static void SetAmbientColours() => Memory.CallFunction<_VoidFn>(0x57FB10)();
        /// <summary>SetFullAmbient — 0x57FB30.</summary>
        public static void SetFullAmbient() => Memory.CallFunction<_VoidFn>(0x57FB30)();
        /// <summary>ActivateDirectional — 0x57FB50.</summary>
        public static void ActivateDirectional() => Memory.CallFunction<_VoidFn>(0x57FB50)();
        /// <summary>DeActivateDirectional — 0x57FB60.</summary>
        public static void DeActivateDirectional() => Memory.CallFunction<_VoidFn>(0x57FB60)();
        /// <summary>ReSetAmbientAndDirectionalColours — 0x57FB70.</summary>
        public static void ReSetAmbientAndDirectionalColours() => Memory.CallFunction<_VoidFn>(0x57FB70)();
        /// <summary>SetBrightMarkerColours — 0x57FBA0.</summary>
        public static void SetBrightMarkerColours(float power) => Memory.CallFunction<_FloatVoidFn>(0x57FBA0)(power);
        /// <summary>SetAmbientAndDirectionalColours — 0x57FC50.</summary>
        public static void SetAmbientAndDirectionalColours(float power) => Memory.CallFunction<_FloatVoidFn>(0x57FC50)(power);
        /// <summary>RemoveExtraDirectionalLights — 0x57FCD0.</summary>
        public static void RemoveExtraDirectionalLights(IntPtr world) => Memory.CallFunction<_PtrVoidFn>(0x57FCD0)(world);
        /// <summary>AddAnExtraDirectionalLight — 0x57FD00.</summary>
        public static void AddAnExtraDirectionalLight(IntPtr world, float x, float y, float z, float red, float green, float blue)
            => Memory.CallFunction<_SixFloatFn>(0x57FD00)(world, x, y, z, red, green, blue);
        /// <summary>WorldReplaceNormalLightsWithScorched — 0x57FE40.</summary>
        public static void WorldReplaceNormalLightsWithScorched(IntPtr world, float intensity) => Memory.CallFunction<_PtrFloatFn>(0x57FE40)(world, intensity);
        /// <summary>LightsDestroy — 0x57FE80.</summary>
        public static IntPtr LightsDestroy(IntPtr world) => Memory.CallFunction<_PtrFn>(0x57FE80)(world);
        /// <summary>LightsCreate — 0x57FF50.</summary>
        public static IntPtr LightsCreate(IntPtr world) => Memory.CallFunction<_PtrFn>(0x57FF50)(world);
        /// <summary>SetLightsWithTimeOfDayColour — 0x5800F0.</summary>
        public static void SetLightsWithTimeOfDayColour(IntPtr world) => Memory.CallFunction<_PtrVoidFn>(0x5800F0)(world);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrFloatFn(IntPtr p, float f);

        /// <summary>GetCurrentAtomicObjectCB — 0x59F1E0.</summary>
        public static IntPtr GetCurrentAtomicObjectCB(IntPtr obj, IntPtr data) => Memory.CallFunction<_ObjDataFn>(0x59F1E0)(obj, data);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _ObjDataFn(IntPtr obj, IntPtr data);

        // ---- Animación (RpAnimBlend) ----
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _ClumpCustomFn(IntPtr clump);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _FillFrameArrayFn(IntPtr clump, IntPtr frameData);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _ClumpUIntFn(IntPtr clump, uint v);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _ClumpIntFn(IntPtr clump, int v);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _ClumpFn(IntPtr clump);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ClumpBoolFn(IntPtr clump);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _ClumpUIntFloatFn(IntPtr clump, uint flags, float delta);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _ClumpFloatBoolFn(IntPtr clump, float step, [MarshalAs(UnmanagedType.U1)] bool onScreen);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _VoidBoolFn();

        /// <summary>RpAnimBlendAllocateData — 0x407520 (devuelve puntero a CAnimBlendClumpData).</summary>
        public static IntPtr RpAnimBlendAllocateData(IntPtr clump) => Memory.CallFunction<_ClumpCustomFn>(0x407520)(clump);
        /// <summary>RpAnimBlendClumpFillFrameArray — 0x407AC0.</summary>
        public static void RpAnimBlendClumpFillFrameArray(IntPtr clump, IntPtr frameData) => Memory.CallFunction<_FillFrameArrayFn>(0x407AC0)(clump, frameData);
        /// <summary>RpAnimBlendClumpGetAssociation — 0x407780.</summary>
        public static CAnimBlendAssociation RpAnimBlendClumpGetAssociation(IntPtr clump, uint animId) { IntPtr p = Memory.CallFunction<_ClumpUIntFn>(0x407780)(clump, animId); return p != IntPtr.Zero ? new CAnimBlendAssociation(p) : null; }
        /// <summary>RpAnimBlendClumpGetFirstAssociation — 0x402E20.</summary>
        public static CAnimBlendAssociation RpAnimBlendClumpGetFirstAssociation(IntPtr clump) { IntPtr p = Memory.CallFunction<_ClumpCustomFn>(0x402E20)(clump); return p != IntPtr.Zero ? new CAnimBlendAssociation(p) : null; }
        /// <summary>RpAnimBlendClumpGetFirstAssociation (flags) — 0x4075F0.</summary>
        public static CAnimBlendAssociation RpAnimBlendClumpGetFirstAssociation(IntPtr clump, uint flags) { IntPtr p = Memory.CallFunction<_ClumpUIntFn>(0x4075F0)(clump, flags); return p != IntPtr.Zero ? new CAnimBlendAssociation(p) : null; }
        /// <summary>RpAnimBlendClumpGetMainAssociation — 0x407660.</summary>
        public static CAnimBlendAssociation RpAnimBlendClumpGetMainAssociation(IntPtr clump, int n) { IntPtr p = Memory.CallFunction<_ClumpIntFn>(0x407660)(clump, n); return p != IntPtr.Zero ? new CAnimBlendAssociation(p) : null; }
        /// <summary>RpAnimBlendClumpGetMainPartialAssociation — 0x407620.</summary>
        public static CAnimBlendAssociation RpAnimBlendClumpGetMainPartialAssociation(IntPtr clump, int n) { IntPtr p = Memory.CallFunction<_ClumpIntFn>(0x407620)(clump, n); return p != IntPtr.Zero ? new CAnimBlendAssociation(p) : null; }
        /// <summary>RpAnimBlendClumpInit — 0x407890.</summary>
        public static void RpAnimBlendClumpInit(IntPtr clump) => Memory.CallFunction<_ClumpFn>(0x407890)(clump);
        /// <summary>RpAnimBlendClumpIsInitialized — 0x407870.</summary>
        public static bool RpAnimBlendClumpIsInitialized(IntPtr clump) => Memory.CallFunction<_ClumpBoolFn>(0x407870)(clump);
        /// <summary>RpAnimBlendClumpRemoveAllAssociations — 0x407800.</summary>
        public static void RpAnimBlendClumpRemoveAllAssociations(IntPtr clump) => Memory.CallFunction<_ClumpFn>(0x407800)(clump);
        /// <summary>RpAnimBlendClumpRemoveAssociations — 0x4077B0.</summary>
        public static void RpAnimBlendClumpRemoveAssociations(IntPtr clump, uint flags) => Memory.CallFunction<_ClumpUIntFn>(0x4077B0)(clump, flags);
        /// <summary>RpAnimBlendClumpSetBlendDeltas — 0x407830.</summary>
        public static void RpAnimBlendClumpSetBlendDeltas(IntPtr clump, uint flags, float delta) => Memory.CallFunction<_ClumpUIntFloatFn>(0x407830)(clump, flags, delta);
        /// <summary>RpAnimBlendClumpUpdateAnimations — 0x404690.</summary>
        public static void RpAnimBlendClumpUpdateAnimations(IntPtr clump, float step, bool onScreen) => Memory.CallFunction<_ClumpFloatBoolFn>(0x404690)(clump, step, onScreen);
        /// <summary>RpAnimBlendGetNextAssociation — 0x4075D0.</summary>
        public static CAnimBlendAssociation RpAnimBlendGetNextAssociation(CAnimBlendAssociation association) { IntPtr p = association != null ? Memory.CallFunction<_ClumpCustomFn>(0x4075D0)((IntPtr)association.BaseAddress) : IntPtr.Zero; return p != IntPtr.Zero ? new CAnimBlendAssociation(p) : null; }
        /// <summary>RpAnimBlendPluginAttach — 0x4074D0.</summary>
        public static bool RpAnimBlendPluginAttach() => Memory.CallFunction<_VoidBoolFn>(0x4074D0)();

        /// <summary>DefinedState — 0x57F9C0.</summary>
        public static void DefinedState() => Memory.CallFunction<_VoidFn>(0x57F9C0)();
    }
}
