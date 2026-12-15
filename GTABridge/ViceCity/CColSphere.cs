using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CColSphere wrapper (Vice City 1.0 EN). Size: <b>0x14</b>.
    /// <para>
    /// <b>WARNING</b>: the plugin-sdk VC header declares <c>VALIDATE_SIZE(CColSphere, 0x10)</c> and
    /// <c>CColSphere : CSphere</c> with no fields, but that is <b>wrong</b>. The disassembly of
    /// <c>CColSphere::Set</c> (0x4173A0) writes <c>material</c> at <c>[this+0x10]</c> and
    /// <c>flags</c> at <c>[this+0x11]</c>, and the code that copies CColSphere arrays uses
    /// <c>stride 0x14</c> (see 0x48A45A). The fields go here as they are.
    /// </para>
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CColSphere
    {
        /// <summary>Size of this type in native code, in bytes.</summary>
        public const uint _Size = 0x14;

        public CVector m_vecCenter; // 0x0
        public float m_fRadius;     // 0xC
        public byte m_nMaterial;    // 0x10
        public byte m_nFlags;       // 0x11

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _IntersectRayFn(IntPtr _this, ref CVector rayStart, ref CVector rayEnd,
            out CVector intPoint1, out CVector intPoint2);

        /// <summary>
        /// <c>CColSphere::Set(float radius, CVector const&amp; center, uchar material, uchar flags)</c>
        /// (0x4173A0). Managed equivalent, safe outside the game.
        /// </summary>
        public void Set(float radius, CVector center, byte material, byte flags)
        {
            m_fRadius = radius;
            m_vecCenter = center;
            m_nMaterial = material;
            m_nFlags = flags;
        }

        /// <summary>
        /// <c>CColSphere::IntersectRay(CVector const&amp;, CVector const&amp;, CVector&amp;, CVector&amp;)</c>
        /// (0x417260): tests the segment <paramref name="rayStart"/>..<paramref name="rayEnd"/>
        /// against the sphere and returns the two intersection points. Copies the struct to
        /// native memory for the thiscall and restores them on return.
        /// </summary>
        public bool IntersectRay(CVector rayStart, CVector rayEnd, out CVector intPoint1, out CVector intPoint2)
        {
            intPoint1 = default(CVector);
            intPoint2 = default(CVector);
            if (!Memory.IsViceCityImage())
                return false;
            IntPtr buffer = Memory.Allocate(_Size);
            try
            {
                Memory.WriteStruct<CColSphere>(buffer.ToInt32(), this);
                return Memory.CallFunction<_IntersectRayFn>(0x417260)(buffer,
                    ref rayStart, ref rayEnd, out intPoint1, out intPoint2);
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
    }
}
