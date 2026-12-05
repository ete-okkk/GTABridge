using System;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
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

        /// <summary>
        /// Sanny <c>ATTACH_CUTSCENE_OBJECT_TO_COMPONENT</c> (0x0525): attaches this object to a
        /// frame/bone of <paramref name="char_"/>.
        ///
        /// <para>
        /// <paramref name="frameName"/> must be a node name of the char's .dff (for example
        /// <c>"Head"</c>, <c>"Spine"</c>, <c>"R Hand"</c>) or a bone name of its frame ids. The
        /// game resolves it with <c>RpAnimBlendClumpFindFrame</c> (0x407BB0) and dereferences
        /// the result without a null check, so an unknown name is an access violation at
        /// 0x406599 rather than a returned error. This wrapper does the same lookup first and
        /// throws <see cref="GameplayException"/> with the names the model actually has.
        /// </para>
        /// </summary>
        [Sanny("ATTACH_CUTSCENE_OBJECT_TO_COMPONENT", 0x0525, ClassName = "CutsceneObject")]
        public void AttachToComponent(CutsceneObject char_, ScriptString frameName)
        {
            Ensure("CutsceneObject.AttachToComponent");
            EnsureComponentExists(char_, frameName.ToString());
            ScriptCall.Call((ScriptCommands)0x0525, Handle, char_.Handle, frameName);
        }

        /// <summary>
        /// The precondition of 0x0525: the char has a clump with animation data and the name
        /// resolves to one of its frames. Failing here is cheap; failing inside the native is
        /// an uncatchable AV.
        /// </summary>
        private static void EnsureComponentExists(CutsceneObject char_, string component)
        {
            const string action = "CutsceneObject.AttachToComponent";

            CObject entity = CPools.GetObject(char_.Handle);
            if (entity == null || !entity.IsValid)
                throw GameplayException.Stale("objeto de cutscene", action);

            IntPtr clump = entity.RwClump;
            if (clump == IntPtr.Zero || !Memory.IsReadable(clump.ToInt32(), 4))
                throw new GameplayException(action + ": el objeto de cutscene " + char_.Handle +
                    " no tiene clump.\n        Carga el modelo y crea el objeto dentro de la cutscene.");

            if (CAnimManager.GetClumpAnimationData(clump) == IntPtr.Zero)
                throw new GameplayException(action + ": el modelo " + entity.ModelIndex +
                    " no tiene datos de animación (RpAnimBlendClumpData).\n" +
                    "        Llama antes a SetAnim o carga la animación del modelo.");

            if (CAnimManager.FindFrame(clump, component) != IntPtr.Zero)
                return;

            string[] names = CAnimManager.GetFrameNames(clump);
            string available = names.Length == 0
                ? "(no se pudo leer ningún nombre del modelo)"
                : string.Join(", ", names);
            throw new GameplayException(action + ": el componente '" + component +
                "' no existe en el modelo " + entity.ModelIndex + ".\n" +
                "        Usa el nombre de un nodo del .dff o de un hueso. Componentes del modelo:\n" +
                "        " + available);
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
