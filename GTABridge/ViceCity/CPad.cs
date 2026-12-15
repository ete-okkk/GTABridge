using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Input pad of the game (plugin-sdk: CPad). Each process has two of them
    /// (<see cref="GetPad"/>), and the game refreshes them once per frame inside
    /// <c>CGame::Process</c> through <c>CPad::UpdatePads</c>, which copies the raw keyboard
    /// snapshot of the window procedure (<c>TempKeyState</c>) into <c>NewKeyState</c> and
    /// pushes the previous <c>NewKeyState</c> into <c>OldKeyState</c>.
    ///
    /// Everything here is gta-vc.exe 1.0 EN. Read the input from a <c>GameTicking</c> /
    /// <c>GameProcess</c> handler: by then the pads of the frame are already up to date.
    /// </summary>
    public partial class CPad
    {
        public int BaseAddress;

        public CPad(IntPtr address)
        {
            BaseAddress = address.ToInt32();
        }

        #region Keyboard snapshots (static globals, gta-vc.exe 1.0 EN)
        /// <summary>Keyboard state filled by the window procedure during this frame.</summary>
        private const int TempKeyStateAddress = 0x864A00;
        /// <summary>Keyboard state of this frame (copied from TempKeyState by UpdatePads).</summary>
        private const int NewKeyStateAddress = 0x7D15A8;
        /// <summary>Keyboard state of the previous frame (the old NewKeyState).</summary>
        private const int OldKeyStateAddress = 0x7DDB88;

        private static readonly CKeyboardState _tempKeyState = new CKeyboardState((IntPtr)TempKeyStateAddress);
        private static readonly CKeyboardState _newKeyState = new CKeyboardState((IntPtr)NewKeyStateAddress);
        private static readonly CKeyboardState _oldKeyState = new CKeyboardState((IntPtr)OldKeyStateAddress);

        /// <summary>Raw keyboard state as the window procedure recorded it this frame.</summary>
        public static CKeyboardState TempKeyState { get { return _tempKeyState; } }

        /// <summary>Keyboard state of the current frame; use it to test whether a key is down.</summary>
        public static CKeyboardState NewKeyState { get { return _newKeyState; } }

        /// <summary>Keyboard state of the previous frame; compare it with <see cref="NewKeyState"/> for edges.</summary>
        public static CKeyboardState OldKeyState { get { return _oldKeyState; } }

        /// <summary>char CPad::KeyBoardCheatString[30] @ 0xA10942.</summary>
        public const int KeyBoardCheatStringAddress = 0xA10942;

        /// <summary>
        /// The 30-byte keyboard cheat buffer (<c>CPad::KeyBoardCheatString</c>). Reads an empty
        /// string and ignores writes without the game mapped; otherwise clamps to 29 characters
        /// and null-terminates.
        /// </summary>
        public static string KeyBoardCheatString
        {
            get
            {
                if (!Memory.IsViceCityImage())
                    return string.Empty;
                return Memory.ReadString(KeyBoardCheatStringAddress, 30);
            }
            set
            {
                if (!Memory.IsViceCityImage())
                    return;
                Memory.ZeroMemory((IntPtr)KeyBoardCheatStringAddress, 30);
                Memory.WriteString(KeyBoardCheatStringAddress, value, 30);
            }
        }

        /// <summary>True while the key is down (state of the game of the current frame).</summary>
        public static bool IsKeyDown(System.Windows.Forms.Keys key)
        {
            return _newKeyState.IsKeyDown((int)key);
        }

        /// <summary>True while the key (Windows virtual-key code) is down in the game of the current frame.</summary>
        public static bool IsKeyDown(int virtualKey)
        {
            return _newKeyState.IsKeyDown(virtualKey);
        }

        /// <summary>
        /// True only on the frame the key went down: down now, up on the previous frame.
        /// This is the edge the game itself reacts to, so it fires exactly once per press.
        /// </summary>
        public static bool IsKeyJustPressed(System.Windows.Forms.Keys key)
        {
            return _newKeyState.IsKeyDown((int)key) && !_oldKeyState.IsKeyDown((int)key);
        }

        /// <summary>True only on the frame the key was released: up now, down on the previous frame.</summary>
        public static bool IsKeyJustReleased(System.Windows.Forms.Keys key)
        {
            return !_newKeyState.IsKeyDown((int)key) && _oldKeyState.IsKeyDown((int)key);
        }
        #endregion

        #region Mouse state (static globals, gta-vc.exe 1.0 EN)
        /// <summary>Raw mouse state of the frame, written by <see cref="UpdateMouse"/>.</summary>
        private const int NewMouseControllerStateAddress = 0x94D788;
        /// <summary>Raw mouse state of the previous frame.</summary>
        private const int OldMouseControllerStateAddress = 0x936908;

        /// <summary>
        /// Mouse buttons and axes the game sampled this frame. Read it instead of calling
        /// <c>CMousePointerStateHelper.GetMouseSetUp</c> again: the game already consumed the
        /// movement of the frame, so a second call would desynchronise the look.
        /// </summary>
        public static CMouseControllerState NewMouseControllerState
        {
            get { return Memory.ReadStruct<CMouseControllerState>(NewMouseControllerStateAddress); }
        }

        /// <summary>Mouse state of the previous frame (compare it with <see cref="NewMouseControllerState"/>).</summary>
        public static CMouseControllerState OldMouseControllerState
        {
            get { return Memory.ReadStruct<CMouseControllerState>(OldMouseControllerStateAddress); }
        }
        #endregion

        #region Static (cdecl) functions
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _GetPad(int padNumber);

        /// <summary>
        /// Pad of a pad number (0 = player pad). Goes through the game function so any
        /// pad remapping the game does is respected.
        /// </summary>
        public static CPad GetPad(int padNumber)
        {
            return new CPad(Memory.CallFunction<_GetPad>(0x4AB060)(padNumber));
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _CdeclAction();

        /// <summary>Refreshes every pad from the keyboard/mouse/joystick state (once per frame).</summary>
        public static void UpdatePads()
        {
            Memory.CallFunction<_CdeclAction>(0x4AB6C0)();
        }

        /// <summary>Reads the mouse into the pads.</summary>
        public static void UpdateMouse()
        {
            Memory.CallFunction<_CdeclAction>(0x4AD820)();
        }

        /// <summary>Drops the history of mouse movements.</summary>
        public static void ClearMouseHistory()
        {
            Memory.CallFunction<_CdeclAction>(0x4ADB30)();
        }

        /// <summary>Re-reads the pads after a savegame was loaded.</summary>
        public static void FixPadsAfterSave()
        {
            Memory.CallFunction<_CdeclAction>(0x4AB0A0)();
        }

        /// <summary>Resets the keyboard cheat buffer.</summary>
        public static void ResetCheats()
        {
            Memory.CallFunction<_CdeclAction>(0x4A9590)();
        }

        /// <summary>Prints the "no controller" error message of the frontend.</summary>
        public static void PrintErrorMessage()
        {
            Memory.CallFunction<_CdeclAction>(0x4A9660)();
        }

        /// <summary>Stops the shake of every pad.</summary>
        public static void StopPadsShaking()
        {
            Memory.CallFunction<_CdeclAction>(0x4AB080)();
        }

        /// <summary>
        /// <c>CPad::DoCheats()</c> (0x4AB090). In VC 1.0 EN the routine is a single
        /// <c>ret</c> (a leftover from III/SA), so this wrapper is a managed no-op and safe
        /// outside the game.
        /// </summary>
        public static void DoCheats()
        {
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _EditCodesFn(IntPtr outKeyCode, int a2);

        /// <summary>
        /// <c>CPad::EditCodesForControls(int* outKeyCode, int a2)</c> (0x4A90B0): scans the
        /// current key states and writes the selected control key code into
        /// <paramref name="outKeyCode"/> (at least 4 readable bytes). Null pointers are ignored.
        /// </summary>
        public static void EditCodesForControls(IntPtr outKeyCode, int a2)
        {
            if (outKeyCode == IntPtr.Zero || !Memory.IsReadable(outKeyCode, 4) ||
                !Memory.IsViceCityImage())
                return;
            Memory.CallFunction<_EditCodesFn>(0x4A90B0)(outKeyCode, a2);
        }
        #endregion

        #region Input getters (thiscall)
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate short _GetShort(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate byte _GetBool(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate int _GetInt(IntPtr _this);

        /// <summary>Accelerator amount (0..255).</summary>
        public short GetAccelerate()
        {
            return Memory.CallFunction<_GetShort>(0x4AA760)((IntPtr)BaseAddress);
        }

        /// <summary>Brake amount (0..255).</summary>
        public short GetBrake()
        {
            return Memory.CallFunction<_GetShort>(0x4AA960)((IntPtr)BaseAddress);
        }

        /// <summary>Handbrake amount (0..255).</summary>
        public short GetHandBrake()
        {
            return Memory.CallFunction<_GetShort>(0x4AA9B0)((IntPtr)BaseAddress);
        }

        /// <summary>Weapon key amount (0..255), used for the firing strength.</summary>
        public short GetWeapon()
        {
            return Memory.CallFunction<_GetShort>(0x4AA830)((IntPtr)BaseAddress);
        }

        /// <summary>Walk left/right analogue amount (-128..128).</summary>
        public short GetPedWalkLeftRight()
        {
            return Memory.CallFunction<_GetShort>(0x4AAE30)((IntPtr)BaseAddress);
        }

        /// <summary>Walk up/down analogue amount (-128..128).</summary>
        public short GetPedWalkUpDown()
        {
            return Memory.CallFunction<_GetShort>(0x4AAD40)((IntPtr)BaseAddress);
        }

        /// <summary>Steering left/right amount (-128..128).</summary>
        public short GetSteeringLeftRight()
        {
            return Memory.CallFunction<_GetShort>(0x4AAFD0)((IntPtr)BaseAddress);
        }

        /// <summary>Steering up/down amount (-128..128).</summary>
        public short GetSteeringUpDown()
        {
            return Memory.CallFunction<_GetShort>(0x4AAF50)((IntPtr)BaseAddress);
        }

        /// <summary>Car gun left/right analogue amount.</summary>
        public short GetCarGunLeftRight()
        {
            return Memory.CallFunction<_GetShort>(0x4AAEB0)((IntPtr)BaseAddress);
        }

        /// <summary>Car gun up/down analogue amount.</summary>
        public short GetCarGunUpDown()
        {
            return Memory.CallFunction<_GetShort>(0x4AAF00)((IntPtr)BaseAddress);
        }

        /// <summary>Analogue left/right amount of the pad.</summary>
        public short GetAnalogueLeftRight()
        {
            return Memory.CallFunction<_GetShort>(0x4AADC0)((IntPtr)BaseAddress);
        }

        /// <summary>Analogue up/down amount of the pad.</summary>
        public short GetAnalogueUpDown()
        {
            return Memory.CallFunction<_GetShort>(0x4AACC0)((IntPtr)BaseAddress);
        }

        /// <summary>True while the sprint key is held.</summary>
        public bool GetSprint()
        {
            return Memory.CallFunction<_GetBool>(0x4AA390)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True while the target/key is held.</summary>
        public bool GetTarget()
        {
            return Memory.CallFunction<_GetBool>(0x4AA4D0)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True while the horn is held.</summary>
        public bool GetHorn()
        {
            return Memory.CallFunction<_GetBool>(0x4AAB60)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True while the exit-vehicle key is held.</summary>
        public bool GetExitVehicle()
        {
            return Memory.CallFunction<_GetBool>(0x4AA8F0)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True while the car gun is being fired.</summary>
        public bool GetCarGunFired()
        {
            return Memory.CallFunction<_GetBool>(0x4AAA60)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True while the look-left key is held.</summary>
        public bool GetLookLeft()
        {
            return Memory.CallFunction<_GetBool>(0x4AAC90)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True while the look-right key is held.</summary>
        public bool GetLookRight()
        {
            return Memory.CallFunction<_GetBool>(0x4AAC60)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True while the look-behind key is held (on foot).</summary>
        public bool GetLookBehindForPed()
        {
            return Memory.CallFunction<_GetBool>(0x4AAC00)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True while the look-behind key is held (in a vehicle).</summary>
        public bool GetLookBehindForCar()
        {
            return Memory.CallFunction<_GetBool>(0x4AAC30)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True while the analogue pad is pressed up.</summary>
        public bool GetAnaloguePadUp()
        {
            return Memory.CallFunction<_GetBool>(0x4AA2B0)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True while the analogue pad is pressed down.</summary>
        public bool GetAnaloguePadDown()
        {
            return Memory.CallFunction<_GetBool>(0x4AA260)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True while the analogue pad is pressed left.</summary>
        public bool GetAnaloguePadLeft()
        {
            return Memory.CallFunction<_GetBool>(0x4AA200)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True while the analogue pad is pressed right.</summary>
        public bool GetAnaloguePadRight()
        {
            return Memory.CallFunction<_GetBool>(0x4AA1A0)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True on the frame the analogue pad stopped being pressed left.</summary>
        public bool GetAnaloguePadLeftJustUp()
        {
            return Memory.CallFunction<_GetBool>(0x4AA0D0)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True on the frame the analogue pad stopped being pressed right.</summary>
        public bool GetAnaloguePadRightJustUp()
        {
            return Memory.CallFunction<_GetBool>(0x4AA000)((IntPtr)BaseAddress) != 0;
        }
        #endregion

        #region Edges (thiscall): true only on the frame the action started
        /// <summary>True on the frame the jump key went down.</summary>
        public bool JumpJustDown()
        {
            return Memory.CallFunction<_GetBool>(0x4AA400)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True on the frame the duck key went down.</summary>
        public bool DuckJustDown()
        {
            return Memory.CallFunction<_GetBool>(0x4AA430)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True on the frame the target key went down.</summary>
        public bool TargetJustDown()
        {
            return Memory.CallFunction<_GetBool>(0x4AA460)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True on the frame the weapon key went down.</summary>
        public bool WeaponJustDown()
        {
            return Memory.CallFunction<_GetBool>(0x4AA7B0)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True on the frame the horn was pressed.</summary>
        public bool HornJustDown()
        {
            return Memory.CallFunction<_GetBool>(0x4AAAC0)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True on the frame the exit-vehicle key went down.</summary>
        public bool ExitVehicleJustDown()
        {
            return Memory.CallFunction<_GetBool>(0x4AA870)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True on the frame the car gun was fired.</summary>
        public bool CarGunJustDown()
        {
            return Memory.CallFunction<_GetBool>(0x4AA9F0)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True on the frame the cycle-weapon-left key went down.</summary>
        public bool CycleWeaponLeftJustDown()
        {
            return Memory.CallFunction<_GetBool>(0x4AA560)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True on the frame the cycle-weapon-right key went down.</summary>
        public bool CycleWeaponRightJustDown()
        {
            return Memory.CallFunction<_GetBool>(0x4AA530)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True on the frame the change-station key went down.</summary>
        public bool ChangeStationJustDown()
        {
            return Memory.CallFunction<_GetBool>(0x4AA590)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True on the frame the cycle-camera-mode key went down.</summary>
        public bool CycleCameraModeJustDown()
        {
            return Memory.CallFunction<_GetBool>(0x4AA630)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True on the frame the camera-mode-down key went down.</summary>
        public bool CycleCameraModeDownJustDown()
        {
            return Memory.CallFunction<_GetBool>(0x4AA6C0)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True on the frame the camera-mode-up key went down.</summary>
        public bool CycleCameraModeUpJustDown()
        {
            return Memory.CallFunction<_GetBool>(0x4AA700)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True on the frame the shift-target-left key went down.</summary>
        public bool ShiftTargetLeftJustDown()
        {
            return Memory.CallFunction<_GetBool>(0x4AA360)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True on the frame the shift-target-right key went down.</summary>
        public bool ShiftTargetRightJustDown()
        {
            return Memory.CallFunction<_GetBool>(0x4AA300)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True on the frame a pickup can be collected.</summary>
        public bool CollectPickupJustDown()
        {
            return Memory.CallFunction<_GetBool>(0x4A9F80)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True when the camera should be forced behind the player.</summary>
        public bool ForceCameraBehindPlayer()
        {
            return Memory.CallFunction<_GetBool>(0x4A9F00)((IntPtr)BaseAddress) != 0;
        }
        #endregion

        #region Look / zoom (thiscall)
        /// <summary>Camera look left/right while holding the look key.</summary>
        public int LookAroundLeftRight()
        {
            return Memory.CallFunction<_GetInt>(0x4A9A80)((IntPtr)BaseAddress);
        }

        /// <summary>Camera look up/down while holding the look key.</summary>
        public int LookAroundUpDown()
        {
            return Memory.CallFunction<_GetInt>(0x4A98F0)((IntPtr)BaseAddress);
        }

        /// <summary>Sniper camera look left/right.</summary>
        public int SniperModeLookLeftRight()
        {
            return Memory.CallFunction<_GetInt>(0x4A9D40)((IntPtr)BaseAddress);
        }

        /// <summary>Sniper camera look up/down.</summary>
        public int SniperModeLookUpDown()
        {
            return Memory.CallFunction<_GetInt>(0x4A9C40)((IntPtr)BaseAddress);
        }

        /// <summary>True on the frame the sniper zoomed in.</summary>
        public bool SniperZoomIn()
        {
            return Memory.CallFunction<_GetBool>(0x4A9E90)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>True on the frame the sniper zoomed out.</summary>
        public bool SniperZoomOut()
        {
            return Memory.CallFunction<_GetBool>(0x4A9E20)((IntPtr)BaseAddress) != 0;
        }

        /// <summary>Milliseconds since the pad was last touched.</summary>
        public int InputHowLongAgo()
        {
            return Memory.CallFunction<_GetInt>(0x4ADBD0)((IntPtr)BaseAddress);
        }
        #endregion

        #region Actions (thiscall)
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _Action(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ActionInt(IntPtr _this, int value);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ActionShortByte(IntPtr _this, short value, byte value2);

        /// <summary>Clears the pad state and optionally disables the player controls.</summary>
        public void Clear(byte disablePlayerControls)
        {
            Memory.CallFunction<_ActionInt>(0x4ADBE0)((IntPtr)BaseAddress, disablePlayerControls);
        }

        /// <summary>Resets the accumulator used by <see cref="AverageWeapon"/>.</summary>
        public void ResetAverageWeapon()
        {
            Memory.CallFunction<_Action>(0x4A98A0)((IntPtr)BaseAddress);
        }

        /// <summary>Starts shaking the pad for a duration with a frequency.</summary>
        public void StartShake(short duration, byte frequency)
        {
            Memory.CallFunction<_ActionShortByte>(0x4AD2E0)((IntPtr)BaseAddress, duration, frequency);
        }

        /// <summary>Stops a shake started with <see cref="StartShake"/>.</summary>
        public void StopShaking(int a1)
        {
            Memory.CallFunction<_ActionInt>(0x4AB070)((IntPtr)BaseAddress, a1);
        }

        /// <summary>Enables/disables the drunk-driving input delay.</summary>
        public void SetDrunkInputDelay(int enable)
        {
            Memory.CallFunction<_ActionInt>(0x4AD340)((IntPtr)BaseAddress, enable);
        }

        /// <summary>Appends a character to the keyboard cheat buffer of the pad.</summary>
        public void AddToPCCheatString(byte character)
        {
            Memory.CallFunction<_ActionInt>(0x4ABD20)((IntPtr)BaseAddress, character);
        }

        /// <summary>Updates this pad on its own (the game calls it from <c>UpdatePads</c>).</summary>
        public void Update(int a2)
        {
            Memory.CallFunction<_ActionInt>(0x4AB0C0)((IntPtr)BaseAddress, a2);
        }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ReconcileControllersFn(IntPtr _this, IntPtr result,
            ref CControllerState controller1, ref CControllerState controller2);

        /// <summary>
        /// <c>CPad::ReconcileTwoControllersInput(CControllerState const&amp;, CControllerState const&amp;)</c>
        /// (0x4AD350, instance method, returns 0x2A bytes through a hidden result pointer).
        /// Merges two controller snapshots into one. Returns the default state without a
        /// valid pad or outside the game.
        /// </summary>
        public CControllerState ReconcileTwoControllersInput(ref CControllerState controller1,
            ref CControllerState controller2)
        {
            if (BaseAddress == 0 || !Memory.IsReadable(BaseAddress, 4) ||
                !Memory.IsViceCityImage())
                return default(CControllerState);
            IntPtr result = Memory.Allocate(CControllerState._Size);
            try
            {
                Memory.ZeroMemory(result, CControllerState._Size);
                Memory.CallFunction<_ReconcileControllersFn>(0x4AD350)(
                    (IntPtr)BaseAddress, result, ref controller1, ref controller2);
                return Memory.ReadStruct<CControllerState>(result.ToInt32());
            }
            finally
            {
                Marshal.FreeHGlobal(result);
            }
        }

        /// <summary>
        /// Adds control groups to the disabled mask of this pad (VC:
        /// <c>CPad::SetDisablePlayerControls</c>, <c>DisablePlayerControls |= who</c>). While any
        /// group is disabled every <c>Get*</c> of the pad (movement, look, fire, jump...) returns
        /// nothing, so the game ignores the input. It does <b>not</b> touch the ped's damage
        /// flags: a frozen ped can still be shot or run over. For invulnerability use
        /// <see cref="CPlayerInfo.MakePlayerSafe"/> (<c>SET_PLAYER_CONTROL 0</c>).
        /// </summary>
        /// <param name="who">Groups to disable; <c>PLAYERCONTROL_PLAYERINFO</c> is the bit the game uses for the player.</param>
        public void SetDisablePlayerControls(ePlayerControl who)
        {
            DisablePlayerControls = (short)(DisablePlayerControls | (short)who);
        }

        /// <summary>
        /// Removes control groups from the disabled mask of this pad (VC:
        /// <c>CPad::SetEnablePlayerControls</c>, <c>DisablePlayerControls &amp;= ~who</c>). Only the
        /// groups named by <paramref name="who"/> are cleared; another caller's bits stay set.
        /// </summary>
        /// <param name="who">Groups to re-enable.</param>
        public void SetEnablePlayerControls(ePlayerControl who)
        {
            DisablePlayerControls = (short)(DisablePlayerControls & ~(short)who);
        }

        /// <summary>
        /// True while any group of the pad is disabled (VC: <c>CPad::ArePlayerControlsDisabled</c>).
        /// The game checks it in every input getter, so it tells whether the player is ignored.
        /// </summary>
        public bool ArePlayerControlsDisabled
        {
            get { return DisablePlayerControls != 0; }
        }
        #endregion
    }

    /// <summary>
    /// Groups of player controls that <see cref="CPad.DisablePlayerControls"/> can switch off
    /// (VC: the <c>PLAYERCONTROL_*</c> mask of <c>CPad</c>). The bits combine: while any of them
    /// is set the pad returns no input, and each caller clears only its own. The game sets
    /// <c>PLAYERCONTROL_PLAYERINFO</c> from <c>SET_PLAYER_CONTROL 0</c>, the cutscene bit while a
    /// cutscene runs and the phone bit during a call.
    /// </summary>
    [Flags]
    public enum ePlayerControl : short
    {
        /// <summary>No group disabled: the player has full control.</summary>
        PLAYERCONTROL_ENABLED = 0,
        /// <summary>Camera control (pad/mouse look).</summary>
        PLAYERCONTROL_CAMERA = 1,
        /// <summary>Unknown group 2; the game uses it like the others.</summary>
        PLAYERCONTROL_UNK2 = 2,
        /// <summary>Controls inside a garage.</summary>
        PLAYERCONTROL_GARAGE = 4,
        /// <summary>Unknown group 8; the game uses it like the others.</summary>
        PLAYERCONTROL_UNK8 = 8,
        /// <summary>Unknown group 16; the game uses it like the others.</summary>
        PLAYERCONTROL_UNK10 = 16,
        /// <summary>The bit <c>SET_PLAYER_CONTROL 0</c> sets (<c>MakePlayerSafe</c>).</summary>
        PLAYERCONTROL_PLAYERINFO = 32,
        /// <summary>Controls during a phone call.</summary>
        PLAYERCONTROL_PHONE = 64,
        /// <summary>Controls during a cutscene.</summary>
        PLAYERCONTROL_CUTSCENE = 128,
        /// <summary>Controls during a taxi shortcut.</summary>
        PLAYERCONTROL_SHORTCUT_TAXI = 256
    }
}
