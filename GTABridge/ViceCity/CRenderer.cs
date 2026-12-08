using System;
using System.Runtime.CompilerServices;

namespace GTABridge.ViceCity
{
    /// <summary>CRenderer wrapper (Vice City 1.0 EN). Static data only. Addresses verified against plugin-sdk (CRenderer.cpp).</summary>
    public static class CRenderer
    {
        private const int ms_nNoOfVisibleEntitiesAddr = 0xA0D1E4;
        private const int ms_aVisibleEntityPtrsAddr = 0x7D54F8;

        /// <summary>Number of visible entities this frame (ms_nNoOfVisibleEntities).</summary>
        public static int NoOfVisibleEntities
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(ms_nNoOfVisibleEntitiesAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(ms_nNoOfVisibleEntitiesAddr, value);
        }

        /// <summary>Base of the CEntity* ms_aVisibleEntityPtrs[] array (direct indexing).</summary>
        public static int VisibleEntityPtrsAddress => ms_aVisibleEntityPtrsAddr;

        /// <summary>Gets the pointer to visible entity i, or 0 when out of range.</summary>
        public static IntPtr GetVisibleEntityPtr(int index)
        {
            if (index < 0 || index >= NoOfVisibleEntities)
                return IntPtr.Zero;
            return (IntPtr)Memory.ReadInt32(ms_aVisibleEntityPtrsAddr + index * 4);
        }

        /// <summary>Gets visible entity i wrapped in CEntity, or null.</summary>
        public static CEntity GetVisibleEntity(int index)
        {
            IntPtr ptr = GetVisibleEntityPtr(index);
            return ptr == IntPtr.Zero ? null : new CEntity(ptr);
        }
    }
}
