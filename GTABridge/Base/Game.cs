using System;
using GTABridge.ViceCity;

namespace GTABridge
{
    /// <summary>
    /// Entry point for a mod: the few things almost every plugin needs, without knowing
    /// <c>CWorld.Players[0]</c>, <c>CPools</c> or <c>common.FindPlayerPed</c>.
    ///
    /// <para>
    /// This class is purely additive: every member either returns an existing SDK wrapper or
    /// <c>null</c>. Nothing here changes the semantics of the wrappers, so an existing plugin
    /// keeps working exactly as before.
    /// </para>
    ///
    /// <para>
    /// <b>Null instead of garbage.</b> Anything that comes from the game (the player ped, the
    /// vehicle the player is in) may not exist yet — at the main menu there is no player ped at
    /// all. Every accessor validates the pointer with <see cref="Memory.IsReadable(IntPtr, int)"/> first and
    /// returns <c>null</c> when it cannot be trusted, because a native access violation cannot
    /// be caught in .NET Framework 4.
    /// </para>
    ///
    /// <code>
    /// using GTABridge;
    /// using System.Windows.Forms;
    ///
    /// void OnTick()
    /// {
    ///     if (Game.Player == null) return;            // menu, death fade, loading
    ///     if (Game.Input.IsKeyJustPressed(Keys.F5))
    ///         Game.Player.Money += 1000;
    /// }
    /// </code>
    /// </summary>
    public static partial class Game
    {
        private static bool _shuttingDown;

        static Game()
        {
            // Raised before CGame::Shutdown tears the subsystems down. The facade uses it to
            // stop drawing/creating while the process is going away: CFont and the renderer
            // are destroyed in that window and calling them then is an access violation.
            GameEvents.ExitGame += OnExitGame;

            // CGame::Shutdown also runs when the player returns to the frontend, and the
            // instance is never unloaded: the next new game must clear the flag or the HUD,
            // the vehicles and the mouse helpers stay dead for the rest of the process.
            GameEvents.InitGame += OnGameStarted;
            GameEvents.RestartGame += OnGameStarted;
        }

        private static void OnExitGame()
        {
            _shuttingDown = true;
        }

        private static void OnGameStarted()
        {
            _shuttingDown = false;
        }

        /// <summary>
        /// True from <see cref="GameEvents.ExitGame"/> (the game session was torn down, which
        /// includes returning to the frontend) until the next <see cref="GameEvents.InitGame"/>
        /// or <see cref="GameEvents.RestartGame"/>. While it is true
        /// <see cref="SpawnVehicle(string, bool, float)"/> and <see cref="Hud"/> stop touching
        /// the native subsystems. Reading <see cref="Player"/> still works while the pointers live.
        /// </summary>
        public static bool IsShuttingDown
        {
            get { return _shuttingDown; }
        }

        /// <summary>
        /// Player 1 (<c>CWorld::Players[0]</c>), or <c>null</c> when there is no playable ped
        /// right now: main menu, loading screen, while dead or arrested. Callers must check
        /// for null; that is the whole point of the facade.
        /// </summary>
        public static CPlayerPed Player
        {
            get
            {
                CPlayerPed player;
                return TryGetPlayer(out player) ? player : null;
            }
        }

        /// <summary>
        /// Null-safe form of <see cref="Player"/>: returns false (and a null player) instead
        /// of throwing or handing back a wrapper around a dead pointer.
        /// </summary>
        /// <param name="player">Player ped, or null when there is none.</param>
        public static bool TryGetPlayer(out CPlayerPed player)
        {
            player = null;

            // The player ped is created when a game is started and released on the way back to
            // the menu, so the pointer is the real gate; the state check only filters the
            // states in which the ped exists but is not playable (dead, arrested, failed).
            CPlayerInfo info = CPlayerInfo.Player1;
            if (info.PlayerState != ePlayerState.PLAYERSTATE_PLAYING)
                return false;

            int pointer;
            if (!Memory.TryReadPointer(info.BaseAddress, out pointer))
                return false;
            if (!CEntity.IsValidAddress(pointer))
                return false;

            player = new CPlayerPed((IntPtr)pointer);
            return true;
        }

        /// <summary>
        /// True while a game is being played (the player ped exists and is in the playing
        /// state). It is the condition to check before touching <see cref="Player"/>,
        /// <see cref="World"/> or <see cref="Radar"/> from a tick handler.
        /// </summary>
        public static bool IsPlaying
        {
            get
            {
                CPlayerPed player;
                return TryGetPlayer(out player);
            }
        }

        /// <summary>Player 1 info slot (money, state, skin, wanted...).</summary>
        public static CPlayerInfo PlayerInfo
        {
            get { return CPlayerInfo.Player1; }
        }

        /// <summary>The game camera (<c>TheCamera</c>).</summary>
        public static CCamera Camera
        {
            get { return CCamera.TheCamera; }
        }

        /// <summary>
        /// Scripting bridge (SCM opcodes). Call it from the game thread, i.e. from a tick or
        /// draw handler: the opcodes mutate global game state.
        /// </summary>
        public static Scripting Script
        {
            get { return Scripting.Shared; }
        }

        /// <summary>Keyboard / pad queries (the same state the game reads).</summary>
        public static GameInput Input { get; } = new GameInput();

        /// <summary>
        /// Mouse position, delta and buttons, plus the cursor requests
        /// (<see cref="GameMouse.Visible"/> / <see cref="GameMouse.Captured"/>).
        /// </summary>
        public static GameMouse Mouse
        {
            get { return GameMouse.Shared; }
        }

        /// <summary>World helpers: ground height, line of sight, add/remove entities.</summary>
        public static GameWorld World { get; } = new GameWorld();

        /// <summary>Radar blips.</summary>
        public static GameRadar Radar { get; } = new GameRadar();

        /// <summary>Text on screen with the game font (draw callbacks only).</summary>
        public static GameHud Hud { get; } = new GameHud();
    }
}
