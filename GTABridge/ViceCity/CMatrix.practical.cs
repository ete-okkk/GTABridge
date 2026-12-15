using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Practical <see cref="CMatrix"/> methods (Vice City 1.0 EN, plugin-sdk <c>CMatrix.cpp</c>
    /// commit 15f15b6). The inline accessors map the plugin-sdk field names exactly: its
    /// <c>up</c> (0x10) is returned by <c>GetForward</c>, and its <c>at</c> (0x20) by
    /// <c>GetUp</c>. Every call validates the 0x48-byte matrix before touching memory.
    /// </summary>
    public partial class CMatrix
    {
        private const int CopyToRwMatrixAddr = 0x4DE960;
        private const int ReorthogonaliseAddr = 0x4DEA30;
        private const int RotateAddr = 0x4DEBA0;
        private const int RotateZAddr = 0x4DEEB0;
        private const int RotateYAddr = 0x4DEFE0;
        private const int RotateXAddr = 0x4DF110;
        private const int SetRotateAddr = 0x4DF240;
        private const int SetRotateZAddr = 0x4DF3B0;
        private const int SetRotateYAddr = 0x4DF450;
        private const int SetRotateXAddr = 0x4DF4F0;
        private const int SetRotateZOnlyAddr = 0x4DF590;
        private const int SetRotateXOnlyAddr = 0x4DF620;
        private const int SetTranslateOnlyAddr = 0x4DF6B0;
        private const int SetTranslateAddr = 0x4DF6D0;
        private const int SetScaleAddr = 0x4DF730;
        private const int ResetOrientationAddr = 0x4DF780;
        private const int SetUnityAddr = 0x4DF7C0;
        private const int CopyOnlyMatrixAddr = 0x4DF8A0;
        private const int UpdateAddr = 0x4DF970;
        private const int DetachAddr = 0x4DF9E0;
        private const int AttachRWAddr = 0x4DFA00;
        private const int AttachAddr = 0x4DFA40;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _MatThisVoid(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _MatThisFloat(IntPtr _this, float value);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _MatThisThreeFloats(IntPtr _this, float x, float y, float z);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _MatThisPtrVoid(IntPtr _this, IntPtr pointer);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _MatThisPtrU1Void(IntPtr _this, IntPtr pointer,
            [MarshalAs(UnmanagedType.U1)] bool deleteOnDetach);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _MatThisMatVoid(IntPtr _this, IntPtr source);

        private bool IsValid
        {
            get { return Memory.IsValidPointer(BaseAddress, 0x48, 1); }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        /// <summary><c>CMatrix::GetPosition()</c>: matrix translation (pos, 0x30).</summary>
        public CVector GetPosition()
        {
            return IsValid ? Memory.ReadVector(BaseAddress + 0x30) : default(CVector);
        }

        /// <summary><c>CMatrix::GetRight()</c>: right axis (0x0).</summary>
        public CVector GetRight()
        {
            return IsValid ? Memory.ReadVector(BaseAddress + 0x0) : default(CVector);
        }

        /// <summary><c>CMatrix::GetForward()</c>: plugin-sdk <c>up</c> field (0x10).</summary>
        public CVector GetForward()
        {
            return IsValid ? Memory.ReadVector(BaseAddress + 0x10) : default(CVector);
        }

        /// <summary><c>CMatrix::GetUp()</c>: plugin-sdk <c>at</c> field (0x20).</summary>
        public CVector GetUp()
        {
            return IsValid ? Memory.ReadVector(BaseAddress + 0x20) : default(CVector);
        }

        /// <summary><c>CMatrix::Translate</c> (inline): adds to pos.</summary>
        public void Translate(float x, float y, float z)
        {
            if (!IsValid || !IsFinite(x) || !IsFinite(y) || !IsFinite(z))
                return;
            CVector position = Memory.ReadVector(BaseAddress + 0x30);
            position.X += x;
            position.Y += y;
            position.Z += z;
            Memory.WriteVector(BaseAddress + 0x30, position);
        }

        /// <summary><c>CMatrix::Rotate</c> (0x4DEBA0).</summary>
        public void Rotate(float x, float y, float z)
        {
            if (!IsValid || !IsFinite(x) || !IsFinite(y) || !IsFinite(z))
                return;
            Memory.CallFunction<_MatThisThreeFloats>(RotateAddr)((IntPtr)BaseAddress, x, y, z);
        }

        /// <summary><c>CMatrix::RotateX</c> (0x4DF110).</summary>
        public void RotateX(float angle)
        {
            if (IsValid && IsFinite(angle)) Memory.CallFunction<_MatThisFloat>(RotateXAddr)((IntPtr)BaseAddress, angle);
        }

        /// <summary><c>CMatrix::RotateY</c> (0x4DEFE0).</summary>
        public void RotateY(float angle)
        {
            if (IsValid && IsFinite(angle)) Memory.CallFunction<_MatThisFloat>(RotateYAddr)((IntPtr)BaseAddress, angle);
        }

        /// <summary><c>CMatrix::RotateZ</c> (0x4DEEB0).</summary>
        public void RotateZ(float angle)
        {
            if (IsValid && IsFinite(angle)) Memory.CallFunction<_MatThisFloat>(RotateZAddr)((IntPtr)BaseAddress, angle);
        }

        /// <summary><c>CMatrix::SetRotate</c> (0x4DF240).</summary>
        public void SetRotate(float x, float y, float z)
        {
            if (!IsValid || !IsFinite(x) || !IsFinite(y) || !IsFinite(z))
                return;
            Memory.CallFunction<_MatThisThreeFloats>(SetRotateAddr)((IntPtr)BaseAddress, x, y, z);
        }

        /// <summary><c>CMatrix::SetRotateX</c> (0x4DF4F0).</summary>
        public void SetRotateX(float angle)
        {
            if (IsValid && IsFinite(angle)) Memory.CallFunction<_MatThisFloat>(SetRotateXAddr)((IntPtr)BaseAddress, angle);
        }

        /// <summary><c>CMatrix::SetRotateY</c> (0x4DF450).</summary>
        public void SetRotateY(float angle)
        {
            if (IsValid && IsFinite(angle)) Memory.CallFunction<_MatThisFloat>(SetRotateYAddr)((IntPtr)BaseAddress, angle);
        }

        /// <summary><c>CMatrix::SetRotateZ</c> (0x4DF3B0).</summary>
        public void SetRotateZ(float angle)
        {
            if (IsValid && IsFinite(angle)) Memory.CallFunction<_MatThisFloat>(SetRotateZAddr)((IntPtr)BaseAddress, angle);
        }

        /// <summary><c>CMatrix::SetRotateXOnly</c> (0x4DF620).</summary>
        public void SetRotateXOnly(float angle)
        {
            if (IsValid && IsFinite(angle)) Memory.CallFunction<_MatThisFloat>(SetRotateXOnlyAddr)((IntPtr)BaseAddress, angle);
        }

        /// <summary><c>CMatrix::SetRotateZOnly</c> (0x4DF590).</summary>
        public void SetRotateZOnly(float angle)
        {
            if (IsValid && IsFinite(angle)) Memory.CallFunction<_MatThisFloat>(SetRotateZOnlyAddr)((IntPtr)BaseAddress, angle);
        }

        /// <summary>
        /// <c>CMatrix::SetRotateYOnly</c> (inline in the header, ported verbatim). Writes
        /// right/up(0x10)/at(0x20) with the sine/cosine rotation around Y.
        /// </summary>
        public void SetRotateYOnly(float angle)
        {
            if (!IsValid || !IsFinite(angle))
                return;
            float cos = (float)Math.Cos(angle);
            float sin = (float)Math.Sin(angle);
            CVector right = Memory.ReadVector(BaseAddress + 0x0);
            CVector up = Memory.ReadVector(BaseAddress + 0x10);
            CVector at = Memory.ReadVector(BaseAddress + 0x20);
            right.Y = 0f;
            up.X = 0f;
            up.Y = 1f;
            up.Z = 0f;
            at.Y = 0f;
            right.X = cos;
            right.Z = -sin;
            at.X = sin;
            at.Z = cos;
            Memory.WriteVector(BaseAddress + 0x0, right);
            Memory.WriteVector(BaseAddress + 0x10, up);
            Memory.WriteVector(BaseAddress + 0x20, at);
        }

        /// <summary><c>CMatrix::SetTranslateOnly</c> (0x4DF6B0).</summary>
        public void SetTranslateOnly(float x, float y, float z)
        {
            if (!IsValid || !IsFinite(x) || !IsFinite(y) || !IsFinite(z))
                return;
            Memory.CallFunction<_MatThisThreeFloats>(SetTranslateOnlyAddr)((IntPtr)BaseAddress, x, y, z);
        }

        /// <summary><c>CMatrix::SetTranslate</c> (0x4DF6D0).</summary>
        public void SetTranslate(float x, float y, float z)
        {
            if (!IsValid || !IsFinite(x) || !IsFinite(y) || !IsFinite(z))
                return;
            Memory.CallFunction<_MatThisThreeFloats>(SetTranslateAddr)((IntPtr)BaseAddress, x, y, z);
        }

        /// <summary><c>CMatrix::SetScale</c> (0x4DF730).</summary>
        public void SetScale(float factor)
        {
            if (IsValid && IsFinite(factor)) Memory.CallFunction<_MatThisFloat>(SetScaleAddr)((IntPtr)BaseAddress, factor);
        }

        /// <summary><c>CMatrix::ResetOrientation</c> (0x4DF780).</summary>
        public void ResetOrientation()
        {
            if (IsValid) Memory.CallFunction<_MatThisVoid>(ResetOrientationAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CMatrix::SetUnity</c> (0x4DF7C0).</summary>
        public void SetUnity()
        {
            if (IsValid) Memory.CallFunction<_MatThisVoid>(SetUnityAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CMatrix::Reorthogonalise</c> (0x4DEA30).</summary>
        public void Reorthogonalise()
        {
            if (IsValid) Memory.CallFunction<_MatThisVoid>(ReorthogonaliseAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CMatrix::CopyOnlyMatrix</c> (0x4DF8A0).</summary>
        public void CopyOnlyMatrix(CMatrix source)
        {
            if (!IsValid || source == null || !Memory.IsValidPointer(source.BaseAddress, 0x48, 1))
                return;
            Memory.CallFunction<_MatThisMatVoid>(CopyOnlyMatrixAddr)((IntPtr)BaseAddress, (IntPtr)source.BaseAddress);
        }

        /// <summary><c>CMatrix::CopyToRwMatrix</c> (0x4DE960).</summary>
        public void CopyToRwMatrix(IntPtr rwMatrix)
        {
            if (!IsValid || rwMatrix == IntPtr.Zero || !Memory.IsReadable(rwMatrix, 0x40))
                return;
            Memory.CallFunction<_MatThisPtrVoid>(CopyToRwMatrixAddr)((IntPtr)BaseAddress, rwMatrix);
        }

        /// <summary><c>CMatrix::Update</c> (0x4DF970).</summary>
        public void Update()
        {
            if (IsValid) Memory.CallFunction<_MatThisVoid>(UpdateAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CMatrix::Detach</c> (0x4DF9E0).</summary>
        public void Detach()
        {
            if (IsValid) Memory.CallFunction<_MatThisVoid>(DetachAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CMatrix::Attach</c> (0x4DFA40).</summary>
        public void Attach(IntPtr rwMatrix, bool deleteOnDetach)
        {
            if (!IsValid || rwMatrix == IntPtr.Zero || !Memory.IsReadable(rwMatrix, 0x40))
                return;
            Memory.CallFunction<_MatThisPtrU1Void>(AttachAddr)((IntPtr)BaseAddress, rwMatrix, deleteOnDetach);
        }

        /// <summary><c>CMatrix::AttachRW</c> (0x4DFA00).</summary>
        public void AttachRW(IntPtr rwMatrix, bool deleteOnDetach)
        {
            if (!IsValid || rwMatrix == IntPtr.Zero || !Memory.IsReadable(rwMatrix, 0x40))
                return;
            Memory.CallFunction<_MatThisPtrU1Void>(AttachRWAddr)((IntPtr)BaseAddress, rwMatrix, deleteOnDetach);
        }

        /// <summary>
        /// Managed equivalent of <c>CMatrix::operator*(CMatrix const&amp;, CVector const&amp;)</c>
        /// (0x4DFF20) / <c>CVector::FromMultiply</c>: full point transform (3x3 + translation),
        /// matching the order right, up(0x10), at(0x20), pos(0x30).
        /// </summary>
        public CVector TransformPoint(CVector point)
        {
            if (!IsValid)
                return default(CVector);
            CVector right = Memory.ReadVector(BaseAddress + 0x0);
            CVector up = Memory.ReadVector(BaseAddress + 0x10);
            CVector at = Memory.ReadVector(BaseAddress + 0x20);
            CVector pos = Memory.ReadVector(BaseAddress + 0x30);
            return new CVector(
                right.X * point.X + up.X * point.Y + at.X * point.Z + pos.X,
                right.Y * point.X + up.Y * point.Y + at.Y * point.Z + pos.Y,
                right.Z * point.X + up.Z * point.Y + at.Z * point.Z + pos.Z);
        }

        /// <summary>Managed equivalent of <c>Multiply3x3(CMatrix const&amp;, CVector const&amp;)</c> (0x4E0030).</summary>
        public CVector Multiply3x3(CVector vector)
        {
            if (!IsValid)
                return default(CVector);
            CVector right = Memory.ReadVector(BaseAddress + 0x0);
            CVector up = Memory.ReadVector(BaseAddress + 0x10);
            CVector at = Memory.ReadVector(BaseAddress + 0x20);
            return new CVector(
                right.X * vector.X + up.X * vector.Y + at.X * vector.Z,
                right.Y * vector.X + up.Y * vector.Y + at.Y * vector.Z,
                right.Z * vector.X + up.Z * vector.Y + at.Z * vector.Z);
        }
    }
}
