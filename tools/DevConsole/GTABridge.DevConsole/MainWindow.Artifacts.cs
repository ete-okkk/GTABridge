using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using GTABridge.DevConsole.Core.Commands;
using GTABridge.DevConsole.Core.Formatting;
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
        private View _artifactsView;
        private UiListView _artifactsList;
        private UiListView _artifactsDetailList;
        private ArtifactLink[] _artifactLinks = Array.Empty<ArtifactLink>();
        private string _selectedArtifactKey;

        private void BuildArtifacts()
        {
            _artifactsView = NewSectionView(_theme);

            var title = new Label
            {
                X = Pos.Absolute(0),
                Y = Pos.Absolute(0),
                Width = Dim.Fill(),
                Height = Dim.Absolute(1),
                Text = " ARTEFACTOS (crashes / capturas / ficheros)"
            };
            title.SetScheme(_theme.HeaderScheme);
            _artifactsView.Add(title);

            _artifactsList = new UiListView(_theme, _theme.ListScheme);
            _artifactsList.View.X = 0;
            _artifactsList.View.Y = 1;
            _artifactsList.View.Width = Dim.Fill();
            _artifactsList.View.Height = Dim.Fill(Dim.Absolute(13));
            _artifactsList.View.ValueChanged += delegate(object sender, ValueChangedEventArgs<int?> args)
            {
                if (!args.NewValue.HasValue)
                    return;
                int index = args.NewValue.Value;
                if (index >= 0 && index < _artifactLinks.Length)
                {
                    _selectedArtifactKey = ArtifactKey(_artifactLinks[index]);
                    RefreshArtifactDetail();
                }
            };
            _artifactsList.View.KeyDown += delegate(object sender, Key key)
            {
                if (key.KeyCode == KeyCode.Enter)
                {
                    key.Handled = true;
                    OpenSelectedArtifact();
                }
            };
            _artifactsView.Add(_artifactsList.View);

            var detailLabel = new Label
            {
                X = Pos.Absolute(0),
                Y = Pos.AnchorEnd(12),
                Width = Dim.Fill(),
                Height = Dim.Absolute(1),
                Text = "DETALLE (Enter o Ctrl+O abre el artefacto permitido)"
            };
            detailLabel.SetScheme(_theme.HeaderScheme);
            _artifactsView.Add(detailLabel);

            _artifactsDetailList = new UiListView(_theme, _theme.PanelScheme);
            _artifactsDetailList.View.X = 0;
            _artifactsDetailList.View.Y = Pos.AnchorEnd(11);
            _artifactsDetailList.View.Width = Dim.Fill();
            _artifactsDetailList.View.Height = Dim.Absolute(10);
            _artifactsDetailList.View.CanFocus = false;
            _artifactsView.Add(_artifactsDetailList.View);
        }

        private static string ArtifactKey(ArtifactLink link)
        {
            if (link == null)
                return string.Empty;
            return (link.Source ?? string.Empty) + "|" + (link.Kind ?? string.Empty) + "|" +
                (link.Id ?? string.Empty) + "|" + (link.Path ?? string.Empty);
        }

        private ArtifactLink[] CollectArtifacts()
        {
            // A remote hello.logDir points to the game machine; never scan the viewer's local
            // disk with it. Published artifact entries still come from state.artifacts.
            string logDirectory = _model.IsRemote ? null : _model.LogDirectory;
            return ArtifactScanner.Collect(_model.State, logDirectory);
        }

        private void RefreshArtifacts()
        {
            ArtifactLink[] links = CollectArtifacts();
            _artifactLinks = links;
            var lines = new List<string>();
            var tones = new List<UiTone>();
            if (links.Length == 0)
            {
                lines.Add("(sin artefactos: no hay carpetas crash-* en logs ni artefactos publicados)");
                tones.Add(UiTone.Muted);
                lines.Add("  Plugins: DevConsole.PublishArtifact(scope, name, kind, label, rutaAbsoluta)");
                tones.Add(UiTone.Muted);
                lines.Add("  Crashes: <logs>\\crash-<fecha>\\ con dump.dmp, context.txt y session.log");
                tones.Add(UiTone.Muted);
            }
            else
            {
                foreach (ArtifactLink link in links)
                {
                    string kind = (link.Kind ?? "file").ToUpperInvariant();
                    string status = link.Exists
                        ? (link.IsDirectory ? "dir" : FormatSize(link.SizeBytes))
                        : "FALTA";
                    string extra = link.IsDirectory && link.Files != null && link.Files.Length > 0
                        ? " [" + link.Files.Length.ToString(CultureInfo.InvariantCulture) + " ficheros]"
                        : string.Empty;
                    lines.Add((link.Exists ? "o " : "x ") + kind.PadRight(10) + " " +
                        link.DisplayLabel + extra + "  ·  " + link.Path);
                    tones.Add(!link.Exists ? UiTone.Error
                        : string.Equals(link.Kind, "crash", StringComparison.OrdinalIgnoreCase) ? UiTone.Warn
                        : UiTone.Default);
                }
            }

            int desired = 0;
            if (!string.IsNullOrEmpty(_selectedArtifactKey))
            {
                int found = Array.FindIndex(_artifactLinks, l =>
                    string.Equals(ArtifactKey(l), _selectedArtifactKey, StringComparison.OrdinalIgnoreCase));
                if (found >= 0)
                    desired = found;
            }
            if (desired >= _artifactLinks.Length)
                desired = 0;

            _artifactsList.SetLines(lines, tones);
            if (_artifactLinks.Length > 0)
            {
                _artifactsList.SelectedIndex = desired;
                _selectedArtifactKey = ArtifactKey(_artifactLinks[desired]);
            }
            else
            {
                _selectedArtifactKey = null;
            }
            _artifactsList.View.Title = " artefactos " + links.Length + " ";
            RefreshArtifactDetail();
        }

        private void RefreshArtifactDetail()
        {
            var lines = new List<string>();
            var tones = new List<UiTone>();
            ArtifactLink link = SelectedArtifact();
            if (link == null)
            {
                lines.Add("(ningun artefacto seleccionado)");
                tones.Add(UiTone.Muted);
                _artifactsDetailList.SetLines(lines, tones);
                return;
            }

            lines.Add("Tipo: " + (link.Kind ?? "file") + "  ·  " + link.DisplayLabel +
                "  ·  " + (link.Exists ? (link.IsDirectory ? "carpeta" : "fichero") : "NO EXISTE"));
            tones.Add(link.Exists ? UiTone.Accent : UiTone.Error);
            if (!string.IsNullOrEmpty(link.Id))
            {
                lines.Add("Id: " + link.Id + "  ·  origen: " + (link.Source ?? "?"));
                tones.Add(UiTone.Muted);
            }
            lines.Add("Ruta: " + link.Path);
            tones.Add(UiTone.Default);

            if (link.Exists)
            {
                if (link.IsDirectory)
                {
                    string files = link.Files != null && link.Files.Length > 0
                        ? string.Join(", ", link.Files)
                        : "(sin ficheros)";
                    lines.Add("Contenido: " + files);
                    tones.Add(UiTone.Default);
                }
                else
                {
                    lines.Add("Tamano: " + FormatSize(link.SizeBytes) + "  ·  modificado: " +
                        link.ModifiedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                    tones.Add(UiTone.Default);
                }
                if (_model.IsRemote)
                {
                    lines.Add("Artefacto remoto: la ruta pertenece a la maquina del juego; open/Ctrl+O es solo local.");
                    tones.Add(UiTone.Warn);
                }
                else
                {
                    lines.Add(ArtifactScanner.IsOpenAllowed(link.Path)
                        ? "Enter / Ctrl+O / 'open' abre con el visor del sistema (extension permitida)."
                        : "Extension no permitida para abrir desde el visor; abrelo manualmente.");
                    tones.Add(ArtifactScanner.IsOpenAllowed(link.Path) ? UiTone.Info : UiTone.Warn);
                }
            }
            else
            {
                lines.Add(_model.IsRemote
                    ? "Artefacto remoto: la ruta pertenece a la maquina del juego (no se comprueba en local)."
                    : "El fichero/carpeta ya no existe en disco; puede haberse movido o borrado.");
                tones.Add(UiTone.Muted);
            }
            _artifactsDetailList.SetLines(lines, tones);
        }

        private ArtifactLink SelectedArtifact()
        {
            if (string.IsNullOrEmpty(_selectedArtifactKey) || _artifactLinks == null)
                return null;
            return _artifactLinks.FirstOrDefault(l =>
                string.Equals(ArtifactKey(l), _selectedArtifactKey, StringComparison.OrdinalIgnoreCase));
        }

        private static string FormatSize(long bytes)
        {
            if (bytes < 1024)
                return bytes.ToString(CultureInfo.InvariantCulture) + " B";
            if (bytes < 1024 * 1024)
                return (bytes / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) + " KB";
            return (bytes / (1024.0 * 1024.0)).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
        }

        private void OpenSelectedArtifact()
        {
            ArtifactLink link = SelectedArtifact();
            if (link == null)
            {
                SetStatus("No hay artefacto seleccionado", UiTone.Warn);
                return;
            }
            string error;
            if (TryOpenArtifact(link, out error))
                SetStatus("Abierto: " + link.Path, UiTone.Success);
            else
                SetStatus("No se pudo abrir: " + error, UiTone.Error);
        }

        private bool TryOpenArtifact(ArtifactLink link, out string error)
        {
            error = null;
            if (link == null || string.IsNullOrWhiteSpace(link.Path))
            {
                error = "artefacto sin ruta";
                return false;
            }
            if (_model.IsRemote)
            {
                error = "artefacto remoto: la ruta pertenece a la maquina del juego; open es solo local";
                return false;
            }
            if (!ArtifactScanner.IsOpenAllowed(link.Path))
            {
                error = "ruta inexistente o extension no permitida (" + link.Path + ")";
                return false;
            }
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = Path.GetFullPath(link.Path),
                    UseShellExecute = true
                });
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private void OpenEventOrSelectedArtifact()
        {
            if (_currentSection == Section.Artifacts)
            {
                OpenSelectedArtifact();
                return;
            }

            HistoryEntry entry = _model.SelectedEntry;
            if (entry != null)
            {
                foreach (string path in ArtifactScanner.ExtractPathLinks(entry))
                {
                    string full;
                    if (!ArtifactScanner.TryNormalizeExisting(path, out full) ||
                        !ArtifactScanner.IsOpenAllowed(full))
                        continue;
                    string error;
                    if (TryOpenArtifact(new ArtifactLink { Kind = "file", Path = full, Exists = true }, out error))
                    {
                        SetStatus("Abierto enlace del evento: " + full, UiTone.Success);
                        return;
                    }
                    SetStatus("No se pudo abrir el enlace: " + error, UiTone.Error);
                    return;
                }
            }
            SetStatus("Sin enlace de artefacto en el evento seleccionado (Ctrl+O en Artefactos)", UiTone.Warn);
        }

        private bool TryHandleArtifactCommand(ParsedCommand command, out string error)
        {
            error = null;
            if (command == null || command.IsEmpty)
                return false;

            if (string.Equals(command.Name, "artifacts", StringComparison.OrdinalIgnoreCase))
            {
                if (command.Args.Length != 0)
                {
                    error = "usage: artifacts";
                    return true;
                }
                ArtifactLink[] links = CollectArtifacts();
                if (links.Length == 0)
                {
                    AppendCommandOutput("(sin artefactos: no hay crashes en logs ni artefactos publicados)", UiTone.Muted);
                }
                else
                {
                    AppendCommandOutput("Artefactos (" + links.Length + "):", UiTone.Accent);
                    for (int i = 0; i < links.Length; i++)
                    {
                        ArtifactLink link = links[i];
                        AppendCommandOutput("  [" + i + "] " + link.Kind + "  " + link.DisplayLabel +
                            "  -> " + link.Path + (link.Exists ? string.Empty : "  (FALTA)"),
                            link.Exists ? UiTone.Default : UiTone.Error);
                    }
                    AppendCommandOutput("  usa 'open <indice>' o 'open \"<ruta>\"' (solo extensiones/carpetas permitidas)", UiTone.Muted);
                }
                RefreshCommandsOutput();
                return true;
            }

            if (string.Equals(command.Name, "open", StringComparison.OrdinalIgnoreCase))
            {
                if (command.Args.Length > 1)
                {
                    error = "usage: open [indice|ruta]";
                    RefreshCommandsOutput();
                    return true;
                }
                ArtifactLink[] links = CollectArtifacts();
                string targetPath = null;
                if (command.Args.Length == 0)
                {
                    ArtifactLink selected = SelectedArtifact();
                    if (selected == null && links.Length > 0)
                        selected = links[0];
                    if (selected == null)
                    {
                        error = "no hay artefactos; usa 'open \"<ruta>\"'";
                        RefreshCommandsOutput();
                        return true;
                    }
                    targetPath = selected.Path;
                }
                else
                {
                    int index;
                    if (int.TryParse(command.Args[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out index))
                    {
                        if (index < 0 || index >= links.Length)
                        {
                            error = "indice de artefacto fuera de rango (0.." + Math.Max(0, links.Length - 1) + ")";
                            RefreshCommandsOutput();
                            return true;
                        }
                        targetPath = links[index].Path;
                    }
                    else
                    {
                        targetPath = command.Args[0];
                    }
                }

                string openError;
                if (!TryOpenArtifact(new ArtifactLink { Path = targetPath, Kind = "file" }, out openError))
                {
                    error = openError;
                    AppendCommandOutput("ERROR: " + openError, UiTone.Error);
                }
                else
                {
                    string full = Path.GetFullPath(targetPath);
                    AppendCommandOutput("Abierto: " + full, UiTone.Success);
                    SetStatus("Abierto: " + full, UiTone.Success);
                }
                RefreshCommandsOutput();
                return true;
            }

            return false;
        }
    }
}
