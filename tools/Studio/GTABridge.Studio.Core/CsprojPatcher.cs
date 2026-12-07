using System;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace GTABridge.Studio.Core
{
    /// <summary>
    /// Lectura y parcheo del <c>.csproj</c> generado por la plantilla. La version flotante
    /// <c>1.*</c> se sustituye por la elegida sin tocar BOM, saltos de linea ni el resto
    /// del fichero.
    /// </summary>
    public static class CsprojPatcher
    {
        private static readonly Regex PackageElement = new Regex(
            "<PackageReference\\b[^>]*\\bInclude\\s*=\\s*\"GTABridge\\.VC\"[^>]*/>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant);

        private static readonly Regex VersionAttribute = new Regex(
            "(\\bVersion\\s*=\\s*\")([^\"]*)(\")",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex AssemblyNameElement = new Regex(
            "<AssemblyName>\\s*([^<]+?)\\s*</AssemblyName>",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static string PatchPackageVersion(string csprojPath, string version)
        {
            if (string.IsNullOrWhiteSpace(version) || !PackageVersions.IsValidSpec(version))
            {
                throw new StudioException(Localization.M(
                    "Version de paquete invalida: '{0}'.",
                    "Invalid package version: '{0}'.", version));
            }

            if (!File.Exists(csprojPath))
            {
                throw new StudioException(Localization.M(
                    "No existe el proyecto '{0}'.", "The project '{0}' does not exist.", csprojPath));
            }

            byte[] bytes = File.ReadAllBytes(csprojPath);
            bool hasBom = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
            string text = new UTF8Encoding(false).GetString(bytes, hasBom ? 3 : 0, bytes.Length - (hasBom ? 3 : 0));

            Match element = PackageElement.Match(text);
            if (!element.Success)
            {
                throw new StudioException(Localization.M(
                    "No encuentro '<PackageReference Include=\"GTABridge.VC\" ... />' en {0}. " +
                    "La plantilla cambio: no se ha tocado el proyecto.",
                    "Could not find '<PackageReference Include=\"GTABridge.VC\" ... />' in {0}. " +
                    "The template changed: the project was not modified.",
                    Path.GetFileName(csprojPath)));
            }

            Match versionMatch = VersionAttribute.Match(element.Value);
            if (!versionMatch.Success)
            {
                throw new StudioException(Localization.M(
                    "La referencia a GTABridge.VC no tiene atributo Version en {0}. " +
                    "No se ha tocado el proyecto.",
                    "The GTABridge.VC reference has no Version attribute in {0}. " +
                    "The project was not modified.",
                    Path.GetFileName(csprojPath)));
            }

            string oldVersion = versionMatch.Groups[2].Value;
            string patchedElement = element.Value.Substring(0, versionMatch.Groups[2].Index)
                + version
                + element.Value.Substring(versionMatch.Groups[2].Index + versionMatch.Groups[2].Length);

            string patched = text.Substring(0, element.Index) + patchedElement
                + text.Substring(element.Index + element.Length);

            File.WriteAllText(csprojPath, patched, new UTF8Encoding(hasBom));
            return oldVersion;
        }

        /// <summary>Version fijada en el .csproj; <c>1.*</c> si es flotante; null si no hay referencia.</summary>
        public static string ReadPinnedVersion(string csprojPath)
        {
            if (!File.Exists(csprojPath))
                return null;

            string text = File.ReadAllText(csprojPath);
            Match element = PackageElement.Match(text);
            if (!element.Success)
                return null;

            Match versionMatch = VersionAttribute.Match(element.Value);
            return versionMatch.Success ? versionMatch.Groups[2].Value : null;
        }

        public static string ReadAssemblyName(string csprojPath)
        {
            if (!File.Exists(csprojPath))
                return null;

            Match match = AssemblyNameElement.Match(File.ReadAllText(csprojPath));
            return match.Success ? match.Groups[1].Value.Trim() : null;
        }

        public static string ReadRootNamespace(string csprojPath)
        {
            if (!File.Exists(csprojPath))
                return null;

            Match match = Regex.Match(File.ReadAllText(csprojPath),
                "<RootNamespace>\\s*([^<]+?)\\s*</RootNamespace>",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            return match.Success ? match.Groups[1].Value.Trim() : null;
        }
    }

    /// <summary>Escritura y lectura de <c>local.props</c> (la fuente de verdad de la carpeta del juego).</summary>
    public static class LocalProps
    {
        public const string FileName = "local.props";

        public static string Write(string projectDirectory, string pluginsFolder)
        {
            if (string.IsNullOrWhiteSpace(projectDirectory))
            {
                throw new StudioException(Localization.M(
                    "Falta la carpeta del proyecto para escribir local.props.",
                    "Missing the project folder to write local.props."));
            }

            if (string.IsNullOrWhiteSpace(pluginsFolder))
            {
                throw new StudioException(Localization.M(
                    "Falta la carpeta de plugins para escribir local.props.",
                    "Missing the plugins folder to write local.props."));
            }

            Directory.CreateDirectory(projectDirectory);
            string path = Path.Combine(projectDirectory, FileName);

            string escaped = SecurityElement.Escape(
                Path.GetFullPath(pluginsFolder).TrimEnd('\\', '/'));

            string content =
                "<Project>\n" +
                "  <!-- " + Localization.M(
                    "Generado por GTABridge Studio. Puedes editarlo a mano.",
                    "Generated by GTABridge Studio. You can edit it by hand.") + " -->\n" +
                "  <PropertyGroup>\n" +
                "    <GTABRIDGE_GAME_FOLDER>" + escaped + "</GTABRIDGE_GAME_FOLDER>\n" +
                "  </PropertyGroup>\n" +
                "</Project>\n";

            File.WriteAllText(path, content, new UTF8Encoding(false));
            return path;
        }

        /// <summary>Carpeta de plugins declarada en el local.props del proyecto, o null.</summary>
        public static string Read(string projectDirectory)
        {
            if (string.IsNullOrWhiteSpace(projectDirectory))
                return null;

            string path = Path.Combine(projectDirectory, FileName);
            if (!File.Exists(path))
                return null;

            try
            {
                XDocument document = XDocument.Load(path);
                XElement node = document.Root == null
                    ? null
                    : document.Root.Descendants()
                        .FirstOrDefault(e => e.Name.LocalName == "GTABRIDGE_GAME_FOLDER");

                string value = node == null ? null : node.Value.Trim();
                return string.IsNullOrEmpty(value) ? null : value;
            }
            catch (Exception ex)
            {
                throw new StudioException(Localization.M(
                    "local.props no es XML valido: {0}",
                    "local.props is not valid XML: {0}", ex.Message), ex);
            }
        }
    }
}
