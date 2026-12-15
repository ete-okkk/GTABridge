using System;
using System.Collections.Generic;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>Typed 3D marker type (matches <c>e3dMarkerType</c>).</summary>
    public enum MarkerType : ushort
    {
        Arrow = (ushort)e3dMarkerType.MARKERTYPE_ARROW,
        Type2 = (ushort)e3dMarkerType.MARKERTYPE_2,
        Type3 = (ushort)e3dMarkerType.MARKERTYPE_3,
        Cylinder = (ushort)e3dMarkerType.MARKERTYPE_CYLINDER
    }

    /// <summary>
    /// Easy-layer handle for one of the 32 native 3D markers (<c>C3dMarkers</c> array at
    /// 0x814018). Create with <see cref="Create"/>, update through the typed properties and
    /// remove with <see cref="Remove"/>. Markers are tracked by an active
    /// <see cref="MissionScope"/> like fires and spheres.
    ///
    /// <para>
    /// The native <c>C3dMarkers::PlaceMarker</c> only accepts Arrow and Cylinder; Type2/Type3
    /// are rejected before the call. <see cref="Remove"/> clears the marker slot through the
    /// wrapper's <c>DeleteMarkerObject</c> (the RenderWare atomic is not destroyed, as the
    /// SDK has no RpAtomicDestroy wrapper).
    /// </para>
    /// </summary>
    public readonly struct Marker : IEquatable<Marker>
    {
        private const int MarkerStride = (int)C3dMarker._Size;
        private const int TypeRemoved = 0x101;

        private readonly int _slot;
        private readonly int _generation;
        private readonly bool _bound;

        /// <summary>Zero-based slot in <c>C3dMarkers::m_aMarkerArray</c> (0..31).</summary>
        public readonly int Slot;

        private Marker(int slot)
        {
            Slot = slot;
            _slot = slot;
            _generation = GameplayRuntime.WorldGeneration;
            _bound = true;
        }

        /// <summary>Native marker wrapper for this slot, or null when the slot is invalid.</summary>
        public C3dMarker Raw
        {
            get
            {
                if (Slot < 0 || Slot >= C3dMarkers.MaxMarkers)
                    return null;
                return C3dMarkers.GetMarker(Slot);
            }
        }

        /// <summary>True while this handle was bound in this world and the slot is still in use.</summary>
        public bool Exists
        {
            get
            {
                if (!_bound || !GameplayRuntime.IsCurrentWorld(_generation) ||
                    _slot < 0 || _slot >= C3dMarkers.MaxMarkers)
                    return false;
                C3dMarker raw = C3dMarkers.GetMarker(_slot);
                if (!Memory.IsValidPointer(raw.BaseAddress, (int)C3dMarker._Size, 1))
                    return false;
                if (raw.IsUsed || raw.IsActive || raw.Identifier != 0)
                    return true;
                return raw.Type != 0 && raw.Type != TypeRemoved &&
                    raw.Type <= (ushort)e3dMarkerType.MARKERTYPE_CYLINDER;
            }
        }

        /// <summary>
        /// Number of live marker slots (same criterion as <see cref="Exists"/> and
        /// <see cref="All"/>). Not the engine's <c>C3dMarkers.NumActiveMarkers</c>, which
        /// <c>C3dMarkers::Render</c> resets and rebuilds each frame for markers drawn in that
        /// pass and is therefore 0 right after a same-tick <see cref="Create"/>.
        /// </summary>
        public static int Count
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                int count = 0;
                for (int i = 0; i < C3dMarkers.MaxMarkers; i++)
                {
                    if (new Marker(i).Exists)
                        count++;
                }
                return count;
            }
        }

        /// <summary>Wraps an existing slot; the handle reports <see cref="Exists"/> false if unused.</summary>
        public static Marker At(int slot)
        {
            if (slot < 0 || slot >= C3dMarkers.MaxMarkers)
                throw new GameplayException(
                    "Marker.At: slot " + slot + " is outside 0.." +
                    (C3dMarkers.MaxMarkers - 1) + ".\n" +
                    "        The engine has C3dMarkers.MaxMarkers (32) marker slots.");
            return new Marker(slot);
        }

        /// <summary>
        /// Places a new marker through <c>C3dMarkers::PlaceMarker</c> (0x570340). Validates the
        /// game thread, finite position/size/pulse, Arrow/Cylinder type and the fixed array
        /// capacity.
        /// </summary>
        public static Marker Create(CVector position, MarkerType type = MarkerType.Arrow,
            float size = 1f, CRGBA? colour = null, uint id = 0,
            ushort pulsePeriod = 0, float pulseFraction = 1f, short rotateRate = 0)
        {
            const string Operation = "Marker.Create";
            if (type != MarkerType.Arrow && type != MarkerType.Cylinder)
                throw new GameplayException(
                    Operation + ": marker type " + type + " is not supported by " +
                    "C3dMarkers::PlaceMarker (only Arrow and Cylinder are accepted).\n" +
                    "        Use MarkerType.Arrow or MarkerType.Cylinder.");
            World.ValidateFinite(position, Operation, "position");
            if (float.IsNaN(size) || float.IsInfinity(size) || size <= 0f)
                throw new GameplayException(
                    Operation + ": size " + size + " must be a finite positive number.\n" +
                    "        Pass the marker diameter in world units (for example 1f).");
            if (float.IsNaN(pulseFraction) || float.IsInfinity(pulseFraction) || pulseFraction < 0f)
                throw new GameplayException(
                    Operation + ": pulseFraction " + pulseFraction + " must be a finite non-negative number.");
            GameplayRuntime.EnsureGameThread();

            CRGBA c = colour ?? new CRGBA(255, 255, 255, 255);
            CVector pos = position;
            C3dMarker created = C3dMarkers.PlaceMarker(id, (ushort)type, ref pos, size,
                c.r, c.g, c.b, c.a, pulsePeriod, pulseFraction, rotateRate);
            if (created == null || created.BaseAddress == 0)
                throw new GameplayException(
                    Operation + ": the engine returned no marker slot.\n" +
                    "        C3dMarkers has 32 slots: remove an old marker (Marker.Remove) " +
                    "and retry, or reuse an existing Marker.");

            int offset = created.BaseAddress - C3dMarkers.MarkerArrayAddress;
            int slot = offset / MarkerStride;
            if (slot < 0 || slot >= C3dMarkers.MaxMarkers)
                throw new GameplayException(
                    Operation + ": PlaceMarker returned an address outside the marker array.");

            Marker marker = new Marker(slot);
            MissionScope.Track(marker);
            return marker;
        }

        /// <summary>Marker identifier (<c>m_nIdentifier</c>, 0x54).</summary>
        public uint Id
        {
            get { return Exists ? Raw.Identifier : 0u; }
            set
            {
                Ensure("Marker.Id");
                Raw.Identifier = value;
            }
        }

        /// <summary>Marker type (<c>m_nType</c>, 0x50).</summary>
        public MarkerType Type
        {
            get
            {
                if (!Exists)
                    return 0;
                ushort type = Raw.Type;
                return type <= (ushort)MarkerType.Cylinder ? (MarkerType)type : 0;
            }
            set
            {
                Ensure("Marker.Type");
                if (value != MarkerType.Arrow && value != MarkerType.Cylinder)
                    throw new GameplayException(
                        "Marker.Type: only MarkerType.Arrow and MarkerType.Cylinder are supported.\n" +
                        "        Change the marker type with Create(type) or use Arrow/Cylinder.");
                Raw.Type = (ushort)value;
            }
        }

        /// <summary>World position (<c>m_Matrix.pos</c>).</summary>
        public CVector Position
        {
            get
            {
                if (!Exists)
                    return default(CVector);
                return Raw.Matrix.pos;
            }
            set
            {
                Ensure("Marker.Position");
                World.ValidateFinite(value, "Marker.Position", "position");
                Raw.Matrix.pos = value;
            }
        }

        /// <summary>Marker size (<c>m_fSize</c>, 0x6C).</summary>
        public float Size
        {
            get { return Exists ? Raw.Size : 0f; }
            set
            {
                Ensure("Marker.Size");
                if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0f)
                    throw new GameplayException(
                        "Marker.Size: size must be a finite positive number.");
                Raw.Size = value;
            }
        }

        /// <summary>
        /// Marker colour (<c>m_colour</c>, 0x58). The setter writes the exact RGBA value, but
        /// <c>C3dMarkers::PlaceMarker</c> modulates the alpha of newly created Cylinder markers
        /// by distance, so read <c>r</c>/<c>g</c>/<c>b</c> (or assign <see cref="Colour"/> after
        /// creation) when an exact alpha matters.
        /// </summary>
        public CRGBA Colour
        {
            get { return Exists ? Raw.Colour : default(CRGBA); }
            set
            {
                Ensure("Marker.Colour");
                Raw.Colour = value;
            }
        }

        /// <summary>Pulse period (<c>m_nPulsePeriod</c>, 0x5C).</summary>
        public ushort PulsePeriod
        {
            get { return Exists ? Raw.PulsePeriod : (ushort)0; }
            set
            {
                Ensure("Marker.PulsePeriod");
                Raw.PulsePeriod = value;
            }
        }

        /// <summary>Pulse fraction (<c>m_fPulseFraction</c>, 0x64).</summary>
        public float PulseFraction
        {
            get { return Exists ? Raw.PulseFraction : 0f; }
            set
            {
                Ensure("Marker.PulseFraction");
                if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f)
                    throw new GameplayException(
                        "Marker.PulseFraction: pulseFraction must be finite and non-negative.");
                Raw.PulseFraction = value;
            }
        }

        /// <summary>Rotation rate (<c>m_nRotateRate</c>, 0x5E).</summary>
        public ushort RotateRate
        {
            get { return Exists ? Raw.RotateRate : (ushort)0; }
            set
            {
                Ensure("Marker.RotateRate");
                Raw.RotateRate = value;
            }
        }

        /// <summary>Camera range (<c>m_fCameraRange</c>, 0x74).</summary>
        public float CameraRange
        {
            get { return Exists ? Raw.CameraRange : 0f; }
            set
            {
                Ensure("Marker.CameraRange");
                if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f)
                    throw new GameplayException(
                        "Marker.CameraRange: value must be finite and non-negative.");
                Raw.CameraRange = value;
            }
        }

        /// <summary>Brightness (<c>m_fBrightness</c>, 0x70).</summary>
        public float Brightness
        {
            get { return Exists ? Raw.Brightness : 0f; }
            set
            {
                Ensure("Marker.Brightness");
                if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f)
                    throw new GameplayException(
                        "Marker.Brightness: value must be finite and non-negative.");
                Raw.Brightness = value;
            }
        }

        /// <summary>Removes the marker slot (idempotent; stale/removed markers are ignored).</summary>
        public void Remove()
        {
            if (!Exists)
                return;
            Raw.DeleteMarkerObject();
        }

        private void Ensure(string action)
        {
            if (!Exists)
                throw GameplayException.Stale("marker", action);
        }

        /// <summary>All markers whose slots currently report <see cref="Exists"/>.</summary>
        public static Marker[] All()
        {
            GameplayRuntime.EnsureGameThread();
            var list = new List<Marker>();
            for (int i = 0; i < C3dMarkers.MaxMarkers; i++)
            {
                Marker marker = new Marker(i);
                if (marker.Exists)
                    list.Add(marker);
            }
            return list.ToArray();
        }

        public bool Equals(Marker other)
        {
            return _bound == other._bound && _generation == other._generation &&
                _slot == other._slot;
        }

        public override bool Equals(object obj)
        {
            return obj is Marker other && Equals(other);
        }

        public override int GetHashCode()
        {
            return (_slot * 397) ^ _generation;
        }

        public override string ToString()
        {
            return Exists
                ? "Marker#" + Slot + "(" + Type + ", " + Position + ")"
                : "Marker(invalid)";
        }

        public static bool operator ==(Marker a, Marker b) => a.Equals(b);
        public static bool operator !=(Marker a, Marker b) => !a.Equals(b);
    }
}
