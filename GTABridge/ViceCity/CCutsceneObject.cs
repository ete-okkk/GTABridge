using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CCutsceneObject wrapper (Vice City 1.0 EN). Extiende CObject. Size: <b>0x1A0</b>.
    /// Offsets verificados contra plugin-sdk (CCutsceneObject.h) y direcciones de métodos
    /// contra CCutsceneObject.cpp (10en).
    /// </summary>
    public class CCutsceneObject : CObject
    {
        public new const uint _Size = 0x1A0;

        public CCutsceneObject(IntPtr address) : base(address) { }
        public CCutsceneObject(int address) : base((IntPtr)address) { }

        private const int m_pCutsceneShadowOffset = 0x194;
        private const int m_pAttachToOffset = 0x198;
        private const int m_pAttachmentObjectOffset = 0x19C;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);

        private static readonly _ThisVoidFn _Constructor = Memory.CallFunction<_ThisVoidFn>(0x4E04D0);
        private static readonly _ThisVoidFn _CreateShadow = Memory.CallFunction<_ThisVoidFn>(0x4E03E0);

        /// <summary>Sombra de cutscene asociada (CCutsceneShadow*).</summary>
        public IntPtr CutsceneShadow
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + m_pCutsceneShadowOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_pCutsceneShadowOffset, value.ToInt32());
        }

        /// <summary>Frame al que se adjunta (RwFrame*).</summary>
        public IntPtr AttachTo
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + m_pAttachToOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_pAttachToOffset, value.ToInt32());
        }

        /// <summary>Objeto al que está adjunto (CObject*).</summary>
        public IntPtr AttachmentObject
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + m_pAttachmentObjectOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_pAttachmentObjectOffset, value.ToInt32());
        }

        /// <summary>CCutsceneObject::CCutsceneObject — 0x4E04D0.</summary>
        public void Construct() => _Constructor((IntPtr)BaseAddress);

        /// <summary>CCutsceneObject::CreateShadow — 0x4E03E0.</summary>
        public void CreateShadow() => _CreateShadow((IntPtr)BaseAddress);
    }
}
