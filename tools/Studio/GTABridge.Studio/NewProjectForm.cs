using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using GTABridge.Studio.Core;

namespace GTABridge.Studio
{
    /// <summary>Asistente de creacion: nombre, autor, carpetas, version y resumen de comandos.</summary>
    internal sealed class NewProjectForm : Form
    {
        private readonly StudioSettings _settings;
        private readonly PackageVersionCatalog _catalog;
        private readonly IProcessRunner _runner;
        private readonly CreatePluginRequest _resume;
        private readonly bool _autoStart;
        private readonly string _pendingPath;
        private readonly Action<ProjectEntry> _onCreated;
        private readonly List<Control> _inputs = new List<Control>();

        private TextBox _name;
        private TextBox _author;
        private TextBox _parent;
        private TextBox _game;
        private ComboBox _gameChoice;
        private ComboBox _versions;
        private ComboBox _baseKind;
        private ComboBox _sample;
        private TextBox _summary;
        private TextBox _log;
        private Label _progressLabel;
        private Button _createButton;
        private Button _cancelButton;
        private CancellationTokenSource _cancellation;
        private bool _busy;
        private bool _shown;

        public NewProjectForm(
            StudioSettings settings,
            PackageVersionCatalog catalog,
            IProcessRunner runner,
            CreatePluginRequest resume,
            bool autoStart,
            string pendingPath,
            Action<ProjectEntry> onCreated)
        {
            _settings = settings ?? new StudioSettings();
            _catalog = catalog ?? new PackageVersionCatalog();
            _runner = runner ?? new ProcessRunner();
            _resume = resume;
            _autoStart = autoStart;
            _pendingPath = pendingPath;
            _onCreated = onCreated;

            BuildUi();
            ApplyDefaults();
            ThemeManager.Apply(this, _settings.Theme);
        }

        public bool ElevationLaunched { get; private set; }
        public ProjectDetails CreatedProject { get; private set; }

        private void BuildUi()
        {
            Text = Strings.NewProjectTitle;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(840, 800);
            MinimumSize = new Size(720, 620);
            Font = new Font("Segoe UI", 9f);
            ShowInTaskbar = false;

            var fields = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 3,
                Padding = new Padding(12, 12, 12, 4)
            };
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            _name = new TextBox { Dock = DockStyle.Fill };
            _author = new TextBox { Dock = DockStyle.Fill };
            _parent = new TextBox { Dock = DockStyle.Fill };
            _game = new TextBox { Dock = DockStyle.Fill, Text = Strings.GameFolderHint };
            _versions = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDown,
                Text = Strings.LatestVersion
            };

            // Decision cerrada: VC habilitado; III y SA visibles pero deshabilitados con el motivo.
            _gameChoice = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                DrawMode = DrawMode.OwnerDrawFixed
            };
            _gameChoice.Items.Add("GTA Vice City 1.0 EN");
            _gameChoice.Items.Add("GTA III (congelado: sin soporte)");
            _gameChoice.Items.Add("GTA San Andreas (congelado: sin soporte)");
            _gameChoice.SelectedIndex = 0;
            _gameChoice.DrawItem += DrawGameChoice;

            bool selectingGame = false;
            _gameChoice.SelectedIndexChanged += (s, e) =>
            {
                if (selectingGame || _gameChoice.SelectedIndex <= 0)
                    return;

                selectingGame = true;
                _gameChoice.SelectedIndex = 0;
                selectingGame = false;
                MessageBox.Show(this,
                    "El SDK solo soporta GTA Vice City 1.0 EN. GTA III y San Andreas siguen congelados.",
                    Strings.LabelGameKind, MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            AddField(fields, Strings.LabelName, _name, null);
            AddField(fields, Strings.LabelAuthor, _author, null);
            AddField(fields, Strings.LabelParent, _parent, BrowseParent);
            AddField(fields, Strings.LabelGame, _game, BrowseGame);
            AddField(fields, Strings.LabelGameKind, _gameChoice, null);
            AddField(fields, Strings.LabelVersion, _versions, null);

            _baseKind = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                AccessibleName = Strings.LabelPluginBase
            };
            _baseKind.Items.Add(Strings.BasePlugin);
            _baseKind.Items.Add(Strings.BaseScript);
            _baseKind.SelectedIndex = 0;
            _baseKind.SelectedIndexChanged += (s, e) => UpdateSummary();
            AddField(fields, Strings.LabelPluginBase, _baseKind, null);
            _inputs.Add(_baseKind);

            _sample = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                AccessibleName = Strings.LabelSample
            };
            foreach (SampleInfo sample in Samples.All)
                _sample.Items.Add(new SampleChoice(sample, Localization.T(sample.NameKey)));
            _sample.SelectedIndex = 0;
            _sample.SelectedIndexChanged += (s, e) =>
            {
                UpdateBaseAvailability();
                UpdateSummary();
            };
            AddField(fields, Strings.LabelSample, _sample, null);
            _inputs.Add(_sample);

            var summaryLabel = new Label
            {
                Text = Strings.LabelSummary,
                AutoSize = true,
                Margin = new Padding(3, 12, 3, 4)
            };
            int summaryLabelRow = fields.RowCount;
            fields.RowCount = summaryLabelRow + 1;
            fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            fields.Controls.Add(summaryLabel, 0, summaryLabelRow);
            fields.SetColumnSpan(summaryLabel, 3);

            _summary = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Dock = DockStyle.Fill,
                Height = 108,
                Font = new Font("Consolas", 9f),
                BackColor = Color.FromArgb(245, 245, 245)
            };
            int summaryBoxRow = fields.RowCount;
            fields.RowCount = summaryBoxRow + 1;
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 114));
            fields.Controls.Add(_summary, 0, summaryBoxRow);
            fields.SetColumnSpan(_summary, 3);

            _log = new TextBox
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

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(10, 6, 10, 6) };
            _createButton = new Button
            {
                Text = Strings.Create,
                Dock = DockStyle.Right,
                Width = 120
            };
            _createButton.Click += async (s, e) => await StartCreateAsync();

            _cancelButton = new Button
            {
                Text = Strings.Cancel,
                Dock = DockStyle.Right,
                Width = 110
            };
            _cancelButton.Click += (s, e) =>
            {
                if (_busy)
                    _cancellation?.Cancel();
                else
                {
                    DialogResult = DialogResult.Cancel;
                    Close();
                }
            };

            _progressLabel = new Label
            {
                Dock = DockStyle.Fill,
                Text = string.Empty,
                TextAlign = ContentAlignment.MiddleLeft
            };

            bottom.Controls.Add(_progressLabel);
            bottom.Controls.Add(_cancelButton);
            bottom.Controls.Add(_createButton);

            Controls.Add(_log);
            Controls.Add(bottom);
            Controls.Add(fields);

            _name.TextChanged += (s, e) => UpdateSummary();
            _author.TextChanged += (s, e) => UpdateSummary();
            _parent.TextChanged += (s, e) => UpdateSummary();
            _game.TextChanged += (s, e) => UpdateSummary();
            _versions.TextChanged += (s, e) => UpdateSummary();

            _inputs.Add(_name);
            _inputs.Add(_author);
            _inputs.Add(_parent);
            _inputs.Add(_game);
            _inputs.Add(_gameChoice);
            _inputs.Add(_versions);

            Shown += OnFormShown;
            FormClosing += (s, e) => _cancellation?.Cancel();
        }

        private void DrawGameChoice(object sender, DrawItemEventArgs e)
        {
            e.DrawBackground();
            if (e.Index < 0)
                return;

            bool disabled = e.Index > 0;
            Color color = disabled ? SystemColors.GrayText : _gameChoice.ForeColor;
            TextRenderer.DrawText(e.Graphics, _gameChoice.Items[e.Index].ToString(),
                e.Font, e.Bounds, color,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            if (!disabled && (e.State & DrawItemState.Selected) == DrawItemState.Selected)
                e.DrawFocusRectangle();
        }

        private void AddField(TableLayoutPanel table, string label, Control control, Action browse)
        {
            int row = table.RowCount;
            table.RowCount = row + 1;
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var caption = new Label
            {
                Text = label,
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(3, 7, 8, 3)
            };

            control.Margin = new Padding(3, 4, 3, 4);
            table.Controls.Add(caption, 0, row);
            table.Controls.Add(control, 1, row);

            if (browse == null)
            {
                table.SetColumnSpan(control, 2);
            }
            else
            {
                var button = new Button
                {
                    Text = Strings.Browse,
                    Width = 34,
                    Margin = new Padding(3, 3, 3, 3)
                };
                button.Click += (s, e) => browse();
                table.Controls.Add(button, 2, row);
            }
        }

        private void ApplyDefaults()
        {
            _author.Text = Environment.UserName;
            _parent.Text = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "GTABridge");
            _game.Text = _settings.DefaultGameFolder ?? string.Empty;
            _versions.Text = Strings.LatestVersion;

            if (_resume != null)
            {
                _name.Text = _resume.Name;
                _author.Text = _resume.Author;
                _parent.Text = _resume.ParentDirectory;
                _game.Text = _resume.GameFolder;
                _versions.Text = _resume.UsesLatestVersion ? Strings.LatestVersion : _resume.VersionSpec;
                SelectSample(_resume.SampleId);
                _baseKind.SelectedIndex = _resume.BaseKind == PluginBaseKind.Script ? 1 : 0;
                _name.ReadOnly = true;
                _parent.ReadOnly = true;
            }

            UpdateBaseAvailability();
            UpdateSummary();
        }

        private async void OnFormShown(object sender, EventArgs e)
        {
            if (_shown)
                return;
            _shown = true;

            if (_autoStart)
            {
                _ = LoadVersionsAsync();
                await StartCreateAsync();
            }
            else
            {
                await LoadVersionsAsync();
            }
        }

        private async Task LoadVersionsAsync()
        {
            try
            {
                VersionCatalogResult result = await _catalog.GetVersionsAsync();
                if (IsDisposed)
                    return;

                string manual = _versions.Text;

                _versions.Items.Clear();
                _versions.Items.Add(Strings.LatestVersion);
                foreach (string version in result.Versions)
                {
                    string note = PackageVersions.NoteFor(version);
                    _versions.Items.Add(note == null ? version : version + "  (" + note + ")");
                }

                if (!string.IsNullOrWhiteSpace(manual) && manual != Strings.LatestVersion)
                    _versions.Text = manual;
                else
                    _versions.SelectedIndex = 0;

                if (result.Warning != null)
                    AppendLog(result.Warning);
            }
            catch (StudioException ex)
            {
                if (IsDisposed)
                    return;

                _versions.Items.Clear();
                _versions.Items.Add(Strings.LatestVersion);
                _versions.SelectedIndex = 0;
                AppendLog("No se pudo cargar el catálogo de versiones: " + ex.Message +
                    " Escribe una versión a mano si lo necesitas.");
            }
        }

        private void BrowseParent()
        {
            using (var dialog = new FolderBrowserDialog
            {
                Description = "Carpeta donde se creara <Nombre>\\<Nombre>.csproj",
                SelectedPath = SafeDirectory(_parent.Text)
            })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    _parent.Text = dialog.SelectedPath;
            }
        }

        private void BrowseGame()
        {
            using (var dialog = new FolderBrowserDialog
            {
                Description = "Carpeta que contiene gta-vc.exe",
                SelectedPath = SafeDirectory(_game.Text)
            })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    _game.Text = dialog.SelectedPath;
            }
        }

        private static string SafeDirectory(string path)
        {
            try
            {
                string expanded = Environment.ExpandEnvironmentVariables(path ?? string.Empty).Trim().Trim('"');
                return Directory.Exists(expanded) ? expanded : string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        private string ReadVersionSpec()        {
            string text = _versions.Text.Trim();
            if (string.IsNullOrEmpty(text)
                || text.Equals(Strings.LatestVersion, StringComparison.OrdinalIgnoreCase)
                || text.StartsWith("Última", StringComparison.OrdinalIgnoreCase)
                || text.StartsWith("Ultima", StringComparison.OrdinalIgnoreCase))
            {
                return "1.*";
            }

            int note = text.IndexOf("  (", StringComparison.Ordinal);
            if (note > 0)
                text = text.Substring(0, note).Trim();

            return text;
        }

        private void UpdateSummary()
        {
            if (_summary == null)
                return;

            string name = string.IsNullOrWhiteSpace(_name.Text) ? "<Nombre>" : _name.Text.Trim();
            string author = string.IsNullOrWhiteSpace(_author.Text) ? "<Autor>" : _author.Text.Trim();
            string parent = Environment.ExpandEnvironmentVariables(_parent.Text.Trim()).TrimEnd('\\');
            string game = Environment.ExpandEnvironmentVariables(_game.Text.Trim()).TrimEnd('\\');
            string spec = ReadVersionSpec();
            string target = Path.Combine(string.IsNullOrEmpty(parent) ? "<carpeta>" : parent, name);

            string template = spec == "1.*"
                ? PackageVersions.TemplatePackageId
                : PackageVersions.TemplatePackageId + "::" + spec;

            string plugins = string.IsNullOrEmpty(game)
                ? "<carpeta del juego>\\GTABridge"
                : Path.Combine(game, GameInstall.PluginsFolderName);

            var builder = new StringBuilder();
            builder.AppendLine("dotnet new install " + template);
            builder.AppendLine("dotnet new gtabridge-plugin -n " + name +
                " --Author \"" + author + "\" -o \"" + target + "\"");
            builder.AppendLine(target + "\\" + name + ".csproj: GTABridge.VC -> " + spec);
            string sampleId = SelectedSampleId();
            if (string.Equals(sampleId, Samples.Empty, StringComparison.Ordinal))
                builder.AppendLine(target + "\\" + Samples.FileName + ": " + SelectedBaseText());
            else
                builder.AppendLine(target + "\\" + Samples.FileName + ": ejemplo '" + sampleId +
                    "' (" + Strings.BaseScript + ")");
            builder.AppendLine("local.props -> " + plugins);
            builder.Append("dotnet build \"" + target + "\\" + name +
                ".csproj\" -t:Deploy -v:minimal");

            _summary.Text = builder.ToString();
        }

        private CreatePluginRequest BuildRequest()
        {
            return new CreatePluginRequest
            {
                Name = _name.Text.Trim(),
                Author = _author.Text.Trim(),
                ParentDirectory = Environment.ExpandEnvironmentVariables(_parent.Text.Trim()).Trim('"'),
                GameFolder = Environment.ExpandEnvironmentVariables(_game.Text.Trim()).Trim('"'),
                VersionSpec = ReadVersionSpec(),
                SampleId = SelectedSampleId(),
                BaseKind = SelectedBaseKind()
            };
        }

        private PluginBaseKind SelectedBaseKind()
        {
            return _baseKind != null && _baseKind.SelectedIndex == 1
                ? PluginBaseKind.Script
                : PluginBaseKind.Plugin;
        }

        private string SelectedBaseText()
        {
            return SelectedBaseKind() == PluginBaseKind.Script ? Strings.BaseScript : Strings.BasePlugin;
        }

        /// <summary>
        /// La base solo se elige para "vacío": misión, vehículo y HUD son siempre <c>Script</c>.
        /// </summary>
        private void UpdateBaseAvailability()
        {
            if (_baseKind == null)
                return;

            _baseKind.Enabled = string.Equals(
                SelectedSampleId(), Samples.Empty, StringComparison.Ordinal);
        }

        private string SelectedSampleId()
        {
            var choice = _sample == null ? null : _sample.SelectedItem as SampleChoice;
            return choice == null ? Samples.Empty : choice.Sample.Id;
        }

        private void SelectSample(string id)
        {
            if (_sample == null)
                return;

            for (int i = 0; i < _sample.Items.Count; i++)
            {
                var choice = _sample.Items[i] as SampleChoice;
                if (choice != null && string.Equals(choice.Sample.Id, id, StringComparison.Ordinal))
                {
                    _sample.SelectedIndex = i;
                    return;
                }
            }
        }

        private sealed class SampleChoice
        {
            public SampleChoice(SampleInfo sample, string text)
            {
                Sample = sample;
                Text = text;
            }

            public SampleInfo Sample { get; }

            public string Text { get; }

            public override string ToString()
            {
                return Text;
            }
        }

        private async Task StartCreateAsync()
        {
            if (_busy)
                return;

            CreatePluginRequest request;
            try
            {
                request = BuildRequest();
                request.Validate();
            }
            catch (StudioException ex)
            {
                MessageBox.Show(this, ex.Message, Strings.NewProjectTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string target = request.TargetDirectory;
            bool hasCsproj = Directory.Exists(target)
                && Directory.GetFiles(target, "*.csproj", SearchOption.TopDirectoryOnly).Length > 0;

            if (!hasCsproj && Directory.Exists(target)
                && Directory.EnumerateFileSystemEntries(target).Any())
            {
                MessageBox.Show(this,
                    "La carpeta '" + target + "' ya existe y no está vacía.\n" +
                    "Elige otra carpeta padre o vacíala antes de crear el plugin.",
                    Strings.NewProjectTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _parent.Focus();
                return;
            }

            GameLocation game;
            try
            {
                game = GameInstall.Resolve(request.GameFolder);
            }
            catch (StudioException ex)
            {
                MessageBox.Show(this, ex.Message, Strings.NewProjectTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _game.Focus();
                return;
            }

            if (!game.HasExpectedSize)
            {
                DialogResult answer = MessageBox.Show(this, GameInstall.DescribeSize(game) +
                    "\n\n¿Quieres continuar de todas formas?", Strings.NewProjectTitle,
                    MessageBoxButtons.OKCancel, MessageBoxIcon.Warning);
                if (answer != DialogResult.OK)
                    return;
            }

            WriteProbeResult probe = GameInstall.ProbeWrite(game.PluginsFolder);
            if (!probe.CanWrite)
            {
                DialogResult answer = MessageBox.Show(this,
                    probe.Error + "\n\nSí = reiniciar Studio como administrador\n" +
                    "No = elegir otra carpeta del juego",
                    "Permisos", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);

                if (answer == DialogResult.Yes)
                    Elevate(request);
                else if (answer == DialogResult.No)
                    _game.Focus();
                return;
            }

            if (GameInstall.IsRunning())
            {
                DialogResult answer = MessageBox.Show(this, Strings.GameRunningDeploy,
                    Strings.GameRunningTitle, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
                if (answer != DialogResult.Yes)
                    return;

                AppendLog("Cerrando GTA Vice City...");
                GameInstall.CloseGame(TimeSpan.FromSeconds(5));
            }

            _cancellation = new CancellationTokenSource();
            SetBusy(true);
            AppendLog(string.Empty);
            AppendLog("Creando '" + request.Name + "'...");

            try
            {
                var orchestrator = new CreationOrchestrator(_runner, _catalog);
                CreatePluginResult result = await orchestrator.CreateAsync(
                    request, new Progress<string>(AppendLog), _cancellation.Token);

                FinishSuccess(request, result);
            }
            catch (OperationCanceledException)
            {
                if (!IsDisposed)
                {
                    AppendLog(Strings.Cancelled);
                    _progressLabel.Text = Strings.Cancelled;
                }
            }
            catch (StudioException ex)
            {
                if (!IsDisposed)
                {
                    AppendLog("ERROR: " + ex.Message);
                    _progressLabel.Text = "Error";
                    MessageBox.Show(this, ex.Message, Strings.NewProjectTitle,
                        MessageBoxButtons.OK, MessageBoxIcon.Error);

                    if (ex.NeedsElevation)
                    {
                        if (MessageBox.Show(this, "¿Quieres reintentar como administrador?",
                            "Permisos", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                        {
                            Elevate(request);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    AppendLog("ERROR inesperado: " + ex);
                    _progressLabel.Text = "Error";
                    MessageBox.Show(this, ex.ToString(), Strings.NewProjectTitle,
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                if (!IsDisposed)
                    SetBusy(false);
                _cancellation.Dispose();
                _cancellation = null;
            }
        }

        private void FinishSuccess(CreatePluginRequest request, CreatePluginResult result)
        {
            if (IsDisposed)
                return;
            try
            {
                if (!string.IsNullOrEmpty(_pendingPath))
                    new PendingCreateStore(_pendingPath).Delete();
            }
            catch (Exception)
            {
            }

            ProjectDetails details = ProjectInspector.Inspect(result.CsprojPath, _settings);
            CreatedProject = details;
            ProjectEntry entry = ProjectInspector.ToEntry(details);
            entry.LastBuildUtc = DateTimeOffset.UtcNow;
            _onCreated?.Invoke(entry);

            string resolved = result.ResolvedVersion ?? "(desconocida)";
            AppendLog("Plugin creado en " + result.Duration.TotalSeconds.ToString("0.0") + " s. " +
                "Versión resuelta: " + resolved);

            _progressLabel.Text = "Creado: " + details.Name + " (" + resolved + ")";

            string message =
                "Plugin '" + result.ProjectName + "' creado y desplegado.\n\n" +
                "Versión fijada: " + result.PinnedVersion + "\n" +
                "Versión resuelta: " + resolved + "\n\n" +
                Strings.CreateDoneButtons;

            DialogResult answer = MessageBox.Show(this, message, Strings.CreateDoneTitle,
                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Information);

            if (answer == DialogResult.Yes)
            {
                try
                {
                    EditorLauncher.Launch(
                        details.ProjectDirectory, _settings.Editor, _settings.EditorPath);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "No se pudo abrir el editor: " + ex.Message,
                        Strings.NewProjectTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            else if (answer == DialogResult.No)
            {
                try
                {
                    GameLocation game = GameInstall.Resolve(request.GameFolder);
                    if (!GameInstall.IsRunning())
                    {
                        GameInstall.Launch(game, _settings.ShowConsole);
                        AppendLog("Juego lanzado.");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "No se pudo lanzar el juego: " + ex.Message,
                        Strings.NewProjectTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }

            DialogResult = DialogResult.OK;
            Close();
        }

        private void Elevate(CreatePluginRequest request)
        {
            try
            {
                var store = new PendingCreateStore();
                store.Save(request);
                Process.Start(ElevationHelper.BuildElevatedStartInfo(store.Path));
                ElevationLaunched = true;
                DialogResult = DialogResult.Cancel;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "No se pudo reiniciar como administrador: " + ex.Message,
                    Strings.NewProjectTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SetBusy(bool busy)
        {
            if (IsDisposed)
                return;

            _busy = busy;
            foreach (Control input in _inputs)
                input.Enabled = !busy;
            _createButton.Enabled = !busy;
            _cancelButton.Text = busy ? Strings.Cancel : Strings.Close;
            _progressLabel.Text = busy ? Strings.Working : string.Empty;
            UseWaitCursor = busy;
        }

        private void AppendLog(string line)
        {
            if (line == null || IsDisposed)
                return;

            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(AppendLog), line);
                return;
            }

            _log.AppendText(line + Environment.NewLine);
            _log.SelectionStart = _log.TextLength;
            _log.ScrollToCaret();
        }
    }
}
