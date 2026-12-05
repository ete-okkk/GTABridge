namespace GTABridge.Studio
{
    /// <summary>
    /// Textos de la UI centralizados. La 1.0.x sale en español; traducir en 1.1.0 es cambiar
    /// este archivo (docs/studio.md §2).
    /// </summary>
    internal static class Strings
    {
        public const string AppTitle = "GTABridge Studio 0.2.1";

        public const string New = "Nuevo";
        public const string AddExisting = "Añadir existente";
        public const string Build = "Compilar";
        public const string Deploy = "Desplegar";
        public const string BuildAndDeploy = "Compilar y desplegar";
        public const string Play = "Jugar";
        public const string DevLoop = "Dev loop";
        public const string ChangeVersion = "Cambiar versión";
        public const string OpenFolder = "Abrir carpeta";
        public const string OpenEditor = "Abrir en el editor";
        public const string Remove = "Quitar";
        public const string Settings = "Ajustes";
        public const string Cancel = "Cancelar";
        public const string Create = "Crear";
        public const string Browse = "...";
        public const string Save = "Guardar";
        public const string Close = "Cerrar";
        public const string SelectProject = "Selecciona un proyecto de la lista.";

        public const string ColumnName = "Nombre";
        public const string ColumnFolder = "Carpeta";
        public const string ColumnVersion = "Versión";
        public const string ColumnDeployed = "Desplegado";
        public const string ColumnLastBuild = "Último build";

        public const string TabProjects = "Proyectos";
        public const string TabGame = "Juego";

        public const string OutputTitle = "Salida de dotnet";
        public const string Ready = "Listo.";
        public const string Working = "Trabajando...";
        public const string Cancelled = "Cancelado por el usuario.";
        public const string NoSdk = "SDK de .NET no detectado";

        public const string NewProjectTitle = "Nuevo plugin";
        public const string SettingsTitle = "Ajustes";

        public const string LabelName = "Nombre";
        public const string LabelAuthor = "Autor";
        public const string LabelParent = "Carpeta padre";
        public const string LabelGame = "Carpeta de GTA Vice City";
        public const string LabelGameKind = "Juego";
        public const string LabelVersion = "Versión de GTABridge.VC";
        public const string LabelSummary = "Comandos que se ejecutarán";
        public const string LabelDefaultGame = "Carpeta de GTA por defecto";
        public const string LabelEditor = "Editor";
        public const string LabelEditorPath = "Ejecutable";
        public const string Detect = "Detectar";

        public const string EditorAuto = "Automático (VS Code, Visual Studio, Zed, Explorador)";
        public const string EditorVsCode = "Visual Studio Code";
        public const string EditorVisualStudio = "Visual Studio (2022/2026)";
        public const string EditorZed = "Zed";
        public const string EditorCustom = "Otro (ruta al .exe)";
        public const string EditorExplorer = "Explorador de Windows";

        public const string EditorPathHint =
            "Opcional: fija el .exe para abrir siempre con ese editor (Code.exe, devenv.exe, " +
            "zed.exe…). Vacío = detección automática; «Otro» necesita ruta.";

        public const string EditorPathRequired = "El editor «Otro» necesita la ruta de un .exe.";
        public const string EditorNotDetected =
            "No se ha detectado el editor. Indica la ruta del .exe con el botón «...».";

        public const string LatestVersion = "Última (1.*)";
        public const string ManualVersionHint = "Escribe 1.* o una versión como 1.0.1";
        public const string GameFolderHint = @"C:\Program Files (x86)\Grand Theft Auto Vice City";

        public const string ConfirmRemoveTitle = "Quitar de la lista";
        public const string ConfirmRemove =
            "Se quita el proyecto de la lista de Studio. Los archivos no se borran. ¿Continuar?";

        public const string GameRunningTitle = "Juego abierto";
        public const string GameRunningDeploy =
            "GTA Vice City está abierto y mantiene bloqueado el DLL del plugin.\n\n" +
            "¿Quieres cerrarlo, desplegar y volver a lanzarlo? Guarda la partida antes.";

        public const string CreateDoneTitle = "Plugin creado";
        public const string CreateDoneButtons =
            "Sí = abrir en el editor\nNo = jugar\nCancelar = cerrar";

        // P1: pestana Juego.
        public const string GameFolderPrefix = "Juego: ";
        public const string PluginsFolderPrefix = "Plugins: ";
        public const string NoGame =
            "Selecciona un proyecto o configura la carpeta de GTA en Ajustes.";
        public const string NoLogs =
            "Todavía no hay logs. Arranca el juego una vez con GTABridge instalado.";
        public const string NoLogsFolder = "Todavía no existe la carpeta de logs.";
        public const string NoPlugins = "No hay plugins desplegados en esta carpeta.";
        public const string OnlyCompiledPlugins =
            "Solo se listan los *.net.dll desplegados; las fuentes .cs que compila el loader no aparecen aquí.";
        public const string Refresh = "Refrescar";
        public const string Enable = "Activar";
        public const string Disable = "Desactivar";
        public const string EnableDisable = "Activar/Desactivar";
        public const string OpenGameFolder = "Abrir carpeta del juego";
        public const string OpenLogs = "Abrir logs";
        public const string Follow = "Seguir";
        public const string ColumnPlugin = "Plugin";
        public const string ColumnState = "Estado";
        public const string ColumnSize = "Tamaño";
        public const string ColumnModified = "Modificado";
        public const string PluginEnabled = "Activo";
        public const string PluginDisabled = "Desactivado";
        public const string ToggleGameRunningTitle = "Juego abierto";
        public const string ToggleGameRunning =
            "GTA Vice City está abierto y mantiene el DLL bloqueado.\n\n" +
            "¿Cerrarlo para activar/desactivar el plugin? Guarda la partida antes.";
        public const string ToggleFailed = "No se pudo cambiar el plugin";
        public const string GameNotResolved = "No se pudo abrir la carpeta del juego: ";
        public const string LogReadError = "No se pudo leer el log: ";
        public const string SummaryEmpty = "El log no tiene todavía la cabecera del SDK.";
        public const string SummaryLine =
            "Última partida: {0} | fingerprint: {1} | hooks: {2} | plugins: {3}";
        public const string SummaryLoaded = "Cargados: {0} | errores: {1} | avisos: {2}";

        // P1: Dev loop.
        public const string DevLoopGameRunningTitle = "Juego abierto";
        public const string DevLoopGameRunning =
            "GTA Vice City está abierto. dev.ps1 lo cerrará al guardar un cambio; " +
            "guarda la partida antes.\n\n¿Abrir el Dev loop?";
        public const string DevLoopOpened = "Dev loop abierto en una consola.";

        // P1: cambiar version.
        public const string ChangeVersionTitle = "Cambiar versión de GTABridge.VC";
        public const string LabelCurrentVersion = "Versión actual";
        public const string LabelNewVersion = "Nueva versión";
        public const string Change = "Cambiar";
        public const string Reload = "Recargar";
        public const string VersionHintChange =
            "1.* sigue la última 1.x; una versión exacta se fija en el .csproj.";
        public const string VersionCatalogError = "No se pudo cargar el catálogo: ";
        public const string VersionInvalid =
            "La versión no es válida. Usa 1.* o una versión como 1.0.1.";
        public const string VersionChangedTitle = "Versión cambiada";
        public const string VersionChangedText =
            "GTABridge.VC se ha fijado en {0} (resuelta: {1}).\n\n" +
            "Compila y despliega para aplicar el cambio.";
        public const string VersionNotChanged = "GTABridge.VC ya estaba en {0} (resuelta: {1}).";
    }
}
