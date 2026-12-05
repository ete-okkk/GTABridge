using System;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// A car generator created from a script (Sanny's <c>CarGenerator</c> handle). VC has no
    /// command to remove one, so treat it as part of the mission's world: create it once and
    /// switch its state.
    ///
    /// <code>
    /// CarGenerator generator = CarGenerator.Create(
    ///     new CVector(x, y, z), heading, Model.Infernus, 0, 0,
    ///     forceSpawn: true, alarmChance: 0, doorLockChance: 0, minDelay: 30000, maxDelay: 60000);
    /// generator.Switch(1);
    /// </code>
    /// </summary>
    public readonly partial struct CarGenerator : IEquatable<CarGenerator>
    {
        private readonly bool _bound;

        /// <summary>Index returned by the game.</summary>
        public readonly int Handle;

        private CarGenerator(int handle)
        {
            Handle = handle;
            _bound = true;
        }

        /// <summary>True while this handle came from the game (created or wrapped).</summary>
        public bool Exists
        {
            get { return _bound && Handle >= 0; }
        }

        /// <summary>Wraps an index obtained from an opcode.</summary>
        public static CarGenerator FromHandle(int handle)
        {
            return handle < 0 ? default(CarGenerator) : new CarGenerator(handle);
        }

        private void Ensure(string action)
        {
            if (!Exists)
                throw GameplayException.Stale("car generator", action);
        }

        public bool Equals(CarGenerator other) => _bound == other._bound && Handle == other.Handle;

        public override bool Equals(object obj) => obj is CarGenerator other && Equals(other);

        public override int GetHashCode() => Handle;

        public static bool operator ==(CarGenerator a, CarGenerator b) => a.Equals(b);

        public static bool operator !=(CarGenerator a, CarGenerator b) => !a.Equals(b);

        public override string ToString()
        {
            return Exists ? "CarGenerator(" + Handle + ")" : "CarGenerator(invalid)";
        }
    }
}
