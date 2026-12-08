using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GTABridge.CommandGen
{
    /// <summary>
    /// A command that has been exercised IN GAME, with the evidence that proves it.
    /// The key is the Sanny name (<c>CREATE_CHAR</c>), which is unique and stable; the C# type and
    /// member are computed by the generator, so they cannot get out of sync by hand.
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
    /// Registry of evidence for the <c>Verified</c> commands. It is the only source of that state:
    /// a wrapper becomes <c>Verified</c> when a mod, the demo or the smoke exercises it in game
    /// and it is recorded here with the log. Nothing is marked because "it compiles".
    /// </summary>
    internal static class Verified
    {
        public const string FileName = "verified.json";

        public static VerifiedSnapshot Load()
        {
            string path = Path.Combine(Paths.SpecDir, FileName);
            if (!File.Exists(path))
                throw new FileNotFoundException(
                    "missing " + path + ".\n        It is the evidence log for Verified commands.");

            VerifiedSnapshot snapshot = JsonSerializer.Deserialize<VerifiedSnapshot>(
                File.ReadAllText(path), Json.Options);
            if (snapshot == null)
                throw new InvalidOperationException(path + " no contiene un objeto JSON.");
            return snapshot;
        }

        /// <summary>
        /// Indexes by Sanny name and validates against the snapshot: every entry has to exist,
        /// have a class and not belong to an excluded class. A misspelled name or a command
        /// with no wrapper breaks <c>--check</c> instead of staying as a false Verified.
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
                        FileName + ": '" + entry.Sanny + "' has no Sanny class.");
                if (ExcludedClassesForValidation().Contains(command.Class))
                    throw new InvalidOperationException(
                        FileName + ": '" + entry.Sanny + "' belongs to an excluded class (" +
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

        // Avoids exposing ExcludedClasses (private to the emitter) just for the validation.
        private static HashSet<string> ExcludedClassesForValidation()
        {
            return Emit.ExcludedSannyClasses;
        }
    }
}
