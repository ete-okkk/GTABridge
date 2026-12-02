using System;

namespace GTASDK.Gameplay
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
    public readonly struct Phone : IEquatable<Phone>
    {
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

        /// <summary>Finds the phone at a 2D position (the game ignores Z).</summary>
        public static Phone Grab(CVector position)
        {
            return Grab(position.X, position.Y);
        }

        /// <summary>Finds the phone at an X/Y position.</summary>
        public static Phone Grab(float x, float y)
        {
            GameplayRuntime.EnsureGameThread();
            int[] locals = ScriptCall.Run(ScriptCommands.GRAB_PHONE, x, y, new LocalVar(0));
            int handle = ScriptCall.IntAt(locals, 0);
            return handle < 0 ? default(Phone) : new Phone(handle);
        }

        /// <summary>Wraps a phone index obtained from an opcode.</summary>
        public static Phone FromHandle(int handle)
        {
            return handle < 0 ? default(Phone) : new Phone(handle);
        }

        /// <summary>Makes the phone ring.</summary>
        public void TurnOn()
        {
            Ensure("Phone.TurnOn");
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
