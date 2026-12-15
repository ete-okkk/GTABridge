using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>CAnimBlock wrapper (Vice City 1.0 EN). Size: 0x20 . Addresses/layout from plugin-sdk (CAnimBlock.h).</summary>
    public class CAnimBlock
    {
        public const uint _Size = 0x20;

        public int BaseAddress;

        public CAnimBlock(IntPtr address) => BaseAddress = address.ToInt32();
        public CAnimBlock(int address) => BaseAddress = address;

        public string Name => Memory.ReadString(BaseAddress + 0x0, 20);

        public bool Loaded
        {
            get => Memory.Read1bBool(BaseAddress + 0x14);
            set => Memory.Write1bBool(BaseAddress + 0x14, value);
        }

        public short Refs
        {
            get => Memory.ReadInt16(BaseAddress + 0x16);
            set => Memory.WriteInt16(BaseAddress + 0x16, value);
        }

        public int StartAnimation
        {
            get => Memory.ReadInt32(BaseAddress + 0x18);
            set => Memory.WriteInt32(BaseAddress + 0x18, value);
        }

        public int AnimationCount
        {
            get => Memory.ReadInt32(BaseAddress + 0x1C);
            set => Memory.WriteInt32(BaseAddress + 0x1C, value);
        }
    }

    /// <summary>CAnimBlendAssociation wrapper (Vice City 1.0 EN). Size: 0x3C . Addresses/layout from plugin-sdk (CAnimBlendAssociation.h).</summary>
    public class CAnimBlendAssociation
    {
        public const uint _Size = 0x3C;

        public int BaseAddress;

        public CAnimBlendAssociation(IntPtr address) => BaseAddress = address.ToInt32();
        public CAnimBlendAssociation(int address) => BaseAddress = address;

        public IntPtr Vtable => (IntPtr)Memory.ReadInt32(BaseAddress + 0x0);

        public ushort NumBlendNodes
        {
            get => Memory.ReadUInt16(BaseAddress + 0xC);
            set => Memory.WriteUInt16(BaseAddress + 0xC, value);
        }

        public ushort AnimGroup
        {
            get => Memory.ReadUInt16(BaseAddress + 0xE);
            set => Memory.WriteUInt16(BaseAddress + 0xE, value);
        }

        public IntPtr NodeArray => (IntPtr)Memory.ReadInt32(BaseAddress + 0x10);
        public IntPtr Hierarchy => (IntPtr)Memory.ReadInt32(BaseAddress + 0x14);

        public float BlendAmount
        {
            get => Memory.ReadFloat(BaseAddress + 0x18);
            set => Memory.WriteFloat(BaseAddress + 0x18, value);
        }

        public float BlendDelta
        {
            get => Memory.ReadFloat(BaseAddress + 0x1C);
            set => Memory.WriteFloat(BaseAddress + 0x1C, value);
        }

        public float CurrentTime
        {
            get => Memory.ReadFloat(BaseAddress + 0x20);
            set => Memory.WriteFloat(BaseAddress + 0x20, value);
        }

        public float Speed
        {
            get => Memory.ReadFloat(BaseAddress + 0x24);
            set => Memory.WriteFloat(BaseAddress + 0x24, value);
        }

        public float TimeStep
        {
            get => Memory.ReadFloat(BaseAddress + 0x28);
            set => Memory.WriteFloat(BaseAddress + 0x28, value);
        }

        public short AnimId
        {
            get => Memory.ReadInt16(BaseAddress + 0x2C);
            set => Memory.WriteInt16(BaseAddress + 0x2C, value);
        }

        public ushort Flags
        {
            get => Memory.ReadUInt16(BaseAddress + 0x2E);
            set => Memory.WriteUInt16(BaseAddress + 0x2E, value);
        }

        public int CallbackType
        {
            get => Memory.ReadInt32(BaseAddress + 0x30);
            set => Memory.WriteInt32(BaseAddress + 0x30, value);
        }

        public IntPtr CallbackData => (IntPtr)Memory.ReadInt32(BaseAddress + 0x38);
    }

    /// <summary>CAnimManager wrapper (Vice City 1.0 EN). All static (cdecl). Globals from plugin-sdk (CAnimManager.h/.cpp); lifecycle and cache methods located in gta-vc.exe 1.0 EN.</summary>
    public static class CAnimManager
    {
        public const int NumAnimationsAddress = 0x978540;       // int ms_numAnimations
        public const int AnimationsAddress = 0x7F3D28;          // CAnimBlendHierarchy* ms_aAnimations
        public const int NumAnimBlocksAddress = 0x94DDC4;       // int ms_numAnimBlocks
        public const int AnimBlocksAddress = 0x7DB428;          // CAnimBlock* ms_aAnimBlocks
        public const int AnimAssocGroupsAddress = 0x9B5F0C;     // CAnimBlendAssocGroup*& ms_aAnimAssocGroups
        public const int AnimAssocDefinitionsAddress = 0x6857B0; // CAnimationStyleDescriptor* ms_aAnimAssocDefinitions
        public const int AnimCacheAddress = 0xA0D96C;           // CLinkList<CAnimBlendHierarchy*> ms_animCache

        public const int NumAnimAssocDefinitions = 61;

        /// <summary>Size of one <c>CAnimBlendAssocGroup</c> in <c>ms_aAnimAssocGroups</c>.</summary>
        public const int AnimAssocGroupSize = 0x14;

        /// <summary>
        /// Offset of the <c>RpAnimBlendClumpData*</c> inside an <c>RpClump</c>, stored by
        /// <c>RpAnimBlendPluginAttach</c> (0x978798). Zero means the plugin is not attached.
        /// </summary>
        public const int AnimBlendClumpOffsetAddress = 0x978798;

        public static int NumAnimations
        {
            get => Memory.ReadInt32(NumAnimationsAddress);
            set => Memory.WriteInt32(NumAnimationsAddress, value);
        }

        public static int NumAnimBlocks
        {
            get => Memory.ReadInt32(NumAnimBlocksAddress);
            set => Memory.WriteInt32(NumAnimBlocksAddress, value);
        }

        // ms_aAnimations (0x7F3D28), ms_aAnimBlocks (0x7DB428) and ms_aAnimAssocDefinitions (0x6857B0)
        // are DIRECT arrays: the binary indexes them as [reg + 0xADDR] (e.g. `add ebp,7DB428h`).
        // By contrast, ms_aAnimAssocGroups (0x9B5F0C) is a POINTER (`mov eax,ds:[009B5F0Ch]`).
        public static IntPtr Animations => (IntPtr)AnimationsAddress;
        public static IntPtr AnimBlocks => (IntPtr)AnimBlocksAddress;
        public static IntPtr AnimAssocGroups => (IntPtr)Memory.ReadInt32(AnimAssocGroupsAddress);
        public static IntPtr AnimAssocDefinitions => (IntPtr)AnimAssocDefinitionsAddress;

        /// <summary>Block i of the global array (ms_aAnimBlocks @ 0x7DB428, stride 0x20).</summary>
        public static CAnimBlock GetAnimBlock(int index) => new CAnimBlock(AnimBlocksAddress + index * (int)CAnimBlock._Size);

        #region Methods
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _StrIntFn([MarshalAs(UnmanagedType.LPStr)] string name);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _StrPtrFn([MarshalAs(UnmanagedType.LPStr)] string name);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _BlendFn(IntPtr clump, int assocGroupId, int animationId, float speed);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _AddAnimFn(IntPtr clump, int assocGroupId, int animationId);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _GetAssocStrFn(int assocGroupId, [MarshalAs(UnmanagedType.LPStr)] string name);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _GetAssocIntFn(int assocGroupId, int animationId);

        /// <summary>CAnimManager::GetAnimationBlockIndex(char const*) — 0x4059E0.</summary>
        public static int GetAnimationBlockIndex(string name) => Memory.CallFunction<_StrIntFn>(0x4059E0)(name);

        /// <summary>CAnimManager::GetAnimationBlock(char const*) — 0x405A50.</summary>
        public static CAnimBlock GetAnimationBlock(string name)
        {
            IntPtr p = Memory.CallFunction<_StrPtrFn>(0x405A50)(name);
            return p == IntPtr.Zero ? null : new CAnimBlock(p);
        }

        /// <summary>CAnimManager::BlendAnimation(RpClump*,int,int,float) — 0x405640.</summary>
        public static CAnimBlendAssociation BlendAnimation(IntPtr clump, int assocGroupId, int animationId, float speed)
        {
            IntPtr p = Memory.CallFunction<_BlendFn>(0x405640)(clump, assocGroupId, animationId, speed);
            return p == IntPtr.Zero ? null : new CAnimBlendAssociation(p);
        }

        /// <summary>CAnimManager::AddAnimation(RpClump*,int,int) — 0x4058B0.</summary>
        public static CAnimBlendAssociation AddAnimation(IntPtr clump, int assocGroupId, int animationId)
        {
            IntPtr p = Memory.CallFunction<_AddAnimFn>(0x4058B0)(clump, assocGroupId, animationId);
            return p == IntPtr.Zero ? null : new CAnimBlendAssociation(p);
        }

        /// <summary>CAnimManager::GetAnimAssociation(int,char const*) — 0x405940.</summary>
        public static CAnimBlendAssociation GetAnimAssociation(int assocGroupId, string name)
        {
            IntPtr p = Memory.CallFunction<_GetAssocStrFn>(0x405940)(assocGroupId, name);
            return p == IntPtr.Zero ? null : new CAnimBlendAssociation(p);
        }

        /// <summary>CAnimManager::GetAnimAssociation(int,int) — 0x405960.</summary>
        public static CAnimBlendAssociation GetAnimAssociation(int assocGroupId, int animationId)
        {
            IntPtr p = Memory.CallFunction<_GetAssocIntFn>(0x405960)(assocGroupId, animationId);
            return p == IntPtr.Zero ? null : new CAnimBlendAssociation(p);
        }

        // --- Block lifecycle and hierarchy cache (VC 1.0 EN addresses) ---
        private const int GetNumRefsToAnimBlockAddr = 0x404930;
        private const int RemoveAnimBlockRefWithoutDeleteAddr = 0x404940;
        private const int RemoveAnimBlockRefAddr = 0x404950;
        private const int AddAnimBlockRefAddr = 0x404980;
        private const int RemoveAnimBlockAddr = 0x404990;
        private const int RemoveLastAnimFileAddr = 0x404A00;
        private const int LoadAnimFileAddr = 0x404A50;
        private const int RegisterAnimBlockAddr = 0x4053A0;
        private const int CreateAnimAssocGroupsAddr = 0x405430;
        private const int LoadAnimFilesAddr = 0x4055E0;
        private const int GetAnimGroupNameAddr = 0x405980;
        private const int GetAnimationAddr = 0x405990;
        private const int RemoveFromUncompressedCacheAddr = 0x405AA0;
        private const int UncompressAnimationAddr = 0x405AC0;
        private const int ShutdownAddr = 0x405B80;
        private const int InitialiseAddr = 0x405BF0;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _IndexIntFn(int index);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _IndexVoidFn(int index);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _CdeclVoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _LoadAnimFileFn(IntPtr stream, [MarshalAs(UnmanagedType.U1)] bool arg2, IntPtr names);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _PtrIntFn(IntPtr name);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _IndexPtrFn(int index);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _GetAnimationFn([MarshalAs(UnmanagedType.LPStr)] string name, IntPtr animBlock);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _HierarchyVoidFn(IntPtr hierarchy);

        private static bool GameReady
        {
            get { return Memory.IsViceCityImage(); }
        }

        private static bool ValidBlockIndex(int index)
        {
            return index >= 0 && GameReady && index < NumAnimBlocks;
        }

        /// <summary>CAnimManager::GetNumRefsToAnimBlock(int) - 0x404930.</summary>
        public static int GetNumRefsToAnimBlock(int index)
        {
            if (!ValidBlockIndex(index))
                return 0;
            return Memory.CallFunction<_IndexIntFn>(GetNumRefsToAnimBlockAddr)(index);
        }

        /// <summary>CAnimManager::RemoveAnimBlockRefWithoutDelete(int) - 0x404940.</summary>
        public static void RemoveAnimBlockRefWithoutDelete(int index)
        {
            if (!ValidBlockIndex(index))
                return;
            Memory.CallFunction<_IndexVoidFn>(RemoveAnimBlockRefWithoutDeleteAddr)(index);
        }

        /// <summary>CAnimManager::RemoveAnimBlockRef(int) - 0x404950 (releases the streaming block when the ref count reaches 0).</summary>
        public static void RemoveAnimBlockRef(int index)
        {
            if (!ValidBlockIndex(index))
                return;
            Memory.CallFunction<_IndexVoidFn>(RemoveAnimBlockRefAddr)(index);
        }

        /// <summary>CAnimManager::AddAnimBlockRef(int) - 0x404980.</summary>
        public static void AddAnimBlockRef(int index)
        {
            if (!ValidBlockIndex(index))
                return;
            Memory.CallFunction<_IndexVoidFn>(AddAnimBlockRefAddr)(index);
        }

        /// <summary>CAnimManager::RemoveAnimBlock(int) - 0x404990 (destroys associations, hierarchies and resets the block).</summary>
        public static void RemoveAnimBlock(int index)
        {
            if (!ValidBlockIndex(index))
                return;
            Memory.CallFunction<_IndexVoidFn>(RemoveAnimBlockAddr)(index);
        }

        /// <summary>CAnimManager::RemoveLastAnimFile() - 0x404A00.</summary>
        public static void RemoveLastAnimFile()
        {
            if (!GameReady)
                return;
            Memory.CallFunction<_CdeclVoidFn>(RemoveLastAnimFileAddr)();
        }

        /// <summary>
        /// CAnimManager::LoadAnimFile(RwStream*, bool, char const (*)[32]) - 0x404A50.
        /// <paramref name="names"/> may be zero (the game passes null in <see cref="LoadAnimFiles"/>).
        /// </summary>
        public static void LoadAnimFile(IntPtr stream, bool arg2, IntPtr names)
        {
            if (stream == IntPtr.Zero || !Memory.IsReadable(stream, 4) || !GameReady)
                return;
            Memory.CallFunction<_LoadAnimFileFn>(LoadAnimFileAddr)(stream, arg2, names);
        }

        /// <summary>Convenience overload with a null third argument.</summary>
        public static void LoadAnimFile(IntPtr stream, bool arg2)
        {
            LoadAnimFile(stream, arg2, IntPtr.Zero);
        }

        /// <summary>CAnimManager::RegisterAnimBlock(char const*) - 0x4053A0. Returns the block index, or -1 for an empty name.</summary>
        public static int RegisterAnimBlock(string name)
        {
            if (string.IsNullOrEmpty(name) || !GameReady)
                return -1;
            IntPtr buffer = Memory.Allocate(20);
            try
            {
                Memory.ZeroMemory(buffer, 20);
                Memory.WriteString(buffer.ToInt32(), name, 20);
                return Memory.CallFunction<_PtrIntFn>(RegisterAnimBlockAddr)(buffer);
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary>CAnimManager::CreateAnimAssocGroups() - 0x405430.</summary>
        public static void CreateAnimAssocGroups()
        {
            if (!GameReady)
                return;
            Memory.CallFunction<_CdeclVoidFn>(CreateAnimAssocGroupsAddr)();
        }

        /// <summary>CAnimManager::LoadAnimFiles() - 0x4055E0.</summary>
        public static void LoadAnimFiles()
        {
            if (!GameReady)
                return;
            Memory.CallFunction<_CdeclVoidFn>(LoadAnimFilesAddr)();
        }

        /// <summary>CAnimManager::GetAnimGroupName(int) - 0x405980. Null for an index outside 0..60.</summary>
        public static string GetAnimGroupName(int index)
        {
            if (index < 0 || index >= NumAnimAssocDefinitions || !GameReady)
                return null;
            IntPtr p = Memory.CallFunction<_IndexPtrFn>(GetAnimGroupNameAddr)(index);
            return p == IntPtr.Zero ? null : Memory.ReadString(p.ToInt32(), 32);
        }

        /// <summary>
        /// CAnimManager::GetAnimation(char const*, CAnimBlock*) - 0x405990. Returns the
        /// hierarchy pointer inside <c>ms_aAnimations</c>, or zero when the name/block is invalid.
        /// </summary>
        public static IntPtr GetAnimation(string name, CAnimBlock animBlock)
        {
            if (string.IsNullOrEmpty(name) || animBlock == null || animBlock.BaseAddress == 0 ||
                !Memory.IsValidPointer(animBlock.BaseAddress, (int)CAnimBlock._Size, 1) || !GameReady)
                return IntPtr.Zero;
            return Memory.CallFunction<_GetAnimationFn>(GetAnimationAddr)(name, (IntPtr)animBlock.BaseAddress);
        }

        /// <summary>CAnimManager::RemoveFromUncompressedCache(CAnimBlendHierarchy*) - 0x405AA0.</summary>
        public static void RemoveFromUncompressedCache(IntPtr hierarchy)
        {
            if (hierarchy == IntPtr.Zero || !Memory.IsReadable(hierarchy, 0x28) || !GameReady)
                return;
            Memory.CallFunction<_HierarchyVoidFn>(RemoveFromUncompressedCacheAddr)(hierarchy);
        }

        /// <summary>CAnimManager::UncompressAnimation(CAnimBlendHierarchy*) - 0x405AC0.</summary>
        public static void UncompressAnimation(IntPtr hierarchy)
        {
            if (hierarchy == IntPtr.Zero || !Memory.IsReadable(hierarchy, 0x28) || !GameReady)
                return;
            Memory.CallFunction<_HierarchyVoidFn>(UncompressAnimationAddr)(hierarchy);
        }

        /// <summary>CAnimManager::Shutdown() - 0x405B80.</summary>
        public static void Shutdown()
        {
            if (!GameReady)
                return;
            Memory.CallFunction<_CdeclVoidFn>(ShutdownAddr)();
        }

        /// <summary>CAnimManager::Initialise() - 0x405BF0.</summary>
        public static void Initialise()
        {
            if (!GameReady)
                return;
            Memory.CallFunction<_CdeclVoidFn>(InitialiseAddr)();
        }

        #region Clump animation (RpAnimBlend plugin)

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _ClumpAction(IntPtr clump);

        /// <summary>Offset of the animation data pointer inside an RwClump (0x978798).</summary>
        public static int AnimBlendClumpOffset => Memory.ReadInt32(AnimBlendClumpOffsetAddress);

        /// <summary>
        /// <c>RpAnimBlendClumpInit(RpClump*)</c> — 0x407520. Allocates the clump's
        /// <c>RpAnimBlendClumpData</c>; a clump without it crashes <c>BlendAnimation</c>.
        /// Only call it when <see cref="GetClumpAnimationData"/> returns zero (calling it again
        /// would allocate a second block and leak the first one).
        /// </summary>
        public static void InitClumpAnimation(IntPtr clump)
        {
            if (clump == IntPtr.Zero)
                return;
            Memory.CallFunction<_ClumpAction>(0x407520)(clump);
        }

        /// <summary>
        /// <c>*(RpAnimBlendClumpData**)((char*)clump + offset)</c>, or zero when the clump has no
        /// animation data (or the plugin is not attached). Reads memory only, never calls.
        /// </summary>
        public static IntPtr GetClumpAnimationData(IntPtr clump)
        {
            if (clump == IntPtr.Zero)
                return IntPtr.Zero;

            int offset = AnimBlendClumpOffset;
            if (offset <= 0)
                return IntPtr.Zero;

            int field = clump.ToInt32() + offset;
            if (!Memory.IsReadable(field, 4))
                return IntPtr.Zero;

            return (IntPtr)Memory.ReadInt32(field);
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _FindFrameFn(IntPtr clump, [MarshalAs(UnmanagedType.LPStr)] string name);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _BoneNameFn(int boneId);

        /// <summary>
        /// <c>RpAnimBlendClumpFindFrame(RpClump*, char const*)</c> — 0x407BB0. Returns the
        /// <c>AnimBlendFrameData*</c> for that name, or zero. The name is matched against the
        /// .dff node name and, for skinned clumps, the bone name of the frame id (0x405E70),
        /// case-insensitively.
        ///
        /// <para>
        /// This is the lookup <c>ATTACH_CUTSCENE_OBJECT_TO_COMPONENT</c> (0x0525) does right
        /// before <c>mov eax,[eax+0x10]</c>: a miss there is an access violation at 0x406599,
        /// not a returned zero. Checking with this first turns the crash into an error.
        /// </para>
        /// </summary>
        public static IntPtr FindFrame(IntPtr clump, string name)
        {
            if (clump == IntPtr.Zero || string.IsNullOrEmpty(name) ||
                GetClumpAnimationData(clump) == IntPtr.Zero)
                return IntPtr.Zero;

            return Memory.CallFunction<_FindFrameFn>(0x407BB0)(clump, name);
        }

        /// <summary><c>0x405E70(boneId)</c>: bone name for ids 0–0x35, or null.</summary>
        public static string BoneName(uint boneId)
        {
            if (boneId > 0x35)
                return null;
            IntPtr p = Memory.CallFunction<_BoneNameFn>(0x405E70)((int)boneId);
            return p == IntPtr.Zero ? null : Memory.ReadString(p.ToInt32(), 24);
        }

        /// <summary>
        /// Names the frames of <paramref name="clump"/> answer to, for error messages: the
        /// .dff node name and the bone name of each <c>AnimBlendFrameData</c>. It reads memory
        /// only and skips anything it cannot (null frame, unknown id); never call it per frame.
        /// </summary>
        public static string[] GetFrameNames(IntPtr clump)
        {
            IntPtr dataPtr = GetClumpAnimationData(clump);
            if (dataPtr == IntPtr.Zero ||
                !Memory.IsReadable(dataPtr.ToInt32(), (int)CAnimBlendClumpData._Size))
                return new string[0];

            CAnimBlendClumpData data = Memory.ReadStruct<CAnimBlendClumpData>(dataPtr.ToInt32());
            var names = new List<string>();
            for (int i = 0; i < data.NumFrames; i++)
            {
                AnimBlendFrameData frame;
                try
                {
                    frame = data.GetFrame(i);
                }
                catch (ArgumentOutOfRangeException)
                {
                    break;
                }

                if (NodeName.PluginOffset > 0 && frame.Frame != IntPtr.Zero &&
                    Memory.IsReadable(frame.Frame.ToInt32(), 4))
                    AddFrameName(names, NodeName.GetFrameNodeNameStr(frame.Frame));
                AddFrameName(names, BoneName(frame.NodeId));
            }

            return names.ToArray();
        }

        private static void AddFrameName(List<string> names, string name)
        {
            if (string.IsNullOrEmpty(name) ||
                names.Exists(existing => string.Equals(existing, name, StringComparison.OrdinalIgnoreCase)))
                return;
            names.Add(name);
        }

        /// <summary>
        /// True when <paramref name="animationId"/> falls inside the group's table. The game's
        /// <c>GetAnimation</c> (0x401180) indexes <c>m_pAssociations</c> without bounds checks, so
        /// an out-of-range id reads past the array. This is a pure memory read.
        /// </summary>
        public static bool HasAnimation(int assocGroupId, int animationId)
        {
            if (assocGroupId < 0 || assocGroupId >= NumAnimAssocDefinitions)
                return false;
            if (animationId < 0)
                return false;

            IntPtr groups = AnimAssocGroups;
            if (groups == IntPtr.Zero)
                return false;

            int group = groups.ToInt32() + assocGroupId * AnimAssocGroupSize;
            if (!Memory.IsReadable(group, 0x10))
                return false;

            int count = Memory.ReadInt32(group + 0x8);    // m_nNumAnimations
            int idOffset = Memory.ReadInt32(group + 0xC); // m_nIdOffset
            int associations = Memory.ReadInt32(group + 0x4); // m_pAssociations

            long index = (long)animationId - idOffset;
            if (count <= 0 || index < 0 || index >= count || associations == 0)
                return false;

            // GetAnimation builds m_pAssociations + index * 0x3C without checking anything.
            return Memory.IsReadable(associations + (int)index * 0x3C, 0x3C);
        }

        #endregion
        #endregion
    }
}
