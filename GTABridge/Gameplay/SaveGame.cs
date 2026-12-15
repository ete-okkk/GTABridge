using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Save-slot title support for Vice City PC saves. The game always derives a new save's
    /// description from the last passed mission or the GXT key <c>ITBEG</c> ("Al principio...").
    /// This helper can:
    /// <list type="bullet">
    ///   <item>set <see cref="Title"/>: while non-empty, every save written through
    ///   <c>C_PcSave::SaveSlot</c> (0x61D8B0, the pause-menu save path) is patched afterwards
    ///   with that title and the slot info is refreshed;</item>
    ///   <item>patch an existing slot from disk with <see cref="SetSlotTitle"/> (title + padded
    ///   description + checksum + <c>PopulateSlotInfo</c>);</item>
    ///   <item>read it back with <see cref="SlotTitle"/> / <see cref="TryGetSlotTitle"/>.</item>
    /// </list>
    /// <para>
    /// Slots are 0-based (0 = <c>GTAVCsf1.b</c> .. 7 = <c>GTAVCsf8.b</c>), matching the engine's
    /// slot index. Titles are 1..22 printable characters; Vice City stores them as a 0x30-byte
    /// UTF-16LE description with zero padding.
    /// </para>
    /// </summary>
    public static partial class SaveGame
    {
        /// <summary>Number of save slots (0..7).</summary>
        public const int SlotCount = 8;

        /// <summary>Maximum slot title length in characters (1..22).</summary>
        public const int MaxTitleLength = SaveFileFormat.MaxTitleLength;

        private const int SaveDirectoryBufferAddress = 0x97509c;   // "<dir>\GTAVCsf"
        private const int SaveFileNameBufferAddress = 0x978428;    // path built by SaveSlot
        private const int SlotTitlesAddress = 0x7dc148;            // wchar[260] per slot
        private const int SlotTitleStride = 0x208;
        private const int MaxPathLength = 260;

        private const int SaveSlotAddress = 0x61D8B0;
        private static readonly byte[] SaveSlotPrologue =
        {
            0x0F, 0xBE, 0x44, 0x24, 0x04, 0x53, 0x55, 0x89, 0xCB, 0x50, 0xE8, 0x71, 0xCD, 0xFF, 0xFF, 0x59
        };

        private static readonly object HookSync = new object();
        private static Memory.HookHandle _hook;
        private static SaveSlotFn _original;
        private static SaveSlotFn _detour;
        private static volatile string _title;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate byte SaveSlotFn(IntPtr self, int slot);

        /// <summary>
        /// Title applied to every save the game writes while set (through
        /// <c>C_PcSave::SaveSlot</c>). <c>null</c> or empty restores the game's own description.
        /// Setting the first non-empty title installs the SaveSlot hook lazily.
        /// </summary>
        public static string Title
        {
            get { return _title; }
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    _title = null;
                    return;
                }

                string validated = SaveFileFormat.ValidateTitle(value, "SaveGame.Title");
                EnsureHook();
                _title = validated;
            }
        }

        /// <summary>
        /// Reads the title of <paramref name="slot"/> (0..7) from its save file, or returns
        /// <c>null</c> when that slot has no file. Throws <see cref="GameplayException"/> when
        /// the file exists but is corrupt or not a Vice City save.
        /// </summary>
        public static string SlotTitle(int slot)
        {
            ValidateSlot(slot, "SaveGame.SlotTitle");
            GameplayRuntime.EnsureGameThread();

            string path = SlotPath(slot);
            if (!File.Exists(path))
                return null;

            return SaveFileFormat.ReadFileTitle(path);
        }

        /// <summary>
        /// Non-throwing variant of <see cref="SlotTitle"/>: false when the slot has no save
        /// file. An invalid slot still throws; a corrupt file throws on purpose (see
        /// <see cref="SlotTitle"/>).
        /// </summary>
        public static bool TryGetSlotTitle(int slot, out string title)
        {
            ValidateSlot(slot, "SaveGame.TryGetSlotTitle");
            GameplayRuntime.EnsureGameThread();

            string path = SlotPath(slot);
            if (!File.Exists(path))
            {
                title = null;
                return false;
            }

            title = SaveFileFormat.ReadFileTitle(path);
            return true;
        }

        /// <summary>
        /// Patches the description of an existing save file on disk, recomputes its checksum and
        /// refreshes the pause-menu slot info (<c>C_PcSave::PopulateSlotInfo</c>, 0x61D4A0).
        /// Titles are 1..22 printable characters. The file must be a valid Vice City save.
        /// </summary>
        public static void SetSlotTitle(int slot, string title)
        {
            ValidateSlot(slot, "SaveGame.SetSlotTitle");
            string validated = SaveFileFormat.ValidateTitle(title, "SaveGame.SetSlotTitle");
            GameplayRuntime.EnsureGameThread();

            string path = SlotPath(slot);
            SaveFileFormat.PatchFileTitle(path, validated);
            RefreshSlotInfo();
            Diagnostics.Info(string.Format("[SaveGame] slot {0} title set to '{1}'", slot + 1, validated));
        }

        /// <summary>Path of <paramref name="slot"/>'s save file as the game builds it.</summary>
        public static string GetSlotPath(int slot)
        {
            ValidateSlot(slot, "SaveGame.GetSlotPath");
            GameplayRuntime.EnsureGameThread();
            return SlotPath(slot);
        }

        /// <summary>Reads the title <c>PopulateSlotInfo</c> placed in the engine's slot table.</summary>
        internal static string SlotInfoTitle(int slot)
        {
            ValidateSlot(slot, "SaveGame.SlotInfoTitle");
            int address = SlotTitlesAddress + slot * SlotTitleStride;
            var text = new StringBuilder(64);
            for (int i = 0; i < SaveFileFormat.DescriptionBytes / 2; i++)
            {
                short value = Memory.ReadInt16(address + i * 2);
                if (value == 0)
                    break;
                text.Append((char)(ushort)value);
            }
            return text.ToString();
        }

        // Out of line: C_PcSave turns the game addresses into delegates in its static
        // constructor, which must not run while a guard in a public method throws.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void RefreshSlotInfo()
        {
            C_PcSave.Instance.PopulateSlotInfo();
        }

        private static string SlotPath(int slot)
        {
            string prefix = Memory.ReadString(SaveDirectoryBufferAddress, MaxPathLength);
            if (string.IsNullOrEmpty(prefix))
            {
                throw new GameplayException(
                    "SaveGame: the save directory is not initialised yet.\n" +
                    "        Call this from a ticking game (the front end sets it at startup) and not in the menu.");
            }

            return prefix + (slot + 1) + ".b";
        }

        private static void ValidateSlot(int slot, string operation)
        {
            if (slot < 0 || slot >= SlotCount)
            {
                throw new GameplayException(string.Format(
                    "{0}: slot {1} is outside 0..{2}.\n" +
                    "        Slots are 0-based: slot 0 is GTAVCsf1.b, slot 7 is GTAVCsf8.b.",
                    operation, slot, SlotCount - 1));
            }
        }

        private static void EnsureHook()
        {
            lock (HookSync)
            {
                if (_hook != null)
                    return;

                if (GameInfo.Game != GTAGame.ViceCity || GameInfo.Version != GTAVersion.ViceCity10en)
                {
                    throw new GameplayException(
                        "SaveGame.Title: the SaveSlot hook is only verified for Vice City 1.0 EN " +
                        "(detected " + GameInfo.Game + " / " + GameInfo.Version + ").");
                }

                byte[] actual;
                if (!GameInfo.TryReadImageBytes(GameInfo.ExecutablePath, SaveSlotAddress,
                        SaveSlotPrologue.Length, out actual) || !Matches(actual))
                {
                    throw new GameplayException(
                        "SaveGame.Title: 0x" + SaveSlotAddress.ToString("X") +
                        " does not look like C_PcSave::SaveSlot of Vice City 1.0 EN.\n" +
                        "        The hook was not installed; check the executable version.");
                }

                _detour = new SaveSlotFn(SaveSlotDetour);
                _hook = Memory.HookEx((IntPtr)SaveSlotAddress, _detour,
                    delegate(Memory.HookHandle created)
                    {
                        _original = created.GetOriginal<SaveSlotFn>();
                    });
            }
        }

        private static bool Matches(byte[] actual)
        {
            if (actual == null || actual.Length < SaveSlotPrologue.Length)
                return false;
            for (int i = 0; i < SaveSlotPrologue.Length; i++)
            {
                if (actual[i] != SaveSlotPrologue[i])
                    return false;
            }
            return true;
        }

        private static byte SaveSlotDetour(IntPtr self, int slot)
        {
            byte result = _original != null ? _original(self, slot) : (byte)2;
            string title = _title;
            if (result != 0 || string.IsNullOrEmpty(title))
                return result;

            try
            {
                string path = Memory.ReadString(SaveFileNameBufferAddress, MaxPathLength);
                if (string.IsNullOrEmpty(path))
                    path = SlotPath(slot);

                SaveFileFormat.PatchFileTitle(path, title);
                RefreshSlotInfo();
                Diagnostics.Info(string.Format("[SaveGame] slot {0} saved with the title '{1}'", slot + 1, title));
            }
            catch (Exception ex)
            {
                // A title must never make a save fail: the file is already written by the game.
                Diagnostics.Warn("[SaveGame] could not apply the save title: " + ex.Message);
            }

            return result;
        }
    }
}
