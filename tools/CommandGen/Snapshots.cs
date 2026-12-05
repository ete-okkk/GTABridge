using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GTABridge.CommandGen
{
    // ---------------------------------------------------------------------------------------
    // Snapshots que se commitean (datos factuales derivados de Sanny y del juego).
    // ---------------------------------------------------------------------------------------

    internal sealed class NativeSnapshot
    {
        [JsonPropertyName("sannyVersion")] public string SannyVersion { get; set; }
        [JsonPropertyName("sannyCommit")] public string SannyCommit { get; set; }
        [JsonPropertyName("source")] public string Source { get; set; }
        [JsonPropertyName("commands")] public List<NativeCommand> Commands { get; set; } = new List<NativeCommand>();
    }

    internal sealed class NativeCommand
    {
        [JsonPropertyName("id")] public string Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("class")] public string Class { get; set; }
        [JsonPropertyName("member")] public string Member { get; set; }
        [JsonPropertyName("params")] public int Params { get; set; }
        [JsonPropertyName("condition")] public bool Condition { get; set; }
        [JsonPropertyName("static")] public bool Static { get; set; }
        [JsonPropertyName("constructor")] public bool Constructor { get; set; }
        [JsonPropertyName("unsupported")] public bool Unsupported { get; set; }
        [JsonPropertyName("branch")] public bool Branch { get; set; }
        [JsonPropertyName("segment")] public bool Segment { get; set; }
        [JsonPropertyName("nop")] public bool Nop { get; set; }
        [JsonPropertyName("args")] public List<NativeArg> Args { get; set; } = new List<NativeArg>();
    }

    internal sealed class NativeArg
    {
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("type")] public string Type { get; set; }
        [JsonPropertyName("dir")] public string Direction { get; set; }
    }

    internal sealed class EnumSnapshot
    {
        [JsonPropertyName("source")] public string Source { get; set; }
        [JsonPropertyName("enums")] public List<EnumDef> Enums { get; set; } = new List<EnumDef>();
    }

    internal sealed class EnumDef
    {
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("members")] public List<EnumMember> Members { get; set; } = new List<EnumMember>();
    }

    internal sealed class EnumMember
    {
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("value")] public int Value { get; set; }
    }

    internal sealed class ModelSnapshot
    {
        [JsonPropertyName("source")] public string Source { get; set; }
        [JsonPropertyName("models")] public List<ModelEntry> Models { get; set; } = new List<ModelEntry>();
    }

    internal sealed class ModelEntry
    {
        [JsonPropertyName("id")] public int Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("kind")] public string Kind { get; set; }
        [JsonPropertyName("source")] public string Source { get; set; }
    }

    internal sealed class ZoneSnapshot
    {
        [JsonPropertyName("source")] public string Source { get; set; }
        [JsonPropertyName("zones")] public List<string> Zones { get; set; } = new List<string>();
        /// <summary>Navigation-zone labels (<c>data/navig.zon</c>): what the zone opcodes take.</summary>
        [JsonPropertyName("navigation")] public List<string> Navigation { get; set; } = new List<string>();
    }

    internal sealed class GxtSnapshot
    {
        [JsonPropertyName("source")] public string Source { get; set; }
        [JsonPropertyName("keys")] public List<string> Keys { get; set; } = new List<string>();
    }

    // ---------------------------------------------------------------------------------------
    // Formato original de Sanny (solo se usa con --refresh-sanny).
    // ---------------------------------------------------------------------------------------

    internal sealed class SannyRoot
    {
        [JsonPropertyName("meta")] public SannyMeta Meta { get; set; }
        [JsonPropertyName("extensions")] public List<SannyExtension> Extensions { get; set; } = new List<SannyExtension>();
    }

    internal sealed class SannyMeta
    {
        [JsonPropertyName("version")] public string Version { get; set; }
        [JsonPropertyName("url")] public string Url { get; set; }
    }

    internal sealed class SannyExtension
    {
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("commands")] public List<SannyCommand> Commands { get; set; } = new List<SannyCommand>();
    }

    internal sealed class SannyCommand
    {
        [JsonPropertyName("id")] public string Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("class")] public string Class { get; set; }
        [JsonPropertyName("member")] public string Member { get; set; }
        [JsonPropertyName("num_params")] public int NumParams { get; set; }
        [JsonPropertyName("input")] public List<SannyParam> Input { get; set; } = new List<SannyParam>();
        [JsonPropertyName("output")] public List<SannyParam> Output { get; set; } = new List<SannyParam>();
        [JsonPropertyName("attrs")] public SannyAttrs Attrs { get; set; }
    }

    internal sealed class SannyParam
    {
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("type")] public string Type { get; set; }
    }

    internal sealed class SannyAttrs
    {
        [JsonPropertyName("is_condition")] public bool IsCondition { get; set; }
        [JsonPropertyName("is_static")] public bool IsStatic { get; set; }
        [JsonPropertyName("is_constructor")] public bool IsConstructor { get; set; }
        [JsonPropertyName("is_destructor")] public bool IsDestructor { get; set; }
        [JsonPropertyName("is_unsupported")] public bool IsUnsupported { get; set; }
        [JsonPropertyName("is_branch")] public bool IsBranch { get; set; }
        [JsonPropertyName("is_segment")] public bool IsSegment { get; set; }
        [JsonPropertyName("is_nop")] public bool IsNop { get; set; }
    }

    internal static class Json
    {
        public static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };
    }
}
