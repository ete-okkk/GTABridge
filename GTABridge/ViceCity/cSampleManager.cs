using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>tSample wrapper (Vice City 1.0 EN). Size: <b>0x14</b>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct tSample
    {
        public const int _Size = 0x14;
        public uint Offset;      // 0x0
        public uint Size;        // 0x4
        public uint Frequency;   // 0x8
        public uint LoopStart;   // 0xC
        public int LoopEnd;      // 0x10
    }

    /// <summary>
    /// cSampleManager wrapper (Vice City 1.0 EN). Size: <b>0x30D08</b>.
    /// Gestor de audio de bajo nivel (samples DirectSound). Singleton global <c>SampleManager</c> @ <b>0x983B90</b>.
    /// Direcciones verificadas contra plugin-sdk (cSampleManager.h/.cpp) y el binario.
    /// </summary>
    public class cSampleManager
    {
        public const int _Size = 0x30D08;
        public const int InstanceAddress = 0x983B90;
        public const int NumSamples = 9941;

        public static cSampleManager Instance => new cSampleManager(InstanceAddress);

        public int BaseAddress;
        public cSampleManager(IntPtr a) { BaseAddress = a.ToInt32(); }
        public cSampleManager(int a) { BaseAddress = a; }

        public byte EffectsVolume { get => Memory.ReadByte(BaseAddress + 0x0); set => Memory.WriteByte(BaseAddress + 0x0, value); }
        public byte MusicVolume { get => Memory.ReadByte(BaseAddress + 0x1); set => Memory.WriteByte(BaseAddress + 0x1, value); }
        public byte MP3BoostVolume { get => Memory.ReadByte(BaseAddress + 0x2); set => Memory.WriteByte(BaseAddress + 0x2, value); }
        public byte EffectsFadeVolume { get => Memory.ReadByte(BaseAddress + 0x3); set => Memory.WriteByte(BaseAddress + 0x3, value); }
        public byte MusicFadeVolume { get => Memory.ReadByte(BaseAddress + 0x4); set => Memory.WriteByte(BaseAddress + 0x4, value); }
        public bool MonoMode { get => Memory.Read1bBool(BaseAddress + 0x5); set => Memory.Write1bBool(BaseAddress + 0x5, value); }
        public string CDRomRootPath => Memory.ReadString(BaseAddress + 0x6, 80);
        public bool Initialised { get => Memory.Read1bBool(BaseAddress + 0x56); set => Memory.Write1bBool(BaseAddress + 0x56, value); }
        public byte NumberOfProviders { get => Memory.ReadByte(BaseAddress + 0x57); set => Memory.WriteByte(BaseAddress + 0x57, value); }
        public IntPtr GetAudioProvider(int i) => (IntPtr)Memory.ReadInt32(BaseAddress + 0x58 + i * 4);

        /// <summary>m_aSamples[i] (0x158, stride 0x14, 9941 entradas).</summary>
        public tSample GetSample(int i) => Memory.ReadStruct<tSample>(BaseAddress + 0x158 + i * tSample._Size);
        public void SetSample(int i, tSample s) => Memory.WriteStruct(BaseAddress + 0x158 + i * tSample._Size, s);

        public string MiscomPath => Memory.ReadString(BaseAddress + 0x309FC, 260);
        public string WavFilesPath => Memory.ReadString(BaseAddress + 0x30B00, 260);
        public string MP3FilesPath => Memory.ReadString(BaseAddress + 0x30C04, 188);
        public IntPtr GetChannel(int i) => (IntPtr)Memory.ReadInt32(BaseAddress + 0x30CC0 + i * 4);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _BoolFn();

        /// <summary>cSampleManager::IsMP3RadioChannelAvailable — 0x5D80E0 (estático).</summary>
        public static bool IsMP3RadioChannelAvailable() => Memory.CallFunction<_BoolFn>(0x5D80E0)();
    }
}
