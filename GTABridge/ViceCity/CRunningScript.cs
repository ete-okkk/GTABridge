using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace GTABridge.ViceCity
{
    public class CRunningScript
    {
        /// <summary>Size of a CRunningScript instance (plugin-sdk <c>VALIDATE_SIZE</c>).</summary>
        public const int _Size = 0x88;

        public int BaseAddress;

        public CRunningScript(IntPtr Address) => BaseAddress = Address.ToInt32();

        /// <summary>True when this script address passes the pointer checks (size 0x88 readable).</summary>
        public bool IsValid
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.IsValidPointer(BaseAddress, _Size);
        }

        public CRunningScript Next
        {
            get
            {
                int ptr;
                if (!Memory.TryReadPointer(BaseAddress + 0x0, _Size, out ptr) || ptr == BaseAddress)
                    return null;
                return new CRunningScript((IntPtr)ptr);
            }
        }
        public CRunningScript Previous
        {
            get
            {
                int ptr;
                if (!Memory.TryReadPointer(BaseAddress + 0x4, _Size, out ptr) || ptr == BaseAddress)
                    return null;
                return new CRunningScript((IntPtr)ptr);
            }
        }


        public string Name
        {
            // 8 bytes: 7 characters plus the null terminator.
            get
            {
                int nameAddr = BaseAddress + 0x8;
                return Memory.IsReadable(nameAddr, 8) ? Memory.ReadString(nameAddr, 7) : "<invalid>";
            }
            set
            {
                if (Memory.IsReadable(BaseAddress + 0x8, 8))
                    Memory.WriteString(BaseAddress + 0x8, value, 8);
            }
        }

        public int IP
        {
            get => Memory.ReadInt32(BaseAddress + 0x10);
            set => Memory.WriteInt32(BaseAddress + 0x10, value);
        }

        public bool IsActive
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + 0x0078);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + 0x0078, value);
        }
        public bool CondResult
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + 0x0079);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + 0x0079, value);
        }
        public bool UseMissionCleanup
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + 0x007A);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + 0x007A, value);
        }
        public bool Awake
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + 0x007B);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + 0x007B, value);
        }
        public int WakeTime
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + 0x007C);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + 0x007C, value);
        }
        public short LogicalOp
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + 0x0080);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + 0x0080, value);
        }
        public bool NotFlag
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + 0x0082);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + 0x0082, value);
        }
        public bool WastedBustedCheck
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + 0x0083);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + 0x0083, value);
        }
        public bool WastedOrBusted
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + 0x0084);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + 0x0084, value);
        }
        public bool IsMission
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + 0x0085);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + 0x0085, value);
        }

        // m_aLocalVars at offset 0x30, 16 elements of 4 bytes each (tScriptParam)
        public int LocalVar(int index)
        {
            if (index < 0 || index >= 16) throw new ArgumentOutOfRangeException(nameof(index), "0..15");
            return Memory.ReadInt32(BaseAddress + 0x30 + index * 4);
        }
        public void LocalVar(int index, int value)
        {
            if (index < 0 || index >= 16) throw new ArgumentOutOfRangeException(nameof(index), "0..15");
            Memory.WriteInt32(BaseAddress + 0x30 + index * 4, value);
        }
        public float LocalVarFloat(int index)
        {
            if (index < 0 || index >= 16) throw new ArgumentOutOfRangeException(nameof(index), "0..15");
            return Memory.ReadFloat(BaseAddress + 0x30 + index * 4);
        }
        public void LocalVarFloat(int index, float value)
        {
            if (index < 0 || index >= 16) throw new ArgumentOutOfRangeException(nameof(index), "0..15");
            Memory.WriteFloat(BaseAddress + 0x30 + index * 4, value);
        }

        /// <summary>All 16 local variables as int32 (read-only snapshot).</summary>
        public int[] LocalVars
        {
            get
            {
                var arr = new int[16];
                for (int i = 0; i < 16; i++) arr[i] = LocalVar(i);
                return arr;
            }
        }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void _ProcessOneCommand(IntPtr _this);
        public void ProcessOneCommand()
        {
            if (!IsValid) return;
            Memory.CallFunction<_ProcessOneCommand>(0x44FBE0)((IntPtr)BaseAddress);
        }

        // --- Missing CRunningScript helpers (plugin-sdk CRunningScript.cpp, VC 1.0 EN) ---

        private const int InitAddr = 0x450CF0;
        private const int CollectParametersAddr = 0x451010;
        private const int UpdateCompareFlagAddr = 0x463F00;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _RunThisVoid(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _RunCollectFn(IntPtr _this, IntPtr args, short count);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _RunUpdateCompareFn(IntPtr _this, byte flag);

        /// <summary><c>CRunningScript::Init</c> (0x450CF0).</summary>
        public void Init()
        {
            if (!IsValid) return;
            Memory.CallFunction<_RunThisVoid>(InitAddr)((IntPtr)BaseAddress);
        }

        /// <summary>
        /// <c>CRunningScript::CollectParameters</c> (0x451010). Writes <paramref name="count"/>
        /// 32-bit parameters to the native buffer <paramref name="args"/>.
        /// </summary>
        public void CollectParameters(IntPtr args, short count)
        {
            if (!IsValid || args == IntPtr.Zero || count <= 0)
                return;
            int bytes = count * 4;
            if (!Memory.IsReadable(args, bytes))
                return;
            Memory.CallFunction<_RunCollectFn>(CollectParametersAddr)(
                (IntPtr)BaseAddress, args, count);
        }

        /// <summary>Convenience overload of <see cref="CollectParameters(IntPtr, short)"/>.</summary>
        public int[] CollectParameters(short count)
        {
            if (!IsValid || count <= 0)
                return new int[0];
            IntPtr buffer = Memory.Allocate((uint)(count * 4));
            try
            {
                Memory.ZeroMemory(buffer, (uint)(count * 4));
                CollectParameters(buffer, count);
                int[] result = new int[count];
                for (int i = 0; i < count; i++)
                    result[i] = Memory.ReadInt32(buffer.ToInt32() + i * 4);
                return result;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary><c>CRunningScript::UpdateCompareFlag</c> (0x463F00).</summary>
        public void UpdateCompareFlag(byte flag)
        {
            if (!IsValid) return;
            Memory.CallFunction<_RunUpdateCompareFn>(UpdateCompareFlagAddr)(
                (IntPtr)BaseAddress, flag);
        }

        /// <summary>Convenience overload: true = 1, false = 0.</summary>
        public void UpdateCompareFlag(bool flag)
        {
            UpdateCompareFlag(flag ? (byte)1 : (byte)0);
        }

        /// <summary><c>CRunningScript::GetScriptSpaceBase</c> (inline): ScriptSpace base.</summary>
        public static IntPtr GetScriptSpaceBase()
        {
            return (IntPtr)CTheScripts.ScriptSpaceBase;
        }
    }
}
