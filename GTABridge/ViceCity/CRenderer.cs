using System;
using System.Runtime.CompilerServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CRenderer wrapper (Vice City 1.0 EN). Solo datos estáticos.
    /// Direcciones verificadas contra plugin-sdk (CRenderer.cpp).
    /// </summary>
    public static class CRenderer
    {
        private const int ms_nNoOfVisibleEntitiesAddr = 0xA0D1E4;
        private const int ms_aVisibleEntityPtrsAddr = 0x7D54F8;

        /// <summary>Número de entidades visibles este frame (ms_nNoOfVisibleEntities).</summary>
        public static int NoOfVisibleEntities
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(ms_nNoOfVisibleEntitiesAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(ms_nNoOfVisibleEntitiesAddr, value);
        }

        /// <summary>Base del array CEntity* ms_aVisibleEntityPtrs[] (indexación directa).</summary>
        public static int VisibleEntityPtrsAddress => ms_aVisibleEntityPtrsAddr;

        /// <summary>Obtiene el puntero a la entidad visible i, o 0 si fuera de rango.</summary>
        public static IntPtr GetVisibleEntityPtr(int index)
        {
            if (index < 0 || index >= NoOfVisibleEntities)
                return IntPtr.Zero;
            return (IntPtr)Memory.ReadInt32(ms_aVisibleEntityPtrsAddr + index * 4);
        }

        /// <summary>Obtiene la entidad visible i envuelta en CEntity, o null.</summary>
        public static CEntity GetVisibleEntity(int index)
        {
            IntPtr ptr = GetVisibleEntityPtr(index);
            return ptr == IntPtr.Zero ? null : new CEntity(ptr);
        }
    }
}
