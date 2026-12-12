using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>Corner of the game's client area where an external window is anchored.</summary>
    public enum UiCorner
    {
        /// <summary>Top-left (the default).</summary>
        TopLeft,
        /// <summary>Top-right.</summary>
        TopRight,
        /// <summary>Bottom-left.</summary>
        BottomLeft,
        /// <summary>Bottom-right.</summary>
        BottomRight,
        /// <summary>Centered horizontally, at the top margin.</summary>
        TopCenter,
        /// <summary>Centered horizontally, at the bottom margin.</summary>
        BottomCenter,
        /// <summary>
        /// Centered in the game's client area (the margin only applies when the window does
        /// not fit).
        /// </summary>
        Center
    }

    /// <summary>
    /// Hosts a WinForms form as an external window over the game, so a mod can use the
    /// designer (<c>Form.cs</c> + <c>Form.Designer.cs</c>) and let the SDK deal with the
    /// hard parts.
    ///
    /// <para>
    /// The helper owns:
    /// </para>
    /// <list type="bullet">
    /// <item>a dedicated STA thread with its own message loop (WinForms is not safe on the
    /// game thread);</item>
    /// <item><c>WS_EX_NOACTIVATE</c> present when the window is created (and not only applied
    /// afterwards), so neither a click nor the first show takes the focus from the game (in
    /// Vice City, losing the focus opens the pause menu and stops the tick);</item>
    /// <item>the position: anchored to the client area of the game window, not to the
    /// screen, so it lands on the monitor the game uses and follows it when the game
    /// window moves;</item>
    /// <item><see cref="UiMode"/> (system cursor visible, mouse look gated) and
    /// <c>SET_PLAYER_CONTROL</c> while the window is open, plus the restore on every exit
    /// path (close, death, arrest, load, back to the frontend);</item>
    /// <item>a two-way bridge: <see cref="Post"/> (game thread to the window) and
    /// <see cref="RunInGame"/> (window to the game thread).</item>
    /// </list>
    ///
    /// <para>
    /// <b>The mod only designs the form.</b> The class does not have to derive from anything:
    /// it is a normal <see cref="Form"/> created by the Visual Studio designer.
    /// </para>
    ///
    /// <code>
    /// // Plugin.cs
    /// public sealed class Plugin : VCPlugin, IPlugin
    /// {
    ///     public void OnTick()
    ///     {
    ///         UiWindow&lt;MenuForm&gt;.Tick(Keys.NumPad7);   // NUM7 opens and closes it
    ///         UiWindow&lt;MenuForm&gt;.Post(f => f.SetHealth(Player.Local.Health));
    ///     }
    ///
    ///     public void Shutdown() { UiWindow&lt;MenuForm&gt;.Close(); }
    /// }
    ///
    /// // MenuForm.cs (designed in Visual Studio)
    /// private void money_Click(object sender, EventArgs e)
    /// {
    ///     UiWindow&lt;MenuForm&gt;.RunInGame(delegate { Game.PlayerInfo.Money += 1000; });
    /// }
    /// </code>
    ///
    /// <para>
    /// The form's own events (buttons, lists) run on the window thread: they can read their
    /// own controls, never the game. Everything that touches the game goes through
    /// <see cref="RunInGame"/>, and everything that touches the window goes through
    /// <see cref="Post"/>. This is the same rule the rest of the layer follows, without the
    /// mod having to write a single queue.
    /// </para>
    ///
    /// <para>
    /// <b>Not visible over exclusive fullscreen.</b> Like <c>AllocConsole</c>, an external
    /// window cannot be drawn over a truly exclusive fullscreen device; in windowed or
    /// borderless mode it works.
    /// </para>
    /// </summary>
    /// <typeparam name="TForm">
    /// The form to host. It needs the parameterless constructor the designer generates.
    /// </typeparam>
    public static class UiWindow<TForm> where TForm : Form, new()
    {
        // Configuration. Read on the window thread when the form is created or opened, so set
        // it before the first open (a change while the window is open applies the next time).
        private static int _margin = 24;
        private static UiCorner _corner = UiCorner.TopLeft;
        private static Point? _position;
        private static Point _offset;
        private static bool _clickThrough;
        private static bool _freezePlayer = true;
        private static bool _protectPlayer;
        private static bool _keepOpenOnDeath;
        private static double _backgroundOpacity;
        private static Color _backgroundColor = Color.Black;

        // Shared state. Every field is written by the game thread and read by the window
        // thread (or the other way around); volatile makes the writes visible without locks.
        private static volatile bool _open;
        private static volatile bool _closeRequested;
        private static volatile int _clientX;
        private static volatile int _clientY;
        private static volatile int _clientWidth;
        private static volatile int _clientHeight;

        // Handle of the game window, published by the game thread for the window thread: the
        // window thread checks it every tick to hide the form when the game is minimized or
        // hidden, even if the game stops ticking. IntPtr reads/writes are atomic on x86.
        private static IntPtr _publishedGameWindow;

        // Pause/front-end menu state. Read on the game thread from GameProcess (the mod's tick
        // is skipped while the game is paused) and read by the window thread to hide the form.
        private static volatile bool _gameMenuActive;
        private static bool _gameStateSubscribed;

        private static readonly ConcurrentQueue<Action> ToGame = new ConcurrentQueue<Action>();
        private static readonly ConcurrentQueue<Action<TForm>> ToWindow =
            new ConcurrentQueue<Action<TForm>>();

        // Channels live as long as the process: they are the typed path for the data the game
        // sends to the window. The slot keeps non-generic delegates so the window thread can
        // drain every channel without knowing its type.
        private static readonly Dictionary<string, ChannelSlot> Channels =
            new Dictionary<string, ChannelSlot>(StringComparer.Ordinal);
        private static readonly object ChannelsLock = new object();

        private sealed class ChannelSlot
        {
            public object Channel;
            public Action Deliver;
            public Action Discard;
        }

        // Game thread only.
        private static UiMode _ui;
        private static bool _needRestoreControl;
        private static bool _deathHold;
        private static bool _inputFrozen;
        private static bool _padAlreadyDisabled;
        private static IntPtr _gameWindow;

        // Started by the game thread and cleared by the window thread if the form cannot be
        // created, so the next Open retries instead of staying silent forever.
        private static volatile bool _uiThreadStarted;

        private static readonly string Name = typeof(TForm).Name;

        #region Configuration

        /// <summary>
        /// Distance in pixels between the window and the border of the game's client area.
        /// 24 by default.
        /// </summary>
        public static int Margin
        {
            get { return _margin; }
            set { _margin = value < 0 ? 0 : value; }
        }

        /// <summary>Corner of the game's client area the window opens at. Top-left by default.</summary>
        public static UiCorner Corner
        {
            get { return _corner; }
            set { _corner = value; }
        }

        /// <summary>
        /// Exact position of the window inside the game's client area, in client pixels
        /// (the top-left of the client area is <c>0, 0</c>). When set it overrides
        /// <see cref="Corner"/>, <see cref="Margin"/> and <see cref="Offset"/>.
        /// Null by default: the window uses the corner and the margin.
        /// </summary>
        public static Point? Position
        {
            get { return _position; }
            set { _position = value; }
        }

        /// <summary>
        /// Pixels added to the position chosen by <see cref="Corner"/> and
        /// <see cref="Margin"/>: negative moves it left/up, positive right/down. It is
        /// ignored when <see cref="Position"/> is set. Zero by default.
        /// </summary>
        public static Point Offset
        {
            get { return _offset; }
            set { _offset = value; }
        }

        /// <summary>
        /// Makes the window a HUD: <c>WS_EX_TRANSPARENT</c> and <c>WS_EX_LAYERED</c>, so the
        /// system skips it on the hit test and every click goes to the game. While it is a
        /// HUD the helper does not enter <see cref="UiMode"/> and does not block the player,
        /// and its buttons cannot be clicked (the toggle key still closes it). False by
        /// default: an interactive window.
        /// </summary>
        public static bool ClickThrough
        {
            get { return _clickThrough; }
            set { _clickThrough = value; }
        }

        /// <summary>
        /// While the window is open the player does not receive input (no walking, jumping,
        /// shooting, entering cars or moving the camera with WASD or the pad), which is what an
        /// interactive menu wants. True by default.
        ///
        /// <para>
        /// It switches off the player-control groups of the pad
        /// (<see cref="CPad.SetDisablePlayerControls"/>, the <c>CPad.DisablePlayerControls</c>
        /// mask the game reads in every input getter). It does <b>not</b> touch the ped's damage
        /// flags, so the player can still be shot, run over, exploded or killed while the window
        /// is open: it is "frozen", not "safe". That is deliberate, because a menu that opens
        /// during a mission must not make the player invulnerable. For a real pause screen add
        /// <see cref="ProtectPlayer"/>.
        /// </para>
        ///
        /// <para>
        /// Only the bit this window writes is cleared on close (and only if the game had not
        /// already disabled the controls for another reason), so a mission's own
        /// <c>SET_PLAYER_CONTROL 0</c> is left alone. Read when the window opens.
        /// </para>
        /// </summary>
        public static bool FreezePlayer
        {
            get { return _freezePlayer; }
            set { _freezePlayer = value; }
        }

        /// <summary>
        /// Additionally makes the player invulnerable while the window is open. False by default:
        /// <see cref="FreezePlayer"/> only takes the input away.
        ///
        /// <para>
        /// This is <c>SET_PLAYER_CONTROL 0</c> → <c>CPlayerInfo::MakePlayerSafe(true)</c>: the ped
        /// becomes bullet, fire, explosion, collision and melee proof and
        /// <c>m_bCanBeDamaged = false</c>, so nothing kills it (not even <c>ExplodeHead</c> or a
        /// health of zero) until the window closes. It also stops the law enforcers, extinguishes
        /// fires and clears projectiles around the player. Use it for a real pause screen, not for
        /// a debug menu that has to be able to kill: with it on, a menu must close first or give
        /// the control back for the hit.
        /// </para>
        ///
        /// <para>
        /// It implies the input freeze. The restore assumes the player had control when the
        /// window opened. Read when the window opens.
        /// </para>
        /// </summary>
        public static bool ProtectPlayer
        {
            get { return _protectPlayer; }
            set { _protectPlayer = value; }
        }

        /// <summary>
        /// Opacity of the window background, from 0 (default) to 1. Zero leaves the keyed
        /// background fully transparent, as the form is: the game shows through it. Above zero
        /// the helper puts a translucent window of <see cref="BackgroundColor"/> behind the form,
        /// so the game is still visible through the background but dimmed, while the controls are
        /// painted by the form at their own opacity (fully opaque unless the form sets
        /// <see cref="Form.Opacity"/>).
        /// </summary>
        /// <remarks>
        /// <para>
        /// This is the background-only counterpart of <see cref="Form.Opacity"/>, which fades the
        /// whole window, controls included: Windows Forms cannot paint a top-level window's
        /// background with partial alpha, so the translucency is a second window underneath.
        /// </para>
        /// <para>
        /// The form background has to disappear for the veil to be seen. If the form has no
        /// <see cref="Form.TransparencyKey"/> the helper uses its <see cref="Control.BackColor"/>,
        /// so every control that paints that same color is part of the background too; the
        /// Designer's <b>Window &gt; Transparent background</b> sets the pair and shows it on the
        /// canvas. Read when the form is created: set it before the first open.
        /// </para>
        /// </remarks>
        public static double BackgroundOpacity
        {
            get { return _backgroundOpacity; }
            set
            {
                if (double.IsNaN(value) || value < 0)
                    _backgroundOpacity = 0;
                else
                    _backgroundOpacity = value > 1 ? 1 : value;
            }
        }

        /// <summary>
        /// False by default: a death or an arrest closes the window. When true the form stays
        /// open through Wasted/Busted and re-arms the cursor and the player control when the
        /// player respawns, so a debug menu can kill the player without closing itself. A load
        /// or a return to the frontend still closes it.
        ///
        /// <para>
        /// It does not decide whether the player can die: that is <see cref="FreezePlayer"/>
        /// (input only, the ped is still damageable) and <see cref="ProtectPlayer"/> (also
        /// invulnerable). With the defaults the player can be killed with the window open, so a
        /// debug menu needs nothing else; a menu that protects has to give the control back for
        /// the hit or turn <see cref="ProtectPlayer"/> off.
        /// </para>
        /// </summary>
        public static bool KeepOpenOnDeath
        {
            get { return _keepOpenOnDeath; }
            set { _keepOpenOnDeath = value; }
        }

        /// <summary>
        /// Color of the veil painted behind the form when <see cref="BackgroundOpacity"/> is above
        /// zero. Black by default: it dims the game like a dark menu background. Read when the
        /// form is created.
        /// </summary>
        public static Color BackgroundColor
        {
            get { return _backgroundColor; }
            set { _backgroundColor = value; }
        }

        #endregion

        #region State

        /// <summary>True while the window is open (the request, not the paint).</summary>
        public static bool IsOpen
        {
            get { return _open; }
        }

        /// <summary>
        /// Runs the window logic: call it from <c>OnTick</c> every frame (or from the loop of a
        /// <see cref="Script"/>). Handles the queued actions (<see cref="RunInGame"/>,
        /// <see cref="RequestClose"/>), the safety close (death, arrest, load, frontend) and the
        /// restore of the player control.
        ///
        /// <para>
        /// It does <b>not</b> open or close the window: for the toggle key use
        /// <see cref="Toggle(Keys)"/> (or <see cref="Tick(Keys)"/>, which does both), and to choose
        /// the moment yourself call <see cref="Toggle()"/>.
        /// </para>
        /// </summary>
        public static void Update()
        {
            EnsureGameStateSubscription();

            if (_closeRequested)
            {
                _closeRequested = false;
                Close();
            }

            // The world the window was opened on is gone: the cursor and the control belong to
            // a ped that no longer exists. UiMode restores itself on those events; the player
            // control is ours. With KeepOpenOnDeath a Wasted/Busted holds the window over the
            // fade and the respawn instead of closing it.
            if (_open && !Game.IsPlaying && !_deathHold)
                Close();

            // Back in the world after the death: take the cursor and the control again.
            if (_open && _deathHold && Game.IsPlaying)
            {
                _deathHold = false;
                Rearm();
            }

            if (_needRestoreControl && Player.Local.Exists)
            {
                _needRestoreControl = false;
                Player.Local.SetControl(true);
            }

            Action action;
            while (ToGame.TryDequeue(out action))
            {
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    Diagnostics.Error("UiWindow<" + Name + ">.RunInGame", ex);
                }
            }

            // Publish the game window so the window thread can place and follow itself.
            if (_open)
                PublishClientRect();
        }

        /// <summary>Old name of <see cref="Update"/>.</summary>
        public static void Tick()
        {
            Update();
        }

        /// <summary>
        /// <see cref="Toggle(Keys)"/> plus <see cref="Update"/>: one call per frame is enough,
        /// for example <c>UiWindow&lt;MyForm&gt;.Tick(Keys.NumPad7)</c>. Use
        /// <see cref="Toggle(Keys)"/> and <see cref="Update"/> separately when the window is
        /// toggled by something else (a button, an event, your own key handling).
        /// </summary>
        /// <param name="toggleKey">Key that opens the window and closes it again.</param>
        public static void Tick(Keys toggleKey)
        {
            Toggle(toggleKey);
            Update();
        }

        /// <summary>
        /// Toggles the window when <paramref name="toggleKey"/> was just pressed this frame:
        /// <c>UiWindow&lt;MyForm&gt;.Toggle(Keys.NumPad7)</c>.
        /// </summary>
        /// <param name="toggleKey">Key that opens the window and closes it again.</param>
        public static void Toggle(Keys toggleKey)
        {
            if (GameEvents.IsKeyJustPressed(toggleKey))
                Toggle();
        }

        /// <summary>
        /// Subscribes once to <see cref="GameEvents.GameProcess"/> to read the pause/front-end
        /// menu state, and to the world events that hold or end the window. The pause state
        /// cannot be read from <see cref="Update"/>: the mod's tick is skipped while the game is
        /// paused, which is exactly when the window has to hide.
        /// </summary>
        private static void EnsureGameStateSubscription()
        {
            if (_gameStateSubscribed)
                return;

            _gameStateSubscribed = true;
            GameEvents.GameProcess += PublishGameState;
            GameEvents.Wasted += OnDeathOrArrest;
            GameEvents.Busted += OnDeathOrArrest;
            GameEvents.RestartGame += OnWorldGone;
            GameEvents.ExitGame += OnWorldGone;
        }

        /// <summary>
        /// A Wasted/Busted with <see cref="KeepOpenOnDeath"/> keeps the window over the fade; the
        /// respawn re-arms it. Without the option the update closes it, as always.
        /// </summary>
        private static void OnDeathOrArrest()
        {
            if (_open && _keepOpenOnDeath)
                _deathHold = true;
        }

        /// <summary>
        /// A load or a return to the frontend is not a death: the hold ends and the next update
        /// closes the window as usual.
        /// </summary>
        private static void OnWorldGone()
        {
            _deathHold = false;
        }

        /// <summary>
        /// The player respawned with the window held open by <see cref="KeepOpenOnDeath"/>:
        /// UiMode restored the cursor on Wasted, so take it and freeze the input again
        /// (<see cref="ProtectPlayer"/> also makes the new ped safe again).
        /// </summary>
        private static void Rearm()
        {
            if (!_clickThrough)
            {
                _ui = UiMode.Begin();

                if (_freezePlayer)
                {
                    // Force the bit: a load may have reset the pad mask, and the ownership
                    // recorded by Open is still the right one (do not recompute it here, or the
                    // close would not clear our own bit).
                    _inputFrozen = true;
                    CPad.GetPad(0).SetDisablePlayerControls(ePlayerControl.PLAYERCONTROL_PLAYERINFO);
                }

                if (_protectPlayer && Player.Local.Exists)
                    Player.Local.SetControl(false);
            }

            _hiddenByGame = false;
            PublishClientRect();

            Diagnostics.Info("UiWindow<" + Name + ">: re-armed after death");
        }

        /// <summary>
        /// Freezes or releases the player input through the pad mask. It records whether the game
        /// had the bit set on its own (a mission's <c>SET_PLAYER_CONTROL 0</c>, a cutscene), so
        /// closing the window never re-enables controls somebody else disabled.
        /// </summary>
        private static void FreezeInput(bool freeze)
        {
            CPad pad = CPad.GetPad(0);

            if (freeze)
            {
                if (_inputFrozen)
                    return;

                _padAlreadyDisabled =
                    (pad.DisablePlayerControls & (short)ePlayerControl.PLAYERCONTROL_PLAYERINFO) != 0;

                pad.SetDisablePlayerControls(ePlayerControl.PLAYERCONTROL_PLAYERINFO);
                _inputFrozen = true;
            }
            else
            {
                if (!_inputFrozen)
                    return;

                _inputFrozen = false;

                if (!_padAlreadyDisabled)
                    pad.SetEnablePlayerControls(ePlayerControl.PLAYERCONTROL_PLAYERINFO);
            }
        }

        /// <summary>
        /// Reads the menu state on the game thread. The address is validated first so a test or
        /// the Studio can raise the event without gta-vc.exe behind it.
        /// </summary>
        private static void PublishGameState()
        {
            if (!Memory.IsReadable(CMenuManager.FrontEndMenuManagerAddress + 0x38, 1))
                return;

            _gameMenuActive = CMenuManager.FrontEndMenuManager.MenuActive;
        }

        /// <summary>Opens the window (no-op in the frontend, while loading or if already open).</summary>
        public static void Open()
        {
            if (_open || Game.IsShuttingDown || !Game.IsPlaying)
                return;

            EnsureGameStateSubscription();

            _open = true;
            _hiddenByGame = false;

            // Interactive window: the cursor appears, the mouse look stops and the player
            // stands still. A HUD only paints.
            if (!_clickThrough)
            {
                _ui = UiMode.Begin();

                if (_freezePlayer)
                    FreezeInput(true);

                if (_protectPlayer && Player.Local.Exists)
                    Player.Local.SetControl(false);
            }

            PublishClientRect();
            EnsureUiThread();

            Diagnostics.Info("UiWindow<" + Name + ">: open" + (_clickThrough ? " (HUD)" : string.Empty));
        }

        /// <summary>
        /// Closes the window and gives back the cursor and the player control. The form is
        /// hidden, not disposed: it is reused the next time. Safe to call twice.
        /// </summary>
        public static void Close()
        {
            _deathHold = false;

            if (!_open)
                return;

            _open = false;

            if (_ui != null)
            {
                // Idempotent: when the world was reset UiMode already restored the cursor and
                // this only forgets the scope.
                _ui.Dispose();
                _ui = null;
            }

            if (!_clickThrough)
            {
                FreezeInput(false);

                if (_protectPlayer)
                {
                    if (Player.Local.Exists)
                        Player.Local.SetControl(true);
                    else
                        _needRestoreControl = true;   // dead: the control goes to the next ped
                }
            }

            Diagnostics.Info("UiWindow<" + Name + ">: closed");
        }

        /// <summary>Opens the window when it is closed and closes it when it is open.</summary>
        public static void Toggle()
        {
            if (_open)
                Close();
            else
                Open();
        }

        /// <summary>Asks the game thread to close the window (for a button or a form event).</summary>
        public static void RequestClose()
        {
            _closeRequested = true;
        }

        /// <summary>
        /// Runs an action on the game thread, from the window thread. Queued and executed by
        /// the next <see cref="Tick()"/>. Fire and forget: when the result or the confirmation
        /// matters, use <see cref="InvokeInGame(Action,int)"/> or
        /// <see cref="InvokeInGame{T}(Func{T},int)"/>.
        /// </summary>
        public static void RunInGame(Action action)
        {
            if (action != null)
                ToGame.Enqueue(action);
        }

        /// <summary>
        /// Runs an action on the game thread and waits for it, from the window thread. It is the
        /// synchronous version of <see cref="RunInGame"/>: the form gets the confirmation (or
        /// the exception) instead of firing and forgetting.
        ///
        /// <para>
        /// Called from the game thread itself (a <see cref="RunInGame"/> handler, a Script) it
        /// runs inline. Otherwise it waits up to <paramref name="timeoutMs"/> for the next
        /// <see cref="Tick()"/>: keep that timeout short, because the window thread is frozen
        /// while it waits (the game may be paused or loading and not ticking).
        /// </para>
        /// </summary>
        /// <returns>True when the action ran; false when the wait timed out.</returns>
        public static bool TryInvokeInGame(Action action, int timeoutMs = 1000)
        {
            if (action == null)
                throw new ArgumentNullException(nameof(action));

            bool ignored;
            return TryInvokeInGame(delegate { action(); return true; }, out ignored, timeoutMs);
        }

        /// <summary>
        /// Runs an action on the game thread and waits for it. Same as
        /// <see cref="TryInvokeInGame(Action,int)"/> but throws <see cref="TimeoutException"/>
        /// when the game does not run it in time.
        /// </summary>
        public static void InvokeInGame(Action action, int timeoutMs = 1000)
        {
            if (!TryInvokeInGame(action, timeoutMs))
                throw TimeoutError(timeoutMs);
        }

        /// <summary>
        /// Runs a function on the game thread and returns its result, from the window thread.
        /// This is how a form asks the game for data on demand (a click, a fresh open) instead
        /// of receiving it every frame through a channel.
        ///
        /// <code>
        /// int money = UiWindow&lt;MenuForm&gt;.InvokeInGame(() =&gt; Game.PlayerInfo.Money);
        /// </code>
        /// </summary>
        public static T InvokeInGame<T>(Func<T> function, int timeoutMs = 1000)
        {
            T result;
            if (!TryInvokeInGame(function, out result, timeoutMs))
                throw TimeoutError(timeoutMs);

            return result;
        }

        /// <summary>
        /// <see cref="InvokeInGame{T}(Func{T},int)"/> without throwing on timeout. The
        /// exception thrown by <paramref name="function"/> is rethrown here, on the caller's
        /// thread, with its original stack.
        /// </summary>
        /// <returns>True when the function ran; false when the wait timed out.</returns>
        public static bool TryInvokeInGame<T>(Func<T> function, out T result, int timeoutMs = 1000)
        {
            if (function == null)
                throw new ArgumentNullException(nameof(function));

            // Already on the game thread: run it now. Queueing it would wait for a Tick that
            // cannot happen until this call returns.
            if (GameplayRuntime.IsGameThread)
            {
                result = function();
                return true;
            }

            T value = default(T);
            Exception error = null;
            bool ran = false;

            // Not disposed on timeout on purpose: the queued call may still run on a later Tick
            // and Set() on a disposed event would throw inside the game thread.
            ManualResetEventSlim done = new ManualResetEventSlim(false);

            ToGame.Enqueue(delegate
            {
                try
                {
                    value = function();
                    ran = true;
                }
                catch (Exception ex)
                {
                    error = ex;
                }
                finally
                {
                    done.Set();
                }
            });

            if (!done.Wait(timeoutMs < 0 ? Timeout.Infinite : timeoutMs))
            {
                result = default(T);
                return false;
            }

            if (error != null)
                ExceptionDispatchInfo.Capture(error).Throw();

            result = value;
            return ran;
        }

        private static TimeoutException TimeoutError(int timeoutMs)
        {
            return new TimeoutException(
                "UiWindow<" + Name + ">.InvokeInGame: the game did not run the call within " +
                timeoutMs + " ms. Is Tick() still called from OnTick and is the game running?");
        }

        /// <summary>
        /// Typed channel from the game thread to the window thread, by name. Same name, same
        /// instance; a name reused with another type throws.
        /// </summary>
        public static UiChannel<T> Channel<T>(string name)
        {
            if (string.IsNullOrEmpty(name))
                throw new ArgumentException("The channel name cannot be empty.", nameof(name));

            lock (ChannelsLock)
            {
                ChannelSlot slot;
                if (Channels.TryGetValue(name, out slot))
                {
                    UiChannel<T> existing = slot.Channel as UiChannel<T>;
                    if (existing == null)
                    {
                        throw new InvalidOperationException(
                            "UiWindow<" + Name + ">: the channel '" + name + "' already exists " +
                            "with type " + slot.Channel.GetType().GetGenericArguments()[0].FullName +
                            " and cannot be reused as " + typeof(T).FullName + ".");
                    }

                    return existing;
                }

                UiChannel<T> channel = new UiChannel<T>(name);
                Channels[name] = new ChannelSlot
                {
                    Channel = channel,
                    Deliver = channel.Deliver,
                    Discard = channel.Discard
                };

                return channel;
            }
        }

        /// <summary>
        /// Typed channel whose name is the type name: the usual case, no string to keep in
        /// sync between the plugin and the form.
        /// </summary>
        public static UiChannel<T> Channel<T>()
        {
            return Channel<T>(typeof(T).Name);
        }

        /// <summary>
        /// Runs an action on the window thread, from the game thread (data to paint, a hide,
        /// a confirmation). Actions posted while the window is closed or the game is minimized
        /// are discarded.
        /// </summary>
        public static void Post(Action<TForm> action)
        {
            if (action != null)
                ToWindow.Enqueue(action);
        }

        /// <summary>Closes the window on shutdown (back to the frontend).</summary>
        public static void Shutdown()
        {
            Close();
        }

        #endregion

        #region Window thread

        // The form is created through a subclass generated at runtime that is created without
        // activation (see UiWindowHost). Resolved once per TForm.
        private static Type _hostType;
        private static bool _hostTypeResolved;

        /// <summary>
        /// Creates the form. It is a subclass of <typeparamref name="TForm"/> with
        /// <c>WS_EX_NOACTIVATE</c> at creation and <c>ShowWithoutActivation</c>, so the first
        /// show does not take the focus from the game (which would open the pause menu once).
        /// When a subclass cannot be built (a sealed form) the form is used as it is.
        /// </summary>
        private static TForm CreateForm()
        {
            if (!_hostTypeResolved)
            {
                _hostTypeResolved = true;

                try
                {
                    _hostType = UiWindowHost.Build(typeof(TForm));
                }
                catch (Exception ex)
                {
                    Diagnostics.Once("UiWindow<" + Name + ">.host", LogLevel.Warn,
                        "UiWindow<" + Name + ">: the no-activation subclass could not be built (" +
                        ex.Message + "); using the form as it is (the first open may take the " +
                        "focus).");
                    _hostType = null;
                }
            }

            if (_hostType == null)
                return new TForm();

            return (TForm)Activator.CreateInstance(_hostType);
        }

        private static void EnsureUiThread()
        {
            if (_uiThreadStarted)
                return;

            _uiThreadStarted = true;

            Thread thread = new Thread(delegate ()
            {
                try
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);

                    TForm form = CreateForm();
                    ApplyWindowStyle(form);
                    PrepareBackground(form);

                    // The helper owns the lifetime: a close request (Alt+F4, a menu item, a
                    // designer button) is a hide, so the next Open finds the same form alive.
                    form.FormClosing += delegate (object sender, FormClosingEventArgs e)
                    {
                        if (e.CloseReason == CloseReason.ApplicationExitCall ||
                            e.CloseReason == CloseReason.WindowsShutDown)
                            return;

                        e.Cancel = true;
                        HideWindow(form);
                    };

                    // The form is created hidden and shown by the timer once the position is
                    // known: that way it never paints for a frame at a screen corner.
                    System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
                    timer.Interval = 50;              // 20 times per second is enough
                    timer.Tick += delegate { Sync(form); };
                    timer.Start();

                    // No main form: the loop stays alive when the form is hidden.
                    Application.Run();
                }
                catch (Exception ex)
                {
                    // The form could not be created (a designer mistake, a missing resource):
                    // report it and let the next Open try again instead of leaving the mod
                    // with a dead thread that never shows anything.
                    _uiThreadStarted = false;
                    Diagnostics.Error("UiWindow<" + Name + ">.thread", ex);
                }
            });

            thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground = true;          // never keeps the process alive
            thread.Name = "GTABridge.UI." + Name;
            thread.Start();
        }

        /// <summary>
        /// Mirrors the state the game thread writes into the form. Runs on the window thread,
        /// so it is the only place that touches the form.
        /// </summary>
        private static void Sync(TForm form)
        {
            try
            {
                if (!_open)
                {
                    while (ToWindow.TryDequeue(out _))
                    {
                    }

                    DiscardChannels();

                    if (form.Visible)
                        HideWindow(form);
                    return;
                }

                // The game is minimized, hidden, out of focus or showing the pause menu: the
                // form must not stay floating over the desktop or over the game menu. The
                // window thread checks the window itself (so it also works when the game stops
                // ticking while minimized); the menu flag comes from GameProcess, because the
                // mod's tick is skipped while the game is paused.
                if (!GameWindowIsVisible() || !GameWindowIsForeground() || _gameMenuActive)
                {
                    while (ToWindow.TryDequeue(out _))
                    {
                    }

                    DiscardChannels();

                    if (form.Visible)
                    {
                        HideWindow(form);
                        _hiddenByGame = true;
                    }
                    return;
                }

                Action<TForm> action;
                while (ToWindow.TryDequeue(out action))
                {
                    try
                    {
                        action(form);
                    }
                    catch (Exception ex)
                    {
                        Diagnostics.Error("UiWindow<" + Name + ">.Post", ex);
                    }
                }

                DeliverChannels();

                if (_hiddenByGame)
                {
                    // Back from minimized: show it where it was, without re-anchoring (that
                    // would lose the position the player dragged it to).
                    _hiddenByGame = false;
                    ShowWindow(form);
                    _lastClientX = _clientX;
                    _lastClientY = _clientY;
                    return;
                }

                if (!form.Visible)
                {
                    // Fresh open: anchor to the configured corner of the game's client area.
                    form.Location = ResolvePosition(ClientRect(), form.Size, _corner, _margin,
                        _position, _offset);
                    ShowWindow(form);
                    _lastClientX = _clientX;
                    _lastClientY = _clientY;
                    return;
                }

                // The game window moved (windowed mode): follow it with the same delta, which
                // keeps the offset the player chose by dragging the form.
                int dx = _clientX - _lastClientX;
                int dy = _clientY - _lastClientY;
                if (dx != 0 || dy != 0)
                {
                    _lastClientX = _clientX;
                    _lastClientY = _clientY;
                    form.Location = new Point(form.Left + dx, form.Top + dy);
                }

                SyncBackdrop(form);
            }
            catch (ObjectDisposedException)
            {
                // The form is going away with the process: nothing left to mirror.
            }
            catch (Exception ex)
            {
                Diagnostics.Error("UiWindow<" + Name + ">.Sync", ex);
            }
        }

        // Window thread only.
        private static int _lastClientX;
        private static int _lastClientY;
        private static bool _hiddenByGame;

        /// <summary>
        /// Whether the game window is visible and not minimized. Pure, so it can be tested
        /// outside the game.
        /// </summary>
        internal static bool GameIsVisible(bool windowVisible, bool iconic)
        {
            return windowVisible && !iconic;
        }

        private static bool GameWindowIsVisible()
        {
            IntPtr window = _publishedGameWindow;
            if (window == IntPtr.Zero)
                return true;   // not resolved yet: do not hide a window we cannot check

            return GameIsVisible(UiWindowNative.IsWindowVisible(window),
                UiWindowNative.IsIconic(window));
        }

        /// <summary>
        /// True when the game window is the foreground window. The form never takes the focus
        /// (<c>WS_EX_NOACTIVATE</c>), so clicking it does not change this.
        /// </summary>
        private static bool GameWindowIsForeground()
        {
            IntPtr window = _publishedGameWindow;
            if (window == IntPtr.Zero)
                return true;

            return UiWindowNative.GetForegroundWindow() == window;
        }

        /// <summary>Delivers the pending values of every channel (window thread).</summary>
        private static void DeliverChannels()
        {
            ChannelSlot[] slots;
            lock (ChannelsLock)
            {
                if (Channels.Count == 0)
                    return;

                slots = new ChannelSlot[Channels.Count];
                Channels.Values.CopyTo(slots, 0);
            }

            for (int i = 0; i < slots.Length; i++)
                slots[i].Deliver();
        }

        /// <summary>Drops the pending values of every channel (window closed).</summary>
        private static void DiscardChannels()
        {
            ChannelSlot[] slots;
            lock (ChannelsLock)
            {
                if (Channels.Count == 0)
                    return;

                slots = new ChannelSlot[Channels.Count];
                Channels.Values.CopyTo(slots, 0);
            }

            for (int i = 0; i < slots.Length; i++)
                slots[i].Discard();
        }

        private static Rectangle ClientRect()
        {
            return new Rectangle(_clientX, _clientY, _clientWidth, _clientHeight);
        }

        private static void ApplyWindowStyle(TForm form)
        {
            form.StartPosition = FormStartPosition.Manual;
            form.TopMost = true;                 // over the game window
            form.ShowInTaskbar = false;

            // The handle has to exist to change the extended style, and it must be created
            // here (this is the thread that will own it).
            IntPtr handle = form.Handle;

            int style = UiWindowNative.GetWindowLong(handle, UiWindowNative.GWL_EXSTYLE);
            style |= UiWindowNative.WS_EX_NOACTIVATE;   // never takes the focus: the game keeps running

            if (_clickThrough)
            {
                // A HUD: the system skips it on the hit test, so the game keeps every click.
                style |= UiWindowNative.WS_EX_TRANSPARENT | UiWindowNative.WS_EX_LAYERED;
            }

            UiWindowNative.SetWindowLong(handle, UiWindowNative.GWL_EXSTYLE, style);

            if (_clickThrough)
            {
                // A layered window must publish its alpha or it does not paint, and LWA_ALPHA
                // alone would clear a transparency key the form already has: send both.
                double opacity = form.Opacity;
                byte alpha = (byte)Math.Round(255 * (opacity < 0 ? 0 : (opacity > 1 ? 1 : opacity)));
                uint flags = UiWindowNative.LWA_ALPHA;
                uint key = 0;
                Color transparency = form.TransparencyKey;
                if (!transparency.IsEmpty)
                {
                    key = (uint)ColorTranslator.ToWin32(transparency);
                    flags |= UiWindowNative.LWA_COLORKEY;
                }

                UiWindowNative.SetLayeredWindowAttributes(handle, key, alpha, flags);
            }
        }

        // Window thread only.
        private static Form _backdrop;

        /// <summary>
        /// Creates the veil window when <see cref="BackgroundOpacity"/> is above zero and makes
        /// sure the form background disappears so the veil is seen: without a key the form paints
        /// its background over the veil.
        /// </summary>
        private static void PrepareBackground(TForm form)
        {
            if (_backgroundOpacity <= 0)
                return;

            if (form.TransparencyKey.IsEmpty)
                form.TransparencyKey = form.BackColor;

            // A top-level window does not accept a transparent BackColor: keep the alpha out of
            // the veil color (its opacity is BackgroundOpacity).
            Color veil = _backgroundColor;
            if (veil.A != 255)
                veil = Color.FromArgb(255, veil);

            _backdrop = new BackdropWindow
            {
                FormBorderStyle = FormBorderStyle.None,
                StartPosition = FormStartPosition.Manual,
                ShowInTaskbar = false,
                TopMost = true,
                BackColor = veil,
                Opacity = _backgroundOpacity,
                Bounds = form.Bounds
            };

            // The handle is created here, on the window thread, and the alpha is published
            // explicitly: a layered window without attributes does not paint, and Opacity = 1
            // makes Windows Forms skip its own call.
            IntPtr handle = _backdrop.Handle;
            byte alpha = (byte)Math.Round(255 * _backgroundOpacity);
            UiWindowNative.SetLayeredWindowAttributes(handle, 0, alpha, UiWindowNative.LWA_ALPHA);
        }

        /// <summary>Shows the form, with the veil underneath when there is one.</summary>
        private static void ShowWindow(TForm form)
        {
            if (_backdrop != null)
            {
                _backdrop.Bounds = form.Bounds;
                if (!_backdrop.Visible)
                    _backdrop.Show();
            }

            form.Show();

            // Both are topmost: the veil is shown first and the form has to stay above it.
            if (_backdrop != null)
                form.BringToFront();
        }

        /// <summary>Hides the form and the veil together.</summary>
        private static void HideWindow(TForm form)
        {
            if (_backdrop != null && _backdrop.Visible)
                _backdrop.Hide();

            if (form.Visible)
                form.Hide();
        }

        /// <summary>Keeps the veil under the form when it moves or is resized.</summary>
        private static void SyncBackdrop(TForm form)
        {
            if (_backdrop == null || !_backdrop.Visible || _backdrop.Bounds == form.Bounds)
                return;

            _backdrop.Bounds = form.Bounds;
        }

        /// <summary>
        /// The veil behind a transparent form: topmost, never activated and click-through, so it
        /// only paints the background color at the configured opacity and the game keeps the
        /// mouse.
        /// </summary>
        private sealed class BackdropWindow : Form
        {
            protected override bool ShowWithoutActivation
            {
                get { return true; }
            }

            protected override CreateParams CreateParams
            {
                get
                {
                    CreateParams createParams = base.CreateParams;
                    createParams.ExStyle |= UiWindowNative.WS_EX_NOACTIVATE |
                                            UiWindowNative.WS_EX_TRANSPARENT |
                                            UiWindowNative.WS_EX_LAYERED |
                                            UiWindowNative.WS_EX_TOOLWINDOW;
                    return createParams;
                }
            }
        }

        #endregion

        #region Placement

        /// <summary>
        /// Position of the window inside the client area for a corner and a margin. Pure, so
        /// it can be tested outside the game.
        /// </summary>
        internal static Point CornerPosition(Rectangle client, Size size, UiCorner corner, int margin)
        {
            if (margin < 0)
                margin = 0;

            int x;
            int y;

            switch (corner)
            {
                case UiCorner.TopRight:
                    x = client.Right - size.Width - margin;
                    y = client.Y + margin;
                    break;
                case UiCorner.BottomLeft:
                    x = client.X + margin;
                    y = client.Bottom - size.Height - margin;
                    break;
                case UiCorner.BottomRight:
                    x = client.Right - size.Width - margin;
                    y = client.Bottom - size.Height - margin;
                    break;
                case UiCorner.TopCenter:
                    x = client.X + (client.Width - size.Width) / 2;
                    y = client.Y + margin;
                    break;
                case UiCorner.BottomCenter:
                    x = client.X + (client.Width - size.Width) / 2;
                    y = client.Bottom - size.Height - margin;
                    break;
                case UiCorner.Center:
                    x = client.X + (client.Width - size.Width) / 2;
                    y = client.Y + (client.Height - size.Height) / 2;
                    break;
                default:
                    x = client.X + margin;
                    y = client.Y + margin;
                    break;
            }

            // A window bigger than the client area would land outside it: pin it to the
            // top-left margin instead of letting it hang off the screen.
            if (x < client.X + margin)
                x = client.X + margin;
            if (y < client.Y + margin)
                y = client.Y + margin;

            return new Point(x, y);
        }

        /// <summary>
        /// Position of the window inside the client area: an exact <paramref name="position"/>
        /// when it is set, otherwise the corner anchor plus the optional offset. Pure, so it
        /// can be tested outside the game.
        /// </summary>
        internal static Point ResolvePosition(Rectangle client, Size size, UiCorner corner,
            int margin, Point? position, Point offset)
        {
            if (position.HasValue)
            {
                return new Point(
                    client.X + position.Value.X,
                    client.Y + position.Value.Y);
            }

            Point anchor = CornerPosition(client, size, corner, margin);
            return new Point(anchor.X + offset.X, anchor.Y + offset.Y);
        }

        /// <summary>Client area of the game window, in screen coordinates (game thread).</summary>
        private static void PublishClientRect()
        {
            IntPtr hwnd = GameWindowHandle();
            if (hwnd == IntPtr.Zero)
                return;

            _publishedGameWindow = hwnd;

            UiWindowNative.RECT client;
            if (!UiWindowNative.GetClientRect(hwnd, out client))
                return;

            UiWindowNative.POINT origin = new UiWindowNative.POINT();
            if (!UiWindowNative.ClientToScreen(hwnd, ref origin))
                return;

            _clientX = origin.X;
            _clientY = origin.Y;
            _clientWidth = client.Right - client.Left;
            _clientHeight = client.Bottom - client.Top;
        }

        private static IntPtr GameWindowHandle()
        {
            if (_gameWindow != IntPtr.Zero && UiWindowNative.IsWindow(_gameWindow))
                return _gameWindow;

            // Normal case: the game window is in the foreground. Our own window never takes
            // the focus (WS_EX_NOACTIVATE), so it cannot be picked here by mistake.
            IntPtr foreground = UiWindowNative.GetForegroundWindow();
            if (foreground != IntPtr.Zero && IsCurrentProcessWindow(foreground))
            {
                _gameWindow = foreground;
                return _gameWindow;
            }

            // Otherwise, the first visible top-level window of the game thread: the game
            // window is created by the thread that ticks. The console lives in conhost and
            // the mod's window in its own thread, so neither is a candidate.
            IntPtr found = IntPtr.Zero;
            UiWindowNative.EnumWindowsProc callback = delegate (IntPtr hWnd, IntPtr lParam)
            {
                if (!UiWindowNative.IsWindowVisible(hWnd))
                    return true;
                if (UiWindowNative.GetWindow(hWnd, UiWindowNative.GW_OWNER) != IntPtr.Zero)
                    return true;

                found = hWnd;
                return false;
            };

            UiWindowNative.EnumThreadWindows(UiWindowNative.GetCurrentThreadId(), callback,
                IntPtr.Zero);
            _gameWindow = found;
            return _gameWindow;
        }

        private static bool IsCurrentProcessWindow(IntPtr window)
        {
            uint processId;
            UiWindowNative.GetWindowThreadProcessId(window, out processId);
            return processId == UiWindowNative.GetCurrentProcessId();
        }

        #endregion
    }

    /// <summary>
    /// Win32 entry points of <see cref="UiWindow{TForm}"/>. They live outside the generic
    /// class because <c>DllImport</c> cannot be applied inside a generic type.
    /// </summary>
    internal static class UiWindowNative
    {
        internal const int GWL_EXSTYLE = -20;
        internal const int WS_EX_TRANSPARENT = 0x00000020;
        internal const int WS_EX_LAYERED = 0x00080000;
        internal const int WS_EX_NOACTIVATE = 0x08000000;
        internal const int WS_EX_TOOLWINDOW = 0x00000080;
        internal const uint LWA_COLORKEY = 0x1;
        internal const uint LWA_ALPHA = 0x2;
        internal const uint GW_OWNER = 4;

        internal delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        internal struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct POINT
        {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")]
        internal static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        internal static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        internal static extern bool SetLayeredWindowAttributes(IntPtr hWnd, uint crKey, byte bAlpha,
            uint dwFlags);

        [DllImport("user32.dll")]
        internal static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        internal static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        internal static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        internal static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        internal static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        internal static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("user32.dll")]
        internal static extern bool EnumThreadWindows(int threadId, EnumWindowsProc callback,
            IntPtr lParam);

        [DllImport("user32.dll")]
        internal static extern bool GetClientRect(IntPtr hWnd, out RECT rect);

        [DllImport("user32.dll")]
        internal static extern bool ClientToScreen(IntPtr hWnd, ref POINT point);

        [DllImport("kernel32.dll")]
        internal static extern uint GetCurrentProcessId();

        [DllImport("kernel32.dll")]
        internal static extern int GetCurrentThreadId();
    }
}
