using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;

namespace GTABridge.Studio.Core
{
    /// <summary>UI language. Stored in <c>projects.json</c> with the rest of the settings.</summary>
    public enum StudioLanguage
    {
        Spanish = 0,
        English = 1
    }

    /// <summary>UI appearance. Stored with the rest of the settings.</summary>
    public enum StudioTheme
    {
        Light = 0,
        Dark = 1
    }

    /// <summary>
    /// UI texts in a single place, with Spanish and English. 1.0.x shipped in Spanish
    /// only; Studio's language switch uses this table (docs/studio.md §13).
    /// </summary>
    public static class Localization
    {
        /// <summary>Active language. The UI sets it on startup from the settings.</summary>
        public static StudioLanguage Current { get; set; } = StudioLanguage.Spanish;

        /// <summary>
        /// Version of this Studio build (<c>0.4.1</c>), read from the assembly instead of typed
        /// again: the window title is built from it, so a hardcoded number cannot go stale
        /// (0.4.0 shipped as "GTABridge Studio 0.3.0" in the title). The Core and the window
        /// project are released together; <c>pack-studio.ps1</c> fails if their versions differ.
        /// </summary>
        public static readonly string Version = ReadVersion();

        private static string ReadVersion()
        {
            Assembly assembly = typeof(Localization).Assembly;
            string version = null;
            try
            {
                FileVersionInfo info = FileVersionInfo.GetVersionInfo(assembly.Location);
                version = info.ProductVersion;
                if (string.IsNullOrEmpty(version))
                    version = info.FileVersion;
            }
            catch (Exception)
            {
                // Locked or shadow-copied assembly: the assembly version is enough.
            }

            if (string.IsNullOrEmpty(version))
                version = assembly.GetName().Version.ToString();

            int metadata = version.IndexOf('+');   // "0.4.0+<sha>"
            if (metadata > 0)
                version = version.Substring(0, metadata);

            return version.Trim();
        }

        private static readonly Dictionary<string, string[]> Map =
            new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                { "AppTitle", new[] { "GTABridge Studio", "GTABridge Studio" } },

                // Toolbar.
                { "New", new[] { "Nuevo", "New" } },
                { "AddExisting", new[] { "Añadir existente", "Add existing" } },
                { "Build", new[] { "Compilar", "Build" } },
                { "Deploy", new[] { "Desplegar", "Deploy" } },
                { "BuildAndDeploy", new[] { "Compilar y desplegar", "Build and deploy" } },
                { "Play", new[] { "Jugar", "Play" } },
                { "DevLoop", new[] { "Dev loop", "Dev loop" } },
                { "Design", new[] { "Diseñar", "Design" } },
                { "DevConsole", new[] { "DevConsole", "DevConsole" } },
                { "DevConsoleOpened", new[] { "DevConsole abierto.", "DevConsole opened." } },
                { "ChangeVersion", new[] { "Cambiar versión", "Change version" } },
                { "OpenFolder", new[] { "Abrir carpeta", "Open folder" } },
                { "OpenEditor", new[] { "Abrir en el editor", "Open in editor" } },
                { "Remove", new[] { "Quitar", "Remove" } },
                { "Settings", new[] { "Ajustes", "Settings" } },
                { "Updates", new[] { "Actualizaciones", "Updates" } },

                // Common.
                { "Cancel", new[] { "Cancelar", "Cancel" } },
                { "Create", new[] { "Crear", "Create" } },
                { "Browse", new[] { "...", "..." } },
                { "Save", new[] { "Guardar", "Save" } },
                { "Close", new[] { "Cerrar", "Close" } },
                { "Open", new[] { "Abrir", "Open" } },
                { "SelectProject", new[] { "Selecciona un proyecto de la lista.", "Select a project from the list." } },

                // Project list.
                { "ColumnName", new[] { "Nombre", "Name" } },
                { "ColumnFolder", new[] { "Carpeta", "Folder" } },
                { "ColumnVersion", new[] { "Versión", "Version" } },
                { "ColumnDeployed", new[] { "Desplegado", "Deployed" } },
                { "ColumnLastBuild", new[] { "Último build", "Last build" } },

                // Tabs.
                { "TabProjects", new[] { "Proyectos", "Projects" } },
                { "TabGame", new[] { "Juego", "Game" } },

                // Output.
                { "OutputTitle", new[] { "Salida de dotnet", "dotnet output" } },
                { "Ready", new[] { "Listo.", "Ready." } },
                { "Working", new[] { "Trabajando...", "Working..." } },
                { "Cancelled", new[] { "Cancelado por el usuario.", "Cancelled by the user." } },
                { "NoSdk", new[] { "SDK de .NET no detectado", ".NET SDK not detected" } },
                { "SdkDetecting", new[] { "SDK de .NET: detectando...", ".NET SDK: detecting..." } },
                { "SdkVersion", new[] { "SDK de .NET {0}", ".NET SDK {0}" } },

                // Wizard.
                { "NewProjectTitle", new[] { "Nuevo plugin", "New plugin" } },
                { "SettingsTitle", new[] { "Ajustes", "Settings" } },
                { "LabelName", new[] { "Nombre", "Name" } },
                { "LabelAuthor", new[] { "Autor", "Author" } },
                { "LabelParent", new[] { "Carpeta padre", "Parent folder" } },
                { "LabelGame", new[] { "Carpeta de GTA Vice City", "GTA Vice City folder" } },
                { "LabelGameKind", new[] { "Juego", "Game" } },
                { "LabelVersion", new[] { "Versión de GTABridge.VC", "GTABridge.VC version" } },
                { "LabelPluginBase", new[] { "Base del plugin", "Plugin base" } },
                { "BasePlugin", new[] { "Plugin (IPlugin): OnTick/OnDraw", "Plugin (IPlugin): OnTick/OnDraw" } },
                { "BaseScript", new[] { "Script: Main con corrutina", "Script: Main coroutine" } },
                { "LabelSummary", new[] { "Comandos que se ejecutarán", "Commands that will run" } },
                { "LabelDefaultGame", new[] { "Carpeta de GTA por defecto", "Default GTA folder" } },
                { "LabelEditor", new[] { "Editor", "Editor" } },
                { "LabelEditorPath", new[] { "Ejecutable", "Executable" } },
                { "Detect", new[] { "Detectar", "Detect" } },
                { "LabelDesignerPath", new[] { "Diseñador", "Designer" } },
                { "DesignerPathHint", new[] {
                    "Opcional: GTABridge.Designer.exe (archivo o carpeta). Vacío = junto a Studio, en una carpeta Designer, en el PATH o en el build del repositorio.",
                    "Optional: GTABridge.Designer.exe (file or folder). Empty = next to Studio, in a Designer folder, on the PATH or in the repository build." } },
                { "LabelSample", new[] { "Ejemplo", "Sample" } },
                { "LabelTheme", new[] { "Tema", "Theme" } },
                { "LabelLanguage", new[] { "Idioma", "Language" } },

                // Editors.
                { "EditorAuto", new[] { "Automático (VS Code, Visual Studio, Zed, Explorador)", "Automatic (VS Code, Visual Studio, Zed, Explorer)" } },
                { "EditorVsCode", new[] { "Visual Studio Code", "Visual Studio Code" } },
                { "EditorVisualStudio", new[] { "Visual Studio (2022/2026)", "Visual Studio (2022/2026)" } },
                { "EditorZed", new[] { "Zed", "Zed" } },
                { "EditorCustom", new[] { "Otro (ruta al .exe)", "Other (path to .exe)" } },
                { "EditorExplorer", new[] { "Explorador de Windows", "Windows Explorer" } },
                { "EditorPathHint", new[] {
                    "Opcional: fija el .exe para abrir siempre con ese editor (Code.exe, devenv.exe, zed.exe…). Vacío = detección automática; «Otro» necesita ruta.",
                    "Optional: pin the .exe to always open with that editor (Code.exe, devenv.exe, zed.exe…). Empty = automatic detection; «Other» needs a path." } },
                { "EditorPathRequired", new[] { "El editor «Otro» necesita la ruta de un .exe.", "The «Other» editor needs the path to an .exe." } },
                { "EditorNotDetected", new[] {
                    "No se ha detectado el editor. Indica la ruta del .exe con el botón «...».",
                    "The editor was not detected. Set the .exe path with the «...» button." } },
                { "BrowseGameFolder", new[] { "Carpeta que contiene gta-vc.exe", "Folder containing gta-vc.exe" } },
                { "BrowseEditorTitle", new[] { "Elegir el ejecutable del editor", "Choose the editor executable" } },
                { "BrowseEditorFilter", new[] {
                    "Ejecutables (*.exe;*.cmd;*.bat)|*.exe;*.cmd;*.bat|Todos los archivos (*.*)|*.*",
                    "Executables (*.exe;*.cmd;*.bat)|*.exe;*.cmd;*.bat|All files (*.*)|*.*" } },
                { "BrowseDesignerTitle", new[] { "Elegir GTABridge.Designer.exe", "Choose GTABridge.Designer.exe" } },
                { "BrowseDesignerFilter", new[] {
                    "Ejecutables (*.exe)|*.exe|Todos los archivos (*.*)|*.*",
                    "Executables (*.exe)|*.exe|All files (*.*)|*.*" } },
                { "ShowConsole", new[] {
                    "Mostrar la consola del SDK al lanzar el juego (GTABRIDGE_CONSOLE=1)",
                    "Show the SDK console when launching the game (GTABRIDGE_CONSOLE=1)" } },
                { "ThemeHint", new[] { "El tema se aplica al instante.", "The theme applies immediately." } },
                { "LanguageHint", new[] { "El idioma se aplica al guardar.", "The language applies when you save." } },
                { "BrowseGameAccessible", new[] { "Elegir la carpeta del juego", "Choose the game folder" } },
                { "BrowseEditorAccessible", new[] { "Examinar el ejecutable del editor", "Browse the editor executable" } },
                { "DetectEditorAccessible", new[] { "Detectar el ejecutable del editor", "Detect the editor executable" } },
                { "BrowseDesignerAccessible", new[] { "Examinar GTABridge.Designer.exe", "Browse GTABridge.Designer.exe" } },

                // Package version.
                { "LatestVersion", new[] { "Última (1.*)", "Latest (1.*)" } },
                { "ManualVersionHint", new[] { "Escribe 1.* o una versión como 1.0.1", "Type 1.* or a version like 1.0.1" } },
                { "GameFolderHint", new[] { @"C:\Program Files (x86)\Grand Theft Auto Vice City", @"C:\Program Files (x86)\Grand Theft Auto Vice City" } },

                // Confirmations.
                { "ConfirmRemoveTitle", new[] { "Quitar de la lista", "Remove from list" } },
                { "ConfirmRemove", new[] {
                    "Se quita el proyecto de la lista de Studio. Los archivos no se borran. ¿Continuar?",
                    "The project is removed from Studio's list. Files are not deleted. Continue?" } },
                { "GameRunningTitle", new[] { "Juego abierto", "Game running" } },
                { "GameRunningDeploy", new[] {
                    "GTA Vice City está abierto y mantiene bloqueado el DLL del plugin.\n\n¿Quieres cerrarlo, desplegar y volver a lanzarlo? Guarda la partida antes.",
                    "GTA Vice City is running and keeps the plugin DLL locked.\n\nClose it, deploy and relaunch? Save your game first." } },
                { "CreateDoneTitle", new[] { "Plugin creado", "Plugin created" } },
                { "CreateDoneButtons", new[] {
                    "Sí = abrir en el editor\nNo = jugar\nCancelar = cerrar",
                    "Yes = open in editor\nNo = play\nCancel = close" } },

                // Game tab.
                { "GameFolderPrefix", new[] { "Juego: ", "Game: " } },
                { "PluginsFolderPrefix", new[] { "Plugins: ", "Plugins: " } },
                { "NoGame", new[] { "Selecciona un proyecto o configura la carpeta de GTA en Ajustes.", "Select a project or set the GTA folder in Settings." } },
                { "NoLogs", new[] { "Todavía no hay logs. Arranca el juego una vez con GTABridge instalado.", "No logs yet. Run the game once with GTABridge installed." } },
                { "NoLogsFolder", new[] { "Todavía no existe la carpeta de logs.", "The logs folder does not exist yet." } },
                { "NoPlugins", new[] { "No hay plugins desplegados en esta carpeta.", "No plugins deployed in this folder." } },
                { "OnlyCompiledPlugins", new[] {
                    "Solo se listan los *.net.dll desplegados; las fuentes .cs que compila el loader no aparecen aquí.",
                    "Only deployed *.net.dll files are listed; .cs sources compiled by the loader are not shown here." } },
                { "Refresh", new[] { "Refrescar", "Refresh" } },
                { "Enable", new[] { "Activar", "Enable" } },
                { "Disable", new[] { "Desactivar", "Disable" } },
                { "EnableDisable", new[] { "Activar/Desactivar", "Enable/Disable" } },
                { "OpenGameFolder", new[] { "Abrir carpeta del juego", "Open game folder" } },
                { "OpenLogs", new[] { "Abrir logs", "Open logs" } },
                { "Follow", new[] { "Seguir", "Follow" } },
                { "ColumnPlugin", new[] { "Plugin", "Plugin" } },
                { "ColumnState", new[] { "Estado", "State" } },
                { "ColumnSize", new[] { "Tamaño", "Size" } },
                { "ColumnModified", new[] { "Modificado", "Modified" } },
                { "PluginEnabled", new[] { "Activo", "Enabled" } },
                { "PluginDisabled", new[] { "Desactivado", "Disabled" } },
                { "ToggleGameRunningTitle", new[] { "Juego abierto", "Game running" } },
                { "ToggleGameRunning", new[] {
                    "GTA Vice City está abierto y mantiene el DLL bloqueado.\n\n¿Cerrarlo para activar/desactivar el plugin? Guarda la partida antes.",
                    "GTA Vice City is running and keeps the DLL locked.\n\nClose it to enable/disable the plugin? Save your game first." } },
                { "ToggleFailed", new[] { "No se pudo cambiar el plugin", "Could not change the plugin" } },
                { "GameNotResolved", new[] { "No se pudo abrir la carpeta del juego: ", "Could not open the game folder: " } },
                { "LogReadError", new[] { "No se pudo leer el log: ", "Could not read the log: " } },
                { "SummaryEmpty", new[] { "El log no tiene todavía la cabecera del SDK.", "The log does not have the SDK header yet." } },
                { "SummaryLine", new[] {
                    "Última partida: {0} | fingerprint: {1} | hooks: {2} | plugins: {3}",
                    "Last session: {0} | fingerprint: {1} | hooks: {2} | plugins: {3}" } },
                { "SummaryLoaded", new[] { "Cargados: {0} | errores: {1} | avisos: {2}", "Loaded: {0} | errors: {1} | warnings: {2}" } },

                // Dev loop.
                { "DevLoopGameRunningTitle", new[] { "Juego abierto", "Game running" } },
                { "DevLoopGameRunning", new[] {
                    "GTA Vice City está abierto. dev.ps1 lo cerrará al guardar un cambio; guarda la partida antes.\n\n¿Abrir el Dev loop?",
                    "GTA Vice City is running. dev.ps1 will close it when you save a change; save your game first.\n\nOpen the Dev loop?" } },
                { "DevLoopOpened", new[] { "Dev loop abierto en una consola.", "Dev loop opened in a console." } },

                // Change version.
                { "ChangeVersionTitle", new[] { "Cambiar versión de GTABridge.VC", "Change GTABridge.VC version" } },
                { "LabelCurrentVersion", new[] { "Versión actual", "Current version" } },
                { "LabelNewVersion", new[] { "Nueva versión", "New version" } },
                { "Change", new[] { "Cambiar", "Change" } },
                { "Reload", new[] { "Recargar", "Reload" } },
                { "VersionHintChange", new[] { "1.* sigue la última 1.x; una versión exacta se fija en el .csproj.", "1.* follows the latest 1.x; an exact version is pinned in the .csproj." } },
                { "VersionCatalogError", new[] { "No se pudo cargar el catálogo: ", "Could not load the catalog: " } },
                { "VersionInvalid", new[] { "La versión no es válida. Usa 1.* o una versión como 1.0.1.", "Invalid version. Use 1.* or a version like 1.0.1." } },
                { "VersionChangedTitle", new[] { "Versión cambiada", "Version changed" } },
                { "VersionChangedText", new[] {
                    "GTABridge.VC se ha fijado en {0} (resuelta: {1}).\n\nCompila y despliega para aplicar el cambio.",
                    "GTABridge.VC is now pinned to {0} (resolved: {1}).\n\nBuild and deploy to apply the change." } },
                { "VersionNotChanged", new[] { "GTABridge.VC ya estaba en {0} (resuelta: {1}).", "GTABridge.VC was already at {0} (resolved: {1})." } },

                // Theme and language.
                { "ThemeLight", new[] { "Claro", "Light" } },
                { "ThemeDark", new[] { "Oscuro", "Dark" } },
                { "LanguageSpanish", new[] { "Español", "Spanish" } },
                { "LanguageEnglish", new[] { "Inglés", "English" } },
                { "SettingsSaved", new[] { "Ajustes guardados.", "Settings saved." } },

                // Updates.
                { "UpdatesTitle", new[] { "Actualizaciones", "Updates" } },
                { "CheckingUpdates", new[] { "Consultando nuget.org...", "Checking nuget.org..." } },
                { "UpdateUpToDate", new[] { "GTABridge.VC {0} es la última versión publicada.", "GTABridge.VC {0} is the latest published version." } },
                { "UpdateAvailable", new[] {
                    "Hay una versión nueva de GTABridge.VC: {0} (tienes {1}).\n\n¿Abrir la página del paquete?",
                    "A new GTABridge.VC version is available: {0} (you have {1}).\n\nOpen the package page?" } },
                { "UpdateAvailableNoCurrent", new[] {
                    "La última versión publicada de GTABridge.VC es {0}.\n\n¿Abrir la página del paquete?",
                    "The latest published GTABridge.VC version is {0}.\n\nOpen the package page?" } },
                { "UpdateFailed", new[] { "No se pudo comprobar la actualización: {0}", "Could not check for updates: {0}" } },
                { "UpdateUnknown", new[] { "Sin conexión con nuget.org.", "No connection to nuget.org." } },
                { "UpdateStatus", new[] { "Nueva versión de GTABridge.VC: {0}", "New GTABridge.VC version: {0}" } },

                // Samples.
                { "SampleEmpty", new[] { "Vacío: esqueleto mínimo", "Empty: minimal skeleton" } },
                { "SampleMission", new[] { "Misión: esqueleto de Script", "Mission: Script skeleton" } },
                { "SampleVehicle", new[] { "Vehículo: crear un coche", "Vehicle: spawn a car" } },
                { "SampleHud", new[] { "HUD: texto en pantalla", "HUD: on-screen text" } },
                { "SampleHint", new[] {
                    "El ejemplo escribe solo Plugin.cs, sin tocar nada más del proyecto.",
                    "The sample writes only Plugin.cs and leaves the rest of the project untouched." } },

                // Miscellaneous messages of the main window.
                { "Added", new[] { "Añadido {0}", "Added {0}" } },
                { "ProjectRemoved", new[] { "Proyecto quitado de la lista.", "Project removed from the list." } },
                { "GameLaunched", new[] { "Juego lanzado.", "Game launched." } },
                { "BuildFailedNoLocalProps", new[] {
                    "El proyecto no tiene local.props y no hay carpeta de juego en Ajustes.",
                    "The project has no local.props and there is no game folder in Settings." } },
                { "GameAlreadyRunning", new[] { "GTA Vice City ya está abierto.", "GTA Vice City is already running." } },
                { "GameFolderUnknown", new[] {
                    "No se conoce la carpeta del juego. Comprueba el local.props del proyecto o Ajustes.",
                    "The game folder is unknown. Check the project's local.props or Settings." } },
                { "BuildFailed", new[] { "El build falló (código {0}).\n{1}", "The build failed (code {0}).\n{1}" } },
                { "ResumeFailed", new[] { "No se pudo reanudar la creación: ", "Could not resume creation: " } },
                { "AddFailed", new[] { "No se pudo añadir el proyecto: ", "Could not add the project: " } },
                { "OpenFolderFailed", new[] { "No se pudo abrir la carpeta: ", "Could not open the folder: " } },
                { "OpenEditorFailed", new[] { "No se pudo abrir el editor: ", "Could not open the editor: " } },
                { "DesignerOpened", new[] { "Diseñador abierto: {0}", "Designer opened: {0}" } },
                { "OpenDesignerFailed", new[] { "No se pudo abrir el diseñador: ", "Could not open the designer: " } },
                { "DesignerNoFormConfirm", new[] {
                    "El proyecto todavía no tiene ningún formulario (*.Designer.cs).\n\n¿Crear MainForm y abrirlo en el diseñador?",
                    "The project has no form (*.Designer.cs) yet.\n\nCreate MainForm and open it in the designer?" } },
                { "DesignerNewFormOpened", new[] {
                    "Diseñador abierto con el formulario nuevo: {0}",
                    "Designer opened with the new form: {0}" } },
                { "DesignerFormTitle", new[] { "Elegir el formulario", "Choose the form" } },
                { "DesignerFormPrompt", new[] {
                    "El proyecto tiene varios formularios. Elige el que quieres diseñar:",
                    "The project has several forms. Choose the one to design:" } },
                { "ClosingGame", new[] { "Cerrando GTA Vice City...", "Closing GTA Vice City..." } },
                { "GameRelaunched", new[] { "Juego relanzado.", "Game relaunched." } },
                { "BuildOk", new[] { "OK en {0} s", "OK in {0} s" } },
                { "Error", new[] { "Error", "Error" } },
                { "UnexpectedError", new[] { "ERROR inesperado: ", "Unexpected ERROR: " } },
                { "VersionPinned", new[] { "Versión fijada: {0} (resuelta: {1})", "Version pinned: {0} (resolved: {1})" } },
                { "ChangeVersionTitleOperation", new[] { "Cambiar versión: {0}", "Change version: {0}" } },
                { "AddProjectFile", new[] { "Proyecto (*.csproj)...", "Project (*.csproj)..." } },
                { "AddProjectFolder", new[] { "Carpeta del proyecto...", "Project folder..." } },
                { "CsprojFilter", new[] { "Proyecto de C# (*.csproj)|*.csproj|Todos los archivos (*.*)|*.*", "C# project (*.csproj)|*.csproj|All files (*.*)|*.*" } },
                { "FolderWithOneCsproj", new[] { "Carpeta que contiene un unico .csproj", "Folder containing a single .csproj" } },
                { "ErrorPrefix", new[] { "ERROR: ", "ERROR: " } },
                { "Yes", new[] { "Sí", "Yes" } },
                { "No", new[] { "No", "No" } },

                // Texts that used to be embedded in the forms.
                { "CatalogError", new[] {
                    "No se pudo cargar el catálogo de versiones: ",
                    "Could not load the version catalog: " } },
                { "CatalogErrorHint", new[] {
                    " Escribe una versión a mano si lo necesitas.",
                    " Type a version manually if you need to." } },
                { "Creating", new[] { "Creando '{0}'...", "Creating '{0}'..." } },
                { "AdminRetryTitle", new[] { "Permisos", "Permissions" } },
                { "AdminRetry", new[] {
                    "¿Quieres reintentar como administrador?",
                    "Do you want to retry as administrator?" } },
                { "UnknownVersion", new[] { "(desconocida)", "(unknown)" } },
                { "PluginCreatedLog", new[] {
                    "Plugin creado en {0} s. Versión resuelta: {1}",
                    "Plugin created in {0} s. Resolved version: {1}" } },
                { "CreatedLabel", new[] { "Creado: {0} ({1})", "Created: {0} ({1})" } },
                { "CreatedMessage", new[] {
                    "Plugin '{0}' creado y desplegado.\n\nVersión fijada: {1}\nVersión resuelta: {2}\n\n",
                    "Plugin '{0}' created and deployed.\n\nPinned version: {1}\nResolved version: {2}\n\n" } },
                { "LaunchFailed", new[] { "No se pudo lanzar el juego: ", "Could not launch the game: " } },
                { "RelaunchAdminFailed", new[] {
                    "No se pudo reiniciar como administrador: ",
                    "Could not restart as administrator: " } },
                { "ToggleOn", new[] { " activado.", " enabled." } },
                { "ToggleOff", new[] { " desactivado.", " disabled." } },
                { "ToggleGameClosed", new[] {
                    " Juego cerrado; arráncalo para aplicarlo.",
                    " Game closed; start it to apply the change." } },
                { "ToggleApplyOnStart", new[] {
                    " Se aplicará al arrancar el juego.",
                    " It will apply when the game starts." } },
                { "CatalogCached", new[] {
                    "Catálogo cargado de la caché.",
                    "Catalog loaded from cache." } },
                { "FolderNotEmpty", new[] {
                    "La carpeta '{0}' ya existe y no está vacía.\nElige otra carpeta padre o vacíala antes de crear el plugin.",
                    "The folder '{0}' already exists and is not empty.\nChoose another parent folder or empty it before creating the plugin." } },
                { "ContinueAnyway", new[] {
                    "\n\n¿Quieres continuar de todas formas?",
                    "\n\nDo you want to continue anyway?" } },
                { "PermissionsChoices", new[] {
                    "Sí = reiniciar Studio como administrador\nNo = elegir otra carpeta del juego",
                    "Yes = restart Studio as administrator\nNo = choose another game folder" } }
            };

        /// <summary>All known keys (for tests and diagnostics).</summary>
        public static IEnumerable<string> Keys
        {
            get { return Map.Keys; }
        }

        public static bool Has(string key)
        {
            return key != null && Map.ContainsKey(key);
        }

        /// <summary>Text of the key in the active language. An unknown key returns the key.</summary>
        public static string T(string key)
        {
            string[] pair;
            if (key == null || !Map.TryGetValue(key, out pair))
                return key;

            return Current == StudioLanguage.English ? pair[1] : pair[0];
        }

        /// <summary>Text of the key in a specific language (tests and preview).</summary>
        public static string T(string key, StudioLanguage language)
        {
            string[] pair;
            if (key == null || !Map.TryGetValue(key, out pair))
                return key;

            return language == StudioLanguage.English ? pair[1] : pair[0];
        }

        public static string Format(string key, params object[] args)
        {
            return string.Format(T(key), args);
        }

        /// <summary>
        /// One-off message (errors and progress from the services). It does not use a key because
        /// each text appears in a single place; Spanish remains the default language.
        /// </summary>
        public static string M(string spanish, string english)
        {
            return Current == StudioLanguage.English ? english : spanish;
        }

        /// <summary>Same as <see cref="M(string, string)"/> with format <c>{0}</c>, <c>{1}</c>…</summary>
        public static string M(string spanish, string english, params object[] args)
        {
            return string.Format(Current == StudioLanguage.English ? english : spanish, args);
        }
    }
}
