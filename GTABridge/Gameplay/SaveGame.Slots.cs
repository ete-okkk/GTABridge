using System;
using System.IO;
using System.Runtime.CompilerServices;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    public static partial class SaveGame
    {
        private static void EnsureGameReady(string operation)
        {
            GameplayRuntime.EnsureGameThread();
            if (!GameplayRuntime.IsAttached || !Game.IsPlaying)
            {
                throw new GameplayException(
                    operation + ": no playable game is attached.\n" +
                    "        Saving, deleting and refreshing slots are engine operations: call them " +
                    "from OnTick/OnDraw on the game thread with a loaded, playable game (not from " +
                    "the front end or a loading screen).");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static eSaveSlot SaveSlotNative(int slot)
        {
            C_PcSave save = C_PcSave.Instance;
            eSaveSlot result = save.SaveSlot(slot);
            if (result == eSaveSlot.SLOT_OK)
                save.PopulateSlotInfo();
            return result;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool DeleteSlotNative(int slot)
        {
            C_PcSave save = C_PcSave.Instance;
            bool deleted = save.DeleteSlot(slot);
            if (deleted)
                save.PopulateSlotInfo();
            return deleted;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void PopulateSlotInfoNative()
        {
            C_PcSave.Instance.PopulateSlotInfo();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static eSaveStatus ErrorCodeNative()
        {
            return C_PcSave.Instance.ErrorCode;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool CheckSlotDataValidNative(int slot)
        {
            return GenericGameStorage.CheckSlotDataValid(slot);
        }

        /// <summary>
        /// Writes the current game to <paramref name="slot"/> (0..7) through
        /// <c>C_PcSave::SaveSlot</c> (0x61D8B0), the same routine the pause menu uses, and
        /// refreshes the engine's slot table. Returns the engine's <see cref="eSaveSlot"/> result;
        /// <see cref="ErrorCode"/> holds the detailed <see cref="eSaveStatus"/>.
        ///
        /// <para>
        /// Preconditions: must be called on the game thread with a loaded, playable game and an
        /// initialised save directory (the front end sets it); do not call it from the front end,
        /// a loading screen or a cutscene. The call writes <c>GTAVCsfN.b</c> and has the same
        /// side effects as saving from the pause menu. If <see cref="Title"/> is set, the existing
        /// SaveSlot hook patches the new file's title.
        /// </para>
        /// </summary>
        public static eSaveSlot SaveSlot(int slot)
        {
            const string Operation = "SaveGame.SaveSlot";
            ValidateSlot(slot, Operation);
            EnsureGameReady(Operation);
            return SaveSlotNative(slot);
        }

        /// <summary>
        /// Deletes the save file of <paramref name="slot"/> through <c>C_PcSave::DeleteSlot</c>
        /// (0x61D430) and refreshes the slot table. Returns false if the engine could not delete
        /// the file (for example an empty or already missing slot after a refused delete).
        /// Same game-thread and playable-game preconditions as <see cref="SaveSlot(int)"/>.
        /// </summary>
        public static bool DeleteSlot(int slot)
        {
            const string Operation = "SaveGame.DeleteSlot";
            ValidateSlot(slot, Operation);
            EnsureGameReady(Operation);
            return DeleteSlotNative(slot);
        }

        /// <summary>
        /// Refreshes <c>C_PcSave</c>'s slot table (<c>PopulateSlotInfo</c>, 0x61D4A0).
        /// Requires the game thread and a playable game.
        /// </summary>
        public static void PopulateSlotInfo()
        {
            const string Operation = "SaveGame.PopulateSlotInfo";
            EnsureGameReady(Operation);
            PopulateSlotInfoNative();
        }

        /// <summary>
        /// Last save/load result code (<c>C_PcSave::nErrorCode</c>). Requires the game thread.
        /// </summary>
        public static eSaveStatus ErrorCode
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return ErrorCodeNative();
            }
        }

        /// <summary>
        /// Validates a slot's save data through <c>GenericGameStorage::CheckSlotDataValid</c>
        /// (0x61A6C0). Requires the game thread and a playable game; returns false for an empty,
        /// corrupt or unreadable slot.
        /// </summary>
        public static bool CheckSlotDataValid(int slot)
        {
            const string Operation = "SaveGame.CheckSlotDataValid";
            ValidateSlot(slot, Operation);
            EnsureGameReady(Operation);
            return CheckSlotDataValidNative(slot);
        }

        /// <summary>Alias of <see cref="CheckSlotDataValid(int)"/>.</summary>
        public static bool IsSlotValid(int slot)
        {
            return CheckSlotDataValid(slot);
        }

        /// <summary>
        /// Pure file inspection: returns <see cref="eSaveSlot.SLOT_EMPTY"/> when the file does
        /// not exist, <see cref="eSaveSlot.SLOT_CORRUPTED"/> when it cannot be read or fails the
        /// VC save block/checksum validation, and <see cref="eSaveSlot.SLOT_OK"/> otherwise.
        /// It does not touch the game and is safe in tests or tools.
        /// </summary>
        public static eSaveSlot InspectSlotFile(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return eSaveSlot.SLOT_EMPTY;
            try
            {
                byte[] data = File.ReadAllBytes(path);
                string reason;
                return SaveFileFormat.IsValid(data, out reason)
                    ? eSaveSlot.SLOT_OK
                    : eSaveSlot.SLOT_CORRUPTED;
            }
            catch (IOException)
            {
                return eSaveSlot.SLOT_CORRUPTED;
            }
            catch (UnauthorizedAccessException)
            {
                return eSaveSlot.SLOT_CORRUPTED;
            }
        }

        /// <summary>Inspects the save file of <paramref name="slot"/> (0..7) on disk.</summary>
        public static eSaveSlot InspectSlot(int slot)
        {
            ValidateSlot(slot, "SaveGame.InspectSlot");
            GameplayRuntime.EnsureGameThread();
            return InspectSlotFile(SlotPath(slot));
        }
    }
}
