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
        private const int StartTestScriptAddr = 0x44FE60;
        private const int IsPlayerOnAMissionAddr = 0x44FE30;
        private const int IsPlayerStoppedAddr = 0x45ED50;
        private const int IsVehicleStoppedAddr = 0x45ED20;
        private const int CleanUpThisPedAddr = 0x45EB10;
        private const int CleanUpThisVehicleAddr = 0x45EAD0;
        private const int CleanUpThisObjectAddr = 0x45EA80;
        private const int ClearSpaceForMissionEntityAddr = 0x45F180;
        private const int ProcessAddr = 0x44FED0;
        private const int DrawScriptSpheresAddr = 0x458E50;
        private const int UndoBuildingSwapsAddr = 0x458CC0;
        private const int UndoEntityInvisibilitySettingsAddr = 0x458C90;
        private const int UpdateObjectIndicesAddr = 0x45E820;
        private const int RemoveScriptTextureDictionaryAddr = 0x450C80;
        private const int RemoveThisPedAddr = 0x45EC70;
        private const int InitAddr = 0x450330;
        private const int ReadMultiScriptFileOffsetsFromScriptAddr = 0x45E530;
        private const int ReadObjectNamesFromScriptAddr = 0x45E910;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _StartNewScript(int scriptIpOffset);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _CdeclPtr();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _CdeclBool();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _CdeclPtrBool(IntPtr pointer);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _CdeclPtrVoid(IntPtr pointer);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _CdeclRefVectorPtrVoid(ref CVector position, IntPtr entity);

        // Created on first use, not in a field initializer. A field initializer runs as soon as
        // the type is touched, and Marshal.GetDelegateForFunctionPointer against an address of
        // gta-vc.exe faults in a process without the game behind it (the test host, the Studio,
        // the preview): ScriptGlobals.IsValidSlot only needs ScriptSpaceLength, but that access
        // initialized the whole type. Lazy keeps the class safe to touch outside the game.
        private static _StartNewScript _startNewScript;
        private static _CdeclPtr _startTestScript;
        private static _CdeclBool _isPlayerOnAMission;
        private static _CdeclPtrBool _isPlayerStopped;
        private static _CdeclPtrBool _isVehicleStopped;
        private static _CdeclPtrVoid _cleanUpThisPed;
        private static _CdeclPtrVoid _cleanUpThisVehicle;
        private static _CdeclPtrVoid _cleanUpThisObject;
        private static _CdeclPtrVoid _removeThisPed;
        private static _CdeclRefVectorPtrVoid _clearSpaceForMissionEntity;
        private static _CdeclVoidLazy _process;
        private static _CdeclVoidLazy _drawScriptSpheres;
        private static _CdeclVoidLazy _undoBuildingSwaps;
        private static _CdeclVoidLazy _undoEntityInvisibilitySettings;
        private static _CdeclVoidLazy _updateObjectIndices;
        private static _CdeclVoidLazy _removeScriptTextureDictionary;
        private static _CdeclVoidLazy _init;
        private static _CdeclVoidLazy _readMultiScriptFileOffsetsFromScript;
        private static _CdeclVoidLazy _readObjectNamesFromScript;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _CdeclVoidLazy();

        private static T Lazy<T>(ref T field, int address) where T : Delegate
        {
            T function = field;
            if (function == null)
            {
                function = Memory.CallFunction<T>(address);
                field = function;
            }
            return function;
        }

        private static _StartNewScript StartNewScriptFunction
        {
            get { return Lazy(ref _startNewScript, StartNewScriptAddr); }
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
            if (scriptIpOffset < 0 || scriptIpOffset >= ScriptSpaceSize)
                throw new ArgumentOutOfRangeException(nameof(scriptIpOffset),
                    "The offset must be inside ScriptSpace (0..ScriptSpaceLength-1).");
            IntPtr result = StartNewScriptFunction(scriptIpOffset);
            if (result == IntPtr.Zero) return null;
            return new CRunningScript(result);
        }

        /// <summary>
        /// Named entry points are not available in Vice City: the loaded <c>main.scm</c> only
        /// carries byte offsets (<c>MultiScriptArray</c>) and <c>CRunningScript::Init</c> stores
        /// no label name (the engine's script names are empty). Use <see cref="StartNewScript(int)"/>
        /// with a known offset or <see cref="StartTestScript"/>.
        /// </summary>
        public static CRunningScript StartNewScript(string scriptName)
        {
            throw new NotSupportedException(
                "CTheScripts.StartNewScript(string): Vice City script entry points have no " +
                "names loaded by the engine. Use StartNewScript(int ipOffset) with a known " +
                "offset, or StartTestScript().");
        }

        /// <summary><c>CTheScripts::StartTestScript</c> (0x44FE60).</summary>
        public static CRunningScript StartTestScript()
        {
            IntPtr result = Lazy(ref _startTestScript, StartTestScriptAddr)();
            return result == IntPtr.Zero ? null : new CRunningScript(result);
        }

        /// <summary><c>CTheScripts::IsPlayerOnAMission</c> (0x44FE30).</summary>
        public static bool IsPlayerOnAMission()
        {
            return Lazy(ref _isPlayerOnAMission, IsPlayerOnAMissionAddr)();
        }

        /// <summary><c>CTheScripts::IsPlayerStopped</c> (0x45ED50).</summary>
        public static bool IsPlayerStopped(CPlayerInfo playerInfo)
        {
            if (playerInfo == null ||
                !Memory.IsValidPointer(playerInfo.BaseAddress, 0x170, 1))
                return false;
            return Lazy(ref _isPlayerStopped, IsPlayerStoppedAddr)((IntPtr)playerInfo.BaseAddress);
        }

        /// <summary><c>CTheScripts::IsVehicleStopped</c> (0x45ED20).</summary>
        public static bool IsVehicleStopped(CVehicle vehicle)
        {
            if (vehicle == null || !vehicle.IsValid)
                return false;
            return Lazy(ref _isVehicleStopped, IsVehicleStoppedAddr)((IntPtr)vehicle.BaseAddress);
        }

        /// <summary><c>CTheScripts::CleanUpThisPed</c> (0x45EB10).</summary>
        public static void CleanUpThisPed(CPed ped)
        {
            if (ped == null || !ped.IsValid)
                return;
            Lazy(ref _cleanUpThisPed, CleanUpThisPedAddr)((IntPtr)ped.BaseAddress);
        }

        /// <summary><c>CTheScripts::CleanUpThisVehicle</c> (0x45EAD0).</summary>
        public static void CleanUpThisVehicle(CVehicle vehicle)
        {
            if (vehicle == null || !vehicle.IsValid)
                return;
            Lazy(ref _cleanUpThisVehicle, CleanUpThisVehicleAddr)((IntPtr)vehicle.BaseAddress);
        }

        /// <summary><c>CTheScripts::CleanUpThisObject</c> (0x45EA80).</summary>
        public static void CleanUpThisObject(CObject mapObject)
        {
            if (mapObject == null || !mapObject.IsValid)
                return;
            Lazy(ref _cleanUpThisObject, CleanUpThisObjectAddr)((IntPtr)mapObject.BaseAddress);
        }

        /// <summary><c>CTheScripts::RemoveThisPed</c> (0x45EC70).</summary>
        public static void RemoveThisPed(CPed ped)
        {
            if (ped == null || !ped.IsValid)
                return;
            Lazy(ref _removeThisPed, RemoveThisPedAddr)((IntPtr)ped.BaseAddress);
        }

        /// <summary><c>CTheScripts::ClearSpaceForMissionEntity</c> (0x45F180).</summary>
        public static void ClearSpaceForMissionEntity(ref CVector position, CEntity entity)
        {
            if (entity == null || !entity.IsValid)
                return;
            if (float.IsNaN(position.X) || float.IsNaN(position.Y) || float.IsNaN(position.Z) ||
                float.IsInfinity(position.X) || float.IsInfinity(position.Y) || float.IsInfinity(position.Z))
                return;
            Lazy(ref _clearSpaceForMissionEntity, ClearSpaceForMissionEntityAddr)(
                ref position, (IntPtr)entity.BaseAddress);
        }

        /// <summary>Convenience overload of <see cref="ClearSpaceForMissionEntity(ref CVector, CEntity)"/>.</summary>
        public static void ClearSpaceForMissionEntity(CVector position, CEntity entity)
        {
            ClearSpaceForMissionEntity(ref position, entity);
        }

        /// <summary><c>CTheScripts::Process</c> (0x44FED0).</summary>
        public static void Process()
        {
            Lazy(ref _process, ProcessAddr)();
        }

        /// <summary><c>CTheScripts::DrawScriptSpheres</c> (0x458E50).</summary>
        public static void DrawScriptSpheres()
        {
            Lazy(ref _drawScriptSpheres, DrawScriptSpheresAddr)();
        }

        /// <summary><c>CTheScripts::UndoBuildingSwaps</c> (0x458CC0).</summary>
        public static void UndoBuildingSwaps()
        {
            Lazy(ref _undoBuildingSwaps, UndoBuildingSwapsAddr)();
        }

        /// <summary><c>CTheScripts::UndoEntityInvisibilitySettings</c> (0x458C90).</summary>
        public static void UndoEntityInvisibilitySettings()
        {
            Lazy(ref _undoEntityInvisibilitySettings, UndoEntityInvisibilitySettingsAddr)();
        }

        /// <summary><c>CTheScripts::UpdateObjectIndices</c> (0x45E820).</summary>
        public static void UpdateObjectIndices()
        {
            Lazy(ref _updateObjectIndices, UpdateObjectIndicesAddr)();
        }

        /// <summary><c>CTheScripts::RemoveScriptTextureDictionary</c> (0x450C80).</summary>
        public static void RemoveScriptTextureDictionary()
        {
            Lazy(ref _removeScriptTextureDictionary, RemoveScriptTextureDictionaryAddr)();
        }

        /// <summary><c>CTheScripts::Init</c> (0x450330).</summary>
        public static void Init()
        {
            Lazy(ref _init, InitAddr)();
        }

        /// <summary><c>CTheScripts::ReadMultiScriptFileOffsetsFromScript</c> (0x45E530).</summary>
        public static void ReadMultiScriptFileOffsetsFromScript()
        {
            Lazy(ref _readMultiScriptFileOffsetsFromScript, ReadMultiScriptFileOffsetsFromScriptAddr)();
        }

        /// <summary><c>CTheScripts::ReadObjectNamesFromScript</c> (0x45E910).</summary>
        public static void ReadObjectNamesFromScript()
        {
            Lazy(ref _readObjectNamesFromScript, ReadObjectNamesFromScriptAddr)();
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

        /// <summary>Wrap slot <paramref name="index"/> of the static script pool (128 slots), active or not.</summary>
        public static CRunningScript GetScriptSlot(int index)
        {
            if (index < 0 || index >= MaxScripts)
                throw new ArgumentOutOfRangeException(nameof(index));
            int addr = ScriptsArrayAddr + index * ScriptSize;
            // The pool holds 128 CRunningScript objects reused through a free list; free slots
            // are still valid memory, just with m_bIsActive false. Return the slot unconditionally
            // and let callers inspect IsActive.
            return Memory.IsValidPointer(addr, ScriptSize)
                ? new CRunningScript((IntPtr)addr)
                : null;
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