using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GTABridge.CommandGen
{
    /// <summary>
    /// Texto revisado a mano para un comando del catalogo. Se emite como documentacion XML
    /// del wrapper generado, de modo que IntelliSense y la referencia API no se queden en
    /// "Sanny X": el modder ve que hace el comando y que significa cada argumento.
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
    /// Carga <c>data/descriptions.json</c>. Los nombres son los de Sanny (unicos) y se
    /// validan contra el snapshot: una errata en la clave hace fallar la generacion en vez
    /// de dejar el comando sin documentar en silencio. Un parametro que ya no existe
    /// tambien es un error.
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
                    "data/descriptions.json no es JSON valido: " + ex.Message, ex);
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
                    problems.Add(pair.Key + " (no existe en el catalogo)");
                    continue;
                }

                CommandDescription description = pair.Value;
                if (description == null || string.IsNullOrWhiteSpace(description.Summary))
                {
                    problems.Add(pair.Key + " (sin summary)");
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

        /// <summary>Escapa el texto para que sea contenido XML valido de un comentario.</summary>
        public static string Xml(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;
            return text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
        }
    }
}
