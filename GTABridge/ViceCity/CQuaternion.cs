using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CQuaternion wrapper (Vice City 1.0 EN): <c>imag</c> (CVector) @0x0 and <c>real</c>
    /// @0xC; size 0x10. The arithmetic helpers are ported verbatim from plugin-sdk
    /// (plugin_vc/game_vc/CQuaternion.cpp); the three game routines (Get matrix,
    /// Set from axis/angle, Slerp) are called natively (thiscall).
    /// </summary>
    public class CQuaternion
    {
        public const int _Size = 0x10;

        public int BaseAddress;

        public CQuaternion(IntPtr baseAddress) { BaseAddress = baseAddress.ToInt32(); }
        public CQuaternion(int baseAddress) { BaseAddress = baseAddress; }

        public CVector imag
        {
            get => Memory.ReadVector(BaseAddress + 0x0);
            set => Memory.WriteVector(BaseAddress + 0x0, value);
        }

        public float real
        {
            get => Memory.ReadFloat(BaseAddress + 0xC);
            set => Memory.WriteFloat(BaseAddress + 0xC, value);
        }

        // --- Native methods (thiscall). ---
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _GetMatrixFn(IntPtr self, IntPtr outMatrix);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _SetAxisAngleFn(IntPtr self, ref CVector axis, float angle);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _SlerpFn(IntPtr self, IntPtr from, IntPtr to, float halftheta, float sinthetaInv, float t);

        private static readonly _GetMatrixFn _GetMatrix = Memory.CallFunction<_GetMatrixFn>(0x4DFD30);
        private static readonly _SetAxisAngleFn _SetAxisAngle = Memory.CallFunction<_SetAxisAngleFn>(0x4DFE20);
        private static readonly _SlerpFn _Slerp = Memory.CallFunction<_SlerpFn>(0x4DFBE0);

        /// <summary>CQuaternion::Get(RwMatrixTag*) (0x4DFD30): quaternion to rotation matrix.</summary>
        public void GetMatrix(IntPtr outMatrix) => _GetMatrix((IntPtr)BaseAddress, outMatrix);

        /// <summary>CQuaternion::Set(RwV3d*, float) (0x4DFE20): quaternion from axis and angle.</summary>
        public void SetFromAxisAngle(ref CVector axis, float angle) => _SetAxisAngle((IntPtr)BaseAddress, ref axis, angle);

        /// <summary>CQuaternion::Slerp (0x4DFBE0): spherical linear interpolation.</summary>
        public void Slerp(CQuaternion from, CQuaternion to, float halftheta, float sinthetaInv, float t)
            => _Slerp((IntPtr)BaseAddress, (IntPtr)from.BaseAddress, (IntPtr)to.BaseAddress, halftheta, sinthetaInv, t);

        /// <summary>Multiplies the quaternion by a scalar.</summary>
        public void Scale(float multiplier)
        {
            CVector i = imag;
            i.X *= multiplier; i.Y *= multiplier; i.Z *= multiplier;
            imag = i;
            real *= multiplier;
        }

        public void Add(CQuaternion right)
        {
            CVector i = imag, r = right.imag;
            imag = new CVector(i.X + r.X, i.Y + r.Y, i.Z + r.Z);
            real += right.real;
        }

        public void Subtract(CQuaternion right)
        {
            CVector i = imag, r = right.imag;
            imag = new CVector(i.X - r.X, i.Y - r.Y, i.Z - r.Z);
            real -= right.real;
        }

        public void CopyFrom(CQuaternion right)
        {
            imag = right.imag;
            real = right.real;
        }

        public void Normalise()
        {
            CVector i = imag;
            float d = i.X * i.X + i.Y * i.Y + i.Z * i.Z + real * real;
            if (d == 0.0f)
            {
                real = 1.0f;
            }
            else
            {
                float r = 1.0f / (float)Math.Sqrt(d);
                imag = new CVector(i.X * r, i.Y * r, i.Z * r);
                real *= r;
            }
        }

        public void Conjugate()
        {
            CVector i = imag;
            imag = new CVector(-i.X, -i.Y, -i.Z);
        }

        /// <summary>Quaternion to axis &amp; angle (ported from plugin-sdk).</summary>
        public void GetAxisAngle(out CVector axis, out float angle)
        {
            CVector i = imag;
            float a = (float)Math.Acos(real + real);
            angle = a;
            float r = 1.0f / (float)Math.Sin(a);
            axis = new CVector(r * i.X, r * i.Y, r * i.Z);
        }

        /// <summary>Quaternion from a rotation matrix (ported verbatim from plugin-sdk's Set(RwMatrix const&amp;)).</summary>
        public void SetFromMatrix(CVector right, CVector up, CVector at)
        {
            float a = up.Y + right.X + at.Z;
            if (a < 0.0f)
            {
                float b = right.X - up.Y - at.Z;
                if (b < 0.0f)
                {
                    float c = up.Y - right.X - at.Z;
                    if (c < 0.0f)
                    {
                        float d = (float)Math.Sqrt(at.Z - (up.Y + right.X) + 1.0f);
                        imag = new CVector((at.X + right.Z) * (0.5f / d), (up.Z + at.Y) * (0.5f / d), 0.5f * d);
                        real = (right.Y - up.X) * (0.5f / d);
                    }
                    else
                    {
                        float f = (float)Math.Sqrt(c + 1.0f);
                        float g = 0.5f / f;
                        imag = new CVector((up.X - right.Y) * g, 0.5f * f, (at.Y + up.Z) * g);
                        real = (at.X - right.Z) * g;
                    }
                }
                else
                {
                    float h = (float)Math.Sqrt(b + 1.0f);
                    float i = 0.5f / h;
                    imag = new CVector(0.5f * h, (up.X + right.Y) * i, (at.X + right.Z) * i);
                    real = (up.Z - at.Y) * i;
                }
            }
            else
            {
                float j = (float)Math.Sqrt(a + 1.0f);
                float k = 0.5f / j;
                imag = new CVector((up.Z - at.Y) * k, (at.X - right.Z) * k, (right.Y - up.X) * k);
                real = 0.5f * j;
            }
        }

        /// <summary>
        /// Stores the result of quaternion multiplication <c>a * b</c>. Ported verbatim from
        /// plugin-sdk (the intermediate aliasing on <c>this</c> is intentional).
        /// </summary>
        public void Multiply(CQuaternion a, CQuaternion b)
        {
            CVector ai = a.imag, bi = b.imag;
            CVector tmp = imag;
            float r = real;

            tmp.X = bi.Z * ai.Y - ai.Z * bi.Y;
            tmp.Y = tmp.Z * bi.X - tmp.X * bi.Z;
            tmp.Z = tmp.X * bi.Y - bi.X * tmp.Y;
            tmp.X = b.real * tmp.X + r * bi.X + tmp.X;
            tmp.Y = r * bi.Y + b.real * tmp.Y + tmp.Y;
            tmp.Z = tmp.Z * b.real + r * bi.Z + tmp.Z;
            imag = tmp;
            real = r * b.real - (tmp.X * bi.X + tmp.Z * bi.Z + ai.Y * bi.Y);
        }
    }
}
