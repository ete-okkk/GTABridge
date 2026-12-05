using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GTABridge.CommandGen
{
    /// <summary>
    /// Un comando que se ha ejercitado EN PARTIDA, con la evidencia que lo demuestra.
    /// La clave es el nombre Sanny (<c>CREATE_CHAR</c>), que es unico y estable; el tipo y
    /// miembro C# los calcula el generador, asi que no pueden desincronizarse a mano.
    /// </summary>
    internal sealed class VerifiedEntry
    {
        [JsonPropertyName("sanny")] public string Sanny { get; set; }
        [JsonPropertyName("date")] public string Date { get; set; }
        [JsonPropertyName("evidence")] public string Evidence { get; set; }
        [JsonPropertyName("how")] public string How { get; set; }
    }

    internal sealed class VerifiedSnapshot
    {
        [JsonPropertyName("note")] public string Note { get; set; }
        [JsonPropertyName("commands")] public List<VerifiedEntry> Commands { get; set; } = new List<VerifiedEntry>();
    }

    /// <summary>
    /// Registro de evidencia de los comandos <c>Verified</c>. Es la unica fuente de ese estado:
    /// un wrapper pasa a <c>Verified</c> cuando un mod, la demo o el smoke lo ejercita en partida
    /// y se anota aqui con el log. Nada se marca por "compila".
    /// </summary>
    internal static class Verified
    {
        public const string FileName = "verified.json";

        public static VerifiedSnapshot Load()
        {
            string path = Path.Combine(Paths.SpecDir, FileName);
            if (!File.Exists(path))
                throw new FileNotFoundException(
                    "falta " + path + ".\n        Es el registro de evidencia de los comandos Verified.");

            VerifiedSnapshot snapshot = JsonSerializer.Deserialize<VerifiedSnapshot>(
                File.ReadAllText(path), Json.Options);
            if (snapshot == null)
                throw new InvalidOperationException(path + " no contiene un objeto JSON.");
            return snapshot;
        }

        /// <summary>
        /// Indexa por nombre Sanny y valida contra el snapshot: cada entrada tiene que existir,
        /// tener clase y no pertenecer a una clase excluida. Un nombre mal escrito o un comando
        /// que no tiene wrapper rompe <c>--check</c> en vez de quedarse como un Verified falso.
        /// </summary>
        public static Dictionary<string, VerifiedEntry> Index(VerifiedSnapshot snapshot,
            NativeSnapshot natives)
        {
            var index = new Dictionary<string, VerifiedEntry>(StringComparer.OrdinalIgnoreCase);
            if (snapshot.Commands == null)
                return index;

            foreach (VerifiedEntry entry in snapshot.Commands)
            {
                if (entry == null || string.IsNullOrEmpty(entry.Sanny))
                    throw new InvalidOperationException(
                        FileName + ": hay una entrada sin 'sanny'.");

                NativeCommand command = natives.Commands.Find(c =>
                    string.Equals(c.Name, entry.Sanny, StringComparison.OrdinalIgnoreCase));
                if (command == null)
                    throw new InvalidOperationException(
                        FileName + ": '" + entry.Sanny + "' no existe en vc.json.");
                if (string.IsNullOrEmpty(command.Class))
                    throw new InvalidOperationException(
                        FileName + ": '" + entry.Sanny + "' no tiene clase Sanny.");
                if (ExcludedClassesForValidation().Contains(command.Class))
                    throw new InvalidOperationException(
                        FileName + ": '" + entry.Sanny + "' pertenece a una clase excluida (" +
                        command.Class + ").");
                if (string.IsNullOrEmpty(entry.Date) || string.IsNullOrEmpty(entry.Evidence))
                    throw new InvalidOperationException(
                        FileName + ": '" + entry.Sanny + "' necesita 'date' y 'evidence'.");
                if (index.ContainsKey(command.Name))
                    throw new InvalidOperationException(
                        FileName + ": '" + entry.Sanny + "' esta repetido.");

                index.Add(command.Name, entry);
            }

            return index;
        }

        // Evita exponer ExcludedClasses (privado del emisor) solo para la validacion.
        private static HashSet<string> ExcludedClassesForValidation()
        {
            return Emit.ExcludedSannyClasses;
        }
    }
}
