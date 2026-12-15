using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    public partial class CMatrix
    {
        private const int UpdateRWAddress = 0x4DF8F0; // CMatrix::UpdateRW (VC 1.0 EN)

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _UpdateRWFn(IntPtr _this);

        // Bound lazily: a static field would call Marshal.GetDelegateForFunctionPointer when
        // the type is first used, and outside gta-vc.exe that address is unmapped.
        private static _UpdateRWFn _callUpdateRW;

        public int BaseAddress;

        /// <summary>
        /// <c>CMatrix::UpdateRW</c> (VC 1.0 EN: 0x4DF8F0): copies the matrix into its attached
        /// RenderWare matrix (the entity frame) and calls <c>RwMatrixUpdate</c>. Writing the
        /// fields alone does not move the model; this is the step the game does before drawing.
        /// </summary>
        public void UpdateRW()
        {
            if (_callUpdateRW == null)
                _callUpdateRW = Memory.CallFunction<_UpdateRWFn>(UpdateRWAddress);
            _callUpdateRW((IntPtr)BaseAddress);
        }

        public CVector right
        {
            get => Memory.ReadVector(BaseAddress);
            set => Memory.WriteVector(BaseAddress, value);
        }

        public CVector at
        {
            get => Memory.ReadVector(BaseAddress + 0x10);
            set => Memory.WriteVector(BaseAddress + 0x10, value);
        }

        public CVector up
        {
            get => Memory.ReadVector(BaseAddress + 0x20);
            set => Memory.WriteVector(BaseAddress + 0x20, value);
        }




        public CVector pos
        {
            get => Memory.ReadVector(BaseAddress + 0x30);
            set => Memory.WriteVector(BaseAddress + 0x30, value);
        }

        //public IntPtr m_pAttachMatrix;

        public bool DeleteOnDetach
        {
            get => Memory.Read4bBool(BaseAddress + 0x44);
            set => Memory.Write4bBool(BaseAddress + 0x44, value);
        }





    }

    [StructLayout(LayoutKind.Sequential)]
    public class _CMatrix
    {
        public CVector right;
        public uint flags;
        public CVector up;
        public uint _pad1;
        public CVector at;
        private uint _pad2;
        public CVector pos;
        private uint _pad3;
        public IntPtr RwMatrix_AttachMatrix;
        [MarshalAs(UnmanagedType.Bool)] public bool OwnsAttachedMatrix;
    }
}
