using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>GenericGameStorage wrapper (Vice City 1.0 EN). cdecl functions + global. Addresses verified against plugin-sdk (GenericGameStorage.h/.cpp).</summary>
    public static class GenericGameStorage
    {
        /// <summary>Was a recent save game found that the user wants to load?</summary>
        public const int FoundRecentSavedGameWantToLoadAddress = 0xA10B6E; // bool

        /// <summary><c>b_FoundRecentSavedGameWantToLoad</c> — global @ 0xA10B6E.</summary>
        public static bool FoundRecentSavedGameWantToLoad
        {
            get => Memory.Read1bBool(FoundRecentSavedGameWantToLoadAddress);
            set => Memory.Write1bBool(FoundRecentSavedGameWantToLoadAddress, value);
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _IntBoolFn(int slot);

        private static _IntBoolFn _CheckSlotDataValidStorage;
        private static _IntBoolFn _CheckSlotDataValid =>
            _CheckSlotDataValidStorage ?? (_CheckSlotDataValidStorage = Memory.CallFunction<_IntBoolFn>(0x61A6C0));

        /// <summary>CheckSlotDataValid — 0x61A6C0.</summary>
        public static bool CheckSlotDataValid(int slot) => _CheckSlotDataValid(slot);
    }
}
