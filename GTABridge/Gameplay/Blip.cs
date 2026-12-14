using System;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>Readable aliases for the blip colours of <see cref="eBlipColour"/>.</summary>
    public enum BlipColor : uint
    {
        Red = eBlipColour.BLIP_COLOUR_RED,
        Green = eBlipColour.BLIP_COLOUR_GREEN,
        LightBlue = eBlipColour.BLIP_COLOUR_LIGHT_BLUE,
        Gray = eBlipColour.BLIP_COLOUR_GRAY,
        Yellow = eBlipColour.BLIP_COLOUR_YELLOW,
        Magenta = eBlipColour.BLIP_COLOUR_MAGENTA,
        Cyan = eBlipColour.BLIP_COLOUR_CYAN
    }

    /// <summary>Where a blip is shown: radar, 3D marker or both.</summary>
    public enum BlipDisplay : ushort
    {
        Neither = eBlipDisplay.BLIP_DISPLAY_NEITHER,
        MarkerOnly = eBlipDisplay.BLIP_DISPLAY_MARKER_ONLY,
        RadarOnly = eBlipDisplay.BLIP_DISPLAY_BLIP_ONLY,
        Both = eBlipDisplay.BLIP_DISPLAY_BOTH
    }

    /// <summary>
    /// A radar blip. Create it with one of the <c>AddFor...</c> methods, remove it with
    /// <see cref="Remove"/>; forgetting to remove it is the classic leaked blip.
    ///
    /// <para>
    /// The game only marks the radar trace as "in use" on the next frame, so a blip created
    /// this frame would report <see cref="Exists"/> = <c>false</c> even though it is alive.
    /// The handle keeps the creation frame and grants a one-frame grace.
    /// </para>
    ///
    /// <para>
    /// <b>Two different indices.</b> <see cref="Index"/> is the slot in
    /// <c>CRadar::ms_RadarTrace</c>; <see cref="Handle"/> is the value the game returns
    /// (<c>(counter &lt;&lt; 16) | slot</c>). The trace is read with <see cref="Index"/>, but
    /// <c>ChangeBlip*</c>/<c>ClearBlip</c> must receive <see cref="Handle"/>: passing the slot
    /// silently does nothing because the game checks the counter.
    /// </para>
    /// </summary>
    public readonly partial struct Blip : IEquatable<Blip>
    {
        /// <summary>CRadar::ms_RadarTrace has 32 slots in VC (re3 NUMRADARBLIPS).</summary>
        private const int RadarTraceCount = 32;

        private readonly bool _bound;
        private readonly uint _createdFrame;
        private readonly int _generation;

        /// <summary>
        /// Slot in <c>CRadar::ms_RadarTrace</c> (the low 16 bits of the game handle). Use it to
        /// read the trace; the game's <c>ChangeBlip*</c>/<c>ClearBlip</c> functions want
        /// <see cref="Handle"/>, not this index.
        /// </summary>
        public readonly int Index;

        /// <summary>
        /// Full blip handle returned by the game (<c>(counter &lt;&lt; 16) | slot</c>). It is what
        /// <c>ClearBlip</c> and the <c>ChangeBlip*</c> functions expect. Do not pass it to
        /// <c>CRadar.GetTrace</c>.
        /// </summary>
        public readonly int Handle;

        private Blip(int handle)
        {
            Handle = handle;
            Index = handle & 0xFFFF;
            _createdFrame = CTimer.FrameCounter;
            _generation = GameplayRuntime.WorldGeneration;
            _bound = true;
        }

        /// <summary>True while the game still has the blip in use in the current world.</summary>
        public bool Exists
        {
            get
            {
                if (!_bound || !GameplayRuntime.IsCurrentWorld(_generation) ||
                    Index < 0 || Index >= RadarTraceCount)
                    return false;

                if (CTimer.FrameCounter <= _createdFrame + 1)
                    return true;

                return CRadar.GetTrace(Index).m_bInUse != 0;
            }
        }

        /// <summary>World position stored in the radar trace.</summary>
        public CVector Position
        {
            get
            {
                if (!Exists)
                    return default(CVector);
                return CRadar.GetTrace(Index).m_vecPos;
            }
        }

        /// <summary>Current colour. Writing it changes the live blip.</summary>
        public BlipColor Color
        {
            get { return Exists ? (BlipColor)CRadar.GetTrace(Index).m_nColour : BlipColor.Red; }
            set { if (Exists) CRadar.ChangeBlipColour(Handle, (uint)value); }
        }

        /// <summary>Blip scale (1 = normal).</summary>
        public int Scale
        {
            get { return Exists ? CRadar.GetTrace(Index).m_nBlipSize : 0; }
            set { if (Exists) CRadar.ChangeBlipScale(Handle, value); }
        }

        /// <summary>Radar / marker visibility.</summary>
        public BlipDisplay Display
        {
            get { return Exists ? (BlipDisplay)CRadar.GetTrace(Index).m_nBlipDisplay : BlipDisplay.RadarOnly; }
            set { if (Exists) CRadar.ChangeBlipDisplay(Handle, (eBlipDisplay)value); }
        }

        /// <summary>True when the blip is drawn brighter.</summary>
        public bool Bright
        {
            get { return Exists && CRadar.GetTrace(Index).m_bBright != 0; }
            set { if (Exists) CRadar.ChangeBlipBrightness(Handle, value ? 1 : 0); }
        }

        /// <summary>True when the blip only appears at short range.</summary>
        public bool ShortRange
        {
            get { return Exists && CRadar.GetTrace(Index).m_bShortRange != 0; }
        }

        /// <summary>
        /// Adds a blip at a world coordinate. <paramref name="radar"/> and
        /// <paramref name="marker"/> choose whether it appears on the radar, on screen or both
        /// (Sanny's <c>ADD_BLIP_FOR_COORD</c> uses both).
        /// </summary>
        public static Blip AddForCoord(CVector position, BlipColor color = BlipColor.Red,
            bool radar = true, bool marker = true)
        {
            return AddForCoord(position, color,
                radar && marker ? BlipDisplay.Both : (radar ? BlipDisplay.RadarOnly : BlipDisplay.MarkerOnly));
        }

        /// <summary>Adds a blip at a world coordinate with an explicit display mode.</summary>
        public static Blip AddForCoord(CVector position, BlipColor color, BlipDisplay display)
        {
            GameplayRuntime.EnsureGameThread();
            int handle = CRadar.SetCoordBlip(eBlipType.BLIP_COORD, position, (uint)color, (eBlipDisplay)display);
            Blip blip = handle < 0 ? default(Blip) : new Blip(handle);
            MissionScope.Track(blip);
            return blip;
        }

        /// <summary>Adds a blip that only appears when the player is close.</summary>
        public static Blip AddShortRangeForCoord(CVector position, BlipColor color = BlipColor.Red,
            BlipDisplay display = BlipDisplay.Both)
        {
            GameplayRuntime.EnsureGameThread();
            int handle = CRadar.SetShortRangeCoordBlip(eBlipType.BLIP_COORD, position, (uint)color,
                (eBlipDisplay)display);
            Blip blip = handle < 0 ? default(Blip) : new Blip(handle);
            MissionScope.Track(blip);
            return blip;
        }

        /// <summary>Adds a blip attached to a ped (it follows the ped).</summary>
        public static Blip AddForPed(Ped ped, BlipColor color = BlipColor.Red,
            BlipDisplay display = BlipDisplay.Both)
        {
            return AddForEntity(ScriptCommands.ADD_BLIP_FOR_CHAR, ped.Handle, color, display);
        }

        /// <summary>Adds a blip attached to a vehicle.</summary>
        public static Blip AddForCar(Car car, BlipColor color = BlipColor.Red,
            BlipDisplay display = BlipDisplay.Both)
        {
            return AddForEntity(ScriptCommands.ADD_BLIP_FOR_CAR, car.Handle, color, display);
        }

        /// <summary>Adds a blip attached to a map object.</summary>
        public static Blip AddForObject(MapObject mapObject, BlipColor color = BlipColor.Red,
            BlipDisplay display = BlipDisplay.Both)
        {
            return AddForEntity(ScriptCommands.ADD_BLIP_FOR_OBJECT, mapObject.Handle, color, display);
        }

        /// <summary>Adds a blip attached to a pickup.</summary>
        public static Blip AddForPickup(Pickup pickup, BlipColor color = BlipColor.Red,
            BlipDisplay display = BlipDisplay.Both)
        {
            return AddForEntity(ScriptCommands.ADD_BLIP_FOR_PICKUP, pickup.Handle, color, display);
        }

        /// <summary>Adds a blip at a contact point (mission marker).</summary>
        public static Blip AddForContactPoint(CVector position, BlipColor color = BlipColor.Red,
            BlipDisplay display = BlipDisplay.Both)
        {
            GameplayRuntime.EnsureGameThread();
            int handle = CRadar.SetCoordBlip(eBlipType.BLIP_CONTACTPOINT, position, (uint)color,
                (eBlipDisplay)display);
            Blip blip = handle < 0 ? default(Blip) : new Blip(handle);
            MissionScope.Track(blip);
            return blip;
        }

        private static Blip AddForEntity(ScriptCommands opcode, int entityHandle, BlipColor color,
            BlipDisplay display)
        {
            GameplayRuntime.EnsureGameThread();
            if (entityHandle < 0)
                return default(Blip);

            int[] locals = ScriptCall.Run(opcode, entityHandle, new LocalVar(0));
            int handle = ScriptCall.IntAt(locals, 0);
            if (handle <= 0)
                return default(Blip);

            Blip blip = new Blip(handle);
            blip.Color = color;
            blip.Display = display;
            MissionScope.Track(blip);
            return blip;
        }

        /// <summary>Removes the blip from the radar/map.</summary>
        public void Remove()
        {
            // 0 is a valid handle (counter 0, slot 0): the first blip of a session gets it.
            // Only a default(Blip) is unusable, and that is what _bound marks.
            if (!_bound)
                return;
            CRadar.ClearBlip(Handle);
        }

        private void Ensure(string action)
        {
            if (!Exists)
                throw GameplayException.Stale("blip", action);
        }

        /// <summary>Changes the colour of an existing blip.</summary>
        public void SetColor(BlipColor color)
        {
            Color = color;
        }

        /// <summary>Changes the visibility of an existing blip.</summary>
        public void SetDisplay(BlipDisplay display)
        {
            Display = display;
        }

        /// <summary>Wraps a blip handle obtained from an opcode.</summary>
        public static Blip FromHandle(int handle)
        {
            return handle <= 0 ? default(Blip) : new Blip(handle);
        }

        public bool Equals(Blip other) =>
            _bound == other._bound && _generation == other._generation && Handle == other.Handle;

        public override bool Equals(object obj) => obj is Blip other && Equals(other);

        public override int GetHashCode() => Handle;

        public static bool operator ==(Blip a, Blip b) => a.Equals(b);

        public static bool operator !=(Blip a, Blip b) => !a.Equals(b);

        public override string ToString()
        {
            return Exists ? "Blip(" + Index + ")" : "Blip(invalid)";
        }
    }
}
