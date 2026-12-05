using System;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Temporary UI mode: while it is alive the game stops moving the camera and firing with
    /// the mouse, and the system cursor is shown for the mod's own menus, maps or inventories.
    ///
    /// <code>
    /// using (UiMode.Begin())
    /// {
    ///     // draw the menu and read Game.Mouse...
    /// }
    /// // cursor restored, look restored, no jump
    /// </code>
    ///
    /// <para>
    /// Scopes are nestable: the first <see cref="Begin"/> takes the cursor and suspends the
    /// look, the last <see cref="Dispose"/> gives everything back. When a
    /// <see cref="MissionScope"/> is active the UI is closed with it, and a game restart,
    /// exit, death or arrest also restores the cursor (a load must never leave a ghost cursor
    /// or a blocked camera). The first scope also centres the cursor in the game window:
    /// hiding it does not freeze it, so otherwise the next menu would start wherever the
    /// invisible cursor wandered to.
    /// </para>
    ///
    /// <para>
    /// The gate is the <c>CPad::UpdateMouse</c> detour of <see cref="GameEvents"/>. If it could
    /// not be installed (an unexpected build), <see cref="Begin"/> falls back to
    /// <c>CControllerConfigManager.MouseAssociated = false</c>, which is restored on the last
    /// <see cref="Dispose"/>.
    /// </para>
    /// </summary>
    public sealed class UiMode : IDisposable
    {
        private static readonly object Sync = new object();

        private static int _depth;
        private static bool _savedVisible;
        private static bool _savedCaptured;
        private static bool _savedMouseAssociated;
        private static bool _usedMouseAssociatedFallback;

        private bool _registered;

        static UiMode()
        {
            // A load or a death destroys the world the menu was drawn on: give the cursor and
            // the controls back instead of waiting for a Dispose that may never come.
            GameEvents.ExitGame += ResetAll;
            GameEvents.RestartGame += ResetAll;
            GameEvents.Wasted += ResetAll;
            GameEvents.Busted += ResetAll;
        }

        private UiMode()
        {
        }

        /// <summary>True while at least one UI scope is open.</summary>
        public static bool IsActive
        {
            get { lock (Sync) return _depth > 0; }
        }

        /// <summary>Number of nested <see cref="Begin"/> calls currently open.</summary>
        public static int Depth
        {
            get { lock (Sync) return _depth; }
        }

        /// <summary>
        /// Enters UI mode. Returns an inert scope when a game is not being played (main menu,
        /// loading, death fade), so callers can always use <c>using</c> without checking.
        /// </summary>
        public static UiMode Begin()
        {
            if (!Game.IsPlaying || Game.IsShuttingDown)
                return new UiMode();

            UiMode mode = new UiMode();
            lock (Sync)
            {
                if (_depth == 0)
                {
                    _savedVisible = GameMouse.Shared.Visible;
                    _savedCaptured = GameMouse.Shared.Captured;
                    _savedMouseAssociated = CControllerConfigManager.Instance.MouseAssociated;
                    _usedMouseAssociatedFallback = false;

                    GameMouse.SuppressLook = true;

                    // The detour is the precise gate (the game never sees the movement). If the
                    // build did not match, disconnect the mouse from the pad as a fallback.
                    if (!GameEvents.MouseLookGateAvailable)
                    {
                        CControllerConfigManager.Instance.MouseAssociated = false;
                        _usedMouseAssociatedFallback = true;
                        Diagnostics.Once("UiMode.MouseAssociatedFallback", LogLevel.Warn,
                            "UiMode: CPad::UpdateMouse no se pudo enganchar; se usa " +
                            "MouseAssociated=false como plan B.");
                    }

                    GameMouse.Shared.Visible = true;
                    GameMouse.Shared.Captured = false;
                    GameMouse.CenterCursor();
                    GameMouse.Shared.ResetDelta();
                    Diagnostics.Info("UiMode: activo (profundidad 1)");
                }

                _depth++;
                mode._registered = true;
            }

            // A mission scope closes the menu if the script ends while it is open.
            MissionScope.TrackCleanup(mode.Dispose);

            return mode;
        }

        /// <summary>
        /// Leaves UI mode. Idempotent: disposing twice (or after a world reset) is harmless.
        /// </summary>
        public void Dispose()
        {
            lock (Sync)
            {
                if (!_registered)
                    return;
                _registered = false;

                if (_depth == 0)
                    return;

                _depth--;
                if (_depth != 0)
                    return;

                GameMouse.SuppressLook = false;

                if (_usedMouseAssociatedFallback)
                {
                    CControllerConfigManager.Instance.MouseAssociated = _savedMouseAssociated;
                    _usedMouseAssociatedFallback = false;
                }

                GameMouse.Shared.Visible = _savedVisible;
                GameMouse.Shared.Captured = _savedCaptured;
                GameMouse.Shared.ResetDelta();
                Diagnostics.Info("UiMode: cerrado (cursor y look restaurados)");
            }
        }

        /// <summary>
        /// Forgets every open scope and restores the cursor. Used by the game lifecycle events;
        /// instances still open later hit the <c>_depth == 0</c> guard in <see cref="Dispose"/>.
        /// </summary>
        private static void ResetAll()
        {
            lock (Sync)
            {
                if (_depth > 0 && _usedMouseAssociatedFallback)
                {
                    try
                    {
                        CControllerConfigManager.Instance.MouseAssociated = _savedMouseAssociated;
                    }
                    catch (Exception ex)
                    {
                        Diagnostics.Error("UiMode.ResetAll", ex);
                    }
                }

                _usedMouseAssociatedFallback = false;
                _depth = 0;
            }

            GameMouse.SuppressLook = false;
            GameMouse.ReleaseAll();
        }
    }
}
