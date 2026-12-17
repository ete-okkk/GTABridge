using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GTABridge
{
    /// <summary>Subscriber of an event that carries no arguments.</summary>
    public delegate void GameEventHandler();

    /// <summary>
    /// Subscriber of the keyboard event: a Windows virtual key code and whether the key was
    /// released (true) or pressed (false).
    /// </summary>
    public delegate void KeyboardEventHandler(int keyCode, bool up);

    /// <summary>
    /// Catalog of game events (the equivalent of <c>plugin::Events</c> from plugin-sdk).
    ///
    /// Every event is backed by a detour installed with <see cref="Memory.HookEx(IntPtr, Delegate)"/> on the
    /// entry of a real game function. Addresses are for <b>gta-vc.exe 1.0 EN</b> only and were
    /// cross-checked twice: against the plugin-sdk <c>meta/*.h</c> headers (which declare the
    /// address of each function) and against the disassembly of the executable, so the hooked
    /// bytes really are the prologue of that function.
    ///
    /// Rules that apply to the whole catalog:
    /// <list type="bullet">
    /// <item>Subscribers are invoked on the game thread with <see cref="PluginEventsManager.SafeInvoke(GameEventHandler)"/>,
    /// so a broken plugin can never take the game down.</item>
    /// <item>The original function always runs (before or after the event depending on the event),
    /// so the game keeps working even with no subscriber at all.</item>
    /// <item>Unsubscribe normally with <c>-=</c>; disable a whole plugin at runtime with
    /// <see cref="SetPluginEnabled"/>; mute everything with <see cref="Enabled"/>.</item>
    /// </list>
    /// </summary>
    public static class GameEvents
    {
        #region Hooked addresses (gta-vc.exe 1.0 EN)
        /// <summary>
        /// One hooked function: its name, its absolute address and the first bytes it must have
        /// in the executable file (the "second gate" that refuses to hook a foreign build).
        /// </summary>
        private sealed class HookSpec
        {
            public readonly string Name;
            public readonly int Address;
            public readonly byte[] Prologue;

            public HookSpec(string name, int address, byte[] prologue)
            {
                Name = name;
                Address = address;
                Prologue = prologue;
            }
        }

        /// <summary>InitialiseGame: the game session (re)starts. plugin-sdk: initGameEvent.</summary>
        private static readonly HookSpec SpecInitGame = new HookSpec("InitGame", 0x4A5C40,
            new byte[] { 0x68, 0x94, 0xE5, 0x68, 0x00 }); // push 68E594h
        /// <summary>CGame::Shutdown: the process is going away.</summary>
        private static readonly HookSpec SpecExitGame = new HookSpec("ExitGame", 0x4A49E0,
            new byte[] { 0x53, 0x56, 0x57, 0x55, 0x6A }); // push ebx; push esi; push edi; push ebp; push 0
        /// <summary>CGame::Process: once per frame, drives the whole simulation.</summary>
        private static readonly HookSpec SpecGameProcess = new HookSpec("GameProcess", 0x4A4410,
            new byte[] { 0x53, 0x55, 0xE8, 0xA9, 0x72 });
        /// <summary>CTheScripts::Process: runs the SCM scripts of the frame.</summary>
        private static readonly HookSpec SpecProcessScripts = new HookSpec("ProcessScripts", 0x44FED0,
            new byte[] { 0x53, 0x56, 0x57, 0x55, 0x83 });
        /// <summary>CTheScripts::Init: the script space is (re)initialised.</summary>
        private static readonly HookSpec SpecInitScripts = new HookSpec("InitScripts", 0x450330,
            new byte[] { 0x53, 0x56, 0x57, 0x55, 0x83 });
        /// <summary>Render2dStuff: starts the 2D (interface) drawing of the frame.</summary>
        private static readonly HookSpec SpecDraw = new HookSpec("Draw", 0x4A6190,
            new byte[] { 0x53, 0x83, 0xEC, 0x70, 0x6A });
        /// <summary>CHud::DrawAfterFade: draws over the fade (plugin-sdk: CHud::DrawAfterFade).</summary>
        private static readonly HookSpec SpecDrawAfterFade = new HookSpec("DrawAfterFade", 0x5566E0,
            new byte[] { 0x53, 0x56, 0x55, 0x83, 0xEC });
        /// <summary>CHud::Draw: draws the HUD (plugin-sdk: drawHudEvent).</summary>
        private static readonly HookSpec SpecDrawHud = new HookSpec("DrawHud", 0x557320,
            new byte[] { 0x53, 0x56, 0x57, 0x55, 0x81 });
        /// <summary>CMenuManager::PrintMap: draws the big map of the front-end (pause map).</summary>
        private static readonly HookSpec SpecDrawMenuMap = new HookSpec("DrawMenuMap", 0x49A5B7,
            new byte[] { 0x53, 0x56, 0x57, 0x55, 0x89 }); // push ebx; push esi; push edi; push ebp; mov ebx,ecx
        /// <summary>CGame::ReInitGameObjectVariables: a game was loaded/restarted (plugin-sdk: restartGameEvent).</summary>
        private static readonly HookSpec SpecRestartGame = new HookSpec("RestartGame", 0x4A4850,
            new byte[] { 0x53, 0x55, 0xE8, 0x29, 0x7C });
        /// <summary>
        /// CPad::UpdateMouse: reads the mouse into the pad once per frame. It is not an event:
        /// the detour is the gate <c>UiMode</c> uses to stop the look/fire while a mod owns the
        /// cursor (see <see cref="GameMouse.SuppressLook"/>).
        /// </summary>
        private static readonly HookSpec SpecUpdateMouse = new HookSpec("UpdateMouse", 0x4AD820,
            new byte[] { 0x53, 0x83, 0xEC, 0x20, 0x89 }); // push ebx; sub esp,20h; mov [esp+8],ecx

        /// <summary>
        /// CTheScripts::IsPlayerOnAMission (cdecl bool()). Not hooked, only called once per
        /// frame to raise MissionStart/MissionEnd, but its bytes are verified like the hooks.
        /// </summary>
        private static readonly HookSpec SpecIsPlayerOnAMission = new HookSpec("MissionStart/End", 0x44FE30,
            new byte[] { 0x83, 0x3D, 0x48, 0x87, 0x97, 0x00 }); // cmp dword ptr [978748h], 0

        private static readonly HookSpec[] Specs = new HookSpec[]
        {
            SpecInitGame, SpecExitGame, SpecGameProcess, SpecProcessScripts, SpecInitScripts,
            SpecDraw, SpecDrawAfterFade, SpecDrawHud, SpecDrawMenuMap, SpecRestartGame,
            SpecUpdateMouse, SpecIsPlayerOnAMission
        };

        /// <summary>CWorld::Players (CPlayerInfo[2]), player 0 starts here.</summary>
        private const int PlayersAddress = 0x94AD28;
        /// <summary>CPlayerInfo::m_nPlayerState (unsigned char) inside CPlayerInfo.</summary>
        private const int PlayerStateOffset = 0xCC;

        // ePlayerState (plugin-sdk CPlayerInfo.h)
        private const byte PlayerStatePlaying = 0;
        private const byte PlayerStateHasDied = 1;
        private const byte PlayerStateHasBeenArrested = 2;
        #endregion

        #region Delegates and hook state
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void CdeclAction();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool CdeclFunction();

        /// <summary>Detour of a thiscall game function that takes no arguments (ecx = this).</summary>
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void ThisCallAction(IntPtr _this);

        /// <summary>Kept for the lifetime of the process: EasyHook unhooks from the finalizer.</summary>
        private static readonly List<Memory.HookHandle> Hooks = new List<Memory.HookHandle>();

        private static readonly object InstallLock = new object();
        private static bool _installed;

        private static CdeclFunction _initialiseGame;
        private static CdeclFunction _cgameShutdown;
        private static CdeclAction _cgameProcess;
        private static CdeclAction _scriptsProcess;
        private static CdeclAction _scriptsInit;
        private static CdeclAction _render2dStuff;
        private static CdeclAction _hudDrawAfterFade;
        private static CdeclAction _hudDraw;
        private static ThisCallAction _printMap;
        private static CdeclAction _reInitGameObjects;
        private static CdeclAction _updateMouse;

        /// <summary>CTheScripts::IsPlayerOnAMission, bound when its bytes match the build.</summary>
        private static CdeclFunction _isPlayerOnAMission;
        private static bool _missionStateSeeded;
        private static bool _onMission;
        #endregion

        #region Events
        /// <summary>The game session started (after InitialiseGame returns).</summary>
        public static event GameEventHandler InitGame;

        /// <summary>The game is shutting down (before CGame::Shutdown runs): release resources here.</summary>
        public static event GameEventHandler ExitGame;

        /// <summary>Once per frame after CGame::Process, i.e. after the simulation advanced.</summary>
        public static event GameEventHandler GameProcess;

        /// <summary>After the SCM scripts of the frame have been processed (after CTheScripts::Process).</summary>
        public static event GameEventHandler ProcessScripts;

        /// <summary>After the script space was initialised (after CTheScripts::Init).</summary>
        public static event GameEventHandler InitScripts;

        /// <summary>
        /// Before the game draws the 2D interface of the frame (at the entry of Render2dStuff):
        /// whatever the subscriber draws here ends up <b>below</b> the HUD.
        /// </summary>
        public static event GameEventHandler Draw;

        /// <summary>After CHud::Draw: draw overlays on top of the HUD here.</summary>
        public static event GameEventHandler DrawHud;

        /// <summary>
        /// After <c>CMenuManager::PrintMap</c>: the big map of the front-end (pause map) has just
        /// been drawn, so this is the place to overlay on it (the front-end never runs
        /// <see cref="DrawHud"/>). Check <see cref="ViceCity.CMenuManager.CurrentMenuPage"/> ==
        /// <c>MENUPAGE_MAP</c> to know the map is the active page.
        /// </summary>
        public static event GameEventHandler DrawMenuMap;

        /// <summary>After CHud::DrawAfterFade: draws on top of the screen fade.</summary>
        public static event GameEventHandler DrawAfterFade;

        /// <summary>After CGame::ReInitGameObjectVariables: a new game or a save was loaded.</summary>
        public static event GameEventHandler RestartGame;

        /// <summary>The player entered a mission (IsPlayerOnAMission false -> true).</summary>
        public static event GameEventHandler MissionStart;

        /// <summary>The mission ended (IsPlayerOnAMission true -> false).</summary>
        public static event GameEventHandler MissionEnd;

        /// <summary>The player died (CPlayerInfo::m_nPlayerState of player 0: PLAYING -> HASDIED).</summary>
        public static event GameEventHandler Wasted;

        /// <summary>The player was arrested (PLAYING -> HASBEENARRESTED).</summary>
        public static event GameEventHandler Busted;

        /// <summary>A key was pressed or released (only transitions, no repeats).</summary>
        public static event KeyboardEventHandler Keyboard;
        #endregion

        #region Session generation
        /// <summary>Bumped once per world: a new game (<c>InitGame</c>) or a loaded save (<c>RestartGame</c>).</summary>
        private static int _gameGeneration;

        /// <summary>
        /// Counter of the world this process is playing in. It only grows, and it changes when
        /// <see cref="InitGame"/> or <see cref="RestartGame"/> is raised. <see cref="GTABridge.Gameplay.Script"/>
        /// compares it on every tick, so a coroutine that missed the event (for example while a
        /// whole plugin was muted) still notices that its handles belong to a world that is gone.
        /// </summary>
        internal static int GameGeneration
        {
            get { return _gameGeneration; }
        }
        #endregion

        #region Runtime switches
        private static bool _enabled = true;

        /// <summary>
        /// Master switch: while false no event of the catalog is raised (the game keeps running
        /// because the original functions are always called).
        /// </summary>
        public static bool Enabled
        {
            get { return _enabled; }
            set { _enabled = value; }
        }

        private static readonly HashSet<string> DisabledPlugins = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly object GateLock = new object();

        /// <summary>
        /// Every name a loaded plugin answers to: <c>FullName</c>, class name and
        /// <see cref="PluginInfoAttribute.Id"/>. Filled by the loader, so the hot path can
        /// resolve a mute without reading attributes.
        /// </summary>
        private static readonly Dictionary<Type, string[]> PluginAliases = new Dictionary<Type, string[]>();

        /// <summary>
        /// True while at least one plugin is muted. The common case (nothing disabled) avoids
        /// taking <see cref="GateLock"/> for every subscriber of every event on every frame.
        /// </summary>
        private static volatile bool _anyDisabledPlugins;

        /// <summary>
        /// Enables or disables every event subscriber and lifecycle callback of a plugin
        /// without unloading it. The plugin keeps its state and subscriptions; its
        /// <c>OnTick</c>, <c>OnDraw</c>, <c>Shutdown</c> and event handlers are simply skipped.
        ///
        /// <para>
        /// The plugin can be named by its <see cref="PluginInfoAttribute.Id"/>, its class
        /// name or its full type name; matching is case-insensitive. Disabling an unknown
        /// name is harmless, which lets a mod mute a plugin that may not be installed
        /// (<c>SetPluginEnabled("MiMod", false)</c>).
        /// </para>
        /// </summary>
        public static void SetPluginEnabled(string pluginTypeName, bool enabled)
        {
            if (pluginTypeName == null)
                return;

            lock (GateLock)
            {
                if (enabled)
                    DisabledPlugins.Remove(pluginTypeName);
                else
                    DisabledPlugins.Add(pluginTypeName);

                _anyDisabledPlugins = DisabledPlugins.Count != 0;
            }
        }

        /// <summary>True while at least one plugin is muted (fast-path flag for the dispatchers).</summary>
        internal static bool AnyPluginDisabled
        {
            get { return _anyDisabledPlugins; }
        }

        /// <summary>
        /// Registers the names of a loaded plugin so <see cref="SetPluginEnabled"/> accepts
        /// any of them. Called by <see cref="PluginsLoader"/> before the plugin is built.
        /// </summary>
        internal static void RegisterPluginAliases(Type pluginType)
        {
            if (pluginType == null)
                return;

            var names = new List<string>(3);
            if (!string.IsNullOrEmpty(pluginType.FullName))
                names.Add(pluginType.FullName);
            if (!names.Contains(pluginType.Name))
                names.Add(pluginType.Name);

            try
            {
                PluginInfoAttribute info = pluginType.GetCustomAttribute<PluginInfoAttribute>();
                if (info != null && !string.IsNullOrEmpty(info.Id) && !names.Contains(info.Id))
                    names.Add(info.Id);
            }
            catch
            {
                // Without the attribute the type name still works.
            }

            lock (GateLock)
                PluginAliases[pluginType] = names.ToArray();
        }

        /// <summary>False when <see cref="SetPluginEnabled"/> disabled the given type.</summary>
        public static bool IsPluginEnabled(string pluginTypeName)
        {
            if (pluginTypeName == null || !_anyDisabledPlugins)
                return true;

            lock (GateLock)
            {
                if (DisabledPlugins.Contains(pluginTypeName))
                    return false;

                // The caller may name the plugin by another of its aliases (Id, class name
                // or full name); resolve it so both directions of the mute agree.
                foreach (KeyValuePair<Type, string[]> pair in PluginAliases)
                {
                    string[] aliases = pair.Value;
                    bool matches = false;
                    for (int i = 0; i < aliases.Length; i++)
                    {
                        if (string.Equals(aliases[i], pluginTypeName, StringComparison.OrdinalIgnoreCase))
                        {
                            matches = true;
                            break;
                        }
                    }

                    if (matches)
                        return !IsAnyAliasDisabled(aliases);
                }

                return true;
            }
        }

        /// <summary>
        /// Same as <see cref="IsPluginEnabled(string)"/> without materialising the type name:
        /// the aliases are only consulted when something is actually muted.
        /// </summary>
        internal static bool IsPluginEnabled(Type pluginType)
        {
            if (pluginType == null || !_anyDisabledPlugins)
                return true;

            lock (GateLock)
            {
                string[] aliases;
                if (PluginAliases.TryGetValue(pluginType, out aliases))
                    return !IsAnyAliasDisabled(aliases);

                return !DisabledPlugins.Contains(pluginType.FullName);
            }
        }

        private static bool IsAnyAliasDisabled(string[] aliases)
        {
            for (int i = 0; i < aliases.Length; i++)
            {
                if (DisabledPlugins.Contains(aliases[i]))
                    return true;
            }
            return false;
        }

        /// <summary>Current ePlayerState of player 0 (0 = playing, 1 = wasted, 2 = busted...).</summary>
        public static byte PlayerState { get; private set; }

        /// <summary>
        /// True while <c>CTheScripts::IsPlayerOnAMission</c> (0x44FE30) reports a mission: the
        /// mission flag is installed and its global is 1. It is the native the engine exposes to
        /// scripts, called on the current thread, so read it from the game thread. When the
        /// function was not bound (another build) it returns <c>false</c>.
        /// </summary>
        public static bool IsPlayerOnAMission
        {
            get { return _isPlayerOnAMission != null && _isPlayerOnAMission(); }
        }

        private static bool _playerStateSeeded;
        #endregion

        #region Installation
        /// <summary>
        /// Installs the event detours. Safe to call more than once and safe to call when the
        /// running build is not Vice City 1.0 EN: in that case nothing is hooked (the addresses
        /// would crash the game) and the reason is reported.
        /// </summary>
        public static void Install()
        {
            lock (InstallLock)
            {
                if (_installed)
                    return;
                _installed = true;

                if (GameInfo.Game != GTAGame.ViceCity || GameInfo.Version != GTAVersion.ViceCity10en)
                {
                    PluginEventsManager.Report("GameEvents",
                        string.Format(
                            "Events not installed: addresses are only verified for Vice City 1.0 EN (detected {0} / {1}).",
                            GameInfo.Game, GameInfo.Version));
                    return;
                }

                InstallEvent<CdeclFunction>(SpecInitGame,
                    new CdeclFunction(InitialiseGameHook),
                    delegate(CdeclFunction original) { _initialiseGame = original; });

                InstallEvent<CdeclFunction>(SpecExitGame,
                    new CdeclFunction(CGameShutdownHook),
                    delegate(CdeclFunction original) { _cgameShutdown = original; });

                InstallEvent<CdeclAction>(SpecGameProcess,
                    new CdeclAction(CGameProcessHook),
                    delegate(CdeclAction original) { _cgameProcess = original; });

                InstallEvent<CdeclAction>(SpecProcessScripts,
                    new CdeclAction(ScriptsProcessHook),
                    delegate(CdeclAction original) { _scriptsProcess = original; });

                InstallEvent<CdeclAction>(SpecInitScripts,
                    new CdeclAction(ScriptsInitHook),
                    delegate(CdeclAction original) { _scriptsInit = original; });

                InstallEvent<CdeclAction>(SpecDraw,
                    new CdeclAction(Render2dStuffHook),
                    delegate(CdeclAction original) { _render2dStuff = original; });

                InstallEvent<CdeclAction>(SpecDrawAfterFade,
                    new CdeclAction(HudDrawAfterFadeHook),
                    delegate(CdeclAction original) { _hudDrawAfterFade = original; });

                InstallEvent<CdeclAction>(SpecDrawHud,
                    new CdeclAction(HudDrawHook),
                    delegate(CdeclAction original) { _hudDraw = original; });

                InstallEvent<ThisCallAction>(SpecDrawMenuMap,
                    new ThisCallAction(PrintMapHook),
                    delegate(ThisCallAction original) { _printMap = original; });

                InstallEvent<CdeclAction>(SpecRestartGame,
                    new CdeclAction(ReInitGameObjectsHook),
                    delegate(CdeclAction original) { _reInitGameObjects = original; });

                InstallEvent<CdeclAction>(SpecUpdateMouse,
                    new CdeclAction(UpdateMouseHook),
                    delegate(CdeclAction original) { _updateMouse = original; });

                // MissionStart/MissionEnd are not backed by a detour: the game function is
                // called once per frame and its transitions are turned into events.
                string reason;
                if (!Matches(SpecIsPlayerOnAMission, out reason))
                {
                    PluginEventsManager.Report("GameEvents.MissionStart/End", "Skipped: " + reason);
                }
                else
                {
                    try
                    {
                        _isPlayerOnAMission = Memory.CallFunction<CdeclFunction>(SpecIsPlayerOnAMission.Address);
                    }
                    catch (Exception ex)
                    {
                        PluginEventsManager.Report("GameEvents.MissionStart/End", ex);
                    }
                }
            }
        }

        /// <summary>True once <see cref="Install"/> ran (with or without hooks).</summary>
        public static bool Installed
        {
            get { lock (InstallLock) return _installed; }
        }

        /// <summary>Number of detours currently installed.</summary>
        public static int HookCount
        {
            get { lock (InstallLock) return Hooks.Count; }
        }

        /// <summary>
        /// True when the <c>CPad::UpdateMouse</c> gate could be installed. <c>UiMode</c> uses it
        /// to choose between the hook and the <c>MouseAssociated</c> fallback.
        /// </summary>
        internal static bool MouseLookGateAvailable
        {
            get { lock (InstallLock) return _updateMouse != null; }
        }

        /// <summary>
        /// Checks every hooked address against the executable <b>file</b> (never against the
        /// running process). Returns null when all of them still look like Vice City 1.0 EN,
        /// otherwise the name of the first address that does not match. Useful as a diagnostic
        /// and by tests outside the game.
        /// </summary>
        public static string VerifyAddresses()
        {
            foreach (HookSpec spec in Specs)
            {
                string reason;
                if (!Matches(spec, out reason))
                    return spec.Name + ": " + reason;
            }
            return null;
        }

        /// <summary>
        /// Hook table for the DevConsole <c>hooks</c> command: name and absolute address
        /// of every event detour, or why that address cannot be hooked on this executable.
        /// </summary>
        internal static string[] DescribeHooks()
        {
            var lines = new string[Specs.Length];
            for (int i = 0; i < Specs.Length; i++)
            {
                HookSpec spec = Specs[i];
                string reason;
                bool ok = Matches(spec, out reason);
                lines[i] = string.Format("0x{0:X8} {1,-20} {2}",
                    spec.Address, spec.Name, ok ? "verified" : "mismatch: " + reason);
            }
            return lines;
        }

        /// <summary>
        /// Hooks one address. The original function is bound <b>before</b> the hook starts
        /// intercepting threads, so the handler can never run with a missing trampoline; if the
        /// binding fails the hook is never activated and the event is simply reported as missing.
        /// </summary>
        private static void InstallEvent<TOriginal>(HookSpec spec, Delegate handler,
            Action<TOriginal> bindOriginal) where TOriginal : Delegate
        {
            string reason;
            if (!Matches(spec, out reason))
            {
                PluginEventsManager.Report("GameEvents." + spec.Name,
                    "Skipped: " + reason);
                return;
            }

            try
            {
                Memory.HookHandle handle = Memory.HookEx((IntPtr)spec.Address, handler,
                    delegate(Memory.HookHandle created) { bindOriginal(created.GetOriginal<TOriginal>()); });
                Hooks.Add(handle);
            }
            catch (Exception ex)
            {
                PluginEventsManager.Report("GameEvents." + spec.Name, ex);
            }
        }

        /// <summary>
        /// Compares the target bytes of the spec in the executable file with its recorded
        /// prologue. Returns false (with the reason) when they differ or the file cannot be
        /// read, so nothing gets hooked on an unexpected build.
        /// </summary>
        private static bool Matches(HookSpec spec, out string reason)
        {
            byte[] actual;
            if (!GameInfo.TryReadImageBytes(GameInfo.ExecutablePath, spec.Address, spec.Prologue.Length, out actual))
            {
                reason = string.Format("could not verify the bytes at 0x{0:X} in {1}.",
                    spec.Address, GameInfo.ExecutablePath);
                return false;
            }

            for (int i = 0; i < spec.Prologue.Length; i++)
            {
                if (actual[i] == spec.Prologue[i])
                    continue;

                reason = string.Format(
                    "0x{0:X} does not look like Vice City 1.0 EN (expected {1:X2} {2:X2}..., found {3:X2} {4:X2}...).",
                    spec.Address, spec.Prologue[0], spec.Prologue[1], actual[0], actual[1]);
                return false;
            }

            reason = null;
            return true;
        }

        /// <summary>
        /// Unhooks everything. Must never be called from inside an event handler (EasyHook would
        /// be asked to remove the detour that is currently executing).
        /// </summary>
        public static void Uninstall()
        {
            lock (InstallLock)
            {
                if (!_installed)
                    return;

                foreach (Memory.HookHandle hook in Hooks)
                {
                    try
                    {
                        hook.Dispose();
                    }
                    catch (Exception ex)
                    {
                        PluginEventsManager.Report("GameEvents.Uninstall", ex);
                    }
                }
                Hooks.Clear();

                _initialiseGame = null;
                _cgameShutdown = null;
                _cgameProcess = null;
                _scriptsProcess = null;
                _scriptsInit = null;
                _render2dStuff = null;
                _hudDrawAfterFade = null;
                _hudDraw = null;
                _printMap = null;
                _reInitGameObjects = null;
                _updateMouse = null;
                _isPlayerOnAMission = null;
                _missionStateSeeded = false;
                _onMission = false;

                // The per-frame sampler is gone with the hooks: the keyboard queries fall back
                // to Windows until the catalog is installed again.
                _keyboardPolled = false;

                _installed = false;
            }
        }
        #endregion

        #region Handlers (run on the game thread)
        private static bool InitialiseGameHook()
        {
            bool result = _initialiseGame != null ? _initialiseGame() : false;

            // The world was just built (new game or loaded save): everything a plugin held
            // from the previous session is stale from this point on.
            _gameGeneration++;
            RaiseEvent(InitGame);
            return result;
        }

        private static bool CGameShutdownHook()
        {
            // Before the game tears its subsystems down, so plugins can still use them.
            RaiseEvent(ExitGame);
            return _cgameShutdown != null ? _cgameShutdown() : false;
        }

        private static void CGameProcessHook()
        {
            if (_cgameProcess != null)
                _cgameProcess();

            try
            {
                PollMissionState();
                PollPlayerState();
                PollKeyboard();
            }
            catch (Exception ex)
            {
                PluginEventsManager.Report("GameEvents", ex);
            }

            RaiseEvent(GameProcess);
        }

        private static void ScriptsProcessHook()
        {
            if (_scriptsProcess != null)
                _scriptsProcess();
            RaiseEvent(ProcessScripts);
        }

        private static void ScriptsInitHook()
        {
            if (_scriptsInit != null)
                _scriptsInit();
            RaiseEvent(InitScripts);
        }

        private static void Render2dStuffHook()
        {
            // Raised at the entry: the interface of the frame is drawn after the subscribers.
            RaiseEvent(Draw);
            if (_render2dStuff != null)
                _render2dStuff();
        }

        private static void HudDrawAfterFadeHook()
        {
            if (_hudDrawAfterFade != null)
                _hudDrawAfterFade();
            RaiseEvent(DrawAfterFade);
        }

        private static void HudDrawHook()
        {
            if (_hudDraw != null)
                _hudDraw();
            RaiseEvent(DrawHud);
        }

        private static void PrintMapHook(IntPtr _this)
        {
            if (_printMap != null)
                _printMap(_this);
            RaiseEvent(DrawMenuMap);
        }

        private static void ReInitGameObjectsHook()
        {
            if (_reInitGameObjects != null)
                _reInitGameObjects();

            // A loaded save replaces the pools and the script space: same stale-world rule
            // as a new game (InitGame), different game function.
            _gameGeneration++;
            RaiseEvent(RestartGame);
        }

        /// <summary>
        /// Gate of <c>CPad::UpdateMouse</c>. The original always runs (it is what samples the
        /// mouse and feeds <see cref="Game.Mouse"/>), but while a <c>UiMode</c> is active its
        /// pad-facing result is copied for the mod and then zeroed, so the game cannot move the
        /// camera or fire. The original is reached through the trampoline, never through the
        /// hooked address (that would recurse).
        /// </summary>
        private static void UpdateMouseHook()
        {
            if (_updateMouse != null)
                _updateMouse();

            if (!GameMouse.SuppressLook)
                return;

            GameMouse.CaptureSuppressedMouse();
            GameMouse.ZeroPadMouseState();
        }
        #endregion

        #region Raising
        /// <summary>
        /// Invokes <paramref name="handlers"/> honouring <see cref="Enabled"/> and the plugins
        /// disabled through <see cref="SetPluginEnabled"/>. Each subscriber is invoked on its own
        /// (see <see cref="PluginEventsManager.SafeInvoke(GameEventHandler)"/>) and nothing thrown can cross the
        /// native boundary. This is also how the classic <c>GameTicking</c> event is raised.
        /// </summary>
        public static void RaiseEvent(GameEventHandler handlers)
        {
            RaiseEach(handlers, InvokeGameEvent);
        }

        /// <summary>Raises the keyboard event (typed, no reflection).</summary>
        public static void RaiseEvent(KeyboardEventHandler handlers, int keyCode, bool up)
        {
            RaiseEach(handlers, InvokeKeyboardEvent, keyCode, up);
        }

        /// <summary>Raises a Direct3D device event (typed, no reflection).</summary>
        public static void RaiseEvent(ViceCity.D3DDeviceEventHandler handlers, IntPtr device)
        {
            RaiseEach(handlers, InvokeDeviceEvent, device);
        }

        /// <summary>Raises the classic per-frame <c>GameTicking</c> event (typed, no reflection).</summary>
        public static void RaiseEvent(ViceCity.VCPlugin.GameTickingHanlder handlers)
        {
            RaiseEach(handlers, InvokeTickingEvent);
        }

        /// <summary>
        /// Generic overload for events with arbitrary arguments. Prefer the typed overloads on
        /// per-frame paths: this one boxes the arguments and reflects on the method.
        /// </summary>
        public static void RaiseEvent(Delegate handlers, params object[] args)
        {
            RaiseEach(handlers, InvokeDynamic, args);
        }

        private static readonly Action<Delegate> InvokeGameEvent =
            delegate (Delegate subscriber) { ((GameEventHandler)subscriber)(); };

        private static readonly Action<Delegate> InvokeTickingEvent =
            delegate (Delegate subscriber) { ((ViceCity.VCPlugin.GameTickingHanlder)subscriber)(); };

        private static readonly Action<Delegate, IntPtr> InvokeDeviceEvent =
            delegate (Delegate subscriber, IntPtr device) { ((ViceCity.D3DDeviceEventHandler)subscriber)(device); };

        private static readonly Action<Delegate, int, bool> InvokeKeyboardEvent =
            delegate (Delegate subscriber, int key, bool up) { ((KeyboardEventHandler)subscriber)(key, up); };

        private static readonly Action<Delegate, object[]> InvokeDynamic =
            delegate (Delegate subscriber, object[] args) { subscriber.DynamicInvoke(args); };

        private static void RaiseEach(Delegate handlers, Action<Delegate> invoke)
        {
            Delegate[] subscribers;
            if (!TryGetSubscribers(handlers, out subscribers))
                return;

            for (int i = 0; i < subscribers.Length; i++)
            {
                Delegate subscriber = subscribers[i];
                if (!IsSubscriberEnabled(subscriber))
                    continue;

                string previous = Diagnostics.EnterPlugin(Diagnostics.LabelFor(subscriber.Method.DeclaringType));
                try
                {
                    invoke(subscriber);
                }
                catch (Exception ex)
                {
                    PluginEventsManager.Report(subscriber, ex);
                }
                finally
                {
                    Diagnostics.ExitPlugin(previous);
                }
            }
        }

        private static void RaiseEach<TArg>(Delegate handlers, Action<Delegate, TArg> invoke, TArg arg)
        {
            Delegate[] subscribers;
            if (!TryGetSubscribers(handlers, out subscribers))
                return;

            for (int i = 0; i < subscribers.Length; i++)
            {
                Delegate subscriber = subscribers[i];
                if (!IsSubscriberEnabled(subscriber))
                    continue;

                string previous = Diagnostics.EnterPlugin(Diagnostics.LabelFor(subscriber.Method.DeclaringType));
                try
                {
                    invoke(subscriber, arg);
                }
                catch (Exception ex)
                {
                    PluginEventsManager.Report(subscriber, ex);
                }
                finally
                {
                    Diagnostics.ExitPlugin(previous);
                }
            }
        }

        private static void RaiseEach<TArg1, TArg2>(Delegate handlers,
            Action<Delegate, TArg1, TArg2> invoke, TArg1 arg1, TArg2 arg2)
        {
            Delegate[] subscribers;
            if (!TryGetSubscribers(handlers, out subscribers))
                return;

            for (int i = 0; i < subscribers.Length; i++)
            {
                Delegate subscriber = subscribers[i];
                if (!IsSubscriberEnabled(subscriber))
                    continue;

                string previous = Diagnostics.EnterPlugin(Diagnostics.LabelFor(subscriber.Method.DeclaringType));
                try
                {
                    invoke(subscriber, arg1, arg2);
                }
                catch (Exception ex)
                {
                    PluginEventsManager.Report(subscriber, ex);
                }
                finally
                {
                    Diagnostics.ExitPlugin(previous);
                }
            }
        }

        private static bool TryGetSubscribers(Delegate handlers, out Delegate[] subscribers)
        {
            subscribers = null;
            if (handlers == null || !_enabled)
                return false;

            try
            {
                // Cached per thread: the invocation list only changes when a subscriber is
                // added or removed, so this does not allocate on the per-frame path.
                subscribers = InvocationListCache.Get(handlers);
                return true;
            }
            catch (Exception ex)
            {
                PluginEventsManager.Report("GameEvents", ex);
                return false;
            }
        }

        private static bool IsSubscriberEnabled(Delegate subscriber)
        {
            // Fast path: with nothing muted there is no need to walk the type tree or to
            // materialise FullName (a string) for every subscriber on every frame.
            if (!_anyDisabledPlugins)
                return true;

            Type declaringType = subscriber.Method.DeclaringType;
            if (declaringType == null)
                return true;

            // Lambdas and anonymous methods live in a compiler-generated nested type, so the
            // gate is applied to the outermost type, which is what SetPluginEnabled receives.
            while (declaringType.DeclaringType != null)
                declaringType = declaringType.DeclaringType;

            return IsPluginEnabled(declaringType);
        }
        #endregion

        #region Keyboard
        [DllImport("USER32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private static readonly bool[] KeyDown = new bool[256];
        private static readonly bool[] KeyPressed = new bool[256];
        private static readonly bool[] KeyReleased = new bool[256];

        /// <summary>
        /// Samples whether a key (Windows virtual-key code) is down in the running game. The
        /// game layer registers it — Vice City hands over the keyboard buffers of
        /// <c>CPad.NewKeyState</c> — so the catalog reports the very input the game sees.
        /// While it is null (no game layer registered it) Windows is sampled instead.
        /// Set once at startup, read from the game thread.
        /// </summary>
        private static Func<int, bool> _keySampler;

        /// <summary>True once <see cref="PollKeyboard"/> has run at least once (hooks installed).</summary>
        private static volatile bool _keyboardPolled;

        /// <summary>
        /// Registers the function used to sample the keyboard of the game (see
        /// <see cref="_keySampler"/>). Pass null to go back to sampling Windows.
        /// </summary>
        public static void SetKeySampler(Func<int, bool> sampler)
        {
            _keySampler = sampler;
        }

        /// <summary>
        /// True while the key is down (state of the current frame). While the catalog is not
        /// polling (hooks not installed) there is no frame state, so a live read of the Windows
        /// key state is returned instead.
        /// </summary>
        public static bool IsKeyDown(Keys key)
        {
            if (_keyboardPolled)
                return KeyDown[(int)key];
            return (GetAsyncKeyState((int)key) & 0x8000) != 0;
        }

        /// <summary>
        /// True only on the frame the key went down (no repeats). Requires the catalog to be
        /// polling, i.e. the hooks of Vice City 1.0 EN installed; otherwise it is always false.
        /// </summary>
        public static bool IsKeyJustPressed(Keys key)
        {
            return _keyboardPolled && KeyPressed[(int)key];
        }

        /// <summary>
        /// True only on the frame the key was released. Like <see cref="IsKeyJustPressed"/>,
        /// it requires the catalog to be polling.
        /// </summary>
        public static bool IsKeyJustReleased(Keys key)
        {
            return _keyboardPolled && KeyReleased[(int)key];
        }

        /// <summary>
        /// Samples the keyboard once per frame and turns the state of the frame into down/up
        /// transitions, which is what <see cref="Keyboard"/>, <see cref="IsKeyJustPressed"/> and
        /// <see cref="IsKeyJustReleased"/> report. The sample comes from the game when a sampler
        /// was registered (<see cref="SetKeySampler"/>), from Windows otherwise. Called from the
        /// GameProcess hook, after the original <c>CGame::Process</c> has already refreshed the
        /// pads of the frame.
        /// </summary>
        private static void PollKeyboard()
        {
            Array.Clear(KeyPressed, 0, KeyPressed.Length);
            Array.Clear(KeyReleased, 0, KeyReleased.Length);

            Func<int, bool> sampler = _keySampler;

            for (int key = 1; key < KeyDown.Length; key++)
            {
                bool down = sampler != null
                    ? sampler(key)
                    : (GetAsyncKeyState(key) & 0x8000) != 0;
                if (down == KeyDown[key])
                    continue;

                KeyDown[key] = down;
                if (down)
                    KeyPressed[key] = true;
                else
                    KeyReleased[key] = true;

                KeyboardEventHandler handler = Keyboard;
                if (handler != null)
                    RaiseEvent(handler, key, !down);
            }

            _keyboardPolled = true;
        }
        #endregion

        #region Mission start / end
        /// <summary>
        /// Calls CTheScripts::IsPlayerOnAMission once per frame and turns its transitions into
        /// <see cref="MissionStart"/>/<see cref="MissionEnd"/>. The first sample only seeds the
        /// state, so subscribing in the middle of a mission fires nothing. Called from the
        /// GameProcess hook.
        /// </summary>
        private static void PollMissionState()
        {
            if (_isPlayerOnAMission == null)
                return;

            bool onMission = _isPlayerOnAMission();

            if (!_missionStateSeeded)
            {
                _missionStateSeeded = true;
                _onMission = onMission;
                return;
            }

            if (onMission == _onMission)
                return;

            _onMission = onMission;

            if (onMission)
                RaiseEvent(MissionStart);
            else
                RaiseEvent(MissionEnd);
        }
        #endregion

        #region Wasted / Busted
        /// <summary>
        /// Watches CPlayerInfo::m_nPlayerState of player 0 and raises <see cref="Wasted"/> or
        /// <see cref="Busted"/> on the transition out of PLAYING. The first sample only seeds
        /// the state, so subscribing in the middle of a death does not fire a spurious event.
        /// Called from the GameProcess hook.
        /// </summary>
        private static void PollPlayerState()
        {
            byte state = Memory.ReadByte(PlayersAddress + PlayerStateOffset);

            if (!_playerStateSeeded)
            {
                // First sample only: subscribing in the middle of a death must not fire anything.
                _playerStateSeeded = true;
                PlayerState = state;
                return;
            }

            if (PlayerState == state)
                return;

            byte previous = PlayerState;
            PlayerState = state;

            if (previous != PlayerStatePlaying)
                return;

            if (state == PlayerStateHasDied)
                RaiseEvent(Wasted);
            else if (state == PlayerStateHasBeenArrested)
                RaiseEvent(Busted);
        }
        #endregion
    }
}
