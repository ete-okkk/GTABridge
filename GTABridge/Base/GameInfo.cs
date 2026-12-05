using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace GTABridge
{
    /// <summary>
    /// Identifies the game executable the SDK is running inside and which build it is.
    ///
    /// Detection only reads the executable <b>file</b> (PE header, section table and one
    /// probe byte per build), never the process memory, so it can never crash the game.
    /// It replaces the single-memory-byte check of <see cref="GameVersion"/>, which could
    /// not tell III/SA apart and could read unmapped addresses on a different build.
    ///
    /// Currently only Vice City builds have probe data (this SDK targets VC 1.0 EN);
    /// III and SA are recognised at game level only until their probes are recorded.
    /// </summary>
    public static class GameInfo
    {
        /// <summary>One distinguishable byte of a specific build, plus optional file fingerprints.</summary>
        private sealed class BuildProbe
        {
            public readonly GTAVersion Version;
            /// <summary>Relative address of the distinguishing byte (image base is not included).</summary>
            public readonly int ProbeRva;
            public readonly byte ProbeValue;
            /// <summary>Expected file size in bytes, 0 = not recorded for this build.</summary>
            public readonly long FileSize;
            /// <summary>Expected PE optional header checksum, 0 = not recorded for this build.</summary>
            public readonly uint PeChecksum;

            public BuildProbe(GTAVersion version, int probeRva, byte probeValue, long fileSize = 0, uint peChecksum = 0)
            {
                Version = version;
                ProbeRva = probeRva;
                ProbeValue = probeValue;
                FileSize = fileSize;
                PeChecksum = peChecksum;
            }

            public bool FingerprintMatches(long fileSize, uint peChecksum)
            {
                if (FileSize != 0 && FileSize != fileSize)
                    return false;
                if (PeChecksum != 0 && PeChecksum != peChecksum)
                    return false;
                return true;
            }
        }

        private static readonly Dictionary<string, BuildProbe[]> ProbesByExecutable =
            new Dictionary<string, BuildProbe[]>(StringComparer.OrdinalIgnoreCase)
            {
                // Vice City: the byte at RVA 0x267BED (VA 0x667BED, image base 0x400000) is
                // 0x90 on 1.0 EN, 0x88 on 1.1 EN and 0x34 on Steam. The 1.1/Steam entries
                // reuse the 1.0 RVA: the legacy check assumed the same address on every build
                // and it has not been verified against those exes yet.
                { "gta-vc.exe", new[]
                    {
                        new BuildProbe(GTAVersion.ViceCity10en, 0x267BED, 0x90, 3088896, 0x2F4042),
                        new BuildProbe(GTAVersion.ViceCity11en, 0x267BED, 0x88),
                        new BuildProbe(GTAVersion.ViceCitySteam, 0x267BED, 0x34),
                    }
                },
                // TODO: gta3.exe and gta_sa.exe build probes (not recorded yet).
            };

        private static readonly object Sync = new object();
        private static bool _detected;

        /// <summary>Game we were injected into, or null when the executable is not recognised.</summary>
        public static GTAGame? Game { get; private set; }

        /// <summary>Exact build, <see cref="GTAVersion.UNKNOWN"/> when no probe matched.</summary>
        public static GTAVersion Version { get; private set; }

        /// <summary>Full path of the game executable.</summary>
        public static string ExecutablePath { get; private set; }

        /// <summary>File name of the game executable (gta-vc.exe, gta3.exe, gta_sa.exe).</summary>
        public static string ExecutableName { get; private set; }

        /// <summary>Size of the executable file in bytes.</summary>
        public static long FileSize { get; private set; }

        /// <summary>Checksum stored in the PE optional header.</summary>
        public static uint PeChecksum { get; private set; }

        /// <summary>SizeOfImage from the PE optional header (memory image size).</summary>
        public static uint PeSizeOfImage { get; private set; }

        /// <summary>
        /// True when the file size and PE checksum recorded for <see cref="Version"/> also
        /// match, i.e. the executable is byte-for-byte the expected build. False only means
        /// "no recorded fingerprint" or "file patched by a mod" - the probe byte is what
        /// decides the build, so a patched-but-otherwise-1.0 exe still reports 1.0 EN.
        /// </summary>
        public static bool IsFingerprintExact { get; private set; }

        /// <summary>True when both the game and the build are known.</summary>
        public static bool IsRecognised
        {
            get { return Game.HasValue && Version != GTAVersion.UNKNOWN; }
        }

        static GameInfo()
        {
            Detect();
        }

        /// <summary>Re-runs detection (mainly for tests outside the game process).</summary>
        public static void Refresh()
        {
            lock (Sync)
            {
                _detected = false;
                Detect();
            }
        }

        /// <summary>
        /// Runs detection against an explicit executable instead of the current process.
        /// Used by tests and by tools that want to inspect a game build they are not running in.
        /// </summary>
        public static void DetectFrom(string executablePath)
        {
            lock (Sync)
            {
                Reset();
                DetectCore(executablePath);
            }
        }

        private static void Detect()
        {
            if (_detected)
                return;
            _detected = true;

            string path = null;
            try
            {
                path = Process.GetCurrentProcess().MainModule.FileName;
            }
            catch
            {
                // MainModule is not always readable; without a path nothing else can be checked.
            }

            Reset();
            DetectCore(path);
        }

        private static void Reset()
        {
            Game = null;
            Version = GTAVersion.UNKNOWN;
            ExecutablePath = null;
            ExecutableName = null;
            FileSize = 0;
            PeChecksum = 0;
            PeSizeOfImage = 0;
            IsFingerprintExact = false;
        }

        private static void DetectCore(string executablePath)
        {
            if (string.IsNullOrEmpty(executablePath))
                return;

            ExecutablePath = executablePath;
            ExecutableName = Path.GetFileName(executablePath);

            if (string.IsNullOrEmpty(ExecutableName))
                return;

            Game = GameFromExecutableName(ExecutableName);
            if (Game == null)
                return;

            byte[] header;
            long fileSize;
            if (!TryReadHeader(ExecutablePath, out header, out fileSize))
                return;

            uint peChecksum;
            uint sizeOfImage;
            int sectionTableOffset;
            int sectionCount;
            if (!TryParsePe(header, out peChecksum, out sizeOfImage, out sectionTableOffset, out sectionCount))
                return;

            FileSize = fileSize;
            PeChecksum = peChecksum;
            PeSizeOfImage = sizeOfImage;

            BuildProbe[] probes;
            if (!ProbesByExecutable.TryGetValue(ExecutableName, out probes))
                return;

            foreach (BuildProbe probe in probes)
            {
                byte? value = ReadByteAtRva(ExecutablePath, header, sectionTableOffset, sectionCount, probe.ProbeRva);
                if (!value.HasValue || value.Value != probe.ProbeValue)
                    continue;

                Version = probe.Version;
                IsFingerprintExact = probe.FingerprintMatches(fileSize, peChecksum);
                return;
            }
        }

        private static GTAGame? GameFromExecutableName(string executableName)
        {
            switch (executableName.ToLowerInvariant())
            {
                case "gta3.exe":
                    return GTAGame.III;
                case "gta-vc.exe":
                    return GTAGame.ViceCity;
                case "gta_sa.exe":
                    return GTAGame.SanAndreas;
                default:
                    return null;
            }
        }

        /// <summary>Reads up to 8 KB of file header: enough for the PE header and section table.</summary>
        private static bool TryReadHeader(string path, out byte[] header, out long fileSize)
        {
            header = null;
            fileSize = 0;

            try
            {
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete))
                {
                    fileSize = stream.Length;
                    int toRead = (int)Math.Min(stream.Length, 8192);
                    header = new byte[toRead];

                    int read = 0;
                    while (read < toRead)
                    {
                        int chunk = stream.Read(header, read, toRead - read);
                        if (chunk <= 0)
                            break;
                        read += chunk;
                    }

                    if (read < toRead)
                        Array.Resize(ref header, read);

                    return header.Length >= 0x40;
                }
            }
            catch
            {
                // Locked or missing file: build stays UNKNOWN, the game still runs.
                header = null;
                return false;
            }
        }

        private static bool TryParsePe(byte[] data, out uint checkSum, out uint sizeOfImage,
            out int sectionTableOffset, out int sectionCount)
        {
            checkSum = 0;
            sizeOfImage = 0;
            sectionTableOffset = 0;
            sectionCount = 0;

            // "MZ"
            if (data.Length < 0x40 || data[0] != 0x4D || data[1] != 0x5A)
                return false;

            int peOffset = BitConverter.ToInt32(data, 0x3C);
            if (peOffset < 0 || peOffset + 24 > data.Length)
                return false;

            // "PE\0\0"
            if (data[peOffset] != 0x50 || data[peOffset + 1] != 0x45 ||
                data[peOffset + 2] != 0 || data[peOffset + 3] != 0)
                return false;

            int coff = peOffset + 4;
            sectionCount = BitConverter.ToUInt16(data, coff + 2);
            int optionalHeaderSize = BitConverter.ToUInt16(data, coff + 16);
            int optional = coff + 20;

            if (sectionCount <= 0 || sectionCount > 96)
                return false;
            if (optional + optionalHeaderSize > data.Length)
                return false;

            // 0x10B = PE32, 0x20B = PE32+; SizeOfImage/CheckSum live at the same offsets.
            ushort magic = BitConverter.ToUInt16(data, optional);
            if (magic != 0x10B && magic != 0x20B)
                return false;

            if (optional + 68 > data.Length)
                return false;

            sizeOfImage = BitConverter.ToUInt32(data, optional + 56);
            checkSum = BitConverter.ToUInt32(data, optional + 64);

            sectionTableOffset = optional + optionalHeaderSize;
            if (sectionTableOffset + sectionCount * 40 > data.Length)
                return false;

            return true;
        }

        /// <summary>Converts an RVA to a file offset using the section table (null when the RVA
        /// is not backed by file data, e.g. it belongs to a section without a file image).</summary>
        private static long? MapRvaToOffset(byte[] header, int sectionTableOffset, int sectionCount, int rva)
        {
            long? offset = null;

            for (int i = 0; i < sectionCount; i++)
            {
                int section = sectionTableOffset + i * 40;
                uint virtualSize = BitConverter.ToUInt32(header, section + 8);
                uint virtualAddress = BitConverter.ToUInt32(header, section + 12);
                uint rawSize = BitConverter.ToUInt32(header, section + 16);
                uint rawPointer = BitConverter.ToUInt32(header, section + 20);

                uint span = Math.Max(virtualSize, rawSize);
                if (span == 0)
                    continue;
                if (rva < virtualAddress || rva >= virtualAddress + span)
                    continue;

                // PointerToRawData == 0 means the section has no file image (.bss).
                if (rawPointer == 0)
                    return null;

                long candidate = rawPointer + (rva - virtualAddress);
                if (candidate >= 0)
                    offset = candidate;
                break;
            }

            return offset;
        }

        /// <summary>
        /// Reads <paramref name="count"/> raw bytes of the executable <b>image file</b> at the
        /// given virtual address (the file, never the running process). Used to double-check
        /// that a fixed address still holds the expected code before hooking it.
        /// </summary>
        public static bool TryReadImageBytes(string executablePath, int virtualAddress, int count, out byte[] data)
        {
            data = null;
            if (string.IsNullOrEmpty(executablePath) || count <= 0)
                return false;

            byte[] header;
            long fileSize;
            if (!TryReadHeader(executablePath, out header, out fileSize))
                return false;

            uint peChecksum;
            uint sizeOfImage;
            int sectionTableOffset;
            int sectionCount;
            if (!TryParsePe(header, out peChecksum, out sizeOfImage, out sectionTableOffset, out sectionCount))
                return false;

            // ImageBase sits at optional header + 28 (PE32) or + 24 (PE32+); the RVA is the
            // address relative to it.
            int peOffset = BitConverter.ToInt32(header, 0x3C);
            int optional = peOffset + 4 + 20;
            ushort magic = BitConverter.ToUInt16(header, optional);
            uint imageBase = BitConverter.ToUInt32(header, magic == 0x20B ? optional + 24 : optional + 28);

            long rva = (long)virtualAddress - imageBase;
            if (rva < 0 || rva > int.MaxValue)
                return false;

            long? offset = MapRvaToOffset(header, sectionTableOffset, sectionCount, (int)rva);
            if (!offset.HasValue)
                return false;

            try
            {
                using (var stream = new FileStream(executablePath, FileMode.Open, FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete))
                {
                    if (offset.Value + count > stream.Length)
                        return false;

                    stream.Seek(offset.Value, SeekOrigin.Begin);
                    var buffer = new byte[count];
                    int read = 0;
                    while (read < count)
                    {
                        int chunk = stream.Read(buffer, read, count - read);
                        if (chunk <= 0)
                            return false;
                        read += chunk;
                    }

                    data = buffer;
                    return true;
                }
            }
            catch
            {
                data = null;
                return false;
            }
        }

        /// <summary>Converts an RVA to a file offset using the section table and reads one byte.</summary>
        private static byte? ReadByteAtRva(string path, byte[] header, int sectionTableOffset,
            int sectionCount, int rva)
        {
            long? offset = MapRvaToOffset(header, sectionTableOffset, sectionCount, rva);
            if (!offset.HasValue)
                return null;

            try
            {
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete))
                {
                    if (offset.Value >= stream.Length)
                        return null;

                    stream.Seek(offset.Value, SeekOrigin.Begin);
                    int value = stream.ReadByte();
                    return value < 0 ? (byte?)null : (byte)value;
                }
            }
            catch
            {
                return null;
            }
        }
    }
}
