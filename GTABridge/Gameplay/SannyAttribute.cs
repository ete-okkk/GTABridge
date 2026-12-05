using System;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Links a curated wrapper with the Sanny command it implements. It makes the catalog
    /// searchable from a method and lets the generator mark a command as <c>CoveredBy</c>
    /// without hardcoding a list.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Property, AllowMultiple = true,
        Inherited = false)]
    public sealed class SannyAttribute : Attribute
    {
        /// <summary>Sanny name, for example <c>"SET_CHAR_HEALTH"</c>.</summary>
        public string Name { get; private set; }

        /// <summary>Opcode, for example <c>0x0223</c>.</summary>
        public int Opcode { get; private set; }

        /// <summary>Sanny class, for example <c>"Char"</c>; may be null.</summary>
        public string ClassName { get; set; }

        /// <summary>Name of the curated member that covers it; may be null.</summary>
        public string CoveredBy { get; set; }

        public SannyAttribute(string name, int opcode)
        {
            Name = name;
            Opcode = opcode;
        }
    }
}
