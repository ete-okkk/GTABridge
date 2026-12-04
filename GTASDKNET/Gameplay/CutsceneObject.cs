using System;

namespace GTASDK.Gameplay
{
    /// <summary>
    /// A cutscene object (Sanny <c>CutsceneObject</c>). It only exists while a cutscene is
    /// loaded: the game creates it with <c>CREATE_CUTSCENE_OBJECT</c> and drops it with
    /// <c>CLEAR_CUTSCENE</c>. Keep the value in a local and do not use it after the cutscene.
    ///
    /// <code>
    /// Cutscene.Load("tax_1");
    /// CutsceneObject taxi = CutsceneObject.Create(Model.Taxi);
    /// taxi.SetAnim("taxi_drive");
    /// </code>
    /// </summary>
    public readonly partial struct CutsceneObject : IEquatable<CutsceneObject>
    {
        private readonly bool _bound;

        /// <summary>SCM variable the game uses as the cutscene object.</summary>
        public readonly int Handle;

        private CutsceneObject(int handle)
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
        public static CutsceneObject FromHandle(int handle)
        {
            return handle < 0 ? default(CutsceneObject) : new CutsceneObject(handle);
        }

        /// <summary>Starts an animation by name (7-character Sanny string).</summary>
        public void SetAnim(string animation)
        {
            Ensure("CutsceneObject.SetAnim");
            SetAnim(new ScriptString(animation));
        }

        private void Ensure(string action)
        {
            if (!Exists)
                throw GameplayException.Stale("objeto de cutscene", action);
        }

        public bool Equals(CutsceneObject other) => _bound == other._bound && Handle == other.Handle;

        public override bool Equals(object obj) => obj is CutsceneObject other && Equals(other);

        public override int GetHashCode() => Handle;

        public static bool operator ==(CutsceneObject a, CutsceneObject b) => a.Equals(b);

        public static bool operator !=(CutsceneObject a, CutsceneObject b) => !a.Equals(b);

        public override string ToString()
        {
            return Exists ? "CutsceneObject(" + Handle + ")" : "CutsceneObject(invalid)";
        }
    }
}
