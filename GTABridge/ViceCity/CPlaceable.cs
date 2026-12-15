using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{

    public class CPlaceable : CMatrix
    {
        public CPlaceable(IntPtr address)
        {
            BaseAddress = address.ToInt32();
        }

        private const int SetHeadingAddress = 0x4BBA80;   // CPlaceable::SetHeading (plugin-sdk VC)
        private const int IsWithinArea6Address = 0x4BB900; // CPlaceable::IsWithinArea(x1,y1,z1,x2,y2,z2)
        private const int IsWithinArea4Address = 0x4BB9E0; // CPlaceable::IsWithinArea(x1,y1,x2,y2)

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _SetHeadingFn(IntPtr _this, float heading);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _IsWithinArea6Fn(IntPtr _this, float x1, float y1, float z1,
            float x2, float y2, float z2);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _IsWithinArea4Fn(IntPtr _this, float x1, float y1, float x2, float y2);


        private bool IsUsable
        {
            get { return BaseAddress != 0 && Memory.IsReadable(BaseAddress, 0x48); }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        /// <summary>
        /// <c>CPlaceable::SetHeading</c> (VC 1.0 EN: 0x4BBA80): orients the matrix towards
        /// <paramref name="heading"/> (radians, like the rest of the game). The position does not change.
        /// </summary>
        public void SetHeading(float heading)
        {
            if (!IsUsable)
                return;
            Memory.CallFunction<_SetHeadingFn>(SetHeadingAddress)((IntPtr)BaseAddress, heading);
        }

        /// <summary>
        /// <c>CPlaceable::IsWithinArea(float x1, float y1, float z1, float x2, float y2, float z2)</c>
        /// (0x4BB900): true when the placement position is inside the 3D box.
        /// </summary>
        public bool IsWithinArea(float x1, float y1, float z1, float x2, float y2, float z2)
        {
            if (!IsUsable || !Memory.IsViceCityImage())
                return false;
            return Memory.CallFunction<_IsWithinArea6Fn>(IsWithinArea6Address)(
                (IntPtr)BaseAddress, x1, y1, z1, x2, y2, z2);
        }

        /// <summary>
        /// <c>CPlaceable::IsWithinArea(float x1, float y1, float x2, float y2)</c> (0x4BB9E0):
        /// true when the placement position is inside the 2D rectangle.
        /// </summary>
        public bool IsWithinArea(float x1, float y1, float x2, float y2)
        {
            if (!IsUsable || !Memory.IsViceCityImage())
                return false;
            return Memory.CallFunction<_IsWithinArea4Fn>(IsWithinArea4Address)(
                (IntPtr)BaseAddress, x1, y1, x2, y2);
        }

        /// <summary>
        /// <c>CPlaceable::SetOrientation(float x, float y, float z)</c> (inline in plugin-sdk
        /// CPlaceable.cpp): applies the rotation with <see cref="CMatrix.SetRotate"/> while
        /// preserving the placement position.
        /// </summary>
        public void SetOrientation(float x, float y, float z)
        {
            if (!IsUsable || !IsFinite(x) || !IsFinite(y) || !IsFinite(z))
                return;
            CVector savedPos = GetPosition();
            if (Memory.IsViceCityImage())
                SetRotate(x, y, z);
            pos = savedPos;
        }

        /// <summary>
        /// <c>CPlaceable::GetOrientation(float&amp; x, float&amp; y, float&amp; z)</c> (inline in
        /// plugin-sdk CPlaceable.cpp): extracts the Euler angles from the matrix axes.
        /// </summary>
        public void GetOrientation(out float x, out float y, out float z)
        {
            x = 0f;
            y = 0f;
            z = 0f;
            if (!IsUsable)
                return;

            CVector forward = GetForward(); // plugin-sdk `up` at 0x10
            CVector upAxis = GetUp();       // plugin-sdk `at` at 0x20

            x = (float)Math.Asin(forward.Z);
            float cosx = (float)Math.Cos(x);
            y = (float)Math.Acos(upAxis.Z / cosx);
            z = (float)Math.Acos(forward.Y / cosx);
        }

        /// <summary><c>CPlaceable::GetMatrix()</c> (inline): this object is the matrix.</summary>
        public CMatrix GetMatrix()
        {
            return this;
        }
    }
}
