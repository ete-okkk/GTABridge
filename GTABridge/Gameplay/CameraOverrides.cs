using System;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Persistent field-of-view override. <c>CCamera::Process</c> runs inside
    /// <c>CGame::Process</c> and copies the active camera's FOV to <c>CDraw::SetFOV</c>
    /// (0x54A2E0) every frame. The <see cref="GameEvents.GameProcess"/> handler runs right
    /// after <c>CGame::Process</c> and before rendering, so it rewrites the rendered
    /// <see cref="CDraw.FOV"/> (0x696658) while the override is active. The override is
    /// cleared on a new game or a loaded save through <see cref="GameEvents.GameGeneration"/>.
    /// </summary>
    internal static class CameraFovOverride
    {
        private static readonly object Sync = new object();
        private static bool _subscribed;
        private static volatile bool _hasOverride;
        private static float _override;
        private static int _generation;

        internal static bool IsActive
        {
            get { return _hasOverride; }
        }

        internal static float Value
        {
            get { return _override; }
        }

        internal static void Set(float fov)
        {
            EnsureSubscribed();
            _generation = GameEvents.GameGeneration;
            _override = fov;
            _hasOverride = true;
            try { CDraw.FOV = fov; }
            catch { }
        }

        internal static void Clear()
        {
            _hasOverride = false;
        }

        private static void EnsureSubscribed()
        {
            lock (Sync)
            {
                if (_subscribed)
                    return;
                GameEvents.GameProcess += OnGameProcess;
                _subscribed = true;
            }
        }

        private static void OnGameProcess()
        {
            try
            {
                float over;
                if (TryGet(out over))
                    CDraw.FOV = over;
            }
            catch
            {
                // Never let a diagnostic failure cross the event boundary.
            }
        }

        /// <summary>
        /// Returns the active override for the current world, dropping a stale one left by a
        /// previous game.
        /// </summary>
        internal static bool TryGet(out float fov)
        {
            if (_hasOverride)
            {
                if (_generation == GameEvents.GameGeneration)
                {
                    fov = _override;
                    return true;
                }

                _hasOverride = false;
            }

            fov = 0f;
            return false;
        }
    }
}
