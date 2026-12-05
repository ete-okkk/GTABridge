using System;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// A pre-recorded object path (Sanny <c>ObjectPath</c>). The game records the path when the
    /// mission is authored; the script only starts an object on it and changes its speed.
    ///
    /// <code>
    /// ObjectPath path = ObjectPath.Initialise(1, 1.0f);
    /// path.Start(myObject);
    /// path.SetSpeed(0.5f);
    /// path.Clear();
    /// </code>
    /// </summary>
    public readonly partial struct ObjectPath : IEquatable<ObjectPath>
    {
        private readonly bool _bound;

        /// <summary>SCM variable the game uses as the path descriptor.</summary>
        public readonly int Handle;

        private ObjectPath(int handle)
        {
            Handle = handle;
            _bound = true;
        }

        /// <summary>True while the handle was produced by the game.</summary>
        public bool Exists
        {
            get { return _bound && Handle >= 0; }
        }

        /// <summary>Wraps a handle obtained from an opcode.</summary>
        public static ObjectPath FromHandle(int handle)
        {
            return handle < 0 ? default(ObjectPath) : new ObjectPath(handle);
        }

        private void Ensure(string action)
        {
            if (!Exists)
                throw GameplayException.Stale("ruta de objeto", action);
        }

        public bool Equals(ObjectPath other) => _bound == other._bound && Handle == other.Handle;

        public override bool Equals(object obj) => obj is ObjectPath other && Equals(other);

        public override int GetHashCode() => Handle;

        public static bool operator ==(ObjectPath a, ObjectPath b) => a.Equals(b);

        public static bool operator !=(ObjectPath a, ObjectPath b) => !a.Equals(b);

        public override string ToString()
        {
            return Exists ? "ObjectPath(" + Handle + ")" : "ObjectPath(invalid)";
        }
    }
}
