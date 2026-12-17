using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using GTABridge.Studio.Core;

namespace GTABridge.Studio
{
    /// <summary>
    /// "Game" tab: deployed plugins (enable/disable by renaming to .disabled) and the tail
    /// of the latest <c>gtabridge-*.log</c> with a session summary and error/AV highlighting.
    /// </summary>
    internal sealed class GameTabControl : UserControl
    {
        private readonly Timer _timer;
        private readonly ToolTip _toolTip = new ToolTip();

        private ListView _plugins;
        private RichTextBox _log;
        private CheckBox _follow;
        private Button _toggle;
        private Button _refresh;
        private Button _openGame;
        private Button _openLogs;
        private Button _devConsole;
        private Label _folder;
        private Label _summary;
        private Label _notice;

        private GameLocation _game;
        private string _pluginsFolder;
        private string _logPath;
        private long _logOffset;
        private string _pendingLine = string.Empty;
        private int _summaryTicks;

        public GameTabControl()
        {
            BuildUi();
            _timer = new Timer { Interval = 800 };
            _timer.Tick += (s, e) => OnTick();
            _timer.Start();
            VisibleChanged += (s, e) =>
            {
                if (Visible)
                    RefreshAll();
            };
        }

        /// <summary>Game or plugins folder. Accepts both, like GameInstall.Resolve.</summary>
        public void SetPluginsFolder(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder))
            {
                ShowNoGame(null);
                return;
            }

            GameLocation game;
            try
            {
                game = GameInstall.Resolve(folder);
            }
            catch (StudioException ex)
            {
                ShowNoGame(ex.Message);
                return;
            }

            bool changed = _game == null
                || !string.Equals(_pluginsFolder, game.PluginsFolder, StringComparison.OrdinalIgnoreCase);

            _game = game;
            _pluginsFolder = game.PluginsFolder;
            _folder.ForeColor = SystemColors.ControlText;
            _folder.Text = Strings.GameFolderPrefix + game.GameRoot;
            _toolTip.SetToolTip(_folder, Strings.PluginsFolderPrefix + game.PluginsFolder);
            SetGameEnabled(true);

            if (changed)
                ResetLogView();

            RefreshPlugins();
            if (changed)
                LoadLatestLog();
            else
                UpdateSummary();
        }

        public void RefreshAll()
        {
            if (_pluginsFolder == null)
                return;

            RefreshPlugins();
            LoadLatestLog();
        }

        private void BuildUi()
        {
            Dock = DockStyle.Fill;
            Font = new Font("Segoe UI", 9f);

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(8, 6, 8, 6)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 45f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 55f));

            var info = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, 0, 6)
            };
            info.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            info.RowStyles.Add(new RowStyle(SizeType.Absolute, 20f));
            info.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));

            _folder = new Label
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                AutoEllipsis = true,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            };
            _summary = new Label
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                AutoEllipsis = true,
                ForeColor = Color.DimGray,
                TextAlign = ContentAlignment.TopLeft
            };
            info.Controls.Add(_folder, 0, 0);
            info.Controls.Add(_summary, 0, 1);
            root.Controls.Add(info, 0, 0);

            var pluginPanel = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0) };
            _plugins = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                HideSelection = false,
                MultiSelect = false,
                BorderStyle = BorderStyle.FixedSingle,
                AccessibleName = "Plugins desplegados"
            };
            _plugins.Columns.Add(Strings.ColumnPlugin, 190);
            _plugins.Columns.Add(Strings.ColumnState, 100);
            _plugins.Columns.Add(Strings.ColumnSize, 90);
            _plugins.Columns.Add(Strings.ColumnModified, 150);
            _plugins.SelectedIndexChanged += (s, e) => UpdateToggleButton();

            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 36,
                WrapContents = false,
                Padding = new Padding(0, 2, 0, 2),
                Margin = new Padding(0)
            };
            _refresh = MakeButton(Strings.Refresh, OnRefresh);
            _toggle = MakeButton(Strings.EnableDisable, OnToggle);
            _openGame = MakeButton(Strings.OpenGameFolder, OnOpenGame);
            _openLogs = MakeButton(Strings.OpenLogs, OnOpenLogs);
            _devConsole = MakeButton(Strings.DevConsole, OnOpenDevConsole);
            buttons.Controls.Add(_refresh);
            buttons.Controls.Add(_toggle);
            buttons.Controls.Add(_openGame);
            buttons.Controls.Add(_openLogs);
            buttons.Controls.Add(_devConsole);

            _notice = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 22,
                AutoEllipsis = true,
                ForeColor = Color.DimGray,
                TextAlign = ContentAlignment.MiddleLeft
            };

            pluginPanel.Controls.Add(_plugins);
            pluginPanel.Controls.Add(_notice);
            pluginPanel.Controls.Add(buttons);
            root.Controls.Add(pluginPanel, 0, 1);

            var logPanel = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0) };
            var logBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 32,
                WrapContents = false,
                Padding = new Padding(0, 2, 0, 2),
                Margin = new Padding(0)
            };
            _follow = new CheckBox
            {
                Text = Strings.Follow,
                Checked = true,
                AutoSize = true,
                Padding = new Padding(4, 4, 14, 0)
            };
            _follow.CheckedChanged += (s, e) =>
            {
                if (_follow.Checked)
                    FollowLog();
            };
            logBar.Controls.Add(_follow);

            _log = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                WordWrap = false,
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(26, 26, 26),
                ForeColor = Color.Gainsboro,
                Font = new Font("Consolas", 9f),
                DetectUrls = false,
                AccessibleName = Localization.M("Log del SDK", "SDK log")
            };

            logPanel.Controls.Add(_log);
            logPanel.Controls.Add(logBar);
            root.Controls.Add(logPanel, 0, 2);

            Controls.Add(root);
            ShowNoGame(null);
        }

        private static Button MakeButton(string text, EventHandler handler)
        {
            var button = new Button
            {
                Text = text,
                AutoSize = true,
                Margin = new Padding(3, 2, 3, 2),
                Padding = new Padding(6, 2, 6, 2)
            };
            button.Click += handler;
            return button;
        }

        private void ShowNoGame(string extra)
        {
            _game = null;
            _pluginsFolder = null;
            _logPath = null;
            _logOffset = 0;
            _pendingLine = string.Empty;
            _folder.Text = string.IsNullOrWhiteSpace(extra) ? Strings.NoGame : extra;
            _folder.ForeColor = string.IsNullOrWhiteSpace(extra)
                ? SystemColors.ControlText
                : Color.Firebrick;
            _summary.Text = string.Empty;
            _notice.Text = string.Empty;
            _plugins.Items.Clear();
            ShowLogPlaceholder(Strings.NoLogs);
            SetGameEnabled(false);
        }

        private void SetGameEnabled(bool enabled)
        {
            _refresh.Enabled = enabled;
            _openGame.Enabled = enabled;
            _openLogs.Enabled = enabled;
            _devConsole.Enabled = enabled;
            _follow.Enabled = enabled;
            UpdateToggleButton();
        }

        private void UpdateToggleButton()
        {
            DeployedPlugin plugin = SelectedPlugin();
            _toggle.Enabled = _pluginsFolder != null && plugin != null;
            _toggle.Text = plugin == null
                ? Strings.EnableDisable
                : (plugin.Enabled ? Strings.Disable : Strings.Enable);
        }

        private DeployedPlugin SelectedPlugin()
        {
            return _plugins.SelectedItems.Count == 0
                ? null
                : _plugins.SelectedItems[0].Tag as DeployedPlugin;
        }

        private void RefreshPlugins()
        {
            if (_pluginsFolder == null)
                return;

            string selectedPath = SelectedPlugin() == null ? null : SelectedPlugin().FullPath;
            _plugins.BeginUpdate();
            try
            {
                _plugins.Items.Clear();

                System.Collections.Generic.IReadOnlyList<DeployedPlugin> plugins;
                try
                {
                    plugins = DeployedPlugins.Read(_pluginsFolder);
                }
                catch (StudioException ex)
                {
                    _notice.Text = ex.Message;
                    return;
                }

                foreach (DeployedPlugin plugin in plugins)
                {
                    var item = new ListViewItem(plugin.DisplayName);
                    item.SubItems.Add(plugin.Enabled ? Strings.PluginEnabled : Strings.PluginDisabled);
                    item.SubItems.Add(FormatSize(plugin.Size));
                    item.SubItems.Add(plugin.LastWriteUtc == DateTime.MinValue
                        ? "-"
                        : plugin.LastWriteUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"));
                    item.Tag = plugin;

                    if (!plugin.Enabled)
                        item.ForeColor = Color.Gray;

                    _plugins.Items.Add(item);

                    if (selectedPath != null && string.Equals(
                        plugin.FullPath, selectedPath, StringComparison.OrdinalIgnoreCase))
                    {
                        item.Selected = true;
                    }
                }

                _notice.Text = plugins.Count == 0 ? Strings.NoPlugins : Strings.OnlyCompiledPlugins;
            }
            finally
            {
                _plugins.EndUpdate();
                UpdateToggleButton();
            }
        }

        private void SelectPlugin(string fullPath)
        {
            foreach (ListViewItem item in _plugins.Items)
            {
                var plugin = item.Tag as DeployedPlugin;
                if (plugin != null && string.Equals(
                    plugin.FullPath, fullPath, StringComparison.OrdinalIgnoreCase))
                {
                    item.Selected = true;
                    item.Focused = true;
                    item.EnsureVisible();
                    return;
                }
            }
        }

        private void OnRefresh(object sender, EventArgs e)
        {
            RefreshAll();
        }

        private void OnToggle(object sender, EventArgs e)
        {
            DeployedPlugin plugin = SelectedPlugin();
            if (plugin == null)
                return;

            bool gameWasRunning = GameInstall.IsRunning();
            if (gameWasRunning)
            {
                DialogResult answer = MessageBox.Show(this, Strings.ToggleGameRunning,
                    Strings.ToggleGameRunningTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (answer != DialogResult.Yes)
                    return;

                GameInstall.CloseGame(TimeSpan.FromSeconds(5));
            }

            try
            {
                DeployedPlugin toggled = DeployedPlugins.Toggle(plugin);
                RefreshPlugins();
                SelectPlugin(toggled.FullPath);
                _notice.Text = toggled.DisplayName +
                    (toggled.Enabled ? Strings.ToggleOn : Strings.ToggleOff) +
                    (gameWasRunning ? Strings.ToggleGameClosed : Strings.ToggleApplyOnStart);
            }
            catch (StudioException ex)
            {
                MessageBox.Show(this, ex.Message, Strings.ToggleFailed,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnOpenGame(object sender, EventArgs e)
        {
            if (_game == null)
                return;

            try
            {
                EditorLauncher.OpenFolder(_game.GameRoot);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Strings.GameNotResolved + ex.Message, Strings.AppTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnOpenLogs(object sender, EventArgs e)
        {
            if (_pluginsFolder == null)
                return;

            string folder = GameLogs.LogsFolder(_pluginsFolder);
            if (!Directory.Exists(folder))
            {
                _notice.Text = Strings.NoLogsFolder;
                return;
            }

            try
            {
                EditorLauncher.OpenFolder(folder);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Strings.LogReadError + ex.Message, Strings.AppTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnOpenDevConsole(object sender, EventArgs e)
        {
            try
            {
                string gameRoot = _game != null
                    ? _game.GameRoot
                    : DevConsoleLauncher.FindRunningGameRoot();
                string executable = DevConsoleLauncher.FindExecutable(
                    null, gameRoot, AppDomain.CurrentDomain.BaseDirectory);
                DevConsoleLauncher.Launch(executable, DevConsoleLauncher.FindRunningGamePid());
                _notice.Text = Strings.DevConsoleOpened;
            }
            catch (StudioException ex)
            {
                MessageBox.Show(this, ex.Message, Strings.DevConsole,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Strings.DevConsole,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnTick()
        {
            if (!Visible || _pluginsFolder == null)
                return;

            if (_follow.Checked)
                FollowLog();

            _summaryTicks++;
            if (_summaryTicks >= 3)
            {
                _summaryTicks = 0;
                UpdateSummary();
            }
        }

        private void LoadLatestLog()
        {
            if (_pluginsFolder == null)
                return;

            string latest;
            try
            {
                latest = GameLogs.FindLatest(_pluginsFolder);
            }
            catch (StudioException ex)
            {
                _summary.Text = ex.Message;
                _summary.ForeColor = Color.Firebrick;
                return;
            }

            if (latest == null)
            {
                ResetLogView();
                return;
            }

            _logPath = latest;
            _pendingLine = string.Empty;
            try
            {
                string tail = GameLogs.ReadTail(latest);
                _log.Clear();
                AppendLogText(tail, true);
                _logOffset = new FileInfo(latest).Length;
            }
            catch (Exception ex) when (ex is StudioException || ex is IOException)
            {
                _summary.Text = Strings.LogReadError + ex.Message;
                _summary.ForeColor = Color.Firebrick;
                return;
            }

            UpdateSummary();
        }

        private void FollowLog()
        {
            if (_pluginsFolder == null)
                return;

            if (_logPath == null)
            {
                LoadLatestLog();
                return;
            }

            string latest = GameLogs.FindLatest(_pluginsFolder);
            if (latest == null)
            {
                ResetLogView();
                return;
            }

            if (!string.Equals(latest, _logPath, StringComparison.OrdinalIgnoreCase))
            {
                LoadLatestLog();
                return;
            }

            LogReadResult read;
            try
            {
                read = GameLogs.ReadNew(_logPath, _logOffset);
            }
            catch (StudioException ex)
            {
                _summary.Text = ex.Message;
                _summary.ForeColor = Color.Firebrick;
                return;
            }

            if (read.Reset)
            {
                LoadLatestLog();
                return;
            }

            if (read.Text.Length == 0)
                return;

            AppendLogText(read.Text, true);
            _logOffset = read.Offset;
        }

        private void AppendLogText(string text, bool scroll)
        {
            if (string.IsNullOrEmpty(text))
                return;

            bool wasAtBottom = _log.TextLength == 0
                || _log.SelectionStart >= _log.TextLength - 2;

            string combined = _pendingLine + text;
            _pendingLine = string.Empty;

            string[] lines = combined.Replace("\r\n", "\n").Split('\n');
            int count = lines.Length;
            if (!combined.EndsWith("\n", StringComparison.Ordinal))
            {
                _pendingLine = lines[count - 1];
                count--;
            }

            _log.SelectionStart = _log.TextLength;
            _log.SelectionLength = 0;

            for (int i = 0; i < count; i++)
            {
                string line = lines[i].TrimEnd('\r');
                if (line.Length == 0)
                {
                    _log.AppendText(Environment.NewLine);
                    continue;
                }

                _log.SelectionColor = ColorFor(GameLogLines.Classify(line));
                _log.AppendText(line + Environment.NewLine);
            }

            if (scroll && wasAtBottom)
            {
                _log.SelectionStart = _log.TextLength;
                _log.ScrollToCaret();
            }

            if (_log.TextLength > 500000 && _logPath != null)
            {
                // A huge log must not slow the UI down: the tail is reloaded.
                try
                {
                    string tail = GameLogs.ReadTail(_logPath);
                    _log.Clear();
                    _pendingLine = string.Empty;
                    AppendLogText(tail, true);
                    _logOffset = new FileInfo(_logPath).Length;
                }
                catch (Exception)
                {
                    // If the reload fails the current view is kept; the next tick retries.
                }
            }
        }

        private void UpdateSummary()
        {
            if (_logPath == null)
            {
                _summary.Text = string.Empty;
                return;
            }

            try
            {
                GameLogSummary summary = GameLogs.ReadSummary(_logPath);
                if (!summary.HasHeader && summary.LoadedPlugins.Count == 0)
                {
                    _summary.Text = Strings.SummaryEmpty;
                    _summary.ForeColor = Color.DimGray;
                    return;
                }

                string first = string.Format(
                    CultureInfo.InvariantCulture,
                    Strings.SummaryLine,
                    summary.Version ?? "?",
                    summary.Fingerprint ?? "?",
                    summary.Hooks.HasValue ? summary.Hooks.Value.ToString() : "?",
                    summary.Plugins.HasValue ? summary.Plugins.Value.ToString() : "?");

                string loaded = summary.LoadedPlugins.Count == 0
                    ? "(ninguno)"
                    : string.Join(", ", summary.LoadedPlugins.ToArray());

                string second = string.Format(
                    CultureInfo.InvariantCulture,
                    Strings.SummaryLoaded,
                    loaded,
                    summary.Errors,
                    summary.Warnings) + (summary.PartialScan ? " (parcial)" : string.Empty);

                _summary.Text = first + Environment.NewLine + second;
                _summary.ForeColor = summary.Errors > 0 ? Color.Firebrick : Color.DimGray;
            }
            catch (StudioException ex)
            {
                _summary.Text = Strings.LogReadError + ex.Message;
                _summary.ForeColor = Color.Firebrick;
            }
        }

        private void ResetLogView()
        {
            _logPath = null;
            _logOffset = 0;
            _pendingLine = string.Empty;
            ShowLogPlaceholder(Strings.NoLogs);
            _summary.Text = string.Empty;
            _summary.ForeColor = Color.DimGray;
        }

        private void ShowLogPlaceholder(string message)
        {
            _log.Clear();
            _log.ForeColor = Color.DimGray;
            _log.Text = message;
        }

        private static Color ColorFor(LogLineKind kind)
        {
            switch (kind)
            {
                case LogLineKind.Error:
                    return Color.FromArgb(255, 107, 107);
                case LogLineKind.Warning:
                    return Color.FromArgb(255, 200, 87);
                case LogLineKind.Loaded:
                    return Color.FromArgb(126, 217, 87);
                case LogLineKind.Header:
                    return Color.FromArgb(127, 179, 255);
                default:
                    return Color.Gainsboro;
            }
        }

        private static string FormatSize(long bytes)
        {
            if (bytes < 1024)
                return bytes.ToString(CultureInfo.InvariantCulture) + " B";
            if (bytes < 1024 * 1024)
                return (bytes / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) + " KB";
            return (bytes / (1024.0 * 1024.0)).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Stop();
                _timer.Dispose();
                _toolTip.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
