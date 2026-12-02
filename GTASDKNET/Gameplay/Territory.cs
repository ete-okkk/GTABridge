using System;
using System.Collections.Generic;
using GTASDK.ViceCity;

namespace GTASDK.Gameplay
{
    /// <summary>Who owns a territory.</summary>
    public enum TerritoryOwner
    {
        /// <summary>No gang or player owns it yet.</summary>
        Neutral,
        /// <summary>The player owns it.</summary>
        Player,
        /// <summary>An enemy gang owns it; standing inside captures it.</summary>
        Enemy
    }

    /// <summary>Result of one <see cref="Territory.Update(CVector, float)"/> call.</summary>
    public enum TerritoryUpdate
    {
        None,
        Entered,
        Left,
        Capturing,
        Decaying,
        Captured
    }

    /// <summary>
    /// A San Andreas-style territory in Vice City: a rectangular area with an owner and a
    /// capture progress. It is a plain C# class (no hooks, no renderer), so the same object
    /// works in a mission, a trainer or a CLEO-like script.
    ///
    /// <code>
    /// var territory = Territory.FromZoneAt(Player.Local.Position);
    /// territory.Owner = TerritoryOwner.Enemy;
    /// territory.ShowBlip(BlipColor.Red);
    ///
    /// while (Game.IsPlaying)
    /// {
    ///     territory.Update(Player.Local.Position, 0.02f);
    ///     yield return null;
    /// }
    /// </code>
    ///
    /// <para>
    /// The fancy radar/map overlay of the old <c>VCTerritory</c> example is not part of this
    /// class: it needs render hooks and the map transform. The mechanics (bounds, ownership,
    /// capture, blips and events) are here, and a rendering helper can be added later without
    /// changing them.
    /// </para>
    /// </summary>
    public sealed class Territory : IDisposable
    {
        private bool _wasInside;
        private bool _entered;
        private bool _initialized;
        private Blip _blip;
        private bool _hasBlip;
        private bool _overlayVisible;

        /// <summary>Display name (the info-zone name when built from a zone).</summary>
        public string Name { get; set; }

        public float MinX { get; set; }
        public float MinY { get; set; }
        public float MaxX { get; set; }
        public float MaxY { get; set; }

        /// <summary>Current owner.</summary>
        public TerritoryOwner Owner { get; set; }

        /// <summary>Capture progress from 0 to 1.</summary>
        public float CaptureProgress { get; private set; }

        /// <summary>Seconds of uninterrupted presence needed to capture.</summary>
        public float CaptureSeconds { get; set; }

        /// <summary>How much faster progress decays when the player leaves (1.5 = 1.5x).</summary>
        public float DecayFactor { get; set; }

        /// <summary>
        /// When true, capture only starts after the player has entered the territory; spawning
        /// inside it does not count. This matches the old example's behaviour.
        /// </summary>
        public bool RequireEntry { get; set; }

        /// <summary>
        /// Colour of the territory area (radar/map overlay). It has an alpha channel, so a
        /// translucent fill is just a lower <c>a</c> value.
        /// </summary>
        public CRGBA FillColor { get; set; }

        /// <summary>Colour of the overlay border (only drawn when <see cref="DrawBorder"/> is true).</summary>
        public CRGBA EdgeColor { get; set; }

        /// <summary>
        /// When true (default), <see cref="FillColor"/>/<see cref="EdgeColor"/> follow the owner:
        /// purple for an enemy and cyan for the player. Set it to false to keep your own colours.
        /// </summary>
        public bool AutoColors { get; set; }

        /// <summary>Draw the overlay border? Off by default, like the old VCTerritory example.</summary>
        public bool DrawBorder { get; set; }

        /// <summary>Border thickness in screen pixels when <see cref="DrawBorder"/> is true.</summary>
        public float BorderThickness { get; set; }

        /// <summary>True while <see cref="ShowOverlay"/> has this territory on the radar/map.</summary>
        public bool OverlayVisible
        {
            get { return _overlayVisible; }
        }

        /// <summary>Automatically create and update a blip? Call <see cref="ShowBlip"/> to opt in.</summary>
        public bool HasBlip
        {
            get { return _hasBlip && _blip.Exists; }
        }

        /// <summary>Raised once when the player completes the capture.</summary>
        public event Action<Territory> Captured;

        public Territory(string name, float minX, float minY, float maxX, float maxY)
        {
            Name = string.IsNullOrEmpty(name) ? "TERRITORIO" : name;
            MinX = Math.Min(minX, maxX);
            MinY = Math.Min(minY, maxY);
            MaxX = Math.Max(minX, maxX);
            MaxY = Math.Max(minY, maxY);
            Owner = TerritoryOwner.Enemy;
            CaptureSeconds = 12f;
            DecayFactor = 1.5f;
            RequireEntry = true;
            AutoColors = true;
            DrawBorder = false;
            BorderThickness = 2f;
            FillColor = TerritoryVisual.EnemyFill;
            EdgeColor = TerritoryVisual.EnemyEdge;
        }

        /// <summary>Centre of the rectangle.</summary>
        public CVector Center
        {
            get { return new CVector((MinX + MaxX) * 0.5f, (MinY + MaxY) * 0.5f, 0f); }
        }

        public float Width
        {
            get { return MaxX - MinX; }
        }

        public float Height
        {
            get { return MaxY - MinY; }
        }

        public float Area
        {
            get { return Width * Height; }
        }

        /// <summary>True when the point is inside the rectangle (2D, like the radar).</summary>
        public bool Contains(CVector position)
        {
            return position.X >= MinX && position.X <= MaxX &&
                position.Y >= MinY && position.Y <= MaxY;
        }

        /// <summary>True when the point is inside with a margin (negative shrinks).</summary>
        public bool Contains(CVector position, float margin)
        {
            return position.X >= MinX - margin && position.X <= MaxX + margin &&
                position.Y >= MinY - margin && position.Y <= MaxY + margin;
        }

        /// <summary>Builds a square territory around a position.</summary>
        public static Territory CreateAround(CVector center, float halfSize = 90f,
            string name = null)
        {
            if (halfSize <= 0f)
                throw new GameplayException("Territory.CreateAround: halfSize debe ser mayor que cero.");
            return new Territory(name, center.X - halfSize, center.Y - halfSize,
                center.X + halfSize, center.Y + halfSize);
        }

        /// <summary>
        /// Builds a territory from the game info-zone that contains the position. Returns
        /// <c>null</c> when the position is not inside a valid zone (e.g. water).
        /// </summary>
        public static Territory FromZoneAt(CVector position)
        {
            GameplayRuntime.EnsureGameThread();

            if (!IsFinite(position.X) || !IsFinite(position.Y) || !IsFinite(position.Z))
                return null;

            int value;
            try
            {
                value = CTheZones.FindInformationZoneForPosition(ref position);
            }
            catch
            {
                return null;
            }

            int address;
            if (value > 0x10000)
                address = value;
            else if (value >= 0 && value < 8192)
                address = CTheZones.InfoZoneArrayAddress + value * CTheZones.ZoneSize;
            else
                return null;

            if (!Memory.IsReadable(address, (int)CZone._Size))
                return null;

            CZone zone = new CZone(address);
            float x1 = Math.Min(zone.X1, zone.X2);
            float x2 = Math.Max(zone.X1, zone.X2);
            float y1 = Math.Min(zone.Y1, zone.Y2);
            float y2 = Math.Max(zone.Y1, zone.Y2);
            float width = x2 - x1;
            float height = y2 - y1;

            if (width < 20f || height < 20f || width > 2000f || height > 2000f)
                return null;

            return new Territory(CleanName(zone.Name), x1, y1, x2, y2);
        }

        /// <summary>Non-throwing form of <see cref="FromZoneAt"/>.</summary>
        public static bool TryFromZoneAt(CVector position, out Territory territory)
        {
            territory = FromZoneAt(position);
            return territory != null;
        }

        /// <summary>Resets capture progress and ownership.</summary>
        public void Reset()
        {
            CaptureProgress = 0f;
            Owner = TerritoryOwner.Enemy;
            _wasInside = false;
            _entered = false;
            _initialized = false;
            RefreshColors();
        }

        /// <summary>Gives the territory to the player immediately.</summary>
        public void GiveToPlayer()
        {
            Owner = TerritoryOwner.Player;
            CaptureProgress = 0f;
            RefreshColors();
        }

        /// <summary>Marks the territory as enemy-owned and clears the progress.</summary>
        public void GiveToEnemy()
        {
            Owner = TerritoryOwner.Enemy;
            CaptureProgress = 0f;
            RefreshColors();
        }

        private void RefreshColors()
        {
            if (!AutoColors)
                return;

            bool mine = Owner == TerritoryOwner.Player;
            FillColor = mine ? TerritoryVisual.PlayerFill : TerritoryVisual.EnemyFill;
            EdgeColor = mine ? TerritoryVisual.PlayerEdge : TerritoryVisual.EnemyEdge;
        }

        /// <summary>
        /// Adds a blip at the centre of the territory. It follows the owner colour when
        /// <see cref="UpdateBlip"/> or <see cref="Update"/> runs.
        /// </summary>
        public Blip ShowBlip(BlipColor color = BlipColor.Red,
            BlipDisplay display = BlipDisplay.Both)
        {
            HideBlip();
            _blip = Blip.AddForCoord(Center, color, display);
            _hasBlip = _blip.Handle != 0;
            return _blip;
        }

        /// <summary>Updates the blip colour to match the current owner.</summary>
        public void UpdateBlip()
        {
            if (!HasBlip)
                return;

            if (Owner == TerritoryOwner.Player)
                _blip.Color = BlipColor.Green;
            else if (CaptureProgress > 0f)
                _blip.Color = BlipColor.Yellow;
            else
                _blip.Color = BlipColor.Red;
        }

        /// <summary>Removes the territory blip.</summary>
        public void HideBlip()
        {
            if (_hasBlip)
                _blip.Remove();
            _hasBlip = false;
            _blip = default(Blip);
        }

        /// <summary>
        /// Advances the capture state for a player position. Call it every frame with a delta in
        /// seconds (0.02 is a good fallback for 50 FPS).
        /// </summary>
        public TerritoryUpdate Update(CVector playerPosition, float deltaSeconds)
        {
            if (deltaSeconds < 0f)
                deltaSeconds = 0f;
            if (deltaSeconds > 0.25f)
                deltaSeconds = 0.25f;

            bool inside = Contains(playerPosition);
            TerritoryUpdate result = TerritoryUpdate.None;

            if (!_initialized)
            {
                // Starting inside does not count as entering: the old example only captures
                // after the player crosses the boundary.
                _initialized = true;
                _wasInside = inside;
            }
            else if (inside && !_wasInside)
            {
                _entered = true;
                result = TerritoryUpdate.Entered;
                _wasInside = true;
            }
            else if (!inside && _wasInside)
            {
                result = TerritoryUpdate.Left;
                _wasInside = false;
            }

            if (inside && Owner != TerritoryOwner.Player && (!RequireEntry || _entered))
            {
                if (CaptureSeconds <= 0f)
                    CaptureSeconds = 12f;

                CaptureProgress += deltaSeconds / CaptureSeconds;
                if (CaptureProgress >= 1f)
                {
                    CaptureProgress = 0f;
                    Owner = TerritoryOwner.Player;
                    RefreshColors();
                    UpdateBlip();
                    Action<Territory> handler = Captured;
                    if (handler != null)
                        handler(this);
                    return TerritoryUpdate.Captured;
                }

                if (result == TerritoryUpdate.None)
                    result = TerritoryUpdate.Capturing;
            }
            else if (!inside && CaptureProgress > 0f)
            {
                if (CaptureSeconds <= 0f)
                    CaptureSeconds = 12f;

                CaptureProgress -= deltaSeconds / (CaptureSeconds * Math.Max(1f, DecayFactor));
                if (CaptureProgress < 0f)
                    CaptureProgress = 0f;

                if (result == TerritoryUpdate.None)
                    result = TerritoryUpdate.Decaying;
            }

            UpdateBlip();
            return result;
        }

        /// <summary>
        /// Shows the territory area on the radar and on the pause map. The colours and alpha
        /// come from <see cref="FillColor"/>/<see cref="EdgeColor"/>.
        /// </summary>
        public void ShowOverlay()
        {
            GameplayRuntime.EnsureGameThread();
            _overlayVisible = true;
            TerritoryVisual.Show(this);
        }

        /// <summary>Removes the radar/map overlay (the blip stays until <see cref="HideBlip"/>).</summary>
        public void HideOverlay()
        {
            _overlayVisible = false;
            TerritoryVisual.Hide(this);
        }

        /// <summary>Removes the blip and the overlay. Safe to call from a <c>finally</c>.</summary>
        public void Dispose()
        {
            HideOverlay();
            HideBlip();
        }

        public override string ToString()
        {
            return Name + " (" + Owner + ", " + (int)(CaptureProgress * 100f) + "%)";
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static string CleanName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return "TERRITORIO";
            return name.Trim().TrimEnd('\0');
        }
    }

    /// <summary>
    /// A small collection of territories that updates all of them with one call. It also
    /// forwards the <see cref="Territory.Captured"/> event and owns the blips and overlays.
    ///
    /// <code>
    /// var manager = new TerritoryManager();
    /// manager.Add(Territory.FromZoneAt(Player.Local.Position));
    /// manager.ShowBlips();
    ///
    /// while (Game.IsPlaying)
    /// {
    ///     manager.Update(Player.Local.Position);
    ///     yield return null;
    /// }
    /// </code>
    /// </summary>
    public sealed class TerritoryManager : IDisposable
    {
        private readonly List<Territory> _territories = new List<Territory>();
        private int _lastUpdateMs;

        /// <summary>All territories, in insertion order.</summary>
        public IReadOnlyList<Territory> All
        {
            get { return _territories; }
        }

        /// <summary>Raised when any territory is captured.</summary>
        public event Action<Territory> Captured;

        /// <summary>Adds a territory and auto-creates its blip when <paramref name="showBlip"/> is true.</summary>
        public Territory Add(Territory territory, bool showBlip = false,
            BlipColor color = BlipColor.Red, bool showOverlay = false)
        {
            if (territory == null)
                throw new ArgumentNullException(nameof(territory));

            _territories.Add(territory);
            territory.Captured += OnCaptured;
            if (showBlip)
                territory.ShowBlip(color);
            if (showOverlay)
                territory.ShowOverlay();
            return territory;
        }

        /// <summary>
        /// Creates and adds a territory around a position. By default it shows the area on the
        /// radar/map and a centre blip, which is what the T key of the demo exercises.
        /// </summary>
        public Territory AddAround(CVector center, float halfSize = 90f, string name = null,
            bool showBlip = true, BlipColor color = BlipColor.Red, bool showOverlay = true)
        {
            return Add(Territory.CreateAround(center, halfSize, name), showBlip, color, showOverlay);
        }

        /// <summary>Creates and adds the territory of the info-zone at a position.</summary>
        public Territory AddZoneAt(CVector position, bool showBlip = true,
            BlipColor color = BlipColor.Red, bool showOverlay = true)
        {
            Territory territory = Territory.FromZoneAt(position);
            return territory == null ? null : Add(territory, showBlip, color, showOverlay);
        }

        /// <summary>Removes a territory, its blip and its radar/map overlay.</summary>
        public bool Remove(Territory territory)
        {
            if (territory == null || !_territories.Remove(territory))
                return false;

            territory.Captured -= OnCaptured;
            territory.HideOverlay();
            territory.HideBlip();
            return true;
        }

        /// <summary>First territory that contains the point, or <c>null</c>.</summary>
        public Territory At(CVector position)
        {
            for (int i = 0; i < _territories.Count; i++)
                if (_territories[i].Contains(position))
                    return _territories[i];
            return null;
        }

        /// <summary>Territories owned by the player.</summary>
        public IEnumerable<Territory> PlayerOwned
        {
            get
            {
                for (int i = 0; i < _territories.Count; i++)
                    if (_territories[i].Owner == TerritoryOwner.Player)
                        yield return _territories[i];
            }
        }

        /// <summary>Territories still owned by an enemy.</summary>
        public IEnumerable<Territory> EnemyOwned
        {
            get
            {
                for (int i = 0; i < _territories.Count; i++)
                    if (_territories[i].Owner == TerritoryOwner.Enemy)
                        yield return _territories[i];
            }
        }

        /// <summary>Adds blips to every territory without one.</summary>
        public void ShowBlips(BlipColor color = BlipColor.Red)
        {
            for (int i = 0; i < _territories.Count; i++)
                if (!_territories[i].HasBlip)
                    _territories[i].ShowBlip(color);
        }

        /// <summary>Removes every territory blip.</summary>
        public void HideBlips()
        {
            for (int i = 0; i < _territories.Count; i++)
                _territories[i].HideBlip();
        }

        /// <summary>Shows every territory on the radar/map.</summary>
        public void ShowOverlays()
        {
            for (int i = 0; i < _territories.Count; i++)
                _territories[i].ShowOverlay();
        }

        /// <summary>Removes every radar/map overlay.</summary>
        public void HideOverlays()
        {
            for (int i = 0; i < _territories.Count; i++)
                _territories[i].HideOverlay();
        }

        /// <summary>Updates every territory with the game clock (milliseconds).</summary>
        public void Update(CVector playerPosition)
        {
            int now = GameplayRuntime.NowMilliseconds;
            float delta = _lastUpdateMs == 0 ? 0.02f : (now - _lastUpdateMs) / 1000f;
            _lastUpdateMs = now;
            Update(playerPosition, delta);
        }

        /// <summary>Updates every territory with an explicit delta in seconds.</summary>
        public void Update(CVector playerPosition, float deltaSeconds)
        {
            for (int i = 0; i < _territories.Count; i++)
                _territories[i].Update(playerPosition, deltaSeconds);
        }

        /// <summary>Removes all blips, overlays and clears the list.</summary>
        public void Dispose()
        {
            for (int i = 0; i < _territories.Count; i++)
            {
                _territories[i].Captured -= OnCaptured;
                _territories[i].HideOverlay();
                _territories[i].HideBlip();
            }
            _territories.Clear();
        }

        private void OnCaptured(Territory territory)
        {
            Action<Territory> handler = Captured;
            if (handler != null)
                handler(territory);
        }
    }
}
