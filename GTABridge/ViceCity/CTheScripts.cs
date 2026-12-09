using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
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

        // Created on first use, not in a field initializer. A field initializer runs as soon as
        // the type is touched, and Marshal.GetDelegateForFunctionPointer against an address of
        // gta-vc.exe faults in a process without the game behind it (the test host, the Studio,
        // the preview): ScriptGlobals.IsValidSlot only needs ScriptSpaceLength, but that access
        // initialized the whole type. Lazy keeps the class safe to touch outside the game.
        private static _StartNewScript _startNewScript;

        private static _StartNewScript StartNewScriptFunction
        {
            get
            {
                _StartNewScript function = _startNewScript;
                if (function == null)
                {
                    function = Memory.CallFunction<_StartNewScript>(StartNewScriptAddr);
                    _startNewScript = function;
                }

                return function;
            }
        }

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
            IntPtr result = StartNewScriptFunction(scriptIpOffset);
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
                int ptr;
                return Memory.TryReadPointer(PActiveScriptsAddr, CRunningScript._Size, out ptr)
                    ? new CRunningScript((IntPtr)ptr)
                    : null;
            }
        }

        /// <summary>
        /// Iterate all active scripts in the linked list. The traversal validates every node and
        /// stops on a corrupt pointer, a cycle or <see cref="Memory.DefaultMaxListNodes"/>.
        /// </summary>
        public static IEnumerable<CRunningScript> ActiveScripts()
        {
            int head;
            if (!Memory.TryReadPointer(PActiveScriptsAddr, CRunningScript._Size, out head))
                yield break;

            // m_pNext @0x0 is the link the game uses (plugin-sdk CRunningScript.m_pNext).
            foreach (int address in Memory.WalkLinkedList(head, CRunningScript._Size, 0x0))
                yield return new CRunningScript((IntPtr)address);
        }

        /// <summary>Get the static script pool array (128 slots).</summary>
        public static CRunningScript GetScriptSlot(int index)
        {
            if (index < 0 || index >= MaxScripts)
                throw new ArgumentOutOfRangeException(nameof(index));
            int addr = ScriptsArrayAddr + index * ScriptSize;
            // Check if active (m_bIsActive at 0x78)
            if (Memory.IsReadable(addr + 0x78, 1) && Memory.Read1bBool(addr + 0x78))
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

        /// <summary>Number of active scripts (traverses the validated linked list).</summary>
        public static int ActiveScriptCount
        {
            get
            {
                int count = 0;
                foreach (CRunningScript _ in ActiveScripts())
                    count++;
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