using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using GTABridge.DevConsole.Core.Client;
using GTABridge.DevConsole.Core.Commands;
using GTABridge.DevConsole.Core.Formatting;
using GTABridge.DevConsole.Core.Protocol;
using GTABridge.DevConsole.Core.Session;
using Terminal.Gui.App;
using Terminal.Gui.Drawing;
using Terminal.Gui.Drivers;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace GTABridge.DevConsole
{
    public sealed partial class MainWindow : Window
    {
        private static readonly string[] SectionNames =
        {
            "Dashboard", "Eventos", "Plugins", "Paneles", "Artefactos", "Entidades", "Comandos", "Inspector", "Errores"
        };

        private enum Section
        {
            Dashboard = 0,
            Events = 1,
            Plugins = 2,
            Panels = 3,
            Artifacts = 4,
            Entities = 5,
            Commands = 6,
            Inspector = 7,
            Errors = 8
        }

        private readonly IApplication _app;
        private readonly SessionModel _model;
        private readonly ConsoleTheme _theme;
        private readonly bool _unicode;
        private readonly bool _selfTest;
        private readonly Stopwatch _tickWatch = Stopwatch.StartNew();
        private readonly Stopwatch _selfTestWatch = Stopwatch.StartNew();
        private int _selfTestStep;
        private int _selfTestSections;
        private string _selfTestError;
        private string _selfTestPing;
        private string _selfTestEval;
        private string _selfTestFocus;
        private bool _selfTestEvalRequested;
        private readonly Stopwatch _selfTestEvalWatch = Stopwatch.StartNew();

        private Label _header;
        private Label _status;
        private Label _keys;
        private ListView _sidebar;
        private ObservableCollection<string> _sidebarItems;
        private View _content;

        private Section _currentSection = Section.Dashboard;
        private Section _helpReturnSection = Section.Dashboard;
        private bool _helpVisible;

        private long _lastVersion = -1;
        private long _lastHeaderTick;
        private int _lastScreenCols;
        private bool _sidebarUpdating;

        private readonly StringBuilder _statusMessage = new StringBuilder();
        private string _lastCommandStatus = string.Empty;

        private ParsedCommand _pendingMutation;
        private string _pendingMutationText;

        public MainWindow(IApplication app, SessionModel model, ConsoleTheme theme, bool unicode,
            bool selfTest = false)
        {
            _app = app;
            _model = model;
            _theme = theme;
            _unicode = unicode;
            _selfTest = selfTest;

            Title = "GTABridge DevConsole " + ViewerVersion;
            BorderStyle = LineStyle.None;
            X = 0;
            Y = 0;
            Width = Dim.Fill();
            Height = Dim.Fill();
            SetScheme(theme.BaseScheme);

            BuildShell();
            BuildSections();
            SelectSection(Section.Dashboard, false);
            UpdateHeader();
            UpdateFooter();
        }

        private void BuildShell()
        {
            _header = new Label
            {
                X = Pos.Absolute(0),
                Y = Pos.Absolute(0),
                Width = Dim.Fill(),
                Height = Dim.Absolute(1),
                Text = "GTABridge DevConsole"
            };
            _header.SetScheme(_theme.HeaderScheme);
            Add(_header);

            _sidebar = new ListView
            {
                X = Pos.Absolute(0),
                Y = Pos.Absolute(1),
                Width = Dim.Absolute(22),
                Height = Dim.Fill(Dim.Absolute(2))
            };
            _sidebar.SetScheme(_theme.SidebarScheme);
            _sidebarItems = new ObservableCollection<string>();
            _sidebar.SetSource(_sidebarItems);
            _sidebar.ValueChanged += delegate(object sender, ValueChangedEventArgs<int?> args)
            {
                if (_sidebarUpdating || !args.NewValue.HasValue)
                    return;
                int index = args.NewValue.Value;
                if (index >= 0 && index < SectionNames.Length)
                {
                    Section section = (Section)index;
                    if (section == Section.Errors)
                        _eventsLevelFilter = LevelFilter.ErrorsOnly;
                    else if (section == Section.Events && _eventsLevelFilter == LevelFilter.ErrorsOnly)
                        _eventsLevelFilter = LevelFilter.All;
                    SelectSection(section, true);
                }
            };
            _sidebar.KeyDown += delegate(object sender, Key key)
            {
                if (key.KeyCode == KeyCode.Q && !key.IsCtrl)
                {
                    key.Handled = true;
                    RequestStop();
                    return;
                }
                if ((key.KeyCode == KeyCode.Enter || key.KeyCode == KeyCode.Space) &&
                    _currentSection == Section.Commands)
                {
                    key.Handled = true;
                    ShowCommandsInput();
                }
            };
            Add(_sidebar);

            _content = new View
            {
                X = Pos.Absolute(22),
                Y = Pos.Absolute(1),
                Width = Dim.Fill(),
                Height = Dim.Fill(Dim.Absolute(2)),
                CanFocus = true
            };
            _content.SetScheme(_theme.PanelScheme);
            Add(_content);

            _status = new Label
            {
                X = Pos.Absolute(0),
                Y = Pos.AnchorEnd(2),
                Width = Dim.Fill(),
                Height = Dim.Absolute(1),
                Text = string.Empty
            };
            _status.SetScheme(_theme.FooterScheme);
            Add(_status);

            _keys = new Label
            {
                X = Pos.Absolute(0),
                Y = Pos.AnchorEnd(1),
                Width = Dim.Fill(),
                Height = Dim.Absolute(1),
                Text = " F1 Ayuda  F2 Seguir  F3 Errores  F4 Plugin  Ctrl+K Comandos  Ctrl+E Exportar  / Buscar  Tab Foco  Q Salir"
            };
            _keys.SetScheme(_theme.FooterScheme);
            Add(_keys);

            KeyDown += OnWindowKeyDown;
        }

        private void OnWindowKeyDown(object sender, Key key)
        {
            if (key == null)
                return;

            if (key.IsCtrl && key.KeyCode == KeyCode.K)
            {
                key.Handled = true;
                ShowCommandsInput();
                return;
            }

            if (key.IsCtrl && key.KeyCode == KeyCode.E)
            {
                key.Handled = true;
                ExportFromShortcut();
                return;
            }

            if (key.IsCtrl && key.KeyCode == KeyCode.O)
            {
                key.Handled = true;
                OpenEventOrSelectedArtifact();
                return;
            }

            if (key.KeyCode == KeyCode.F1)
            {
                key.Handled = true;
                ToggleHelp();
                return;
            }

            if (key.KeyCode == KeyCode.F2)
            {
                key.Handled = true;
                _eventsFollow = !_eventsFollow;
                SetStatus(_eventsFollow ? "Eventos: siguiendo el final" : "Eventos: pausado (F2 reanuda)", UiTone.Accent);
                RefreshEvents();
                UpdateFooter();
                return;
            }

            if (key.KeyCode == KeyCode.F3)
            {
                key.Handled = true;
                if (_eventsLevelFilter == LevelFilter.ErrorsOnly)
                    _eventsLevelFilter = LevelFilter.All;
                else
                    _eventsLevelFilter = LevelFilter.ErrorsOnly;
                if (_currentSection == Section.Events || _currentSection == Section.Errors)
                    RefreshEvents();
                SetStatus("Filtro de nivel: " + TextFormatting.FormatLevelFilter(_eventsLevelFilter), UiTone.Accent);
                UpdateFooter();
                return;
            }

            if (key.KeyCode == KeyCode.F4)
            {
                key.Handled = true;
                CyclePluginFilter();
                return;
            }

            if (key.KeyCode == KeyCode.F8)
            {
                key.Handled = true;
                ConfirmPendingMutation();
                return;
            }

            if (key.KeyCode == KeyCode.Esc)
            {
                key.Handled = true;
                if (_pendingMutation != null)
                {
                    CancelPendingMutation();
                    return;
                }
                if (_helpVisible)
                {
                    CloseHelp();
                    return;
                }
                if (_sidebar.HasFocus)
                    return;
                _sidebar.SetFocus();
                return;
            }

            if (key.KeyCode == KeyCode.Q && !key.IsCtrl && !IsTextInputFocused())
            {
                key.Handled = true;
                RequestStop();
                return;
            }

            if (key.AsRune.Value == '/' && !IsTextInputFocused())
            {
                key.Handled = true;
                ShowSearchField();
                return;
            }

            if (key.IsCtrl && key.KeyCode == KeyCode.Q)
            {
                key.Handled = true;
                RequestStop();
            }
        }

        private bool IsTextInputFocused()
        {
            return (_eventFilterInput != null && _eventFilterInput.HasFocus) ||
                (_commandInput != null && _commandInput.HasFocus) ||
                (_entityInput != null && _entityInput.HasFocus) ||
                (_inspectorInput != null && _inspectorInput.HasFocus);
        }

        private void ShowSidebarItems()
        {
            _sidebarUpdating = true;
            _sidebarItems.Clear();
            if (_unicode)
            {
                _sidebarItems.Add(" ◆ Dashboard");
                _sidebarItems.Add(" ▤ Eventos");
                _sidebarItems.Add(" ◉ Plugins");
                _sidebarItems.Add(" ▦ Paneles");
                _sidebarItems.Add(" ◈ Artefactos");
                _sidebarItems.Add(" ⚙ Entidades");
                _sidebarItems.Add(" ⌘ Comandos");
                _sidebarItems.Add(" {} Inspector");
                _sidebarItems.Add(" ⚠ Errores");
            }
            else
            {
                _sidebarItems.Add(" * Dashboard");
                _sidebarItems.Add(" > Eventos");
                _sidebarItems.Add(" o Plugins");
                _sidebarItems.Add(" = Paneles");
                _sidebarItems.Add(" + Artefactos");
                _sidebarItems.Add(" # Entidades");
                _sidebarItems.Add(" $ Comandos");
                _sidebarItems.Add(" {} Inspector");
                _sidebarItems.Add(" ! Errores");
            }
            _sidebar.Value = (int)_currentSection;
            _sidebarUpdating = false;
        }

        private void SelectSection(Section section, bool requestInspector)
        {
            _helpVisible = false;
            _helpView.Visible = false;
            _currentSection = section;
            if (section != Section.Commands)
                HideCommandSuggestions();

            _dashboardView.Visible = section == Section.Dashboard;
            _eventsView.Visible = section == Section.Events || section == Section.Errors;
            _pluginsView.Visible = section == Section.Plugins;
            _panelsView.Visible = section == Section.Panels;
            _artifactsView.Visible = section == Section.Artifacts;
            _entitiesView.Visible = section == Section.Entities;
            _commandsView.Visible = section == Section.Commands;
            _inspectorView.Visible = section == Section.Inspector;

            if (section == Section.Errors)
                _eventsLevelFilter = LevelFilter.ErrorsOnly;

            ShowSidebarItems();

            switch (section)
            {
                case Section.Dashboard:
                    RefreshDashboard();
                    break;
                case Section.Events:
                case Section.Errors:
                    RefreshEvents();
                    break;
                case Section.Plugins:
                    RefreshPlugins();
                    break;
                case Section.Panels:
                    RefreshPanels();
                    break;
                case Section.Artifacts:
                    RefreshArtifacts();
                    break;
                case Section.Entities:
                    RefreshEntities();
                    break;
                case Section.Commands:
                    RefreshCommandsOutput();
                    // Selecting Comandos from the sidebar (mouse or arrows) must put the cursor
                    // in the command field so typing works immediately; Esc returns to the sidebar.
                    if (_commandInput != null && _commandsView.Visible)
                        _commandInput.SetFocus();
                    break;
                case Section.Inspector:
                    if (requestInspector)
                        RequestInspectorInfo();
                    RefreshInspector();
                    break;
            }
            UpdateHeader();
            UpdateFooter();
        }

        private int ScreenCols
        {
            get
            {
                int cols = 0;
                try { cols = _app.Driver != null ? _app.Driver.Cols : 0; } catch { }
                if (cols < 20)
                    cols = Frame.Width > 0 ? Frame.Width : (Viewport.Width > 0 ? Viewport.Width : 80);
                return Math.Max(20, cols);
            }
        }

        private void SetStatus(string text, UiTone tone)
        {
            _statusMessage.Clear();
            _statusMessage.Append(text ?? string.Empty);
            _status.Text = " " + TextFormatting.Truncate(_statusMessage.ToString(), Math.Max(10, ScreenCols - 2));
            _status.SetNeedsDraw();
        }

        private void UpdateHeader()
        {
            _lastHeaderTick = _tickWatch.ElapsedMilliseconds;
            HelloMessage hello = _model.Hello;
            StateMessage state = _model.State;
            ConnectionState conn = _model.ConnectionState;
            string version = hello != null ? hello.SdkVersion : "?";
            string game = hello != null && !string.IsNullOrEmpty(hello.GameVersion) ? hello.GameVersion : "VC 1.0 EN";
            string pid = hello != null ? hello.Pid.ToString(CultureInfo.InvariantCulture) : "?";
            string connText;
            switch (conn)
            {
                case ConnectionState.Connected: connText = _model.IsReplay ? "REPLAY" : "CONECTADO"; break;
                case ConnectionState.Connecting: connText = "CONECTANDO"; break;
                case ConnectionState.ProtocolMismatch: connText = "PROTOCOLO INCOMPATIBLE"; break;
                case ConnectionState.AuthFailed: connText = "AUTENTICACION FALLIDA"; break;
                case ConnectionState.Stopped: connText = "DETENIDO"; break;
                default: connText = "DESCONECTADO"; break;
            }

            var sb = new StringBuilder();
            sb.Append(" GTABridge DevConsole ").Append(ViewerVersion);
            sb.Append(" · SDK ").Append(version);
            sb.Append(" · ").Append(game);
            sb.Append(" · pid ").Append(pid);
            if (state != null)
            {
                sb.Append(" · ").Append((state.GameState ?? "Unknown").ToUpperInvariant());
                sb.Append(" · ").Append(TextFormatting.FormatUptime(state.UptimeMs));
                if (state.Fps.HasValue)
                    sb.Append(" · ").Append(state.Fps.Value.ToString("0.0", CultureInfo.InvariantCulture)).Append(" fps");
            }
            sb.Append(" · ").Append(connText);
            if (_model.IsRemote)
            {
                string policy = _model.RemotePolicy;
                sb.Append(" · REMOTE ").Append(string.IsNullOrEmpty(policy) ? "OBSERVE" : policy.ToUpperInvariant());
            }
            if (_model.EvalEnabled)
                sb.Append(" · EVAL");
            sb.Append(' ');
            _header.Text = TextFormatting.Fit(sb.ToString(), ScreenCols);
            _header.SetNeedsDraw();
        }

        private void UpdateFooter()
        {
            if (_pendingMutation != null)
            {
                bool evalPending = string.Equals(_pendingMutation.Name, "eval", StringComparison.OrdinalIgnoreCase);
                _status.Text = " " + (evalPending ? "CONFIRMAR EVAL C# ARBITRARIO: " : "CONFIRMAR MUTACION: ") +
                    TextFormatting.Truncate(_pendingMutationText, Math.Max(10, ScreenCols - (evalPending ? 60 : 46))) +
                    "  [F8 confirmar · Esc cancelar]";
                _status.SetScheme(_theme.FooterScheme);
                _status.SetNeedsDraw();
                return;
            }

            string status = _statusMessage.ToString();
            if (string.IsNullOrEmpty(status))
            {
                ConnectionState conn = _model.ConnectionState;
                if (_model.IsReplay)
                {
                    status = "REPLAY " + Path.GetFileName(_model.ReplayPath) +
                        "  ·  eventos " + _model.History.Count +
                        "  ·  solo lectura (comandos deshabilitados)" +
                        (_model.ReplayResult != null && _model.ReplayResult.Warnings > 0
                            ? "  ·  avisos " + _model.ReplayResult.Warnings
                            : string.Empty);
                }
                else if (conn != ConnectionState.Connected)
                {
                    string error = _model.ConnectionError;
                    string target = (_model.IsRemote ? "TLS " : "pipe ") + _model.PipeName;
                    status = conn == ConnectionState.ProtocolMismatch
                        ? "Protocolo incompatible: " + error
                        : (conn == ConnectionState.AuthFailed
                            ? "Autenticacion rechazada (" + target + "): " + error
                            : (conn == ConnectionState.Connecting ? "Conectando con " + target + "..."
                                : "Desconectado de " + target + (string.IsNullOrEmpty(error) ? string.Empty : " (" + error + ")")));
                }
                else
                {
                    string transport = _model.IsRemote
                        ? "TLS " + _model.PipeName + "  ·  politica " + _model.RemotePolicy
                        : "pipe " + _model.PipeName;
                    status = "Sesion " + (_model.Hello != null ? _model.Hello.SessionId : "?") +
                        "  ·  " + transport +
                        "  ·  eventos " + _model.History.Count;
                    if (_model.GapCount > 0)
                        status += "  ·  gaps " + _model.GapCount;
                    if (!string.IsNullOrEmpty(_model.RecordPath))
                        status += "  ·  REC " + _model.RecordedCount;
                }
            }
            _status.Text = " " + TextFormatting.Truncate(status, Math.Max(10, ScreenCols - 2));
            _status.SetNeedsDraw();

            string keys = " F1 Ayuda  F2 Seguir(" + (_eventsFollow ? "on" : "off") + ")  F3 Errores(" +
                TextFormatting.FormatLevelFilter(_eventsLevelFilter) + ")  F4 Plugin(" +
                (string.IsNullOrEmpty(_eventsPluginFilter) ? "todos" : _eventsPluginFilter) +
                ")  Ctrl+K Comandos  Ctrl+E Exportar  Ctrl+O Abrir  / Buscar  Tab Foco  Q Salir";
            _keys.Text = TextFormatting.Fit(keys, ScreenCols);
            _keys.SetNeedsDraw();
        }

        /// <summary>Called from the application iteration event; throttled inside.</summary>
        public void Tick()
        {
            if (_tickWatch.ElapsedMilliseconds < 80)
                return;

            try
            {
                _model.Poll();
                foreach (CompletedCommand completed in _model.DrainCompleted())
                    HandleCompletedCommand(completed);

                int cols = ScreenCols;
                if (cols != _lastScreenCols)
                {
                    _lastScreenCols = cols;
                    if (_helpVisible)
                        RefreshHelp();
                    else
                        RefreshVisible();
                }

                long version = _model.Version;
                if (version != _lastVersion)
                {
                    _lastVersion = version;
                    RefreshVisible();
                }

                if (_tickWatch.ElapsedMilliseconds - _lastHeaderTick >= 500)
                    UpdateHeader();
                UpdateFooter();
                if (_selfTest)
                    RunSelfTestStep();
            }
            catch (Exception ex)
            {
                _selfTestError = ex.Message;
                _lastCommandStatus = ex.Message;
                SetStatus("viewer error: " + ex.Message, UiTone.Error);
            }
        }

        private void RefreshVisible()
        {
            if (_helpVisible)
                return;
            switch (_currentSection)
            {
                case Section.Dashboard: RefreshDashboard(); break;
                case Section.Events:
                case Section.Errors: RefreshEvents(); break;
                case Section.Plugins: RefreshPlugins(); break;
                case Section.Panels: RefreshPanels(); break;
                case Section.Artifacts: RefreshArtifacts(); break;
                case Section.Entities: RefreshEntities(); break;
                case Section.Commands: RefreshCommandsOutput(); break;
                case Section.Inspector: RefreshInspector(); break;
            }
            UpdateHeader();
        }

        private void HandleCompletedCommand(CompletedCommand completed)
        {
            if (completed == null || completed.Result == null)
                return;
            CommandResultMessage result = completed.Result;
            string tag = completed.Tag ?? string.Empty;
            string text = result.Ok
                ? (result.Lines != null && result.Lines.Length > 0 ? string.Join(Environment.NewLine, result.Lines) : "(ok)")
                : ("ERROR: " + (result.Error ?? "command failed"));
            if (tag == "entities")
            {
                AppendEntityOutput(result.Ok ? text : "ERROR: " + result.Error, result.Ok ? UiTone.Default : UiTone.Error);
                AppendEntityOutput("  (" + completed.Name + ", " + result.DurationMs + " ms)", UiTone.Muted);
                RefreshEntities();
            }
            else if (tag == "inspector")
            {
                AppendInspectorResult(completed.Name, result);
                RefreshInspector();
            }
            else if (tag == "commands")
            {
                if (_selfTest && string.Equals(completed.Name, "ping", StringComparison.OrdinalIgnoreCase))
                    _selfTestPing = result.Ok ? "ok" : "error";
                if (_selfTest && string.Equals(completed.Name, "eval", StringComparison.OrdinalIgnoreCase))
                {
                    _selfTestEval = result.Ok ? "ok" : "error";
                    ViewerLog.Write("viewer selftest eval " +
                        (result.Ok ? "ok lines=" + string.Join(" | ", result.Lines ?? Array.Empty<string>())
                            : "error: " + (result.Error ?? "?")));
                }
                AppendCommandOutput(result.Ok ? text : "ERROR: " + result.Error, result.Ok ? UiTone.Default : UiTone.Error);
                AppendCommandOutput("  (" + result.DurationMs + " ms)", UiTone.Muted);
                _lastCommandStatus = result.Ok ? "ok" : ("error: " + (result.Error ?? "?"));
                SetStatus("Comando " + completed.Name + (result.Ok ? " completado" : " fallido") +
                    " (" + result.DurationMs + " ms)" + (result.Ok ? string.Empty : ": " + result.Error), result.Ok ? UiTone.Success : UiTone.Error);
                RefreshCommandsOutput();
            }
            else
            {
                AppendCommandOutput(result.Ok ? text : "ERROR: " + result.Error, result.Ok ? UiTone.Default : UiTone.Error);
                RefreshCommandsOutput();
            }
            UpdateFooter();
        }

        private void ToggleHelp()
        {
            if (_helpVisible)
            {
                CloseHelp();
                return;
            }
            _helpReturnSection = _currentSection == Section.Errors ? Section.Events : _currentSection;
            _dashboardView.Visible = false;
            _eventsView.Visible = false;
            _pluginsView.Visible = false;
            _panelsView.Visible = false;
            _artifactsView.Visible = false;
            _entitiesView.Visible = false;
            _commandsView.Visible = false;
            _inspectorView.Visible = false;
            _helpVisible = true;
            RefreshHelp();
            _helpView.Visible = true;
            _helpRichView.SetFocus();
        }

        private void CloseHelp()
        {
            _helpVisible = false;
            _helpView.Visible = false;
            SelectSection(_helpReturnSection, false);
        }

        private void RunSelfTestStep()
        {
            if (_selfTestWatch.ElapsedMilliseconds < 900)
                return;
            _selfTestWatch.Restart();
            switch (_selfTestStep)
            {
                case 0:
                    SelectSection(Section.Dashboard, true);
                    break;
                case 1:
                    SelectSection(Section.Events, true);
                    break;
                case 2:
                    SelectSection(Section.Plugins, true);
                    break;
                case 3:
                    SelectSection(Section.Panels, true);
                    break;
                case 4:
                    SelectSection(Section.Artifacts, true);
                    break;
                case 5:
                    SelectSection(Section.Entities, true);
                    break;
                case 6:
                    SelectSection(Section.Commands, true);
                    _selfTestFocus = (_commandInput != null && _commandInput.HasFocus) ? "ok" : "fail";
                    SubmitCommandLine("ping");
                    if (_selfTest && !_model.IsReplay && _model.EvalEnabled &&
                        _model.State != null &&
                        string.Equals(_model.State.GameState, "Running", StringComparison.OrdinalIgnoreCase))
                    {
                        string evalId;
                        string evalError;
                        if (_model.TrySendCommand("eval", new[] { "Player.Local.Health" }, true, "commands",
                            TimeSpan.FromSeconds(20), out evalId, out evalError))
                        {
                            _selfTestEvalRequested = true;
                            _selfTestEvalWatch.Restart();
                        }
                        else
                        {
                            _selfTestEval = "error";
                        }
                    }
                    break;
                case 7:
                    SelectSection(Section.Inspector, true);
                    break;
                case 8:
                    SelectSection(Section.Errors, true);
                    break;
                case 9:
                    ToggleHelp();
                    break;
                case 10:
                    if (_selfTestEvalRequested && _selfTestEval == null &&
                        _selfTestEvalWatch.ElapsedMilliseconds < 20000)
                        return; // wait for the compiled eval result before exporting
                    if (_selfTestEvalRequested && _selfTestEval == null)
                        _selfTestEval = "timeout";
                    CloseHelp();
                    _selfTestSections = 9;
                    {
                        string exportPath = Path.Combine(Path.GetDirectoryName(ViewerSettings.SettingsPath) ?? Path.GetTempPath(),
                            "selftest-export.html");
                        string result;
                        bool ok = TryExportSession("html", exportPath, out result) &&
                            File.Exists(exportPath) && new FileInfo(exportPath).Length > 0;
                        _selfTestExport = ok ? "ok" : "fail";
                        try { if (File.Exists(exportPath)) File.Delete(exportPath); } catch { }
                    }
                    break;
                default:
                    if (!string.IsNullOrEmpty(_selfTestFocus))
                        ViewerLog.Write("viewer selftest focus command-input=" + _selfTestFocus);
                    ViewerLog.Write("viewer selftest " + (string.IsNullOrEmpty(_selfTestError) ? "PASS" : "FAIL " + _selfTestError) +
                        " sections=" + _selfTestSections + " unicode=" + _unicode + " theme=" + _theme.Name +
                        " mode=" + (_model.IsReplay ? "replay" : "live") +
                        " events=" + _model.History.Count +
                        " state=" + (_model.State != null ? _model.State.GameState : "none") +
                        " panels=" + (_model.State != null && _model.State.Panels != null ? _model.State.Panels.Count : 0) +
                        " artifacts=" + CollectArtifacts().Length +
                        " export=" + (_selfTestExport ?? "none") +
                        " ping=" + (_selfTestPing ?? "none") +
                        " eval=" + (_selfTestEval ?? "none"));
                    RequestStop();
                    break;
            }
            _selfTestStep++;
        }
    }
}
