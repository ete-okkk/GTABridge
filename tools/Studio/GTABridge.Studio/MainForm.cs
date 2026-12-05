using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using GTABridge.Studio.Core;

namespace GTABridge.Studio
{
    internal sealed class MainForm : Form
    {
        private readonly StudioOptions _options;
        private readonly ProjectStore _store = new ProjectStore();
        private readonly PackageVersionCatalog _catalog = new PackageVersionCatalog();
        private readonly IProcessRunner _runner = new ProcessRunner();
        private readonly List<Control> _actionControls = new List<Control>();

        private StudioState _state = new StudioState();
        private ListView _list;
        private TextBox _output;
        private ToolStripStatusLabel _status;
        private ToolStripStatusLabel _sdkStatus;
        private Label _duration;
        private Button _cancelButton;
        private CancellationTokenSource _cancellation;
        private SplitContainer _split;
        private TabControl _tabs;
        private TabPage _gamePage;
        private GameTabControl _gameTab;
        private ContextMenuStrip _addExistingMenu;
        private bool _busy;
        private bool _loaded;

        public MainForm(StudioOptions options)
        {
            _options = options ?? new StudioOptions();
            BuildUi();
        }

        private void BuildUi()
        {
            Text = Strings.AppTitle;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1060, 720);
            MinimumSize = new Size(820, 560);
            Font = new Font("Segoe UI", 9f);

            var toolbar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(6, 5, 6, 4),
                WrapContents = true,
                AutoScroll = false
            };

            AddButton(toolbar, Strings.New, OnNew);
            AddButton(toolbar, Strings.AddExisting, OnAddExisting);
            AddButton(toolbar, Strings.Build, OnBuild);
            AddButton(toolbar, Strings.Deploy, OnDeploy);
            AddButton(toolbar, Strings.BuildAndDeploy, OnBuildAndDeploy);
            AddButton(toolbar, Strings.Play, OnPlay);
            AddButton(toolbar, Strings.DevLoop, OnDevLoop);
            AddButton(toolbar, Strings.OpenFolder, OnOpenFolder);
            AddButton(toolbar, Strings.OpenEditor, OnOpenEditor);
            AddButton(toolbar, Strings.ChangeVersion, OnChangeVersion);
            AddButton(toolbar, Strings.Remove, OnRemove);
            AddButton(toolbar, Strings.Settings, OnSettings);

            _list = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                HideSelection = false,
                MultiSelect = false,
                BorderStyle = BorderStyle.None,
                HeaderStyle = ColumnHeaderStyle.Nonclickable
            };
            _list.Columns.Add(Strings.ColumnName, 170);
            _list.Columns.Add(Strings.ColumnFolder, 470);
            _list.Columns.Add(Strings.ColumnVersion, 90);
            _list.Columns.Add(Strings.ColumnDeployed, 80);
            _list.Columns.Add(Strings.ColumnLastBuild, 130);
            _list.DoubleClick += (s, e) => OpenSelectedInEditor();

            _output = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Both,
                WordWrap = false,
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(26, 26, 26),
                ForeColor = Color.Gainsboro,
                Font = new Font("Consolas", 9f)
            };

            var outputFooter = new Panel { Dock = DockStyle.Bottom, Height = 34 };
            _duration = new Label
            {
                Dock = DockStyle.Left,
                Text = Strings.Ready,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoSize = false,
                Width = 640,
                Padding = new Padding(8, 0, 0, 0)
            };
            _cancelButton = new Button
            {
                Text = Strings.Cancel,
                Dock = DockStyle.Right,
                Width = 110,
                Enabled = false
            };
            _cancelButton.Click += (s, e) => _cancellation?.Cancel();
            outputFooter.Controls.Add(_cancelButton);
            outputFooter.Controls.Add(_duration);

            var outputPanel = new Panel { Dock = DockStyle.Fill };
            outputPanel.Controls.Add(_output);
            outputPanel.Controls.Add(outputFooter);

            _split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterWidth = 5
            };

            _split.Panel1.Controls.Add(_list);
            _split.Panel2.Controls.Add(outputPanel);

            var projectsPage = new TabPage(Strings.TabProjects) { Padding = new Padding(0) };
            projectsPage.Controls.Add(_split);

            _gamePage = new TabPage(Strings.TabGame) { Padding = new Padding(0) };
            _gameTab = new GameTabControl { Dock = DockStyle.Fill };
            _gamePage.Controls.Add(_gameTab);

            _tabs = new TabControl { Dock = DockStyle.Fill };
            _tabs.TabPages.Add(projectsPage);
            _tabs.TabPages.Add(_gamePage);
            _tabs.SelectedIndexChanged += (s, e) =>
            {
                if (_tabs.SelectedTab == _gamePage)
                    RefreshGameTab();
            };

            var statusStrip = new StatusStrip();
            _sdkStatus = new ToolStripStatusLabel("SDK de .NET: detectando...");
            _status = new ToolStripStatusLabel(Strings.Ready) { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
            statusStrip.Items.Add(_sdkStatus);
            statusStrip.Items.Add(_status);

            Controls.Add(_tabs);
            Controls.Add(toolbar);
            Controls.Add(statusStrip);

            // SplitterDistance necesita un tamano real; se fija al mostrarse.
            Shown += (s, e) => _split.SplitterDistance = Math.Max(200, (int)(_split.Height * 0.55));
            FormClosing += OnFormClosing;
        }

        private Button AddButton(Control parent, string text, EventHandler handler)
        {
            var button = new Button
            {
                Text = text,
                AutoSize = true,
                Margin = new Padding(3, 4, 3, 4),
                Padding = new Padding(6, 2, 6, 2)
            };
            button.Click += handler;
            parent.Controls.Add(button);
            _actionControls.Add(button);
            return button;
        }

        protected override async void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (_loaded)
                return;
            _loaded = true;

            string warning;
            _state = _store.Load(out warning);
            if (warning != null)
            {
                Append(warning);
                MessageBox.Show(this, warning, Strings.AppTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            RefreshList();
            await UpdateSdkStatusAsync();

            if (!string.IsNullOrWhiteSpace(_options.ResumePath))
                BeginInvoke(new Action(HandleResume));
        }

        private async Task UpdateSdkStatusAsync()
        {
            try
            {
                var service = new DotnetProjectService(_runner);
                Version version = await service.GetSdkVersionAsync(null, CancellationToken.None);
                if (IsDisposed)
                    return;
                _sdkStatus.Text = "SDK de .NET " + version;
            }
            catch (Exception)
            {
                if (!IsDisposed)
                    _sdkStatus.Text = Strings.NoSdk;
            }
        }

        private void HandleResume()
        {
            CreatePluginRequest request;
            try
            {
                request = new PendingCreateStore(_options.ResumePath).Load();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "No se pudo reanudar la creacion: " + ex.Message,
                    Strings.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            using (var form = new NewProjectForm(
                _state.Settings, _catalog, _runner, request, true, _options.ResumePath,
                SaveCreatedProject))
            {
                form.ShowDialog(this);
                if (form.ElevationLaunched)
                {
                    Close();
                    return;
                }
            }

            RefreshList();
        }

        private void RefreshList()
        {
            if (IsDisposed)
                return;

            string selectedPath = SelectedEntry() == null ? null : SelectedEntry().CsprojPath;
            _list.BeginUpdate();
            try
            {
                _list.Items.Clear();
                foreach (ProjectEntry entry in _state.Projects)
                {
                    ProjectDetails details = null;
                    try
                    {
                        details = ProjectInspector.Inspect(entry.CsprojPath, _state.Settings);
                    }
                    catch (Exception)
                    {
                    }

                    if (details != null)
                        entry.Name = details.Name;

                    var item = new ListViewItem(string.IsNullOrEmpty(entry.Name) ? "?" : entry.Name);
                    item.SubItems.Add(details != null
                        ? details.ProjectDirectory
                        : Path.GetDirectoryName(entry.CsprojPath));
                    item.SubItems.Add(details != null ? details.PinnedVersion ?? "?" : "?");
                    item.SubItems.Add(details != null && details.IsDeployed ? "Si" : "No");
                    item.SubItems.Add(entry.LastBuildUtc.HasValue
                        ? entry.LastBuildUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm")
                        : "-");
                    item.Tag = entry;

                    if (details == null)
                        item.ForeColor = Color.Firebrick;

                    _list.Items.Add(item);

                    if (selectedPath != null && string.Equals(
                        entry.CsprojPath, selectedPath, StringComparison.OrdinalIgnoreCase))
                    {
                        item.Selected = true;
                    }
                }
            }
            finally
            {
                _list.EndUpdate();
            }

            if (_tabs != null && _tabs.SelectedTab == _gamePage)
                RefreshGameTab();
        }

        private void RefreshGameTab()
        {
            if (_gameTab == null)
                return;

            string folder = null;
            ProjectEntry entry = SelectedEntry();
            if (entry != null)
            {
                try
                {
                    folder = ProjectInspector.Inspect(entry.CsprojPath, _state.Settings).PluginsFolder;
                }
                catch (Exception)
                {
                }
            }

            if (string.IsNullOrWhiteSpace(folder))
                folder = _state.Settings.DefaultGameFolder;

            _gameTab.SetPluginsFolder(folder);
        }

        private ProjectEntry SelectedEntry()
        {
            return _list.SelectedItems.Count == 0
                ? null
                : _list.SelectedItems[0].Tag as ProjectEntry;
        }

        private ProjectDetails SelectedDetails()
        {
            ProjectEntry entry = SelectedEntry();
            if (entry == null)
            {
                MessageBox.Show(this, Strings.SelectProject, Strings.AppTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return null;
            }

            try
            {
                return ProjectInspector.Inspect(entry.CsprojPath, _state.Settings);
            }
            catch (StudioException ex)
            {
                MessageBox.Show(this, ex.Message, Strings.AppTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }
        }

        private GameLocation ResolveGameFor(ProjectDetails details)
        {
            string candidate = details != null && !string.IsNullOrWhiteSpace(details.PluginsFolder)
                ? details.PluginsFolder
                : _state.Settings.DefaultGameFolder;

            if (string.IsNullOrWhiteSpace(candidate))
                return null;

            try
            {
                return GameInstall.Resolve(candidate);
            }
            catch (StudioException)
            {
                return null;
            }
        }

        private void OnNew(object sender, EventArgs e)
        {
            using (var form = new NewProjectForm(
                _state.Settings, _catalog, _runner, null, false, null, SaveCreatedProject))
            {
                form.ShowDialog(this);
                if (form.ElevationLaunched)
                {
                    Close();
                    return;
                }
            }
            RefreshList();
        }

        private void SaveCreatedProject(ProjectEntry entry)
        {
            _store.Upsert(_state, entry);
            _store.Save(_state);
        }

        private void OnAddExisting(object sender, EventArgs e)
        {
            // El menu se crea una sola vez y no se libera al cerrarse: si se hace Dispose en
            // Closed, WinForms sigue cerrando el desplegable y peta con ObjectDisposedException
            // (System.Windows.Forms 9+). Ver docs/studio.md §8.1.
            if (_addExistingMenu == null)
            {
                _addExistingMenu = new ContextMenuStrip();
                _addExistingMenu.Items.Add("Proyecto (*.csproj)...", null,
                    (s, a) => AddExistingFromFile());
                _addExistingMenu.Items.Add("Carpeta del proyecto...", null,
                    (s, a) => AddExistingFromFolder());
            }

            var button = sender as Control;
            if (button != null)
                _addExistingMenu.Show(button, new Point(0, button.Height));
            else
                _addExistingMenu.Show(Cursor.Position);
        }

        private void AddExistingFromFile()
        {
            using (var dialog = new OpenFileDialog
            {
                Title = Strings.AddExisting,
                Filter = "Proyecto de C# (*.csproj)|*.csproj|Todos los archivos (*.*)|*.*",
                CheckFileExists = true
            })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    AddExistingProject(dialog.FileName);
            }
        }

        private void AddExistingFromFolder()
        {
            using (var dialog = new FolderBrowserDialog
            {
                Description = "Carpeta que contiene un unico .csproj"
            })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    AddExistingProject(dialog.SelectedPath);
            }
        }

        private void AddExistingProject(string fileOrDirectory)
        {
            try
            {
                string csproj = ProjectInspector.ResolveCsproj(fileOrDirectory);
                ProjectDetails details = ProjectInspector.Inspect(csproj, _state.Settings);
                _store.Upsert(_state, ProjectInspector.ToEntry(details));
                _store.Save(_state);
                RefreshList();
                _status.Text = "Añadido " + details.Name;
            }
            catch (StudioException ex)
            {
                MessageBox.Show(this, ex.Message, Strings.AppTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "No se pudo anadir el proyecto: " + ex.Message,
                    Strings.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void OnBuild(object sender, EventArgs e)
        {
            await BuildAsync(false);
        }

        private async void OnDeploy(object sender, EventArgs e)
        {
            await BuildAsync(true);
        }

        private async void OnBuildAndDeploy(object sender, EventArgs e)
        {
            await BuildAsync(true);
        }

        private async Task BuildAsync(bool deploy)
        {
            if (_busy)
                return;

            ProjectDetails details = SelectedDetails();
            if (details == null)
                return;

            bool relaunch = false;
            GameLocation game = ResolveGameFor(details);

            if (deploy)
            {
                if (game == null)
                {
                    MessageBox.Show(this,
                        "El proyecto no tiene local.props y no hay carpeta de juego en Ajustes.",
                        Strings.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (GameInstall.IsRunning())
                {
                    DialogResult answer = MessageBox.Show(this, Strings.GameRunningDeploy,
                        Strings.GameRunningTitle, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
                    if (answer != DialogResult.Yes)
                        return;

                    Append("Cerrando GTA Vice City...");
                    GameInstall.CloseGame(TimeSpan.FromSeconds(5));
                    relaunch = true;
                }
            }

            string title = (deploy ? Strings.BuildAndDeploy : Strings.Build) + ": " + details.Name;
            await RunOperationAsync(title, async (progress, cancellationToken) =>
            {
                var service = new DotnetProjectService(_runner);
                ProcessRunResult result = await service.BuildAsync(
                    details.CsprojPath, deploy, progress, cancellationToken);

                if (!result.Succeeded)
                {
                    throw new StudioException(
                        "El build fallo (codigo " + result.ExitCode + ").\n" +
                        DotnetProjectService.Tail(result.CombinedOutput));
                }

                ProjectEntry entry = FindEntry(details.CsprojPath);
                if (entry != null)
                {
                    entry.LastBuildUtc = DateTimeOffset.UtcNow;
                    _store.Save(_state);
                }

                progress.Report("OK en " + result.Duration.TotalSeconds.ToString("0.0") + " s");

                if (relaunch && game != null)
                {
                    GameInstall.Launch(game, _state.Settings.ShowConsole);
                    progress.Report("Juego relanzado.");
                }
            });
        }

        private ProjectEntry FindEntry(string csprojPath)
        {
            return _state.Projects.Find(p => string.Equals(
                p.CsprojPath, csprojPath, StringComparison.OrdinalIgnoreCase));
        }

        private void OnPlay(object sender, EventArgs e)
        {
            ProjectDetails details = SelectedDetails();
            if (details == null)
                return;

            GameLocation game = ResolveGameFor(details);
            if (game == null)
            {
                MessageBox.Show(this,
                    "No se conoce la carpeta del juego. Comprueba el local.props del proyecto o Ajustes.",
                    Strings.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (GameInstall.IsRunning())
            {
                MessageBox.Show(this, "GTA Vice City ya está abierto.", Strings.AppTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            GameInstall.Launch(game, _state.Settings.ShowConsole);
            _status.Text = "Juego lanzado.";
            if (_tabs.SelectedTab == _gamePage)
                _gameTab.RefreshAll();
        }

        private void OnDevLoop(object sender, EventArgs e)
        {
            ProjectDetails details = SelectedDetails();
            if (details == null)
                return;

            if (GameInstall.IsRunning())
            {
                DialogResult answer = MessageBox.Show(this, Strings.DevLoopGameRunning,
                    Strings.DevLoopGameRunningTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (answer != DialogResult.Yes)
                    return;
            }

            try
            {
                DevLoop.Launch(details.ProjectDirectory);
                _status.Text = Strings.DevLoopOpened;
            }
            catch (StudioException ex)
            {
                MessageBox.Show(this, ex.Message, Strings.DevLoop,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void OnChangeVersion(object sender, EventArgs e)
        {
            ProjectDetails details = SelectedDetails();
            if (details == null)
                return;

            string version;
            using (var dialog = new ChangeVersionForm(details, _catalog))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;
                version = dialog.SelectedVersion;
            }

            await RunOperationAsync("Cambiar versión: " + details.Name, async (progress, cancellationToken) =>
            {
                var orchestrator = new VersionChangeOrchestrator(_runner);
                VersionChangeResult result = await orchestrator.ChangeAsync(
                    details.CsprojPath, version, progress, cancellationToken);

                string resolved = result.ResolvedVersion ?? "(sin verificar)";
                if (!result.Changed)
                {
                    progress.Report(string.Format(
                        Strings.VersionNotChanged, result.NewSpec, resolved));
                    return;
                }

                progress.Report("Versión fijada: " + result.NewSpec + " (resuelta: " + resolved + ")");
                MessageBox.Show(this,
                    string.Format(Strings.VersionChangedText, result.NewSpec, resolved),
                    Strings.VersionChangedTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            });
        }

        private void OnOpenFolder(object sender, EventArgs e)
        {
            ProjectDetails details = SelectedDetails();
            if (details == null)
                return;

            try
            {
                EditorLauncher.OpenFolder(details.ProjectDirectory);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "No se pudo abrir la carpeta: " + ex.Message,
                    Strings.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnOpenEditor(object sender, EventArgs e)
        {
            OpenSelectedInEditor();
        }

        private void OpenSelectedInEditor()
        {
            ProjectDetails details = SelectedDetails();
            if (details == null)
                return;

            try
            {
                EditorLauncher.Launch(
                    details.ProjectDirectory, _state.Settings.Editor, _state.Settings.EditorPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "No se pudo abrir el editor: " + ex.Message,
                    Strings.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnRemove(object sender, EventArgs e)
        {
            ProjectEntry entry = SelectedEntry();
            if (entry == null)
            {
                MessageBox.Show(this, Strings.SelectProject, Strings.AppTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (MessageBox.Show(this, Strings.ConfirmRemove, Strings.ConfirmRemoveTitle,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            _store.Remove(_state, entry.CsprojPath);
            _store.Save(_state);
            RefreshList();
            _status.Text = "Proyecto quitado de la lista.";
        }

        private void OnSettings(object sender, EventArgs e)
        {
            using (var dialog = new SettingsForm(_state.Settings))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                dialog.ApplyTo(_state.Settings);
                _store.Save(_state);
                RefreshList();
                _status.Text = "Ajustes guardados.";
            }
        }

        private async Task RunOperationAsync(
            string title,
            Func<IProgress<string>, CancellationToken, Task> action)
        {
            if (_busy)
                return;

            _cancellation = new CancellationTokenSource();
            SetBusy(true);
            Append(string.Empty);
            Append("=== " + title + " ===");

            var stopwatch = Stopwatch.StartNew();
            try
            {
                await action(new Progress<string>(Append), _cancellation.Token);
                stopwatch.Stop();
                _duration.Text = title + " (" + stopwatch.Elapsed.TotalSeconds.ToString("0.0") + " s)";
                _status.Text = "OK: " + title;
            }
            catch (OperationCanceledException)
            {
                if (!IsDisposed)
                {
                    Append(Strings.Cancelled);
                    _status.Text = Strings.Cancelled;
                }
            }
            catch (StudioException ex)
            {
                if (!IsDisposed)
                {
                    Append("ERROR: " + ex.Message);
                    _status.Text = "Error";
                    MessageBox.Show(this, ex.Message, Strings.AppTitle,
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    Append("ERROR inesperado: " + ex);
                    _status.Text = "Error";
                    MessageBox.Show(this, ex.ToString(), Strings.AppTitle,
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                if (!IsDisposed)
                {
                    SetBusy(false);
                    RefreshList();
                }
                _cancellation.Dispose();
                _cancellation = null;
            }
        }

        private void SetBusy(bool busy)
        {
            if (IsDisposed)
                return;

            _busy = busy;
            foreach (Control control in _actionControls)
                control.Enabled = !busy;
            if (_gameTab != null)
                _gameTab.Enabled = !busy;
            _cancelButton.Enabled = busy;
            UseWaitCursor = busy;
            if (busy)
                _status.Text = Strings.Working;
        }

        private void Append(string line)
        {
            if (line == null || IsDisposed)
                return;

            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(Append), line);
                return;
            }

            _output.AppendText(line + Environment.NewLine);

            if (_output.TextLength > 500000)
                _output.Text = _output.Text.Substring(_output.TextLength - 250000);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _addExistingMenu?.Dispose();
                _addExistingMenu = null;
            }

            base.Dispose(disposing);
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            _cancellation?.Cancel();
        }
    }
}
