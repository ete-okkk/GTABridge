using System;
using System.Collections.Generic;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>Visits a car generator. Return <c>false</c> to stop the scan early.</summary>
    public delegate bool CarGeneratorVisitor(CarGenerator generator);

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
        private readonly int _generation;

        /// <summary>Index returned by the game.</summary>
        public readonly int Handle;

        private CarGenerator(int handle)
        {
            Handle = handle;
            _generation = GameplayRuntime.WorldGeneration;
            _bound = true;
        }

        /// <summary>True while this handle came from the game and belongs to the current world.</summary>
        public bool Exists
        {
            get { return _bound && Handle >= 0 && GameplayRuntime.IsCurrentWorld(_generation); }
        }

        /// <summary>
        /// Number of generators the game has registered (<c>CTheCarGenerators::NumOfCarGenerators</c>,
        /// 0x975360). The <c>main.scm</c> generators and the ones created by scripts are both
        /// counted; the array has room for <see cref="MaxGenerators"/> (185,
        /// <c>NUM_CARGENS</c>).
        /// </summary>
        public static int Count
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                int count = CCarGenerator.NumCarGenerators;
                return count < 0 ? 0 : (count > MaxGenerators ? MaxGenerators : count);
            }
        }

        /// <summary>Largest number of generators the array holds (<c>NUM_CARGENS</c>, 185).</summary>
        public const int MaxGenerators = 185;

        /// <summary>Model the generator spawns, or an invalid model when it picks one by zone.</summary>
        public Model Model
        {
            get
            {
                if (!Exists || Handle >= Count)
                    return default(Model);

                int id = CCarGenerator.GetCarGenerator(Handle).ModelId;
                // A negative id means "choose a car from the zone", a native convention.
                return id >= 0 && CModelInfo.GetModelInfo(id) != null ? Model.FromId(id) : default(Model);
            }
        }

        /// <summary>World position of the generator.</summary>
        public CVector Position
        {
            get
            {
                if (!Exists || Handle >= Count)
                    return default(CVector);

                return CCarGenerator.GetCarGenerator(Handle).Position;
            }
        }

        /// <summary>
        /// True while the generator is producing cars (<c>m_nUsesRemaining != 0</c>).
        /// <see cref="Switch"/>(0) clears it, a positive value turns it back on.
        /// </summary>
        public bool IsEnabled
        {
            get
            {
                if (!Exists || Handle >= Count)
                    return false;

                return CCarGenerator.GetCarGenerator(Handle).Enabled != 0;
            }
        }

        /// <summary>
        /// The generator at an index of the global array, or an invalid one when the index is
        /// out of range. The index is the handle <see cref="Create"/> returned and
        /// <see cref="Count"/> tells how many are registered.
        /// </summary>
        public static CarGenerator At(int index)
        {
            GameplayRuntime.EnsureGameThread();
            return index >= 0 && index < Count ? new CarGenerator(index) : default(CarGenerator);
        }

        /// <summary>Wraps an index and reports whether the game has a generator there.</summary>
        public static bool TryGet(int index, out CarGenerator generator)
        {
            generator = At(index);
            return generator.Exists;
        }

        /// <summary>
        /// A snapshot of every registered generator. It allocates one array per call: use it for
        /// a one-off query, not every frame.
        /// </summary>
        public static CarGenerator[] All()
        {
            GameplayRuntime.EnsureGameThread();
            int count = Count;
            var result = new CarGenerator[count];
            for (int i = 0; i < count; i++)
                result[i] = new CarGenerator(i);

            return result;
        }

        /// <summary>
        /// Calls <paramref name="visitor"/> for each registered generator until it returns
        /// <c>false</c>. It does not allocate per generator; the visitor is the only delegate.
        /// Returns how many were visited.
        /// </summary>
        public static int ForEach(CarGeneratorVisitor visitor)
        {
            if (visitor == null)
                throw new ArgumentNullException(nameof(visitor));

            GameplayRuntime.EnsureGameThread();
            int count = Count;
            for (int i = 0; i < count; i++)
            {
                if (!visitor(new CarGenerator(i)))
                    return i + 1;
            }

            return count;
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

        public bool Equals(CarGenerator other) =>
            _bound == other._bound && _generation == other._generation && Handle == other.Handle;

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
