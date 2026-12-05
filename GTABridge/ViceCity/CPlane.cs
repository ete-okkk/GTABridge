using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CPlane wrapper (Vice City 1.0 EN). Extiende CVehicle (tamaño 0x2B4).
    /// Offsets/direcciones verificados contra plugin-sdk (CPlane.h/.cpp).
    /// </summary>
    public class CPlane : CVehicle
    {
        /// <summary>Tamaño del objeto en memoria (VALIDATE_SIZE(CPlane, 0x2B4)).</summary>
        public new const uint _Size = 0x2B4;

        /// <summary>Índice de ruta (<c>m_nPlaneId</c>, 0x2A0). El constructor nativo no lo inicializa.</summary>
        public short PlaneId
        {
            get { return Memory.ReadInt16(BaseAddress + 0x2A0); }
            set { Memory.WriteInt16(BaseAddress + 0x2A0, value); }
        }

        /// <summary>Nodo actual de la ruta (<c>m_nCurPathNode</c>, 0x2A4).</summary>
        public short CurrentPathNode
        {
            get { return Memory.ReadInt16(BaseAddress + 0x2A4); }
            set { Memory.WriteInt16(BaseAddress + 0x2A4, value); }
        }

        /// <summary>Marca de avión temporal de <c>CPlane::UpdatePlanes</c> (0x2B3).</summary>
        public bool IsTempPlane
        {
            get { return Memory.ReadByte(BaseAddress + 0x2B3) != 0; }
            set { Memory.WriteByte(BaseAddress + 0x2B3, value ? (byte)1 : (byte)0); }
        }

        public CPlane(IntPtr address) : base(address) { }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _Constructor(IntPtr _this, int modelIndex, byte createdBy);

        /// <summary>CPlane::CPlane(int modelIndex, uchar createdBy) — VC 1.0 EN: 0x5B2B50.</summary>
        public CPlane(int modelIndex, byte createdBy) : base(IntPtr.Zero)
        {
            IntPtr p = New(0x2B4);
            BaseAddress = Memory.CallFunction<_Constructor>(0x5B2B50)(p, modelIndex, createdBy).ToInt32();

            // The native constructor leaves the path fields uninitialised, and
            // CPlane::ProcessControl indexes PlanePath2Position[m_nPlaneId] and the path node
            // array unconditionally. A stale value from the pool would be an out-of-bounds read.
            if (BaseAddress != 0)
            {
                PlaneId = 0;
                CurrentPathNode = 0;
                IsTempPlane = false;
            }
        }
    }
}
