using System;
using System.Collections.Generic;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Conjunto de <see cref="ScriptVariable"/> con nombre, creado por
    /// <see cref="ScriptGlobals.Bind"/>. Es el equivalente de <c>SCM.bind</c> de CLEO Redux:
    /// asigna un nombre a un <c>$n</c> para no repetir el numero (ni el <c>* 4</c>) por el mod.
    ///
    /// <code>
    /// private static readonly ScriptBindings Vars = ScriptGlobals.Bind("MiMision")
    ///     .Add("stage", 300)
    ///     .Add("flag_a", 301);
    ///
    /// Vars["stage"].Value = 2;
    /// int stage = Vars["stage"].Value;
    /// Vars["flag_a"].FloatValue = 1.5f;
    /// </code>
    ///
    /// <para>
    /// Cada <see cref="Add"/> reclama el slot en el proceso (ver <see cref="ScriptGlobals.Claim"/>):
    /// si otro plugin ya lo tiene, lanza <see cref="GameplayException"/> al declararlo, no al
    /// usarlo. El rango real del <c>main.scm</c> se valida en cada lectura o escritura.
    /// </para>
    /// </summary>
    public sealed class ScriptBindings
    {
        private readonly Dictionary<string, ScriptVariable> _variables =
            new Dictionary<string, ScriptVariable>(StringComparer.Ordinal);

        internal ScriptBindings(string owner)
        {
            if (string.IsNullOrEmpty(owner))
                throw new ArgumentException("El owner no puede estar vacio (usa el Id del plugin).", nameof(owner));

            Owner = owner;
        }

        /// <summary>Duenyo de todas las variables del conjunto.</summary>
        public string Owner { get; private set; }

        /// <summary>Numero de variables declaradas.</summary>
        public int Count
        {
            get { return _variables.Count; }
        }

        /// <summary>Todas las variables declaradas.</summary>
        public IEnumerable<ScriptVariable> Variables
        {
            get { return _variables.Values; }
        }

        /// <summary>
        /// Devuelve la variable con ese nombre. Lanza <see cref="KeyNotFoundException"/> si no
        /// esta declarada (un typo en el nombre es un error del mod, no del juego).
        /// </summary>
        public ScriptVariable this[string name]
        {
            get
            {
                ScriptVariable variable;
                if (!_variables.TryGetValue(name, out variable))
                {
                    throw new KeyNotFoundException(
                        "ScriptGlobals: '" + Owner + "' no tiene ninguna variable llamada '" + name + "'.");
                }

                return variable;
            }
        }

        /// <summary>
        /// Declara (y reclama) una variable con nombre. Devuelve el propio conjunto para
        /// encadenar. Lanza si el nombre ya existe o si otro plugin tiene el slot.
        /// </summary>
        public ScriptBindings Add(string name, int slot)
        {
            if (string.IsNullOrEmpty(name))
                throw new ArgumentException("El nombre de la variable no puede estar vacio.", nameof(name));
            if (_variables.ContainsKey(name))
            {
                throw new ArgumentException(
                    "ScriptGlobals: '" + name + "' ya esta declarada para '" + Owner + "'.", nameof(name));
            }

            _variables.Add(name, ScriptGlobals.Claim(Owner, name, slot));
            return this;
        }

        /// <summary>Busca una variable sin lanzar. Devuelve false si el nombre no existe.</summary>
        public bool TryGet(string name, out ScriptVariable variable)
        {
            return _variables.TryGetValue(name, out variable);
        }

        /// <summary>Libera los slots de este conjunto (los que sigan siendo de <see cref="Owner"/>).</summary>
        public void Release()
        {
            foreach (ScriptVariable variable in _variables.Values)
                ScriptGlobals.Release(Owner, variable.Slot);
        }
    }
}
