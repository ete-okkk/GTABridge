using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GTABridge.CommandGen
{
    /// <summary>
    /// Hand-reviewed text for a catalog command. It is emitted as the XML documentation
    /// of the generated wrapper, so that IntelliSense and the API reference do not stay at
    /// "Sanny X": the modder sees what the command does and what each argument means.
    /// </summary>
    internal sealed class CommandDescription
    {
        [JsonPropertyName("summary")] public string Summary { get; set; }

        [JsonPropertyName("params")] public Dictionary<string, string> Params { get; set; }

        [JsonPropertyName("returns")] public string Returns { get; set; }
    }

    internal sealed class DescriptionSnapshot
    {
        [JsonPropertyName("note")] public string Note { get; set; }

        [JsonPropertyName("commands")]
        public Dictionary<string, CommandDescription> Commands { get; set; } =
            new Dictionary<string, CommandDescription>(StringComparer.Ordinal);
    }

    /// <summary>
    /// Loads <c>data/descriptions.json</c>. The names are Sanny's (unique) and they are
    /// validated against the snapshot: a typo in the key makes generation fail instead of
    /// silently leaving the command undocumented. A parameter that no longer exists
    /// is also an error.
    /// </summary>
    internal static class Descriptions
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
        };

        public static Dictionary<string, CommandDescription> Load(NativeSnapshot natives)
        {
            var result = new Dictionary<string, CommandDescription>(StringComparer.Ordinal);
            string path = Path.Combine(Paths.DataDir, "descriptions.json");
            if (!File.Exists(path))
                return result;

            DescriptionSnapshot snapshot;
            try
            {
                snapshot = JsonSerializer.Deserialize<DescriptionSnapshot>(
                    File.ReadAllText(path), Options);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    "data/descriptions.json is not valid JSON: " + ex.Message, ex);
            }

            if (snapshot == null || snapshot.Commands == null)
                return result;

            Dictionary<string, NativeCommand> byName = natives.Commands
                .ToDictionary(c => c.Name, StringComparer.Ordinal);

            var problems = new List<string>();
            foreach (var pair in snapshot.Commands)
            {
                NativeCommand command;
                if (!byName.TryGetValue(pair.Key, out command))
                {
                    problems.Add(pair.Key + " (not in the catalog)");
                    continue;
                }

                CommandDescription description = pair.Value;
                if (description == null || string.IsNullOrWhiteSpace(description.Summary))
                {
                    problems.Add(pair.Key + " (no summary)");
                    continue;
                }

                if (description.Params != null)
                {
                    var names = new HashSet<string>(
                        command.Args.Select(a => Naming.Identifier(a.Name)), StringComparer.Ordinal);
                    foreach (string parameter in description.Params.Keys)
                    {
                        if (!names.Contains(parameter))
                            problems.Add(pair.Key + " (parametro inexistente: " + parameter + ")");
                    }
                }

                result[pair.Key] = description;
            }

            if (problems.Count > 0)
                throw new InvalidOperationException(
                    "data/descriptions.json tiene entradas invalidas: " +
                    string.Join(", ", problems) + ".");

            return result;
        }

        /// <summary>Escapes the text so it is valid XML content of a comment.</summary>
        public static string Xml(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;
            return text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
        }
    }
}
