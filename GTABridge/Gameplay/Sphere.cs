using System;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// A script sphere: an invisible trigger volume used by missions and CLEO scripts
    /// (<c>ADD_SPHERE</c> / <c>REMOVE_SPHERE</c>). It is not a renderable sphere; use
    /// <see cref="World.DrawSphere"/> if a visual debug sphere is needed.
    /// </summary>
    public readonly partial struct Sphere : IEquatable<Sphere>
    {
        private readonly bool _bound;

        /// <summary>Sphere handle returned by <c>ADD_SPHERE</c>.</summary>
        public readonly int Handle;

        private Sphere(int handle)
        {
            Handle = handle;
            _bound = true;
        }

        /// <summary>
        /// <c>true</c> while the handle was created by this API. The game has no "does this
        /// sphere still exist" opcode, so this cannot detect an external removal.
        /// </summary>
        public bool Exists
        {
            get { return _bound && Handle >= 0; }
        }

        /// <summary>Creates a sphere at a world position.</summary>
        public static Sphere Create(CVector position, float radius)
        {
            GameplayRuntime.EnsureGameThread();
            if (radius <= 0f)
                throw new GameplayException("Sphere.Create: the radius must be greater than zero.");

            int[] locals = ScriptCall.Run(ScriptCommands.ADD_SPHERE,
                position.X, position.Y, position.Z, radius, new LocalVar(0));
            int handle = ScriptCall.IntAt(locals, 0);
            Sphere sphere = handle < 0 ? default(Sphere) : new Sphere(handle);
            MissionScope.Track(sphere);
            return sphere;
        }

        /// <summary>Removes the sphere.</summary>
        public void Remove()
        {
            if (!Exists)
                return;
            ScriptCall.Call(ScriptCommands.REMOVE_SPHERE, Handle);
        }

        /// <summary>Wraps a sphere handle obtained from an opcode.</summary>
        public static Sphere FromHandle(int handle)
        {
            return handle < 0 ? default(Sphere) : new Sphere(handle);
        }

        private void Ensure(string action)
        {
            if (!Exists)
                throw GameplayException.Stale("sphere", action);
        }

        public bool Equals(Sphere other) => _bound == other._bound && Handle == other.Handle;

        public override bool Equals(object obj) => obj is Sphere other && Equals(other);

        public override int GetHashCode() => Handle;

        public static bool operator ==(Sphere a, Sphere b) => a.Equals(b);

        public static bool operator !=(Sphere a, Sphere b) => !a.Equals(b);

        public override string ToString()
        {
            return Exists ? "Sphere(" + Handle + ")" : "Sphere(invalid)";
        }
    }
}
