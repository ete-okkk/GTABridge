using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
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
    public sealed partial class MainWindow
    {
        private View _dashboardView;
        private View _eventsView;
        private View _pluginsView;
        private View _entitiesView;
        private View _commandsView;
        private View _inspectorView;
        private View _helpView;

        private UiListView _dashboardList;

        private Label _filterInfo;
        private TextField _eventFilterInput;
        private UiListView _feedList;
        private UiListView _feedDetailList;
        private HistoryEntry[] _feedEntries = Array.Empty<HistoryEntry>();
        private LevelFilter _eventsLevelFilter = LevelFilter.All;
        private string _eventsPluginFilter = string.Empty;
        private string _eventsTextFilter = string.Empty;
        private bool _eventsFollow = true;
        private int _feedSelectedIndex = -1;
        private bool _updatingFeed;

        private UiListView _pluginsList;
        private UiListView _pluginsDetailList;
        private string[] _pluginIds = Array.Empty<string>();
        private string _selectedPluginId;

        private UiListView _entitiesOutput;
        private TextField _entityInput;
        private readonly List<string> _entityLines = new List<string>();
        private readonly List<UiTone> _entityTones = new List<UiTone>();
        private readonly List<string> _entityHistory = new List<string>();
        private int _entityHistoryIndex = -1;

        private UiListView _commandsOutput;
        private TextField _commandInput;
        private readonly List<string> _commandLines = new List<string>();
        private readonly List<UiTone> _commandTones = new List<UiTone>();
        private readonly List<string> _commandHistory = new List<string>();
        private int _commandHistoryIndex = -1;
        private bool _commandsOutputDirty = true;
        private string _completionBase;
        private int _completionIndex;

        private UiListView _inspectorList;
        private TextField _inspectorInput;
        private readonly List<string> _inspectorCommandLines = new List<string>();
        private readonly List<UiTone> _inspectorCommandTones = new List<UiTone>();
        private bool _inspectorRequested;
        private string _inspectorSessionId;
        private int _inspectorHistoryIndex = -1;
        private readonly List<string> _inspectorHistory = new List<string>();

        private UiListView _helpList;

        private void BuildSections()
        {
            BuildDashboard();
            BuildEvents();
            BuildPlugins();
            BuildPanels();
            BuildArtifacts();
            BuildEntities();
            BuildCommands();
            BuildInspector();
            BuildHelp();

            _content.Add(_dashboardView);
            _content.Add(_eventsView);
            _content.Add(_pluginsView);
            _content.Add(_panelsView);
            _content.Add(_artifactsView);
            _content.Add(_entitiesView);
            _content.Add(_commandsView);
            _content.Add(_inspectorView);
            _content.Add(_helpView);
        }

        private static View NewSectionView(ConsoleTheme theme)
        {
            var view = new View
            {
                X = Pos.Absolute(0),
                Y = Pos.Absolute(0),
                Width = Dim.Fill(),
                Height = Dim.Fill(),
                // Terminal.Gui v2 only focuses a subview when every superview can focus too.
                CanFocus = true
            };
            view.SetScheme(theme.PanelScheme);
            return view;
        }

        private static Label NewLabel(string text, int x, int y, int width, int height, ConsoleTheme theme,
            Scheme scheme = null)
        {
            var label = new Label
            {
                X = Pos.Absolute(x),
                Y = Pos.Absolute(y),
                Width = Dim.Absolute(width),
                Height = Dim.Absolute(height),
                Text = text ?? string.Empty
            };
            label.SetScheme(scheme ?? theme.PanelScheme);
            return label;
        }

        private static Label NewAnchoredLabel(string text, int x, Pos y, Dim width, int height,
            ConsoleTheme theme, Scheme scheme = null)
        {
            var label = new Label
            {
                X = x < 0 ? Pos.Absolute(0) : Pos.Absolute(x),
                Y = y,
                Width = width,
                Height = Dim.Absolute(height),
                Text = text ?? string.Empty
            };
            label.SetScheme(scheme ?? theme.PanelScheme);
            return label;
        }

        #region Dashboard

        private void BuildDashboard()
        {
            _dashboardView = NewSectionView(_theme);
            _dashboardList = new UiListView(_theme, _theme.ListScheme);
            _dashboardList.View.X = 0;
            _dashboardList.View.Y = 0;
            _dashboardList.View.Width = Dim.Fill();
            _dashboardList.View.Height = Dim.Fill();
            _dashboardView.Add(_dashboardList.View);
        }

        private void RefreshDashboard()
        {
            var lines = new List<string>();
            var tones = new List<UiTone>();
            Action<string, UiTone> add = (text, tone) =>
            {
                lines.Add(text);
                tones.Add(tone);
            };

            HelloMessage hello = _model.Hello;
            StateMessage state = _model.State;
            ConnectionState conn = _model.ConnectionState;

            add("SESION", UiTone.Accent);
            add("  SDK " + (hello != null ? hello.SdkVersion : "?") +
                "  ·  " + (hello != null ? hello.GameVersion : "VC 1.0 EN") +
                "  ·  pid " + (hello != null ? hello.Pid.ToString(CultureInfo.InvariantCulture) : "?") +
                "  ·  sesion " + (hello != null ? hello.SessionId : "?"), UiTone.Default);
            add("  " + (_model.IsReplay ? "replay " : (_model.IsRemote ? "tls " : "pipe ")) + _model.PipeName + "  ·  estado " + (_model.IsReplay ? "Replay (solo lectura)" : conn.ToString()) +
                "  ·  gaps " + _model.GapCount + "  ·  reconexiones " + _model.ReconnectCount, UiTone.Default);
            if (conn != ConnectionState.Connected && conn != ConnectionState.Connecting &&
                !string.IsNullOrEmpty(_model.ConnectionError))
                add("  conexion: " + _model.ConnectionError,
                    (conn == ConnectionState.ProtocolMismatch || conn == ConnectionState.AuthFailed)
                        ? UiTone.Error : UiTone.Warn);
            if (hello != null)
            {
                add("  capacidades: " + string.Join(", ", hello.Capabilities) + "  ·  stateHz " + hello.StateHz +
                    "  ·  replay " + hello.RingCapacity +
                    "  ·  transporte " + (hello.IsRemote ? "tls (" + _model.RemotePolicy + ")" : "pipe"), UiTone.Muted);
                if (_model.EvalEnabled)
                    add("  AVISO: capability eval activa (opt-in) - C# arbitrario en el juego; confirma cada eval con F8", UiTone.Warn);
                if (hello.IsRemote)
                {
                    string policy = _model.RemotePolicy;
                    if (policy == "observe")
                        add("  AVISO: sesion remota en modo observe (solo lectura): mutaciones, snapshot y eval los rechaza el host", UiTone.Warn);
                    else if (policy == "control")
                        add("  REMOTO control: mutaciones con F8 permitidas; eval no permitido en esta politica", UiTone.Warn);
                    else if (policy == "full")
                        add("  REMOTO full: mismas capacidades que el pipe local (eval solo con opt-in y F8)", UiTone.Warn);
                }
            }
            add("", UiTone.Default);

            add("JUEGO", UiTone.Accent);
            if (state == null)
            {
                add("  sin estado todavia (arrancando, menu o esperando ticks del juego)", UiTone.Muted);
            }
            else
            {
                string fps = state.Fps.HasValue ? state.Fps.Value.ToString("0.0", CultureInfo.InvariantCulture) + " fps" : "fps --";
                string frame = state.FrameMs.HasValue ? state.FrameMs.Value.ToString("0.0", CultureInfo.InvariantCulture) + " ms" : "frame --";
                add("  estado " + (state.GameState ?? "Unknown") + "  ·  uptime " + TextFormatting.FormatUptime(state.UptimeMs) +
                    "  ·  " + fps + "  ·  " + frame, state.GameState == "Running" ? UiTone.Success : UiTone.Info);
                if (state.Player != null)
                {
                    PlayerState p = state.Player;
                    add("  jugador: vida " + p.Health.ToString("0.#", CultureInfo.InvariantCulture) +
                        "  ·  chaleco " + p.Armour.ToString("0.#", CultureInfo.InvariantCulture) +
                        "  ·  dinero $" + p.Money + "  ·  wanted " + p.Wanted +
                        "  ·  arma " + (string.IsNullOrEmpty(p.Weapon) ? "?" : p.Weapon), UiTone.Default);
                    if (p.InCar && p.VehicleHandle.HasValue)
                        add("  vehiculo: Car#" + p.VehicleHandle.Value + " (en vehiculo)", UiTone.Default);
                    else
                        add("  vehiculo: a pie", UiTone.Default);
                }
                else
                {
                    add("  jugador: sin partida en curso", UiTone.Muted);
                }
                if (state.World != null)
                {
                    add("  mundo: zona " + (string.IsNullOrEmpty(state.World.Zone) ? "?" : state.World.Zone) +
                        "  ·  clima " + (string.IsNullOrEmpty(state.World.Weather) ? "?" : state.World.Weather) +
                        "  ·  mision " + (state.Mission != null && state.Mission.Active ? "activa " + state.Mission.Name : "inactiva"),
                        UiTone.Default);
                }
            }
            add("", UiTone.Default);

            HistoryCounts counts = _model.History.Counts;
            int[] activity = _model.History.SampleActivity(24);
            add("ACTIVIDAD", UiTone.Accent);
            add("  eventos " + counts.TotalAdded + "  ·  info " + counts.Info + "  ·  warn " + counts.Warn +
                "  ·  error " + counts.Error + "  ·  dominio " + counts.Events + "  ·  descartados " + counts.Dropped,
                counts.Error > 0 ? UiTone.Error : UiTone.Default);
            add("  ultimos 24 s: " + TextFormatting.FormatSparkline(activity, _unicode) +
                "  ·  en historial " + _model.History.Count + "/" + _model.History.Capacity, UiTone.Info);

            HistoryQueryResult errors = _model.History.Query(new HistoryFilter { Level = LevelFilter.ErrorsOnly }, 1);
            if (errors.Entries.Length > 0)
                add("  ultimo error: " + TextFormatting.FormatLine(errors.Entries[errors.Entries.Length - 1]), UiTone.Error);
            else
                add("  ultimo error: ninguno", UiTone.Success);
            add("", UiTone.Default);

            PluginState[] plugins = state != null && state.Plugins != null ? state.Plugins.ToArray() : Array.Empty<PluginState>();
            add("PLUGINS (" + plugins.Length + ")", UiTone.Accent);
            if (plugins.Length == 0)
                add("  (ninguno cargado)", UiTone.Muted);
            else
            {
                foreach (PluginState plugin in plugins)
                {
                    add("  " + (plugin.Errors > 0 ? "x" : "o") + " " + plugin.Id +
                        "  eventos=" + plugin.Events + "  errores=" + plugin.Errors,
                        plugin.Errors > 0 ? UiTone.Error : UiTone.Default);
                }
            }
            add("", UiTone.Default);

            MetricMessage[] metrics = _model.GetMetrics();
            add("METRICAS (" + metrics.Length + ")", UiTone.Accent);
            if (metrics.Length == 0)
                add("  (ninguna publicada; los plugins pueden usar DevConsole.PublishMetric)", UiTone.Muted);
            else
            {
                int shown = Math.Min(metrics.Length, 10);
                for (int i = 0; i < shown; i++)
                {
                    MetricMessage m = metrics[i];
                    string spark = _model.GetMetricSparkline(m.Scope, m.Key, _unicode);
                    add("  " + TextFormatting.FormatMetric(m.Scope, m.Key, m.ValueText, m.Unit, m.UpdatedUtc) +
                        (spark.Length > 0 ? "  " + spark : string.Empty), UiTone.Info);
                }
                if (metrics.Length > shown)
                    add("  ... " + (metrics.Length - shown) + " metricas mas en Plugins", UiTone.Muted);
            }

            string[] warnings = _model.GetWarnings();
            if (warnings.Length > 0)
            {
                add("", UiTone.Default);
                add("AVISOS DEL VISOR", UiTone.Warn);
                for (int i = Math.Max(0, warnings.Length - 3); i < warnings.Length; i++)
                    add("  " + warnings[i], UiTone.Warn);
            }

            _dashboardList.SetLines(lines, tones);
        }

        #endregion

        #region Events

        private void BuildEvents()
        {
            _eventsView = NewSectionView(_theme);

            _filterInfo = new Label
            {
                X = Pos.Absolute(0),
                Y = Pos.Absolute(0),
                Width = Dim.Fill(),
                Height = Dim.Absolute(1),
                Text = "Eventos"
            };
            _filterInfo.SetScheme(_theme.HeaderScheme);
            _eventsView.Add(_filterInfo);

            var filterLabel = new Label
            {
                X = Pos.Absolute(0),
                Y = Pos.Absolute(1),
                Width = Dim.Absolute(7),
                Height = Dim.Absolute(1),
                Text = "Texto:"
            };
            filterLabel.SetScheme(_theme.PanelScheme);
            _eventsView.Add(filterLabel);

            _eventFilterInput = new TextField
            {
                X = Pos.Absolute(7),
                Y = Pos.Absolute(1),
                Width = Dim.Fill(Dim.Absolute(7)),
                Height = Dim.Absolute(1),
                Text = string.Empty
            };
            _eventFilterInput.SetScheme(_theme.InputScheme);
            _eventFilterInput.ValueChanged += delegate(object sender, ValueChangedEventArgs<string> args)
            {
                _eventsTextFilter = args.NewValue ?? string.Empty;
                if (_currentSection == Section.Events || _currentSection == Section.Errors)
                    RefreshEvents();
            };
            _eventFilterInput.KeyDown += delegate(object sender, Key key)
            {
                if (key.KeyCode == KeyCode.Esc)
                {
                    key.Handled = true;
                    _eventFilterInput.Text = string.Empty;
                    _sidebar.SetFocus();
                }
            };
            _eventsView.Add(_eventFilterInput);

            _feedList = new UiListView(_theme, _theme.ListScheme);
            _feedList.View.X = 0;
            _feedList.View.Y = 2;
            _feedList.View.Width = Dim.Fill();
            _feedList.View.Height = Dim.Fill(Dim.Absolute(8));
            _feedList.View.ValueChanged += delegate(object sender, ValueChangedEventArgs<int?> args)
            {
                if (_updatingFeed || !args.NewValue.HasValue)
                    return;
                SelectFeedEntry(args.NewValue.Value);
            };
            _eventsView.Add(_feedList.View);

            var detailLabel = new Label
            {
                X = Pos.Absolute(0),
                Y = Pos.AnchorEnd(7),
                Width = Dim.Fill(),
                Height = Dim.Absolute(1),
                Text = "DETALLE"
            };
            detailLabel.SetScheme(_theme.HeaderScheme);
            _eventsView.Add(detailLabel);

            _feedDetailList = new UiListView(_theme, _theme.PanelScheme);
            _feedDetailList.View.X = 0;
            _feedDetailList.View.Y = Pos.AnchorEnd(6);
            _feedDetailList.View.Width = Dim.Fill();
            _feedDetailList.View.Height = Dim.Absolute(5);
            _feedDetailList.View.CanFocus = false;
            _eventsView.Add(_feedDetailList.View);
        }

        private void SelectFeedEntry(int index)
        {
            if (index < 0 || index >= _feedEntries.Length)
            {
                _model.SetSelectedEntry(null);
                return;
            }
            _feedSelectedIndex = index;
            HistoryEntry entry = _feedEntries[index];
            _model.SetSelectedEntry(entry);
            RefreshFeedDetail(entry);
        }

        private void RefreshFeedDetail(HistoryEntry entry)
        {
            var lines = new List<string>();
            var tones = new List<UiTone>();
            if (entry == null)
            {
                lines.Add("(ningun evento seleccionado)");
                tones.Add(UiTone.Muted);
            }
            else
            {
                lines.Add("seq " + entry.Seq + "  ·  tipo " + entry.Kind + "  ·  nivel " + entry.Level +
                    "  ·  origen " + (string.IsNullOrEmpty(entry.Source) ? "(sdk)" : entry.Source) +
                    "  ·  hora " + (string.IsNullOrEmpty(entry.Time) ? "--" : entry.Time) +
                    (entry.Repeat > 1 ? "  ·  repetido x" + entry.Repeat : string.Empty));
                tones.Add(UiTone.Accent);
                string message = entry.Kind == HistoryEntryKind.Event
                    ? "evento " + entry.Message
                    : entry.Message;
                foreach (string part in (message ?? string.Empty).Split('\n'))
                {
                    lines.Add(part);
                    tones.Add(TextFormatting.ToneOf(entry));
                }
                if (!string.IsNullOrEmpty(entry.Detail))
                {
                    lines.Add("payload: " + entry.Detail);
                    tones.Add(UiTone.Muted);
                }
                foreach (string path in ArtifactScanner.ExtractPathLinks(entry))
                {
                    string full;
                    if (!ArtifactScanner.TryNormalizeExisting(path, out full) ||
                        !ArtifactScanner.IsOpenAllowed(full))
                        continue;
                    lines.Add("  enlace artefacto: " + full + "  (Ctrl+O abre)");
                    tones.Add(UiTone.Info);
                }
            }
            _feedDetailList.SetLines(lines, tones);
        }

        private void RefreshEvents()
        {
            var filter = new HistoryFilter
            {
                Level = _eventsLevelFilter,
                Source = _eventsPluginFilter,
                Text = _eventsTextFilter
            };
            HistoryQueryResult query = _model.History.Query(filter, 500);
            HistoryEntry[] entries = query.Entries;
            string selectedSeqKey = _feedSelectedIndex >= 0 && _feedSelectedIndex < _feedEntries.Length
                ? _feedEntries[_feedSelectedIndex].Seq + ":" + _feedEntries[_feedSelectedIndex].Message
                : null;
            _feedEntries = entries;

            var lines = new List<string>(entries.Length);
            var tones = new List<UiTone>(entries.Length);
            foreach (HistoryEntry entry in entries)
            {
                lines.Add(TextFormatting.FormatLine(entry));
                tones.Add(TextFormatting.ToneOf(entry));
            }

            _updatingFeed = true;
            _feedList.SetLines(lines, tones);
            int targetIndex = -1;
            if (entries.Length > 0)
            {
                if (_eventsFollow)
                {
                    targetIndex = entries.Length - 1;
                }
                else if (selectedSeqKey != null)
                {
                    for (int i = entries.Length - 1; i >= 0; i--)
                    {
                        if ((entries[i].Seq + ":" + entries[i].Message) == selectedSeqKey)
                        {
                            targetIndex = i;
                            break;
                        }
                    }
                }
                if (targetIndex < 0)
                    targetIndex = Math.Min(Math.Max(_feedSelectedIndex, 0), entries.Length - 1);
                _feedList.SelectedIndex = targetIndex;
            }
            _updatingFeed = false;
            _feedSelectedIndex = targetIndex;
            RefreshFeedDetail(targetIndex >= 0 ? entries[targetIndex] : null);
            _model.SetSelectedEntry(targetIndex >= 0 ? entries[targetIndex] : null);

            HistoryCounts counts = query.Counts;
            string title = _currentSection == Section.Errors ? "ERRORES" : "EVENTOS";
            _filterInfo.Text = TextFormatting.Fit(
                " " + title + "  ·  nivel " + TextFormatting.FormatLevelFilter(_eventsLevelFilter) +
                " (F3)  ·  plugin " + (string.IsNullOrEmpty(_eventsPluginFilter) ? "todos" : _eventsPluginFilter) + " (F4)" +
                "  ·  texto '" + _eventsTextFilter + "'  ·  seguir " + (_eventsFollow ? "ON" : "PAUSA") + " (F2)" +
                "  ·  mostrando " + entries.Length + "/" + query.Matched +
                "  ·  info " + counts.Info + " warn " + counts.Warn + " error " + counts.Error +
                " dominio " + counts.Events + "  ·  historial " + _model.History.Count,
                Math.Max(20, ScreenCols - 22));
            _filterInfo.SetNeedsDraw();
        }

        private void CyclePluginFilter()
        {
            var candidates = new List<string> { string.Empty };
            foreach (string id in _model.GetPluginIds())
                candidates.Add(id);
            if (candidates.Count == 1)
            {
                candidates.Add("GTABridge");
                candidates.Add("DevConsole");
            }
            if (!string.IsNullOrEmpty(_eventsPluginFilter) && !candidates.Contains(_eventsPluginFilter))
                candidates.Add(_eventsPluginFilter);

            int current = candidates.FindIndex(c => string.Equals(c, _eventsPluginFilter, StringComparison.OrdinalIgnoreCase));
            int next = (current + 1) % candidates.Count;
            _eventsPluginFilter = candidates[next];
            if (_currentSection != Section.Events && _currentSection != Section.Errors)
                SelectSection(Section.Events, false);
            else
                RefreshEvents();
            SetStatus("Filtro de plugin: " + (string.IsNullOrEmpty(_eventsPluginFilter) ? "todos" : _eventsPluginFilter), UiTone.Accent);
            UpdateFooter();
        }

        private void ShowSearchField()
        {
            if (_currentSection != Section.Events && _currentSection != Section.Errors)
                SelectSection(Section.Events, false);
            _eventFilterInput.SetFocus();
        }

        #endregion

        #region Plugins

        private void BuildPlugins()
        {
            _pluginsView = NewSectionView(_theme);

            var title = new Label
            {
                X = Pos.Absolute(0),
                Y = Pos.Absolute(0),
                Width = Dim.Fill(),
                Height = Dim.Absolute(1),
                Text = " PLUGINS CARGADOS"
            };
            title.SetScheme(_theme.HeaderScheme);
            _pluginsView.Add(title);

            _pluginsList = new UiListView(_theme, _theme.ListScheme);
            _pluginsList.View.X = 0;
            _pluginsList.View.Y = 1;
            _pluginsList.View.Width = Dim.Fill();
            _pluginsList.View.Height = Dim.Fill(Dim.Absolute(8));
            _pluginsList.View.ValueChanged += delegate(object sender, ValueChangedEventArgs<int?> args)
            {
                if (!args.NewValue.HasValue)
                    return;
                int index = args.NewValue.Value;
                if (index >= 0 && index < _pluginIds.Length)
                {
                    _selectedPluginId = _pluginIds[index];
                    RefreshPluginDetail();
                }
            };
            _pluginsView.Add(_pluginsList.View);

            var detailLabel = new Label
            {
                X = Pos.Absolute(0),
                Y = Pos.AnchorEnd(7),
                Width = Dim.Fill(),
                Height = Dim.Absolute(1),
                Text = "DETALLE DEL PLUGIN"
            };
            detailLabel.SetScheme(_theme.HeaderScheme);
            _pluginsView.Add(detailLabel);

            _pluginsDetailList = new UiListView(_theme, _theme.PanelScheme);
            _pluginsDetailList.View.X = 0;
            _pluginsDetailList.View.Y = Pos.AnchorEnd(6);
            _pluginsDetailList.View.Width = Dim.Fill();
            _pluginsDetailList.View.Height = Dim.Absolute(5);
            _pluginsDetailList.View.CanFocus = false;
            _pluginsView.Add(_pluginsDetailList.View);
        }

        private void RefreshPlugins()
        {
            StateMessage state = _model.State;
            PluginState[] plugins = state != null && state.Plugins != null
                ? state.Plugins.OrderBy(p => p.Id, StringComparer.OrdinalIgnoreCase).ToArray()
                : Array.Empty<PluginState>();
            _pluginIds = plugins.Select(p => p.Id).ToArray();

            MetricMessage[] metrics = _model.GetMetrics();
            var lines = new List<string>();
            var tones = new List<UiTone>();
            if (plugins.Length == 0)
            {
                lines.Add("(no plugins cargados)");
                tones.Add(UiTone.Muted);
            }
            else
            {
                foreach (PluginState plugin in plugins)
                {
                    int metricCount = metrics.Count(m => string.Equals(m.Scope, plugin.Id, StringComparison.OrdinalIgnoreCase));
                    lines.Add((plugin.Errors > 0 ? "x " : "o ") + plugin.Id.PadRight(22) +
                        " eventos " + plugin.Events.ToString(CultureInfo.InvariantCulture).PadLeft(6) +
                        "  errores " + plugin.Errors + "  metricas " + metricCount);
                    tones.Add(plugin.Errors > 0 ? UiTone.Error : UiTone.Default);
                }
            }

            int desired = 0;
            if (!string.IsNullOrEmpty(_selectedPluginId))
            {
                int found = Array.FindIndex(_pluginIds, id =>
                    string.Equals(id, _selectedPluginId, StringComparison.OrdinalIgnoreCase));
                if (found >= 0)
                    desired = found;
            }
            if (desired >= _pluginIds.Length)
                desired = 0;
            _pluginsList.SetLines(lines, tones);
            if (_pluginIds.Length > 0)
            {
                _pluginsList.SelectedIndex = desired;
                _selectedPluginId = _pluginIds[desired];
            }
            RefreshPluginDetail();

            if (state != null && state.PluginsSummary != null)
            {
                _pluginsList.View.Title = "total " + state.PluginsSummary.Count +
                    " · eventos " + state.PluginsSummary.Events + " · errores " + state.PluginsSummary.Errors;
            }
        }

        private void RefreshPluginDetail()
        {
            var lines = new List<string>();
            var tones = new List<UiTone>();
            if (string.IsNullOrEmpty(_selectedPluginId))
            {
                lines.Add("(selecciona un plugin)");
                tones.Add(UiTone.Muted);
                _pluginsDetailList.SetLines(lines, tones);
                return;
            }

            PluginState plugin = null;
            StateMessage state = _model.State;
            if (state != null && state.Plugins != null)
                plugin = state.Plugins.FirstOrDefault(p =>
                    string.Equals(p.Id, _selectedPluginId, StringComparison.OrdinalIgnoreCase));

            lines.Add("Plugin " + _selectedPluginId +
                (plugin != null ? "  ·  eventos " + plugin.Events + "  ·  errores " + plugin.Errors : string.Empty));
            tones.Add(plugin != null && plugin.Errors > 0 ? UiTone.Error : UiTone.Accent);

            MetricMessage[] metrics = _model.GetMetrics().Where(m =>
                string.Equals(m.Scope, _selectedPluginId, StringComparison.OrdinalIgnoreCase)).ToArray();
            PluginCommandInfo[] commands = _model.GetCommands().Where(c =>
                c.Name.StartsWith(_selectedPluginId + ".", StringComparison.OrdinalIgnoreCase)).ToArray();
            foreach (PluginCommandInfo command in commands)
            {
                lines.Add("  comando: " + command.Name + " - " + command.Summary +
                    (command.Mutation ? " [mutacion]" : string.Empty));
                tones.Add(UiTone.Default);
            }
            if (metrics.Length == 0)
            {
                lines.Add("  metricas: (ninguna; publica con DevConsole.PublishMetric(\"" + _selectedPluginId + "/clave\", valor))");
                tones.Add(UiTone.Muted);
            }
            else
            {
                foreach (MetricMessage metric in metrics)
                {
                    string spark = _model.GetMetricSparkline(metric.Scope, metric.Key, _unicode);
                    lines.Add("  " + TextFormatting.FormatMetric(metric.Scope, metric.Key, metric.ValueText,
                        metric.Unit, metric.UpdatedUtc) + (spark.Length > 0 ? "  " + spark : string.Empty));
                    tones.Add(UiTone.Info);
                }
            }
            HistoryQueryResult errors = _model.History.Query(new HistoryFilter
            {
                Level = LevelFilter.ErrorsOnly,
                Source = _selectedPluginId
            }, 3);
            foreach (HistoryEntry entry in errors.Entries)
            {
                lines.Add("  " + TextFormatting.FormatLine(entry));
                tones.Add(UiTone.Error);
            }
            _pluginsDetailList.SetLines(lines, tones);
        }

        #endregion

        #region Entities

        private void BuildEntities()
        {
            _entitiesView = NewSectionView(_theme);

            var hint = new Label
            {
                X = Pos.Absolute(0),
                Y = Pos.Absolute(0),
                Width = Dim.Fill(),
                Height = Dim.Absolute(1),
                Text = " Consultas: player | nearest ped|car|object | ped <handle> | car <handle> | object <handle>  (Enter ejecuta, ↑↓ historial)"
            };
            hint.SetScheme(_theme.HeaderScheme);
            _entitiesView.Add(hint);

            var prompt = new Label
            {
                X = Pos.Absolute(0),
                Y = Pos.Absolute(1),
                Width = Dim.Absolute(2),
                Height = Dim.Absolute(1),
                Text = "> "
            };
            prompt.SetScheme(_theme.PanelScheme);
            _entitiesView.Add(prompt);

            _entityInput = new TextField
            {
                X = Pos.Absolute(2),
                Y = Pos.Absolute(1),
                Width = Dim.Fill(Dim.Absolute(2)),
                Height = Dim.Absolute(1),
                Text = string.Empty
            };
            _entityInput.SetScheme(_theme.InputScheme);
            _entityInput.KeyDown += OnEntityInputKeyDown;
            _entitiesView.Add(_entityInput);

            _entitiesOutput = new UiListView(_theme, _theme.ListScheme);
            _entitiesOutput.View.X = 0;
            _entitiesOutput.View.Y = 2;
            _entitiesOutput.View.Width = Dim.Fill();
            _entitiesOutput.View.Height = Dim.Fill(Dim.Absolute(2));
            _entitiesView.Add(_entitiesOutput.View);

            _entityLines.Add("Inspector de entidades (solo lectura).");
            _entityLines.Add("  Escribe 'nearest ped', 'nearest car', 'nearest object', 'ped 77', 'car 769', 'object 12' o 'player'.");
            _entityLines.Add("  Las acciones que cambian el juego se ejecutan desde Comandos con confirmacion.");
            foreach (string line in _entityLines)
                _entityTones.Add(UiTone.Muted);
            _entitiesOutput.SetLines(_entityLines, _entityTones);
        }

        private void OnEntityInputKeyDown(object sender, Key key)
        {
            if (key.KeyCode == KeyCode.Enter)
            {
                key.Handled = true;
                SubmitEntityQuery();
            }
            else if (key.KeyCode == KeyCode.CursorUp)
            {
                key.Handled = true;
                NavigateHistory(_entityHistory, ref _entityHistoryIndex, -1, _entityInput);
            }
            else if (key.KeyCode == KeyCode.CursorDown)
            {
                key.Handled = true;
                NavigateHistory(_entityHistory, ref _entityHistoryIndex, 1, _entityInput);
            }
        }

        private void SubmitEntityQuery()
        {
            string line = (_entityInput.Text ?? string.Empty).Trim();
            if (line.Length == 0)
                return;
            _entityInput.Text = string.Empty;
            _entityHistory.Add(line);
            _entityHistoryIndex = _entityHistory.Count;

            ParsedCommand parsed;
            string error;
            if (!CommandLineParser.TryParse(line, out parsed, out error))
            {
                AppendEntityOutput("ERROR: " + error, UiTone.Error);
                RefreshEntities();
                return;
            }
            if (parsed.IsEmpty)
                return;

            string[] args;
            if (string.Equals(parsed.Name, "inspect", StringComparison.OrdinalIgnoreCase))
                args = parsed.Args;
            else
            {
                args = new string[parsed.Args.Length + 1];
                args[0] = parsed.Name;
                Array.Copy(parsed.Args, 0, args, 1, parsed.Args.Length);
            }

            string echo = "> inspect " + string.Join(" ", args);
            AppendEntityOutput(echo, UiTone.Accent);
            RefreshEntities();

            string id;
            if (!_model.TrySendCommand("inspect", args, false, "entities",
                TimeSpan.FromSeconds(5), out id, out error))
            {
                AppendEntityOutput("ERROR: " + (error ?? "not connected"), UiTone.Error);
                RefreshEntities();
            }
        }

        private void AppendEntityOutput(string text, UiTone tone)
        {
            if (text == null)
                return;
            foreach (string part in text.Replace("\r\n", "\n").Split('\n'))
            {
                _entityLines.Add(part);
                _entityTones.Add(tone);
            }
            while (_entityLines.Count > 1000)
            {
                _entityLines.RemoveAt(0);
                _entityTones.RemoveAt(0);
            }
            _entitiesOutputDirty = true;
        }

        private bool _entitiesOutputDirty;

        private void RefreshEntities()
        {
            if (!_entitiesOutputDirty)
                return;
            _entitiesOutputDirty = false;
            _entitiesOutput.SetLines(_entityLines, _entityTones);
            if (_entityLines.Count > 0)
                _entitiesOutput.SelectedIndex = _entityLines.Count - 1;
        }

        private void NavigateHistory(List<string> history, ref int index, int delta, TextField input)
        {
            if (history.Count == 0)
                return;
            if (index == -1 || index > history.Count)
                index = history.Count;
            int next = index + delta;
            if (next < 0) next = 0;
            if (next > history.Count) next = history.Count;
            index = next;
            input.Text = index >= history.Count ? string.Empty : history[index];
        }

        private void AppendInspectorResult(string name, CommandResultMessage result)
        {
            _inspectorCommandLines.Add("> " + name);
            _inspectorCommandTones.Add(UiTone.Accent);
            if (result.Ok)
            {
                if (result.Lines != null)
                {
                    foreach (string line in result.Lines)
                    {
                        _inspectorCommandLines.Add(line ?? string.Empty);
                        _inspectorCommandTones.Add(UiTone.Default);
                    }
                }
            }
            else
            {
                _inspectorCommandLines.Add("ERROR: " + (result.Error ?? "failed"));
                _inspectorCommandTones.Add(UiTone.Error);
            }
            while (_inspectorCommandLines.Count > 2000)
            {
                _inspectorCommandLines.RemoveAt(0);
                _inspectorCommandTones.RemoveAt(0);
            }
        }

        #endregion

        #region Commands

        private void BuildCommands()
        {
            _commandsView = NewSectionView(_theme);

            _commandsOutput = new UiListView(_theme, _theme.ListScheme);
            _commandsOutput.View.X = 0;
            _commandsOutput.View.Y = 0;
            _commandsOutput.View.Width = Dim.Fill();
            _commandsOutput.View.Height = Dim.Fill(Dim.Absolute(2));
            _commandsView.Add(_commandsOutput.View);

            var hint = new Label
            {
                X = Pos.Absolute(0),
                Y = Pos.AnchorEnd(2),
                Width = Dim.Fill(),
                Height = Dim.Absolute(1),
                Text = " Enter envia · Tab completa · ↑↓ historial · help para la lista · F8 confirma mutaciones"
            };
            hint.SetScheme(_theme.FooterScheme);
            _commandsView.Add(hint);

            var prompt = new Label
            {
                X = Pos.Absolute(0),
                Y = Pos.AnchorEnd(1),
                Width = Dim.Absolute(2),
                Height = Dim.Absolute(1),
                Text = "> "
            };
            prompt.SetScheme(_theme.PanelScheme);
            _commandsView.Add(prompt);

            _commandInput = new TextField
            {
                X = Pos.Absolute(2),
                Y = Pos.AnchorEnd(1),
                Width = Dim.Fill(Dim.Absolute(2)),
                Height = Dim.Absolute(1),
                Text = string.Empty
            };
            _commandInput.SetScheme(_theme.InputScheme);
            _commandInput.KeyDown += OnCommandInputKeyDown;
            _commandsView.Add(_commandInput);

            AppendCommandOutput("DevConsole listo. Escribe 'help' para ver comandos; Ctrl+K enfoca esta linea.", UiTone.Muted);
            AppendCommandOutput("Los comandos se ejecutan en el hilo del juego; las mutaciones piden confirmacion (F8).", UiTone.Muted);
            _commandsOutputDirty = true;
        }

        private void OnCommandInputKeyDown(object sender, Key key)
        {
            if (key.KeyCode == KeyCode.Enter)
            {
                key.Handled = true;
                string line = _commandInput.Text ?? string.Empty;
                _commandInput.Text = string.Empty;
                _completionBase = null;
                _completionIndex = 0;
                SubmitCommandLine(line);
            }
            else if (key.KeyCode == KeyCode.CursorUp)
            {
                key.Handled = true;
                NavigateHistory(_commandHistory, ref _commandHistoryIndex, -1, _commandInput);
            }
            else if (key.KeyCode == KeyCode.CursorDown)
            {
                key.Handled = true;
                NavigateHistory(_commandHistory, ref _commandHistoryIndex, 1, _commandInput);
            }
            else if (key.KeyCode == KeyCode.Tab)
            {
                key.Handled = true;
                CompleteCommandInput();
            }
        }

        private void CompleteCommandInput()
        {
            string input = _commandInput.Text ?? string.Empty;
            if (_completionBase == null)
            {
                _completionBase = input;
                _completionIndex = 0;
            }
            string[] macros = _macros.Names;
            string[] matches = CommandCatalog.Complete(_completionBase, _model.GetCommandNames(), macros);
            if (matches.Length == 0)
            {
                _commandInput.Text = input;
                _completionBase = null;
                return;
            }
            string completed = CommandCatalog.ApplyCompletion(_completionBase, _model.GetCommandNames(),
                _completionIndex % matches.Length, macros);
            _commandInput.Text = completed;
            _commandInput.InsertionPoint = completed.Length;
            _completionIndex++;
        }

        private void SubmitCommandLine(string rawLine)
        {
            string line = (rawLine ?? string.Empty).Trim();
            if (line.Length == 0)
                return;

            _commandHistory.Add(line);
            _commandHistoryIndex = _commandHistory.Count;
            AppendCommandOutput("> " + line, UiTone.Accent);

            if (line.StartsWith("@", StringComparison.Ordinal))
            {
                ExpandAtMacro(line);
                return;
            }
            ExecuteCommandLine(line);
        }

        private void ExecuteCommandLine(string line)
        {
            line = (line ?? string.Empty).Trim();
            if (line.Length == 0)
                return;

            ParsedCommand command;
            string error;
            string evalExpression;
            if (CommandCatalog.TryGetEvalExpression(line, out evalExpression))
            {
                // The C# expression is kept verbatim (quotes and spacing included): the shell
                // tokenizer would strip the quotes a C# string literal needs.
                command = new ParsedCommand
                {
                    Name = "eval",
                    Raw = line,
                    Args = evalExpression.Length == 0 ? Array.Empty<string>() : new[] { evalExpression }
                };
            }
            else if (!CommandLineParser.TryParse(line, out command, out error))
            {
                AppendCommandOutput("ERROR: " + error, UiTone.Error);
                RefreshCommandsOutput();
                return;
            }
            if (command.IsEmpty)
            {
                RefreshCommandsOutput();
                return;
            }

            if (TryHandleLocalCommand(command, line, line))
                return;

            if (string.Equals(command.Name, "help", StringComparison.OrdinalIgnoreCase))
            {
                if (command.Args.Length > 1)
                    AppendCommandOutput("ERROR: usage: help [comando]", UiTone.Error);
                else
                    AppendTextLines(CommandCatalog.FormatHelp(command.Args.Length == 1 ? command.Args[0] : null),
                        UiTone.Default);
                RefreshCommandsOutput();
                return;
            }

            if (string.Equals(command.Name, "clear", StringComparison.OrdinalIgnoreCase))
            {
                if (command.Args.Length > 0)
                {
                    AppendCommandOutput("ERROR: usage: clear", UiTone.Error);
                }
                else
                {
                    _model.History.Clear();
                    _commandLines.Clear();
                    _commandTones.Clear();
                    AppendCommandOutput("Vista de eventos limpiada (el log del juego no se toca).", UiTone.Muted);
                }
                RefreshCommandsOutput();
                return;
            }

            if (!CommandCatalog.TryValidate(command, out error))
            {
                AppendCommandOutput("ERROR: " + error, UiTone.Error);
                RefreshCommandsOutput();
                return;
            }

            string policyRefusal = _model.GetCommandPolicyRefusal(command.Name);
            if (policyRefusal != null)
            {
                AppendCommandOutput("ERROR: " + policyRefusal, UiTone.Error);
                RefreshCommandsOutput();
                return;
            }

            if (CommandCatalog.IsMutation(command.Name) || _model.IsMutationCommand(command.Name))
            {
                if (string.Equals(command.Name, "eval", StringComparison.OrdinalIgnoreCase))
                {
                    if (!_model.IsReplay && _model.Hello != null && !_model.EvalEnabled)
                    {
                        AppendCommandOutput("ERROR: eval esta deshabilitado en el host (opt-in). Arranca el juego con GTABRIDGE_DEVCONSOLE_EVAL=1; ejecuta C# arbitrario con los privilegios del usuario.", UiTone.Error);
                        RefreshCommandsOutput();
                        return;
                    }
                    _pendingMutation = command;
                    _pendingMutationText = line;
                    AppendCommandOutput("AVISO DE SEGURIDAD: eval compila y ejecuta C# arbitrario en el proceso del juego con tus privilegios. Solo con opt-in (GTABRIDGE_DEVCONSOLE_EVAL=1).", UiTone.Warn);
                    AppendCommandOutput("EVAL C# pendiente: " + line + "  -> pulsa F8 para confirmar o Esc para cancelar.", UiTone.Warn);
                    RefreshCommandsOutput();
                    UpdateFooter();
                    return;
                }
                _pendingMutation = command;
                _pendingMutationText = line;
                AppendCommandOutput("MUTACION pendiente: " + line + "  -> pulsa F8 para confirmar o Esc para cancelar.", UiTone.Warn);
                RefreshCommandsOutput();
                UpdateFooter();
                return;
            }

            CommandSpec spec = CommandCatalog.Find(command.Name);
            if (spec != null && spec.LocalOnly)
            {
                AppendCommandOutput("ERROR: comando local no manejado: " + command.Name, UiTone.Error);
                RefreshCommandsOutput();
                return;
            }

            SendUserCommand(command, false);
            RefreshCommandsOutput();
        }

        private void SendUserCommand(ParsedCommand command, bool confirmed)
        {
            string id;
            string error;
            TimeSpan timeout = string.Equals(command.Name, "eval", StringComparison.OrdinalIgnoreCase)
                ? TimeSpan.FromSeconds(20)
                : TimeSpan.FromSeconds(5);
            if (!_model.TrySendCommand(command.Name, command.Args, confirmed, "commands",
                timeout, out id, out error))
            {
                AppendCommandOutput("ERROR: " + (error ?? "not connected"), UiTone.Error);
                return;
            }
            _lastCommandStatus = "enviado " + command.Name + " (" + id + ")";
            SetStatus(string.Equals(command.Name, "eval", StringComparison.OrdinalIgnoreCase)
                ? "Compilando y ejecutando eval C# (opt-in)..."
                : "Ejecutando " + command.Name + "...", UiTone.Info);
        }

        private void ConfirmPendingMutation()
        {
            if (_pendingMutation == null)
                return;
            ParsedCommand command = _pendingMutation;
            string line = _pendingMutationText;
            _pendingMutation = null;
            _pendingMutationText = null;
            AppendCommandOutput("> " + line + "  [confirmado]", UiTone.Warn);
            SendUserCommand(command, true);
            RefreshCommandsOutput();
            UpdateFooter();
        }

        private void CancelPendingMutation()
        {
            if (_pendingMutation == null)
                return;
            AppendCommandOutput("Cancelado: " + _pendingMutationText, UiTone.Muted);
            _pendingMutation = null;
            _pendingMutationText = null;
            RefreshCommandsOutput();
            UpdateFooter();
            SetStatus("Mutacion cancelada", UiTone.Muted);
        }

        private void ShowCommandsInput()
        {
            if (_helpVisible)
                CloseHelp();
            if (_currentSection != Section.Commands)
                SelectSection(Section.Commands, false);
            _commandInput.SetFocus();
        }

        private void AppendCommandOutput(string text, UiTone tone)
        {
            if (text == null)
                return;
            foreach (string part in text.Replace("\r\n", "\n").Split('\n'))
            {
                _commandLines.Add(part);
                _commandTones.Add(tone);
            }
            while (_commandLines.Count > 3000)
            {
                _commandLines.RemoveAt(0);
                _commandTones.RemoveAt(0);
            }
            _commandsOutputDirty = true;
        }

        private void AppendTextLines(string text, UiTone tone)
        {
            if (text == null)
                return;
            foreach (string part in text.Replace("\r\n", "\n").Split('\n'))
                AppendCommandOutput(part, tone);
        }

        private void RefreshCommandsOutput()
        {
            if (_commandsOutputDirty)
            {
                _commandsOutputDirty = false;
                _commandsOutput.SetLines(_commandLines, _commandTones);
                if (_commandLines.Count > 0)
                    _commandsOutput.SelectedIndex = _commandLines.Count - 1;
            }
        }

        #endregion

        #region Inspector

        private void BuildInspector()
        {
            _inspectorView = NewSectionView(_theme);

            _inspectorList = new UiListView(_theme, _theme.ListScheme);
            _inspectorList.View.X = 0;
            _inspectorList.View.Y = 0;
            _inspectorList.View.Width = Dim.Fill();
            _inspectorList.View.Height = Dim.Fill(Dim.Absolute(2));
            _inspectorView.Add(_inspectorList.View);

            var hint = new Label
            {
                X = Pos.Absolute(0),
                Y = Pos.AnchorEnd(2),
                Width = Dim.Fill(),
                Height = Dim.Absolute(1),
                Text = " Inspector: env · hooks · metrics · snapshot [ruta]  (Enter ejecuta; solo lectura)"
            };
            hint.SetScheme(_theme.FooterScheme);
            _inspectorView.Add(hint);

            var prompt = new Label
            {
                X = Pos.Absolute(0),
                Y = Pos.AnchorEnd(1),
                Width = Dim.Absolute(10),
                Height = Dim.Absolute(1),
                Text = "Inspector:"
            };
            prompt.SetScheme(_theme.PanelScheme);
            _inspectorView.Add(prompt);

            _inspectorInput = new TextField
            {
                X = Pos.Absolute(10),
                Y = Pos.AnchorEnd(1),
                Width = Dim.Fill(Dim.Absolute(10)),
                Height = Dim.Absolute(1),
                Text = string.Empty
            };
            _inspectorInput.SetScheme(_theme.InputScheme);
            _inspectorInput.KeyDown += OnInspectorInputKeyDown;
            _inspectorView.Add(_inspectorInput);
        }

        private void OnInspectorInputKeyDown(object sender, Key key)
        {
            if (key.KeyCode == KeyCode.Enter)
            {
                key.Handled = true;
                string line = (_inspectorInput.Text ?? string.Empty).Trim();
                _inspectorInput.Text = string.Empty;
                if (line.Length == 0)
                    return;
                SubmitInspectorCommand(line);
            }
            else if (key.KeyCode == KeyCode.CursorUp)
            {
                key.Handled = true;
                NavigateHistory(_inspectorHistory, ref _inspectorHistoryIndex, -1, _inspectorInput);
            }
            else if (key.KeyCode == KeyCode.CursorDown)
            {
                key.Handled = true;
                NavigateHistory(_inspectorHistory, ref _inspectorHistoryIndex, 1, _inspectorInput);
            }
        }

        private void SubmitInspectorCommand(string line)
        {
            ParsedCommand command;
            string error;
            if (!CommandLineParser.TryParse(line, out command, out error) || command.IsEmpty)
            {
                SetStatus("Inspector: " + (error ?? "empty command"), UiTone.Error);
                return;
            }
            if (CommandCatalog.IsMutation(command.Name))
            {
                _inspectorCommandLines.Add("ERROR: las mutaciones se ejecutan desde Comandos con confirmacion (F8).");
                _inspectorCommandTones.Add(UiTone.Error);
                RefreshInspector();
                return;
            }
            _inspectorHistory.Add(line);
            _inspectorHistoryIndex = _inspectorHistory.Count;
            SendInspectorCommand(command.Name, command.Args, command.Name + " " + string.Join(" ", command.Args));
        }

        private void SendInspectorCommand(string name, string[] args, string label)
        {
            string id;
            string error;
            if (!_model.TrySendCommand(name, args, false, "inspector",
                TimeSpan.FromSeconds(5), out id, out error))
            {
                _inspectorCommandLines.Add("> " + label);
                _inspectorCommandTones.Add(UiTone.Accent);
                _inspectorCommandLines.Add("ERROR: " + (error ?? "not connected"));
                _inspectorCommandTones.Add(UiTone.Error);
                RefreshInspector();
            }
            else
            {
                _inspectorCommandLines.Add("> " + label + " (enviado)");
                _inspectorCommandTones.Add(UiTone.Accent);
                RefreshInspector();
            }
        }

        private void RequestInspectorInfo()
        {
            HelloMessage hello = _model.Hello;
            string sessionId = hello != null ? hello.SessionId : string.Empty;
            if (_inspectorRequested && string.Equals(_inspectorSessionId, sessionId, StringComparison.Ordinal))
                return;
            _inspectorRequested = true;
            _inspectorSessionId = sessionId;
            _inspectorCommandLines.Clear();
            _inspectorCommandTones.Clear();
            if (!_model.IsConnected || _model.IsReplay)
                return;
            SendInspectorCommand("env", Array.Empty<string>(), "env");
            SendInspectorCommand("hooks", Array.Empty<string>(), "hooks");
        }

        private void RefreshInspector()
        {
            if (_inspectorRequested)
            {
                HelloMessage hello = _model.Hello;
                string sessionId = hello != null ? hello.SessionId : string.Empty;
                if (!string.Equals(sessionId, _inspectorSessionId, StringComparison.Ordinal))
                    RequestInspectorInfo();
            }

            var lines = new List<string>();
            var tones = new List<UiTone>();
            Action<string, UiTone> add = (text, tone) =>
            {
                lines.Add(text);
                tones.Add(tone);
            };

            HelloMessage h = _model.Hello;
            ConnectionState conn = _model.ConnectionState;
            add("SESION Y ENTORNO", UiTone.Accent);
            if (_model.IsReplay)
            {
                add("  visor: GTABridge DevConsole " + ViewerVersion + "  ·  REPLAY " + _model.ReplayPath, UiTone.Default);
                add("  modo: solo lectura (los comandos al juego estan deshabilitados)", UiTone.Muted);
            }
            else
            {
                add("  visor: GTABridge DevConsole " + ViewerVersion + "  ·  " +
                    (_model.IsRemote ? "TLS " : "pipe ") + _model.PipeName +
                    (string.IsNullOrEmpty(_model.RecordPath) ? string.Empty : "  ·  grabando " + _model.RecordedCount + " lineas en " + _model.RecordPath),
                    UiTone.Default);
            }
            add("  conexion: " + (_model.IsReplay ? "REPLAY (solo lectura)" : conn.ToString()) + "  ·  " + (string.IsNullOrEmpty(_model.ConnectionError) ? "sin error" : _model.ConnectionError) +
                "  ·  reconexiones " + _model.ReconnectCount + "  ·  gaps " + _model.GapCount +
                "  ·  parseErrors " + _model.ParseErrorCount, UiTone.Default);
            if (h != null)
            {
                add("  hello: protocol " + h.Protocol + "  ·  sdk " + h.SdkVersion + "  ·  " + h.GameVersion +
                    "  ·  pid " + h.Pid + "  ·  inicio " + h.StartedUtc, UiTone.Default);
                add("  capacidades: " + string.Join(", ", h.Capabilities) +
                    "  ·  stateHz " + h.StateHz + "  ·  ring " + h.RingCapacity +
                    "  ·  transporte " + (h.IsRemote ? "tls/" + _model.RemotePolicy : "pipe"), UiTone.Muted);
            }
            add("", UiTone.Default);

            StateMessage state = _model.State;
            add("ESTADO ACTUAL", UiTone.Accent);
            if (state == null)
            {
                add("  (sin snapshot de estado todavia)", UiTone.Muted);
            }
            else
            {
                add("  gameState=" + state.GameState + "  uptimeMs=" + state.UptimeMs +
                    "  fps=" + FormatNullable(state.Fps, "0.0") +
                    "  frameMs=" + FormatNullable(state.FrameMs, "0.0"), UiTone.Default);
                if (state.Player != null)
                    add("  player: health=" + state.Player.Health.ToString("0.#", CultureInfo.InvariantCulture) +
                        " armour=" + state.Player.Armour.ToString("0.#", CultureInfo.InvariantCulture) +
                        " money=" + state.Player.Money + " wanted=" + state.Player.Wanted +
                        " weapon=" + state.Player.Weapon + " inCar=" + state.Player.InCar +
                        " vehicle=" + (state.Player.VehicleHandle.HasValue ? state.Player.VehicleHandle.Value.ToString(CultureInfo.InvariantCulture) : "null"),
                        UiTone.Default);
                if (state.World != null)
                    add("  world: zone=" + state.World.Zone + " weather=" + state.World.Weather +
                        " gameTimeMs=" + state.World.GameTimeMs, UiTone.Default);
                if (state.Mission != null)
                    add("  mission: active=" + state.Mission.Active + " name=" + state.Mission.Name, UiTone.Default);
                if (state.Plugins != null && state.Plugins.Count > 0)
                    add("  plugins: " + string.Join(", ", state.Plugins.Select(p =>
                        p.Id + "(" + p.Events + " ev/" + p.Errors + " err)")), UiTone.Default);
            }

            HistoryEntry selected = _model.SelectedEntry;
            if (selected != null)
            {
                add("", UiTone.Default);
                add("EVENTO SELECCIONADO", UiTone.Accent);
                add("  " + TextFormatting.FormatLine(selected), TextFormatting.ToneOf(selected));
            }

            if (_inspectorCommandLines.Count > 0)
            {
                add("", UiTone.Default);
                add("RESULTADOS DE COMANDOS (env / hooks / snapshot)", UiTone.Accent);
                for (int i = 0; i < _inspectorCommandLines.Count; i++)
                    add(_inspectorCommandLines[i], i < _inspectorCommandTones.Count ? _inspectorCommandTones[i] : UiTone.Default);
            }
            else
            {
                add("", UiTone.Default);
                add("  al entrar en Inspector se piden 'env' y 'hooks' al juego;", UiTone.Muted);
                add("  escribe 'snapshot ruta' o 'snapshot' en la linea inferior para exportar la sesion.", UiTone.Muted);
            }

            _inspectorList.SetLines(lines, tones);
            if (lines.Count > 0)
                _inspectorList.SelectedIndex = Math.Min(lines.Count - 1, _inspectorList.SelectedIndex < 0 ? 0 : _inspectorList.SelectedIndex);
        }

        private static string FormatNullable(double? value, string format)
        {
            return value.HasValue ? value.Value.ToString(format, CultureInfo.InvariantCulture) : "null";
        }

        #endregion

        #region Help

        private void BuildHelp()
        {
            _helpView = NewSectionView(_theme);
            _helpList = new UiListView(_theme, _theme.ListScheme);
            _helpList.View.X = 0;
            _helpList.View.Y = 0;
            _helpList.View.Width = Dim.Fill();
            _helpList.View.Height = Dim.Fill();
            _helpView.Add(_helpList.View);
            _helpView.Visible = false;
        }

        private void RefreshHelp()
        {
            var lines = new List<string>();
            var tones = new List<UiTone>();
            Action<string, UiTone> add = (text, tone) =>
            {
                lines.Add(text);
                tones.Add(tone);
            };
            add("GTABridge DevConsole " + ViewerVersion + " - Herramienta de desarrollo externa", UiTone.Accent);
            add("", UiTone.Default);
            add("NAVEGACION (lista izquierda, flechas / raton)", UiTone.Accent);
            add("  Dashboard   estado de la sesion, jugador, plugins y metricas", UiTone.Default);
            add("  Eventos     feed en vivo con filtros, pausa y detalle", UiTone.Default);
            add("  Plugins     plugins cargados, eventos/errores y metricas", UiTone.Default);
            add("  Paneles     paneles de solo lectura aportados por plugins (DevConsole.RegisterPanel)", UiTone.Default);
            add("  Artefactos  crashes en logs, capturas y ficheros publicados (Enter/Ctrl+O abre)", UiTone.Default);
            add("  Entidades   inspector read-only: jugador, nearest ped/car/object, handles", UiTone.Default);
            add("  Comandos    REPL con historial, Tab de autocompletado y ayuda", UiTone.Default);
            add("  Inspector   sesion, estado, env, hooks y snapshot", UiTone.Default);
            add("  Errores     acceso directo a Eventos filtrado por Error", UiTone.Default);
            add("", UiTone.Default);
            add("TECLAS", UiTone.Accent);
            add("  F1  Ayuda                 F2  Seguir/pausar auto-scroll de Eventos", UiTone.Default);
            add("  F3  Filtro errores        F4  Ciclo de filtro por plugin", UiTone.Default);
            add("  F8  Confirmar mutacion    Esc cancela confirmacion / vuelve al foco", UiTone.Default);
            add("  Ctrl+K  Ir a Comandos     Ctrl+E  Exportar HTML de la sesion", UiTone.Default);
            add("  Ctrl+O  Abrir artefacto/enlace del evento seleccionado (solo tipos permitidos)", UiTone.Default);
            add("  Tab  Foco entre paneles   Q  Salir (Ctrl+Q siempre sale)", UiTone.Default);
            add("  Enter  Ejecuta comando / abre detalle en listas", UiTone.Default);
            add("", UiTone.Default);
            add("SESION (CLI / comandos locales)", UiTone.Accent);
            add("  --record <archivo>  graba el protocolo NDJSON de la sesion en vivo", UiTone.Default);
            add("  --replay <archivo>  abre una grabacion en modo solo lectura", UiTone.Default);
            add("  --connect <h:p> --fingerprint <sha256> --token <secreto>  adjunta remoto por TLS", UiTone.Default);
            add("  remoto: observe (solo lectura, por defecto) / control (mutaciones F8) / full (eval si opt-in);", UiTone.Default);
            add("      el host impone la politica (GTABRIDGE_DEVCONSOLE_REMOTE); el token va en GTABRIDGE_DEVCONSOLE_TOKEN", UiTone.Muted);
            add("  --generate-token    imprime un token aleatorio de 32 bytes (usar en host y visor)", UiTone.Default);
            add("  export [html|text] [ruta]  exporta la timeline (Ctrl+E = HTML por defecto)", UiTone.Default);
            add("  macro <nombre> = <comando...>, macros, run <nombre>, @<nombre>, unmacro <nombre>", UiTone.Default);
            add("  artifacts lista crashes/capturas; open [indice|ruta] abre un artefacto permitido", UiTone.Default);
            add("  eval <expresion C#>  opt-in del host (GTABRIDGE_DEVCONSOLE_EVAL=1); requiere F8 y ejecuta", UiTone.Warn);
            add("      C# arbitrario con tus privilegios; una sola expresion, sin IO/reflection/threads", UiTone.Warn);
            add("", UiTone.Default);
            add("COMANDOS", UiTone.Accent);
            foreach (string line in CommandCatalog.FormatHelp().Split('\n'))
                add("  " + line.TrimEnd(), UiTone.Default);
            add("", UiTone.Default);
            add("Los comandos se ejecutan en el hilo del juego via named pipe local;", UiTone.Muted);
            add("si el visor se cierra o la partida no esta, el juego sigue igual (fallback interno).", UiTone.Muted);

            _helpList.SetLines(lines, tones);
        }

        #endregion
    }
}
