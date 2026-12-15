using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// cDMAudio wrapper (Vice City 1.0 EN). Global instance <c>DMAudio</c> @ <b>0xA10B8A</b>.
    /// Addresses from plugin-sdk (cDMAudio.cpp).
    /// </summary>
    public class cDMAudio
    {
        public const int DMAudioAddress = 0xA10B8A;

        private static readonly cDMAudio _dmaudio = new cDMAudio(DMAudioAddress);

        public int BaseAddress;

        public cDMAudio(IntPtr address) => BaseAddress = address.ToInt32();
        public cDMAudio(int address) => BaseAddress = address;

        /// <summary>Global instance <c>DMAudio</c> @ 0xA10B8A.</summary>
        public static cDMAudio DMAudio => _dmaudio;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisUShortUIntFn(IntPtr _this, ushort a, uint b);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisByteVoidFn(IntPtr _this, byte a);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisByteStrFn(IntPtr _this, byte slot, [MarshalAs(UnmanagedType.LPStr)] string missionAudio);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisIntUShortFloatFn(IntPtr _this, int audioEntity, ushort shot, float volume);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisUIntVoidFn(IntPtr _this, uint a);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisUIntSByteFn(IntPtr _this, uint track, sbyte flag);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisBoolFn(IntPtr _this);

        private bool IsUsable
        {
            get { return BaseAddress != 0 && Memory.IsViceCityImage(); }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static byte ClampVolume(byte volume)
        {
            // The native volume functions clamp every value above 0x7F to 0x7F (0x5F9D50..).
            return volume > 127 ? (byte)127 : volume;
        }

        /// <summary><c>cDMAudio::PlayFrontEndSound(ushort, uint)</c> - 0x5F9960.</summary>
        public void PlayFrontEndSound(ushort frontend, uint volume)
        {
            if (IsUsable)
                Memory.CallFunction<_ThisUShortUIntFn>(0x5F9960)((IntPtr)BaseAddress, frontend, volume);
        }

        /// <summary><c>cDMAudio::PlayLoadedMissionAudio(uchar)</c> - 0x5F97B0 (slot 0..1).</summary>
        public void PlayLoadedMissionAudio(byte slot)
        {
            if (IsUsable && slot < 2)
                Memory.CallFunction<_ThisByteVoidFn>(0x5F97B0)((IntPtr)BaseAddress, slot);
        }

        /// <summary><c>cDMAudio::ClearMissionAudio(uchar)</c> - 0x5F9770 (slot 0..1).</summary>
        public void ClearMissionAudio(byte slot)
        {
            if (IsUsable && slot < 2)
                Memory.CallFunction<_ThisByteVoidFn>(0x5F9770)((IntPtr)BaseAddress, slot);
        }

        /// <summary><c>cDMAudio::PreloadMissionAudio(uchar, char const*)</c> - 0x5F9820 (slot 0..1, non-empty name up to 15 chars).</summary>
        public void PreloadMissionAudio(byte slot, string missionAudio)
        {
            if (!IsUsable || slot >= 2 || string.IsNullOrEmpty(missionAudio) || missionAudio.Length > 15)
                return;
            Memory.CallFunction<_ThisByteStrFn>(0x5F9820)((IntPtr)BaseAddress, slot, missionAudio);
        }

        /// <summary><c>cDMAudio::PlayOneShot(int, ushort, float)</c> - 0x5F9DA0 (finite volume).</summary>
        public void PlayOneShot(int audioEntity, ushort shot, float volume)
        {
            if (IsUsable && IsFinite(volume))
                Memory.CallFunction<_ThisIntUShortFloatFn>(0x5F9DA0)((IntPtr)BaseAddress, audioEntity, shot, volume);
        }

        /// <summary><c>cDMAudio::SetRadioInCar(uint)</c> - 0x5F9730.</summary>
        public void SetRadioInCar(uint radio)
        {
            if (IsUsable)
                Memory.CallFunction<_ThisUIntVoidFn>(0x5F9730)((IntPtr)BaseAddress, radio);
        }

        /// <summary><c>cDMAudio::PlayFrontEndTrack(uint, char)</c> - 0x5F9910.</summary>
        public void PlayFrontEndTrack(uint track, sbyte flag)
        {
            if (IsUsable)
                Memory.CallFunction<_ThisUIntSByteFn>(0x5F9910)((IntPtr)BaseAddress, track, flag);
        }

        /// <summary><c>cDMAudio::StopFrontEndTrack()</c> - 0x5F98F0.</summary>
        public void StopFrontEndTrack()
        {
            if (IsUsable)
                Memory.CallFunction<_ThisVoidFn>(0x5F98F0)((IntPtr)BaseAddress);
        }

        /// <summary><c>cDMAudio::IsMP3RadioChannelAvailable()</c> - 0x5F9BB0.</summary>
        public bool IsMP3RadioChannelAvailable()
        {
            return IsUsable && Memory.CallFunction<_ThisBoolFn>(0x5F9BB0)((IntPtr)BaseAddress);
        }

        /// <summary><c>cDMAudio::SetEffectsFadeVol(uchar)</c> - 0x5F9CC0 (values above 127 clamp to 127).</summary>
        public void SetEffectsFadeVol(byte volume)
        {
            if (IsUsable)
                Memory.CallFunction<_ThisByteVoidFn>(0x5F9CC0)((IntPtr)BaseAddress, ClampVolume(volume));
        }

        /// <summary><c>cDMAudio::SetMusicFadeVol(uchar)</c> - 0x5F9C90 (values above 127 clamp to 127).</summary>
        public void SetMusicFadeVol(byte volume)
        {
            if (IsUsable)
                Memory.CallFunction<_ThisByteVoidFn>(0x5F9C90)((IntPtr)BaseAddress, ClampVolume(volume));
        }

        /// <summary><c>cDMAudio::SetEffectsMasterVolume(uchar)</c> - 0x5F9D50 (values above 127 clamp to 127).</summary>
        public void SetEffectsMasterVolume(byte volume)
        {
            if (IsUsable)
                Memory.CallFunction<_ThisByteVoidFn>(0x5F9D50)((IntPtr)BaseAddress, ClampVolume(volume));
        }

        /// <summary><c>cDMAudio::SetMusicMasterVolume(uchar)</c> - 0x5F9D20 (values above 127 clamp to 127).</summary>
        public void SetMusicMasterVolume(byte volume)
        {
            if (IsUsable)
                Memory.CallFunction<_ThisByteVoidFn>(0x5F9D20)((IntPtr)BaseAddress, ClampVolume(volume));
        }
    }

    /// <summary>
    /// cAudioManager wrapper (Vice City 1.0 EN). Size: <b>0x70</b>. Global instance <c>AudioManager</c> @ <b>0x78D718</b>.
    /// Addresses/layout from plugin-sdk (cAudioManager.h/.cpp).
    /// </summary>
    public class cAudioManager
    {
        public const uint _Size = 0x70;
        public const int AudioManagerAddress = 0x78D718;

        private static readonly cAudioManager _audioManager = new cAudioManager(AudioManagerAddress);

        public int BaseAddress;

        public cAudioManager(IntPtr address) => BaseAddress = address.ToInt32();
        public cAudioManager(int address) => BaseAddress = address;

        /// <summary>Global instance <c>AudioManager</c> @ 0x78D718.</summary>
        public static cAudioManager AudioManager => _audioManager;

        public bool IsInitialised
        {
            get => Memory.Read1bBool(BaseAddress + 0x0);
            set => Memory.Write1bBool(BaseAddress + 0x0, value);
        }

        public bool IsSurround
        {
            get => Memory.Read1bBool(BaseAddress + 0x1);
            set => Memory.Write1bBool(BaseAddress + 0x1, value);
        }

        public bool ReduceReleasingPriority
        {
            get => Memory.Read1bBool(BaseAddress + 0x2);
            set => Memory.Write1bBool(BaseAddress + 0x2, value);
        }

        public byte ActiveSamples
        {
            get => Memory.ReadByte(BaseAddress + 0x3);
            set => Memory.WriteByte(BaseAddress + 0x3, value);
        }

        public bool DynamicAcousticModelingStatus
        {
            get => Memory.Read1bBool(BaseAddress + 0x5);
            set => Memory.Write1bBool(BaseAddress + 0x5, value);
        }

        public float SpeedOfSound
        {
            get => Memory.ReadFloat(BaseAddress + 0x8);
            set => Memory.WriteFloat(BaseAddress + 0x8, value);
        }

        public bool TimerJustReset
        {
            get => Memory.Read1bBool(BaseAddress + 0xC);
            set => Memory.Write1bBool(BaseAddress + 0xC, value);
        }

        public uint Timer
        {
            get => Memory.ReadUInt32(BaseAddress + 0x10);
            set => Memory.WriteUInt32(BaseAddress + 0x10, value);
        }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _ThisPtrFn(IntPtr _this);

        /// <summary>
        /// cAudioManager::FindVehicleOfPlayer() — 0x5F5A60.
        /// The binary calls it as <b>thiscall</b> with <c>ecx = &amp;AudioManager</c>
        /// (the call-site at 0x5F9F40 does <c>mov ecx, 78D718h</c>). plugin-sdk declares it
        /// <c>static</c>, but passing <c>ecx</c> is harmless in both cases.
        /// </summary>
        public static CVehicle FindVehicleOfPlayer()
        {
            IntPtr p = Memory.CallFunction<_ThisPtrFn>(0x5F5A60)((IntPtr)AudioManagerAddress);
            return p == IntPtr.Zero ? null : new CVehicle(p);
        }
    }

    /// <summary>cAudioScriptObject wrapper (Vice City 1.0 EN). Size: 0x14 . Addresses/layout from plugin-sdk (cAudioScriptObject.h/.cpp).</summary>
    public class cAudioScriptObject
    {
        public const uint _Size = 0x14;

        public int BaseAddress;

        public cAudioScriptObject(IntPtr address) => BaseAddress = address.ToInt32();
        public cAudioScriptObject(int address) => BaseAddress = address;

        public ushort EventId
        {
            get => Memory.ReadUInt16(BaseAddress + 0x0);
            set => Memory.WriteUInt16(BaseAddress + 0x0, value);
        }

        public CVector Position
        {
            get => Memory.ReadVector(BaseAddress + 0x4);
            set => Memory.WriteVector(BaseAddress + 0x4, value);
        }

        /// <summary>&gt;=0 sound index, &lt;0 error state.</summary>
        public int StatusIndex
        {
            get => Memory.ReadInt32(BaseAddress + 0x10);
            set => Memory.WriteInt32(BaseAddress + 0x10, value);
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrUIntVoidFn(IntPtr buffer, uint size);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrPtrVoidFn(IntPtr buffer, IntPtr outSize);

        /// <summary>cAudioScriptObject::LoadAllAudioScriptObjects(uchar*,uint) — 0x5F9290.</summary>
        public static void LoadAllAudioScriptObjects(IntPtr buffer, uint size) => Memory.CallFunction<_PtrUIntVoidFn>(0x5F9290)(buffer, size);

        /// <summary>cAudioScriptObject::SaveAllAudioScriptObjects(uchar*,int*) — 0x5F9350.</summary>
        public static void SaveAllAudioScriptObjects(IntPtr buffer, IntPtr outSize) => Memory.CallFunction<_PtrPtrVoidFn>(0x5F9350)(buffer, outSize);
    }
}
