using System;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// A public phone (Sanny's <c>Phone</c>). Grab it at a 2D position, then turn it on to ring
    /// or off to stop it.
    ///
    /// <code>
    /// Phone phone = Phone.Grab(new CVector(198f, -881f, 9f));
    /// phone.TurnOn();
    /// </code>
    /// </summary>
    public readonly partial struct Phone : IEquatable<Phone>
    {
        // Same radius the game uses inside CPhoneInfo::GrabPhone.
        private const float GrabRadius = 100f;

        private readonly bool _bound;

        /// <summary>Phone index returned by <c>GRAB_PHONE</c>.</summary>
        public readonly int Handle;

        private Phone(int handle)
        {
            Handle = handle;
            _bound = true;
        }

        /// <summary>True while the handle is a phone returned by the game.</summary>
        public bool Exists
        {
            get { return _bound && Handle >= 0; }
        }

        /// <summary>
        /// World position of the booth (the game ignores Z when grabbing). Throws a
        /// <see cref="GameplayException"/> when the handle is no longer usable, for example
        /// after loading another save.
        /// </summary>
        public CVector Position
        {
            get
            {
                if (!Exists || !IsUsable(Handle))
                    throw GameplayException.Stale("teléfono", "Phone.Position");

                return CPhoneInfo.Instance.GetPhone(Handle).Pos;
            }
        }

        /// <summary>Finds the phone at a 2D position (the game ignores Z).</summary>
        public static Phone Grab(CVector position)
        {
            return Grab(position.X, position.Y);
        }

        /// <summary>
        /// Finds the phone at an X/Y position. Returns an invalid <see cref="Phone"/> when there
        /// is no booth within 100 m, which is the radius the game uses.
        ///
        /// <para>
        /// A successful grab <b>reserves that booth for the rest of the session</b>: the game
        /// moves it into a script-only range that never shrinks, and <see cref="TurnOff"/> does
        /// not release it. Grab once and keep the handle instead of calling this every frame.
        /// </para>
        /// </summary>
        public static Phone Grab(float x, float y)
        {
            GameplayRuntime.EnsureGameThread();

            // CPhoneInfo::GrabPhone (0x43C490) does not handle the "no phone nearby" case:
            // it leaves its index at -1, writes m_aPhones[-1].m_nState, swaps a bogus struct
            // into slot 0 and returns 0 anyway. The next CPhoneInfo::Update then dereferences
            // that bogus m_pEntity and crashes the game (AV, see gameplay-implementacion §5.20).
            // Mirror its search here so the opcode is only called when it has a real candidate.
            if (!HasPhoneNear(x, y))
                return default(Phone);

            int[] locals = ScriptCall.Run(ScriptCommands.GRAB_PHONE, x, y, new LocalVar(0));
            int handle = ScriptCall.IntAt(locals, 0);

            // The grabbed phone is always moved to the front of the script range, so the
            // handle must be below m_nScriptPhonesMax and still point at a real booth.
            return IsUsable(handle) ? new Phone(handle) : default(Phone);
        }

        /// <summary>Wraps a phone index obtained from an opcode.</summary>
        public static Phone FromHandle(int handle)
        {
            return handle < 0 ? default(Phone) : new Phone(handle);
        }

        /// <summary>Makes the phone ring.</summary>
        /// <remarks>
        /// The game does not start a continuous ring: <c>CPhoneInfo::Update</c> splits the game
        /// clock into 1880 ms halves. The booth shakes during the odd half and the sound
        /// (<c>SCRIPT_SOUND_PAYPHONE_RINGING</c>) only fires <b>on entering</b> that half.
        /// <c>TurnOn</c> does not reset the phase: if called during the odd half, the booth
        /// shakes silently until the next odd half (up to 3.76 s later). To always hear it, keep
        /// it on for at least 3.76 s or turn it on during the even half.
        /// </remarks>
        public void TurnOn()
        {
            Ensure("Phone.TurnOn");

            // TURN_PHONE_ON sets m_aPhones[handle].m_nState = 9 and CPhoneInfo::Update then
            // dereferences m_pEntity every frame. Never arm a phone without a live booth.
            if (!IsUsable(Handle))
                throw GameplayException.Stale("teléfono", "Phone.TurnOn");

            ScriptCall.Call(ScriptCommands.TURN_PHONE_ON, Handle);
        }

        /// <summary>Stops the phone ringing.</summary>
        public void TurnOff()
        {
            Ensure("Phone.TurnOff");
            ScriptCall.Call(ScriptCommands.TURN_PHONE_OFF, Handle);
        }

        private void Ensure(string action)
        {
            if (!Exists)
                throw GameplayException.Stale("teléfono", action);
        }

        /// <summary>
        /// True when <paramref name="handle"/> is inside the script range of <c>gPhoneInfo</c>
        /// and its booth entity is readable. This is the check the game skips.
        /// </summary>
        private static bool IsUsable(int handle)
        {
            if (handle < 0)
                return false;

            CPhoneInfo info = CPhoneInfo.Instance;
            int scriptMax = info.FirstFreeIndex;
            if (handle >= scriptMax || scriptMax > CPhoneInfo.MaxPhones)
                return false;

            return HasEntity(info.GetPhone(handle));
        }

        /// <summary>Replicates <c>CPhoneInfo::GrabPhone</c>'s range check without its bug.</summary>
        private static bool HasPhoneNear(float x, float y)
        {
            CPhoneInfo info = CPhoneInfo.Instance;
            int total = info.TotalPhones;
            int scriptMax = info.FirstFreeIndex;
            if (total <= 0 || total > CPhoneInfo.MaxPhones || scriptMax < 0 || scriptMax > total)
                return false;

            // The game picks the nearest booth with a strict < 100 m comparison and does not
            // look at its state. Mirror that choice, then refuse it if the entity it would
            // swap into the script slot is not readable.
            float nearestDistance = GrabRadius * GrabRadius;
            int nearest = -1;
            for (int i = scriptMax; i < total; i++)
            {
                CVector pos = info.GetPhone(i).Pos;
                float dx = pos.X - x;
                float dy = pos.Y - y;
                float distance = dx * dx + dy * dy;
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = i;
                }
            }

            return nearest >= 0 && HasEntity(info.GetPhone(nearest));
        }

        private static bool HasEntity(CPhone phone)
        {
            int entity = Memory.ReadInt32(phone.BaseAddress + 0x28);
            return entity != 0 && Memory.IsReadable(entity, 0x60);
        }

        public bool Equals(Phone other) => _bound == other._bound && Handle == other.Handle;

        public override bool Equals(object obj) => obj is Phone other && Equals(other);

        public override int GetHashCode() => Handle;

        public static bool operator ==(Phone a, Phone b) => a.Equals(b);

        public static bool operator !=(Phone a, Phone b) => !a.Equals(b);

        public override string ToString()
        {
            return Exists ? "Phone(" + Handle + ")" : "Phone(invalid)";
        }
    }
}
