using System;
using System.Runtime.CompilerServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CScene wrapper (Vice City 1.0 EN). Size: 0x8.
    /// Instancia global <c>Scene</c> @ 0x8100B8.
    /// Offsets verificados contra plugin-sdk (CScene.h/.cpp).
    /// </summary>
    public class CScene
    {
        /// <summary>Dirección de la instancia global <c>Scene</c>.</summary>
        public const int SceneAddress = 0x8100B8;

        public int BaseAddress;

        public CScene(IntPtr address) => BaseAddress = address.ToInt32();
        public CScene(int address) => BaseAddress = address;

        /// <summary>Instancia global de la escena RenderWare.</summary>
        public static CScene Scene => new CScene(SceneAddress);

        /// <summary>RpWorld* m_pWorld @ 0x0.</summary>
        public IntPtr World
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x0);
        }

        /// <summary>RwCamera* m_pCamera @ 0x4.</summary>
        public IntPtr Camera
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x4);
        }
    }
}
