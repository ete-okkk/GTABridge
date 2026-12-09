using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// Minimal reader for the JSON that <c>dotnet msbuild -getProperty</c> prints:
    /// <c>{ "Properties": { "TargetPath": "C:\\...\\X.dll" } }</c>. A JSON library would be a
    /// dependency for three strings, so the three strings are read directly.
    /// </summary>
    internal static class MSBuildJson
    {
        private static readonly Regex PropertyPattern = new Regex(
            @"""(?<name>[^""]+)""\s*:\s*""(?<value>(?:[^""\\]|\\.)*)""",
            RegexOptions.CultureInvariant);

        /// <summary>Value of <paramref name="property"/>, or <c>null</c> if it is not there.</summary>
        public static string GetString(string json, string property)
        {
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(property))
                return null;

            foreach (Match match in PropertyPattern.Matches(json))
            {
                if (match.Groups["name"].Value == property)
                    return Unescape(match.Groups["value"].Value);
            }

            return null;
        }

        private static string Unescape(string value)
        {
            if (value.IndexOf('\\') < 0)
                return value;

            StringBuilder builder = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                char current = value[i];
                if (current != '\\' || i + 1 >= value.Length)
                {
                    builder.Append(current);
                    continue;
                }

                char next = value[++i];
                switch (next)
                {
                    case '\\': builder.Append('\\'); break;
                    case '"': builder.Append('"'); break;
                    case '/': builder.Append('/'); break;
                    case 'b': builder.Append('\b'); break;
                    case 'f': builder.Append('\f'); break;
                    case 'n': builder.Append('\n'); break;
                    case 'r': builder.Append('\r'); break;
                    case 't': builder.Append('\t'); break;
                    case 'u':
                        ushort code;
                        if (i + 4 < value.Length &&
                            ushort.TryParse(value.Substring(i + 1, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                        {
                            builder.Append((char)code);
                            i += 4;
                        }
                        else
                        {
                            builder.Append('u');
                        }
                        break;
                    default:
                        builder.Append(next);
                        break;
                }
            }

            return builder.ToString();
        }
    }
}
