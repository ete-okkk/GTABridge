using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTASDK.ViceCity
{
    /// <summary>
    /// Wrapper for CTheScripts (Vice City 1.0 EN).
    /// Provides access to globals, locals, active script threads, and script creation.
    /// </summary>
    public static class CTheScripts
    {
        // Addresses from plugin-sdk (VC 1.0 EN)
        private const int ScriptSpaceAddr = 0x821280;
        private const int ScriptSpaceSize = 260512;
        private const int ScriptParamsAddr = 0x7D7438;
        private const int PActiveScriptsAddr = 0x975338;
        private const int ScriptsArrayAddr = 0x7DFC40; // CRunningScript[128]
        private const int ScriptSize = 0x88;
        private const int MaxScripts = 128;

        private const int StartNewScriptAddr = 0x450270;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _StartNewScript(int scriptIpOffset);
        private static readonly _StartNewScript _startNewScript = Memory.CallFunction<_StartNewScript>(StartNewScriptAddr);

        /// <summary>Base address of ScriptSpace (globals + script bytecode).</summary>
        public static int ScriptSpaceBase => ScriptSpaceAddr;

        /// <summary>Total size of ScriptSpace in bytes.</summary>
        public static int ScriptSpaceLength => ScriptSpaceSize;

        /// <summary>Direct read/write access to global variables (int32) in ScriptSpace.
        /// Index is the 16-bit offset used by SCM tag 2 (global var).</summary>
        public static int Globals(int index)
        {
            if (index < 0 || index + 3 >= ScriptSpaceSize)
                throw new ArgumentOutOfRangeException(nameof(index));
            return Memory.ReadInt32(ScriptSpaceAddr + index);
        }

        /// <summary>Write a global variable (int32).</summary>
        public static void Globals(int index, int value)
        {
            if (index < 0 || index + 3 >= ScriptSpaceSize)
                throw new ArgumentOutOfRangeException(nameof(index));
            Memory.WriteInt32(ScriptSpaceAddr + index, value);
        }

        /// <summary>Read global as float.</summary>
        public static float GlobalsFloat(int index)
        {
            if (index < 0 || index + 3 >= ScriptSpaceSize)
                throw new ArgumentOutOfRangeException(nameof(index));
            return Memory.ReadFloat(ScriptSpaceAddr + index);
        }

        /// <summary>Write global as float.</summary>
        public static void GlobalsFloat(int index, float value)
        {
            if (index < 0 || index + 3 >= ScriptSpaceSize)
                throw new ArgumentOutOfRangeException(nameof(index));
            Memory.WriteFloat(ScriptSpaceAddr + index, value);
        }

        /// <summary>Read a local variable from a running script (tag 3: index into m_aLocalVars[16]).</summary>
        public static int Locals(CRunningScript script, int index)
        {
            if (index < 0 || index >= 16)
                throw new ArgumentOutOfRangeException(nameof(index), "LocalVar index must be 0..15");
            // m_aLocalVars at offset 0x30, each is 4 bytes (tScriptParam)
            return Memory.ReadInt32(script.BaseAddress + 0x30 + index * 4);
        }

        /// <summary>Write a local variable in a running script.</summary>
        public static void Locals(CRunningScript script, int index, int value)
        {
            if (index < 0 || index >= 16)
                throw new ArgumentOutOfRangeException(nameof(index), "LocalVar index must be 0..15");
            Memory.WriteInt32(script.BaseAddress + 0x30 + index * 4, value);
        }

        /// <summary>Read local as float.</summary>
        public static float LocalsFloat(CRunningScript script, int index)
        {
            if (index < 0 || index >= 16)
                throw new ArgumentOutOfRangeException(nameof(index));
            return Memory.ReadFloat(script.BaseAddress + 0x30 + index * 4);
        }

        /// <summary>Write local as float.</summary>
        public static void LocalsFloat(CRunningScript script, int index, float value)
        {
            if (index < 0 || index >= 16)
                throw new ArgumentOutOfRangeException(nameof(index));
            Memory.WriteFloat(script.BaseAddress + 0x30 + index * 4, value);
        }

        /// <summary>Start a new script at the given IP offset (relative to ScriptSpaceBase).
        /// Returns the created CRunningScript instance, or null on failure.</summary>
        public static CRunningScript StartNewScript(int scriptIpOffset)
        {
            IntPtr result = _startNewScript(scriptIpOffset);
            if (result == IntPtr.Zero) return null;
            return new CRunningScript(result);
        }

        /// <summary>Start a new script from a named label in the currently loaded SCM.
        /// The label must be a valid script entry point (e.g. a mission or external script).</summary>
        public static CRunningScript StartNewScript(string scriptName)
        {
            // ScriptSpace contains the main.scm bytecode. External scripts are loaded separately.
            // For main.scm labels, you'd need to parse the SCM to find the IP.
            // This is a placeholder for the common case: start at a known offset.
            throw new NotImplementedException("Use StartNewScript(int ipOffset) with a known offset, or parse the SCM for labels.");
        }

        /// <summary>Get the head of the active scripts linked list (pActiveScripts).</summary>
        public static CRunningScript ActiveScriptsHead
        {
            get
            {
                try
                {
                    int ptr = Memory.ReadInt32(PActiveScriptsAddr);
                    // Validate pointer: non-zero, aligned, in reasonable range (avoid kernel space > 0x7FFFFFFF)
                    if (ptr == 0 || ptr < 0x10000 || ptr > 0x7FFFFFFF || (ptr & 3) != 0)
                        return null;
                    return new CRunningScript((IntPtr)ptr);
                }
                catch
                {
                    return null;
                }
            }
        }

        /// <summary>Iterate all active scripts in the linked list.</summary>
        public static IEnumerable<CRunningScript> ActiveScripts()
        {
            var current = ActiveScriptsHead;
            var visited = new HashSet<int>();
            while (current != null)
            {
                // Detect cycles
                if (!visited.Add(current.BaseAddress))
                    break;
                yield return current;
                current = current.Next;
            }
        }

        /// <summary>Get the static script pool array (128 slots).</summary>
        public static CRunningScript GetScriptSlot(int index)
        {
            if (index < 0 || index >= MaxScripts)
                throw new ArgumentOutOfRangeException(nameof(index));
            int addr = ScriptsArrayAddr + index * ScriptSize;
            // Check if active (m_bIsActive at 0x78)
            if (Memory.Read1bBool(addr + 0x78))
                return new CRunningScript((IntPtr)addr);
            return null;
        }

        /// <summary>Iterate all 128 script slots (active or not).</summary>
        public static IEnumerable<CRunningScript> AllScriptSlots()
        {
            for (int i = 0; i < MaxScripts; i++)
            {
                var s = GetScriptSlot(i);
                if (s != null) yield return s;
            }
        }

        /// <summary>Number of active scripts (traverses linked list).</summary>
        public static int ActiveScriptCount
        {
            get
            {
                int count = 0;
                var current = ActiveScriptsHead;
                var visited = new HashSet<int>();
                while (current != null)
                {
                    if (!visited.Add(current.BaseAddress))
                        break;
                    count++;
                    current = current.Next;
                }
                return count;
            }
        }

        /// <summary>Read a null-terminated string from ScriptSpace at the given offset.</summary>
        public static string ReadStringFromScriptSpace(int offset, uint maxLength = 256)
        {
            if (offset < 0 || offset >= ScriptSpaceSize)
                throw new ArgumentOutOfRangeException(nameof(offset));
            return Memory.ReadString(ScriptSpaceAddr + offset, maxLength);
        }

        /// <summary>Write a null-terminated string to ScriptSpace at the given offset.</summary>
        public static void WriteStringToScriptSpace(int offset, string value, uint maxLength = 256)
        {
            if (offset < 0 || offset >= ScriptSpaceSize)
                throw new ArgumentOutOfRangeException(nameof(offset));
            Memory.WriteString(ScriptSpaceAddr + offset, value, maxLength);
        }
    }
}