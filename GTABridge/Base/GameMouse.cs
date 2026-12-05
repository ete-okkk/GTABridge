using System;
using System.Runtime.InteropServices;
using GTABridge.ViceCity;

namespace GTABridge
{
    /// <summary>System mouse button, including the two vertical wheel gestures.</summary>
    public enum MouseButton
    {
        Left = 0,
        Right = 1,
        Middle = 2,
        WheelUp = 3,
        WheelDown = 4,
        X1 = 5,
        X2 = 6
    }

    /// <summary>
    /// One frame of mouse input. It is the pure, testable half of <see cref="GameMouse"/>:
    /// no native calls, no game addresses.
    /// </summary>
    internal struct MouseSnapshot
    {
        public float X;
        public float Y;
        public bool Left;
        public bool Right;
        public bool Middle;
        public bool WheelUp;
        public bool WheelDown;
        public bool X1;
        public bool X2;

        public bool IsDown(MouseButton button)
        {
            switch (button)
            {
                case MouseButton.Left: return Left;
                case MouseButton.Right: return Right;
                case MouseButton.Middle: return Middle;
                case MouseButton.WheelUp: return WheelUp;
                case MouseButton.WheelDown: return WheelDown;
                case MouseButton.X1: return X1;
                case MouseButton.X2: return X2;
                default: return false;
            }
        }
    }

    /// <summary>
    /// Turns a sequence of <see cref="MouseSnapshot"/> samples into down / just-pressed /
    /// just-released edges and a per-frame delta. Kept internal and free of native calls so
    /// the edge rules are unit-tested outside the game.
    /// </summary>
    internal sealed class MouseStateTracker
    {
        private const int ButtonCount = 7;

        private readonly bool[] _down = new bool[ButtonCount];
        private readonly bool[] _pressed = new bool[ButtonCount];
        private readonly bool[] _released = new bool[ButtonCount];

        private MouseSnapshot _previous;
        private bool _seeded;
        private float _deltaX;
        private float _deltaY;

        public float DeltaX { get { return _deltaX; } }
        public float DeltaY { get { return _deltaY; } }

        public void Update(MouseSnapshot sample)
        {
            if (_seeded)
            {
                _deltaX = sample.X - _previous.X;
                _deltaY = sample.Y - _previous.Y;
            }
            else
            {
                // The first frame has no previous position: a delta would be a jump from 0,0.
                _deltaX = 0f;
                _deltaY = 0f;
                _seeded = true;
            }

            for (int i = 0; i < ButtonCount; i++)
            {
                bool now = sample.IsDown((MouseButton)i);
                _pressed[i] = now && !_down[i];
                _released[i] = !now && _down[i];
                _down[i] = now;
            }

            _previous = sample;
        }

        /// <summary>Drops the movement accumulated so far and starts again from (x, y).</summary>
        public void Reset(float x, float y)
        {
            _previous.X = x;
            _previous.Y = y;
            _deltaX = 0f;
            _deltaY = 0f;
            _seeded = true;
        }

        public bool IsDown(MouseButton button)
        {
            return _down[Index(button)];
        }

        public bool JustPressed(MouseButton button)
        {
            return _pressed[Index(button)];
        }

        public bool JustReleased(MouseButton button)
        {
            return _released[Index(button)];
        }

        private static int Index(MouseButton button)
        {
            int index = (int)button;
            if (index < 0 || index >= ButtonCount)
                throw new ArgumentOutOfRangeException(nameof(button), "Unknown mouse button.");
            return index;
        }
    }

    /// <summary>
    /// Mouse of the system and of the game, exposed as <see cref="Game.Mouse"/>.
    ///
    /// <para>
    /// Everything is sampled once per frame from the game process (after
    /// <c>CGame::Process</c>), so <see cref="Delta"/> is the movement of <b>this</b> frame and
    /// <see cref="JustPressed"/> / <see cref="JustReleased"/> are real edges. Read it from
    /// <c>OnTick</c> / <c>OnDraw</c> or from a script, like the rest of the facade.
    /// </para>
    ///
    /// <para>
    /// <b>Cursor ownership.</b> <see cref="Visible"/> and <see cref="Captured"/> are requests,
    /// not direct Win32 calls. The SDK keeps its own <c>ShowCursor</c> balance (Win32 counts
    /// calls per thread, so calling it with true/false at random ends up with a duplicated or
    /// invisible cursor), and never touches the cursor while the front-end menu is open
    /// (<c>CMenuManager.MenuActive</c>). On <see cref="GameEvents.ExitGame"/> and
    /// <see cref="GameEvents.RestartGame"/> both requests are dropped and the cursor and the
    /// clip are restored, so a crash or a load cannot leave the game with a ghost cursor.
    /// </para>
    /// </summary>
    public sealed class GameMouse
    {
        /// <summary>Singleton exposed as <see cref="Game.Mouse"/>.</summary>
        internal static readonly GameMouse Shared = new GameMouse();
        #region Game addresses (gta-vc.exe 1.0 EN)
        /// <summary>CWorld::Pads (CPad[2]).</summary>
        private const int PadsAddress = 0x7DBCB0;
        /// <summary>CPad::_Size.</summary>
        private const int PadSize = 0x114;
        /// <summary>CPad::PCTempMouseState inside a pad.</summary>
        private const int PCTempMouseStateOffset = 0xC0;
        /// <summary>CPad::NewMouseControllerState.</summary>
        private const int NewMouseControllerStateAddress = 0x94D788;
        #endregion

        private static readonly MouseStateTracker Tracker = new MouseStateTracker();
        private static readonly object Sync = new object();

        private static bool _visible;
        private static bool _captured;
        private static bool _suppressLook;
        private static CMouseControllerState _suppressedState;
        private static bool _hasSuppressedState;
        private static bool _cursorVisible;
        private static bool _clipApplied;
        private static IntPtr _window;

        private static Memory.HookHandle _showCursorHook;
        private static Memory.HookHandle _setCursorHook;
        private static ShowCursorFn _originalShowCursor;
        private static SetCursorFn _originalSetCursor;
        private static bool _cursorHooksTried;
        private static uint _cursorThreadId;

        static GameMouse()
        {
            // Poll runs after the game refreshed the pads/mouse of the frame (CGame::Process
            // already returned), which is exactly the state a mod wants to read.
            GameEvents.GameProcess += Poll;
            // A second pass while the frame is being drawn: VC may hide the cursor after
            // CGame::Process (WM_SETCURSOR), so re-assert it as late as possible.
            GameEvents.DrawHud += PumpCursor;
            GameEvents.ExitGame += ReleaseAll;
            GameEvents.RestartGame += ReleaseAll;
        }

        private GameMouse()
        {
        }

        #region Read API
        /// <summary>Cursor position in client pixels of the game window (not world units).</summary>
        public CVector2D Position
        {
            get { return ReadPosition(); }
        }

        /// <summary>Mouse movement of this frame, in client pixels.</summary>
        public CVector2D Delta
        {
            get { return new CVector2D(Tracker.DeltaX, Tracker.DeltaY); }
        }

        /// <summary>True while the button (or wheel gesture) is held.</summary>
        public bool IsDown(MouseButton button)
        {
            return Tracker.IsDown(button);
        }

        /// <summary>True only on the frame the button went down.</summary>
        public bool JustPressed(MouseButton button)
        {
            return Tracker.JustPressed(button);
        }

        /// <summary>True only on the frame the button was released.</summary>
        public bool JustReleased(MouseButton button)
        {
            return Tracker.JustReleased(button);
        }
        #endregion

        #region Cursor
        /// <summary>
        /// True while the mod asks for the system cursor. The SDK balances
        /// <c>ShowCursor</c> itself and yields the cursor to the front-end while its menu is
        /// open; setting it to the value it already has is a no-op.
        /// </summary>
        public bool Visible
        {
            get { return _visible; }
            set
            {
                lock (Sync)
                {
                    if (_visible == value)
                        return;
                    _visible = value;
                    if (value)
                        EnsureCursorHooks();
                    UpdateCursorOwnership();
                }
            }
        }

        /// <summary>
        /// True while the cursor is clipped to the client area of the game window and was
        /// recentred once. Like <see cref="Visible"/>, the request is dropped on exit/restart.
        /// </summary>
        public bool Captured
        {
            get { return _captured; }
            set
            {
                lock (Sync)
                {
                    if (_captured == value)
                        return;
                    _captured = value;
                    UpdateCursorOwnership();
                }
            }
        }

        /// <summary>
        /// Forgets the movement accumulated so far and clears the history of the game, so
        /// entering/leaving a UI does not spin the camera with the jump of the cursor.
        /// </summary>
        public void ResetDelta()
        {
            CVector2D position = ReadPosition();
            Tracker.Reset(position.X, position.Y);

            if (!Game.IsPlaying || Game.IsShuttingDown)
                return;

            try
            {
                CPad.ClearMouseHistory();
            }
            catch (Exception ex)
            {
                Diagnostics.Error("GameMouse.ResetDelta", ex);
            }
        }
        #endregion

        #region Frame pump
        private static void Poll()
        {
            if (Game.IsShuttingDown)
                return;
            CVector2D position = ReadPosition();
            CMouseControllerState state = _hasSuppressedState
                ? _suppressedState
                : CPad.NewMouseControllerState;
            _hasSuppressedState = false;

            // CPad::UpdateMouse is the source of truth, but it has early outs (pads being
            // refreshed, DirectInput device not acquired) that skip the button copy for a
            // frame. Merging the OS state keeps a click from being lost; it is only read
            // while this is the foreground game window, so clicking another window is not
            // reported as game input.
            bool physical = Game.IsPlaying && IsGameWindowForeground();

            MouseSnapshot sample = new MouseSnapshot
            {
                X = position.X,
                Y = position.Y,
                Left = state.Lmb != 0 || (physical && IsPhysicalDown(VkLeftButton)),
                Right = state.Rmb != 0 || (physical && IsPhysicalDown(VkRightButton)),
                Middle = state.Mmb != 0 || (physical && IsPhysicalDown(VkMiddleButton)),
                WheelUp = state.WheelUp != 0,
                WheelDown = state.WheelDown != 0,
                X1 = state.Bmx1 != 0 || (physical && IsPhysicalDown(VkXButton1)),
                X2 = state.Bmx2 != 0 || (physical && IsPhysicalDown(VkXButton2))
            };

            Tracker.Update(sample);

            lock (Sync)
            {
                UpdateCursorOwnership();
            }
        }

        /// <summary>
        /// Late re-assert of the cursor during the draw phase. <c>GameProcess</c> can run before
        /// the window procedure that hides the cursor, so this makes the request stick for the
        /// frame that is about to be presented.
        /// </summary>
        private static void PumpCursor()
        {
            if (Game.IsShuttingDown)
                return;

            lock (Sync)
            {
                UpdateCursorOwnership();
            }
        }

        /// <summary>
        /// Applies the current requests without fighting the game: the front-end keeps its
        /// cursor while it is open, and the clip is only held while the game window is in
        /// front (Alt+Tab must not trap the cursor in a background window).
        ///
        /// <para>
        /// Vice City hides the cursor again every frame in gameplay, so the visible request is
        /// re-asserted on each <see cref="GameEvents.GameProcess"/> instead of being a one-shot
        /// <c>ShowCursor(TRUE)</c>. The counter is balanced: if it is already visible the extra
        /// increment is undone, so it never grows without limit.
        /// </para>
        /// </summary>
        private static void UpdateCursorOwnership()
        {
            bool frontEndOwnsCursor = IsFrontEndActive();

            if (_visible && !frontEndOwnsCursor)
            {
                if (IsGameWindowForeground())
                {
                    EnsureVisibility();
                    if (!_cursorVisible)
                    {
                        _cursorVisible = true;
                        LogCursorState();
                    }
                }
                else
                {
                    Diagnostics.Once("GameMouse.NotForeground", LogLevel.Info,
                        "GameMouse.Visible: la ventana del juego no esta en primer plano; " +
                        "el cursor se mostrara al volver.");
                }
            }
            else if (_visible && frontEndOwnsCursor)
            {
                Diagnostics.Once("GameMouse.FrontEnd", LogLevel.Info,
                    "GameMouse.Visible: menu del juego activo; el cursor lo gestiona el juego.");
            }
            else if (!_visible && !frontEndOwnsCursor && _cursorVisible)
            {
                HideCursor();
                _cursorVisible = false;
                Diagnostics.Info("GameMouse: cursor oculto");
            }
            // While the front-end is open the game owns the cursor: do not touch it.

            if (_captured && !frontEndOwnsCursor)
                ApplyClip(IsGameWindowForeground());
            else
                ApplyClip(false);
        }

        /// <summary>
        /// Moves the cursor to the centre of the game window. Used by <c>UiMode</c> when it
        /// opens: hiding the cursor does not freeze it, so without this the next UI would start
        /// wherever the invisible cursor wandered to. The surrounding frame is not clipped.
        /// </summary>
        internal static void CenterCursor()
        {
            if (!IsGameWindowForeground())
                return;

            RECT rect;
            if (!TryGetClientScreenRect(out rect))
                return;

            SetCursorPos((rect.Left + rect.Right) / 2, (rect.Top + rect.Bottom) / 2);
        }

        /// <summary>
        /// Makes the system cursor visible for this frame without letting the <c>ShowCursor</c>
        /// counter grow. If the game had already made it visible, the probe is undone; if it was
        /// hidden, the counter is raised to 0. <c>SetCursor</c> is also re-applied because VC's
        /// window procedure sets a blank cursor while the mouse look is active.
        /// </summary>
        private static void EnsureVisibility()
        {
            int result = NativeShowCursor(true);
            if (result > 0)
            {
                // It was already visible: undo our increment.
                NativeShowCursor(false);
            }
            else
            {
                while (result < 0)
                    result = NativeShowCursor(true);
            }

            NativeSetCursor(LoadCursor(IntPtr.Zero, IdcArrow));
        }

        /// <summary>
        /// Forces the cursor hidden on release. In gameplay VC wants it hidden anyway; while the
        /// front-end is open this is not called (the menu keeps its own cursor).
        /// </summary>
        private static void HideCursor()
        {
            int guard = 0;
            while (NativeShowCursor(false) >= 0 && guard++ < 64)
            {
            }
        }

        /// <summary>
        /// Hooks <c>user32!ShowCursor</c> and <c>user32!SetCursor</c> while a UI is visible. VC
        /// hides the cursor after our draw pass, so re-asserting it once per frame makes it
        /// flicker; intercepting the two calls is what keeps it on screen. The game's menu is
        /// never affected: with <c>CMenuManager.MenuActive</c> the detours pass through.
        /// </summary>
        private static void EnsureCursorHooks()
        {
            if (_cursorHooksTried)
                return;
            _cursorHooksTried = true;
            _cursorThreadId = GetCurrentThreadId();

            try
            {
                IntPtr user32 = GetModuleHandle("user32.dll");
                if (user32 == IntPtr.Zero)
                    return;

                IntPtr showCursor = GetProcAddress(user32, "ShowCursor");
                if (showCursor != IntPtr.Zero)
                {
                    _showCursorHook = Memory.HookEx(showCursor,
                        new ShowCursorFn(ShowCursorDetour),
                        delegate(Memory.HookHandle h)
                        {
                            _originalShowCursor = h.GetOriginal<ShowCursorFn>();
                        });
                    Diagnostics.Info("GameMouse: detour de ShowCursor instalado");
                }

                IntPtr setCursor = GetProcAddress(user32, "SetCursor");
                if (setCursor != IntPtr.Zero)
                {
                    _setCursorHook = Memory.HookEx(setCursor,
                        new SetCursorFn(SetCursorDetour),
                        delegate(Memory.HookHandle h)
                        {
                            _originalSetCursor = h.GetOriginal<SetCursorFn>();
                        });
                    Diagnostics.Info("GameMouse: detour de SetCursor instalado");
                }
            }
            catch (Exception ex)
            {
                Diagnostics.Error("GameMouse.EnsureCursorHooks", ex);
            }
        }

        private static int ShowCursorDetour(bool show)
        {
            if (_originalShowCursor == null)
                return 0;

            if (!show && _cursorVisible && GetCurrentThreadId() == _cursorThreadId &&
                !IsFrontEndActive())
            {
                // The mod owns the cursor: ignore the game hiding it.
                return 0;
            }

            return _originalShowCursor(show);
        }

        private static IntPtr SetCursorDetour(IntPtr cursor)
        {
            if (_originalSetCursor == null)
                return IntPtr.Zero;

            if (_cursorVisible && GetCurrentThreadId() == _cursorThreadId &&
                !IsFrontEndActive() && cursor == IntPtr.Zero)
            {
                cursor = LoadCursor(IntPtr.Zero, IdcArrow);
            }

            return _originalSetCursor(cursor);
        }

        private static int NativeShowCursor(bool show)
        {
            return _originalShowCursor != null ? _originalShowCursor(show) : ShowCursor(show);
        }

        private static IntPtr NativeSetCursor(IntPtr cursor)
        {
            return _originalSetCursor != null ? _originalSetCursor(cursor) : SetCursor(cursor);
        }

        /// <summary>One line of evidence for the in-game matrix: window rect vs screen size.</summary>
        private static void LogCursorState()
        {
            RECT client;
            bool hasRect = TryGetClientScreenRect(out client);
            int screenWidth = GetSystemMetrics(SmCxScreen);
            int screenHeight = GetSystemMetrics(SmCyScreen);

            Diagnostics.Info(hasRect
                ? "GameMouse: cursor visible; ventana (" + client.Left + "," + client.Top +
                    ")-(" + client.Right + "," + client.Bottom + ") pantalla " + screenWidth +
                    "x" + screenHeight
                : "GameMouse: cursor visible; no se pudo leer el rect de la ventana");
        }

        private static void ApplyClip(bool on)
        {
            if (on == _clipApplied)
                return;

            if (!on)
            {
                ClipCursorNull(IntPtr.Zero);
                _clipApplied = false;
                Diagnostics.Info("GameMouse: clip liberado (cursor libre)");
                return;
            }

            RECT rect;
            if (!TryGetClientScreenRect(out rect))
            {
                _clipApplied = false;
                Diagnostics.Once("GameMouse.ClipRect", LogLevel.Warn,
                    "GameMouse: Captured sin rect de ventana; no se aplica el clip.");
                return;
            }

            if (!ClipCursor(ref rect))
            {
                _clipApplied = false;
                Diagnostics.Once("GameMouse.ClipFailed", LogLevel.Warn,
                    "GameMouse: ClipCursor fallo; el cursor no queda atado a la ventana.");
                return;
            }

            _clipApplied = true;
            SetCursorPos((rect.Left + rect.Right) / 2, (rect.Top + rect.Bottom) / 2);
            Diagnostics.Info("GameMouse: clip activo (" + rect.Left + "," + rect.Top + ")-(" +
                rect.Right + "," + rect.Bottom + "); cursor al centro");
        }

        private static bool IsFrontEndActive()
        {
            try
            {
                // Only the open menu owns the cursor. ShowMouse is a preference that can stay
                // true during gameplay; using it here made Visible a no-op and left the cursor
                // hidden.
                return CMenuManager.FrontEndMenuManager.MenuActive;
            }
            catch
            {
                return false;
            }
        }

        private static bool IsGameWindowForeground()
        {
            IntPtr window = GameWindow;
            return window != IntPtr.Zero && GetForegroundWindow() == window;
        }

        /// <summary>Drops both requests and restores <c>ShowCursor</c> and <c>ClipCursor</c>.</summary>
        internal static void ReleaseAll()
        {
            lock (Sync)
            {
                _visible = false;
                _captured = false;
                _hasSuppressedState = false;
                HideCursor();
                _cursorVisible = false;
                ApplyClip(false);
                _window = IntPtr.Zero;
            }
        }
        #endregion

        #region Look gate (Phase 3 UiMode)
        /// <summary>
        /// While true, <c>CPad::UpdateMouse</c> is detoured and never reaches the game: the
        /// mouse cannot move the camera or fire. It is set by <c>UiMode</c>; there is no reason
        /// for a mod to touch it directly.
        /// </summary>
        internal static bool SuppressLook
        {
            get { return _suppressLook; }
            set
            {
                _suppressLook = value;
                if (!value)
                    _hasSuppressedState = false;
            }
        }

        /// <summary>
        /// Zeroes the mouse-derived controller state the game would consume this frame. Called
        /// from the <c>CPad::UpdateMouse</c> detour while <see cref="SuppressLook"/> is true,
        /// after <see cref="CaptureSuppressedMouse"/> already saved a copy for the mod. Uses the
        /// <c>Pads</c> global directly (no game call inside a detour).
        /// </summary>
        internal static void ZeroPadMouseState()
        {
            CControllerState zero = default(CControllerState);
            Memory.WriteStruct(PadsAddress + PCTempMouseStateOffset, zero);
            Memory.WriteStruct(PadsAddress + PadSize + PCTempMouseStateOffset, zero);
            Memory.WriteStruct(NewMouseControllerStateAddress, default(CMouseControllerState));
        }

        /// <summary>
        /// Copies the mouse state the game just sampled, so <see cref="Game.Mouse"/> keeps
        /// reporting real buttons and wheel gestures while the pad state is zeroed.
        /// </summary>
        internal static void CaptureSuppressedMouse()
        {
            _suppressedState = CPad.NewMouseControllerState;
            _hasSuppressedState = true;
        }
        #endregion

        #region Win32
        // Virtual-key codes of the system mouse buttons.
        private const int VkLeftButton = 0x01;
        private const int VkRightButton = 0x02;
        private const int VkMiddleButton = 0x04;
        private const int VkXButton1 = 0x05;
        private const int VkXButton2 = 0x06;

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        private const int GW_OWNER = 4;

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT point);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int virtualKey);

        private static bool IsPhysicalDown(int virtualKey)
        {
            return (GetAsyncKeyState(virtualKey) & 0x8000) != 0;
        }

        [DllImport("user32.dll")]
        private static extern bool ScreenToClient(IntPtr hWnd, ref POINT point);

        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr hWnd, ref POINT point);

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr hWnd, out RECT rect);

        [DllImport("user32.dll")]
        private static extern bool ClipCursor(ref RECT rect);

        [DllImport("user32.dll", EntryPoint = "ClipCursor")]
        private static extern bool ClipCursorNull(IntPtr rect);

        [DllImport("user32.dll")]
        private static extern bool SetCursorPos(int x, int y);

        [DllImport("user32.dll")]
        private static extern int ShowCursor(bool show);

        [DllImport("user32.dll")]
        private static extern IntPtr LoadCursor(IntPtr instance, IntPtr cursorName);

        [DllImport("user32.dll")]
        private static extern IntPtr SetCursor(IntPtr cursor);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int ShowCursorFn(bool show);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate IntPtr SetCursorFn(IntPtr cursor);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi)]
        private static extern IntPtr GetModuleHandle(string moduleName);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi)]
        private static extern IntPtr GetProcAddress(IntPtr module, string procName);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int index);

        private const int SmCxScreen = 0;
        private const int SmCyScreen = 1;

        /// <summary>IDC_ARROW (32512) as a resource id in the low word of the pointer.</summary>
        private static readonly IntPtr IdcArrow = (IntPtr)32512;

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr hWnd, uint command);

        [DllImport("user32.dll")]
        private static extern bool EnumThreadWindows(uint threadId, EnumWindowsProc callback, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentProcessId();

        private static CVector2D ReadPosition()
        {
            POINT point;
            if (!GetCursorPos(out point))
                return default(CVector2D);

            IntPtr window = GameWindow;
            if (window != IntPtr.Zero)
                ScreenToClient(window, ref point);

            return new CVector2D(point.X, point.Y);
        }

        private static IntPtr GameWindow
        {
            get
            {
                if (_window != IntPtr.Zero && IsWindow(_window))
                    return _window;

                _window = FindGameWindow();
                return _window;
            }
        }

        private static IntPtr FindGameWindow()
        {
            IntPtr foreground = GetForegroundWindow();
            if (foreground != IntPtr.Zero && IsCurrentProcessWindow(foreground))
                return foreground;

            IntPtr found = IntPtr.Zero;
            EnumWindowsProc callback = delegate(IntPtr hWnd, IntPtr lParam)
            {
                if (!IsWindowVisible(hWnd))
                    return true;
                if (GetWindow(hWnd, GW_OWNER) != IntPtr.Zero)
                    return true;
                found = hWnd;
                return false;
            };

            EnumThreadWindows(GetCurrentThreadId(), callback, IntPtr.Zero);
            return found;
        }

        private static bool IsCurrentProcessWindow(IntPtr window)
        {
            uint processId;
            GetWindowThreadProcessId(window, out processId);
            return processId == GetCurrentProcessId();
        }

        private static bool TryGetClientScreenRect(out RECT rect)
        {
            rect = default(RECT);

            IntPtr window = GameWindow;
            if (window == IntPtr.Zero)
                return false;

            RECT client;
            if (!GetClientRect(window, out client))
                return false;

            POINT topLeft = new POINT { X = client.Left, Y = client.Top };
            POINT bottomRight = new POINT { X = client.Right, Y = client.Bottom };
            if (!ClientToScreen(window, ref topLeft) || !ClientToScreen(window, ref bottomRight))
                return false;

            rect = new RECT
            {
                Left = topLeft.X,
                Top = topLeft.Y,
                Right = bottomRight.X,
                Bottom = bottomRight.Y
            };

            return rect.Right > rect.Left && rect.Bottom > rect.Top;
        }
        #endregion
    }
}
