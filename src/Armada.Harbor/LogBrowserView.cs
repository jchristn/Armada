namespace Armada.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Hosting;
    using Armada.Core.Services.Localization;
    using Avalonia;
    using Avalonia.Automation;
    using Avalonia.Controls;
    using Avalonia.Controls.Templates;
    using Avalonia.Input.Platform;
    using Avalonia.Layout;
    using Avalonia.Media;
    using Avalonia.Threading;

    /// <summary>
    /// The Logs tab of the Status window: browse Harbor's own log and the logs of jobs run on this computer (always), and
    /// the Admiral's logs (its own log, mission and captain sessions, diffs, instructions, final messages, dock logs)
    /// when the Admiral runs on this computer; open a mission's log by ID; and view any of them. The viewer reads only
    /// the end of a file, can follow it as it grows, filter by severity, and find text.
    /// </summary>
    public class LogBrowserView : UserControl
    {
        #region Private-Members

        private const int _MaxViewerLines = 5000;
        private const int _ListLimit = 500;

        private readonly HarborSession _Session;
        private readonly HarborLogPaths _HarborLogs = new HarborLogPaths(HarborAppSettings.LogDirectory());
        private readonly ComboBox _Category = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        private readonly TextBox _NameFilter = new TextBox { PlaceholderText = "Filter by name" };
        private readonly TextBox _MissionId = new TextBox { PlaceholderText = "msn_... or cpt_..." };
        private readonly ListBox _Files = new ListBox();
        private readonly TextBlock _ListNote = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 12 };
        private readonly TextBlock _FileTitle = new TextBlock { FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
        private readonly TextBlock _FileInfo = new TextBlock { FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis };
        private readonly CopyableIdText _FileId = new CopyableIdText(null, "ID") { HorizontalAlignment = HorizontalAlignment.Left, IsVisible = false };
        private readonly CheckBox _Follow = new CheckBox { Content = "Follow", IsChecked = true };
        private readonly ComboBox _Severity = new ComboBox { SelectedIndex = 0, MinWidth = 130 };
        private readonly TextBox _Find = new TextBox { PlaceholderText = "Find", MinWidth = 160 };
        private readonly TextBox _Viewer;
        private readonly DispatcherTimer _FollowTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        private readonly List<string> _Lines = new List<string>();
        private string _Partial = String.Empty;
        private string? _CurrentPath = null;
        private long _Offset = 0;
        private bool _Reading = false;
        private bool _StartedMidFile = false;
        private bool _Attached = false;
        private string? _ListedLogDirectory = null;
        private bool _UpdatingSources = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="session">Harbor session.</param>
        public LogBrowserView(HarborSession session)
        {
            _Session = session ?? throw new ArgumentNullException(nameof(session));

            HarborText.SetVerbatim(_FileTitle, true);
            HarborText.SetVerbatim(_FileInfo, true);
            HarborText.SetVerbatim(_ListNote, true);
            FillSeverities();
            RefreshSources();
            _Category.SelectionChanged += (sender, args) =>
            {
                if (!_UpdatingSources) RefreshList();
            };
            AutomationProperties.SetName(_Category, "Logs to browse");
            AutomationProperties.SetName(_NameFilter, "Filter log files by name");
            AutomationProperties.SetName(_MissionId, "Mission or captain ID");
            AutomationProperties.SetName(_Severity, "Minimum log level");
            AutomationProperties.SetName(_Find, "Find in log");
            AutomationProperties.SetName(_Files, "Log files");
            ToolTip.SetTip(_Category, "Which logs to list: Harbor's own log, the logs of jobs run on this computer, or the Admiral's logs");
            ToolTip.SetTip(_NameFilter, "Show only log files whose name contains this text");
            ToolTip.SetTip(_MissionId, "A mission ID (msn_) or captain ID (cpt_) whose log you want; press Enter or Open");
            ToolTip.SetTip(_Follow, "Keep reading new lines as they are written and scroll to the end. Untick to stop at what is shown.");
            ToolTip.SetTip(_Severity, "Show only lines at this level or more severe");
            ToolTip.SetTip(_Find, "Text to search for in this log; press Enter or Next for each match");
            _NameFilter.TextChanged += (sender, args) => RefreshList();

            _Files.ItemTemplate = new FuncDataTemplate<LogFileEntry>((entry, scope) =>
            {
                StackPanel item = new StackPanel { Spacing = 1 };
                if (entry == null) return item;
                // A mission's or captain's own log shows its ID (copyable); other files show their name.
                if (!String.IsNullOrEmpty(entry.EntityId)) item.Children.Add(new CopyableIdText(entry.EntityId, IdLabel(entry.EntityId)) { HorizontalAlignment = HorizontalAlignment.Left });
                else
                {
                    TextBlock name = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis };
                    HarborText.SetVerbatim(name, true);
                    name.Text = entry.Name;
                    item.Children.Add(name);
                }
                item.Children.Add(HarborUi.Secondary(new TextBlock
                {
                    Text = DirectoryUsage.FormatBytes(entry.SizeBytes) + "  -  " + HarborUi.LocalTime(entry.LastWriteUtc),
                    FontSize = 11
                }));
                return item;
            });
            // Without a name a screen reader reads the row's class.
            _Files.ContainerPrepared += (sender, args) =>
            {
                if (_Files.ItemsView[args.Index] is LogFileEntry entry) AutomationProperties.SetName(args.Container, entry.Name + ", " + DirectoryUsage.FormatBytes(entry.SizeBytes) + ", " + HarborUi.LocalTime(entry.LastWriteUtc));
            };
            _Files.SelectionChanged += (sender, args) =>
            {
                // Re-selecting the open file after a list refresh must not reload it.
                if (_Files.SelectedItem is LogFileEntry entry && !String.Equals(entry.Path, _CurrentPath, StringComparison.Ordinal)) Open(entry.Path, entry.EntityId);
            };

            Button openMission = HarborUi.Button("Open|verb", () => _ = OpenMissionAsync(), "Open the log of a mission (msn_) or captain (cpt_)");
            _MissionId.KeyDown += (sender, args) =>
            {
                if (args.Key == Avalonia.Input.Key.Enter) _ = OpenMissionAsync();
            };
            Grid missionRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 6 };
            missionRow.Children.Add(_MissionId);
            Grid.SetColumn(openMission, 1);
            missionRow.Children.Add(openMission);

            StackPanel leftTop = new StackPanel { Spacing = 6 };
            leftTop.Children.Add(new TextBlock { Text = "Open a mission's log", FontWeight = FontWeight.SemiBold });
            leftTop.Children.Add(missionRow);
            leftTop.Children.Add(new TextBlock { Text = "Browse", FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 8, 0, 0) });
            leftTop.Children.Add(_Category);
            leftTop.Children.Add(_NameFilter);
            leftTop.Children.Add(HarborUi.Secondary(_ListNote));

            StackPanel leftBottom = HarborUi.ButtonRow();
            leftBottom.Margin = new Thickness(0, 6, 0, 0);
            leftBottom.Children.Add(HarborUi.RefreshButton(RefreshList, "Read the list of log files again"));
            leftBottom.Children.Add(HarborUi.Button("Open Folder", OpenCategoryFolder, "Open the folder that holds this kind of log in Finder or Explorer"));

            DockPanel left = new DockPanel();
            DockPanel.SetDock(leftTop, Dock.Top);
            DockPanel.SetDock(leftBottom, Dock.Bottom);
            leftTop.Margin = new Thickness(0, 0, 0, 6);
            left.Children.Add(leftTop);
            left.Children.Add(leftBottom);
            Border filesBorder = new Border
            {
                Child = _Files,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                ClipToBounds = true
            };
            filesBorder.Bind(Border.BorderBrushProperty, filesBorder.GetResourceObservable("HarborBorderBrush"));
            left.Children.Add(filesBorder);

            _Viewer = new TextBox
            {
                IsReadOnly = true,
                AcceptsReturn = true,
                TextWrapping = TextWrapping.NoWrap,
                VerticalContentAlignment = VerticalAlignment.Top
            };
            _Viewer.Classes.Add("mono");
            AutomationProperties.SetName(_Viewer, "Log text");

            _Follow.IsCheckedChanged += (sender, args) => UpdateTimer();
            _Severity.SelectionChanged += (sender, args) => Render(true);
            _Find.KeyDown += (sender, args) =>
            {
                if (args.Key == Avalonia.Input.Key.Enter) FindNext();
            };

            // Wraps instead of scrolling, so every action stays visible in a narrow window.
            WrapPanel toolbar = new WrapPanel { Orientation = Orientation.Horizontal, ItemSpacing = 8, LineSpacing = 6 };
            toolbar.Children.Add(_Follow);
            toolbar.Children.Add(_Severity);
            toolbar.Children.Add(_Find);
            toolbar.Children.Add(HarborUi.Button("Next", FindNext, "Find the next match (Enter)"));
            toolbar.Children.Add(HarborUi.Button("Copy", () => _ = CopyAsync(), "Copy the log text shown to the clipboard"));
            toolbar.Children.Add(HarborUi.Button("Open File", OpenExternally, "Open in the default app for the file"));
            toolbar.Children.Add(HarborUi.Button("Show in Folder", RevealCurrent, "Show this log file in Finder or Explorer"));

            StackPanel rightTop = new StackPanel { Spacing = 4, Margin = new Thickness(0, 0, 0, 6) };
            rightTop.Children.Add(_FileTitle);
            rightTop.Children.Add(_FileId);
            rightTop.Children.Add(HarborUi.Secondary(_FileInfo));
            rightTop.Children.Add(toolbar);

            DockPanel right = new DockPanel();
            DockPanel.SetDock(rightTop, Dock.Top);
            right.Children.Add(rightTop);
            right.Children.Add(_Viewer);

            Border leftCard = new Border { Child = left };
            leftCard.Classes.Add("card");
            Border rightCard = new Border { Child = right };
            rightCard.Classes.Add("card");

            Grid root = new Grid { ColumnDefinitions = new ColumnDefinitions("300,12,*"), Margin = new Thickness(20, 16, 20, 20) };
            root.Children.Add(leftCard);
            GridSplitter splitter = new GridSplitter { ResizeDirection = GridResizeDirection.Columns, Background = Brushes.Transparent };
            AutomationProperties.SetName(splitter, "Width of the list of log files");
            Grid.SetColumn(splitter, 1);
            root.Children.Add(splitter);
            Grid.SetColumn(rightCard, 2);
            root.Children.Add(rightCard);
            Content = root;

            _FollowTimer.Tick += (sender, args) => _ = PollAsync();
            AttachedToVisualTree += (sender, args) =>
            {
                _Attached = true;
                _Session.Changed += OnSessionChanged;
                RefreshSources();
                RefreshList();
                UpdateTimer();
            };
            DetachedFromVisualTree += (sender, args) =>
            {
                _Attached = false;
                _Session.Changed -= OnSessionChanged;
                _FollowTimer.Stop();
            };
            ShowNothing(HarborText.T("Select a log on the left."));
            AttachedToVisualTree += (sender, args) => HarborText.Changed += OnLanguageChanged;
            DetachedFromVisualTree += (sender, args) => HarborText.Changed -= OnLanguageChanged;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Show a job's log: select the jobs run on this computer, select the file when it is listed, and open it.
        /// </summary>
        /// <param name="path">The job's log file.</param>
        /// <param name="entityId">The mission the job runs, or null.</param>
        public void ShowJobLog(string path, string? entityId)
        {
            if (String.IsNullOrEmpty(path)) return;
            if (_Category.ItemsSource is IEnumerable<LogSource> sources)
            {
                LogSource? jobs = sources.FirstOrDefault(source => source.Kind == LogSourceEnum.HarborJobs);
                if (jobs != null && !ReferenceEquals(_Category.SelectedItem, jobs)) _Category.SelectedItem = jobs;
            }

            RefreshList();
            if (_Files.ItemsSource is IEnumerable<LogFileEntry> entries)
            {
                LogFileEntry? entry = entries.FirstOrDefault(e => String.Equals(e.Path, path, StringComparison.Ordinal));
                if (entry != null)
                {
                    _Files.SelectedItem = entry;
                    if (String.Equals(_CurrentPath, path, StringComparison.Ordinal)) return;
                }
            }

            if (!String.Equals(_CurrentPath, path, StringComparison.Ordinal)) Open(path, entityId);
        }

        #endregion

        #region Private-Methods

        // Combo box items are drawn by a template, so they are translated here.
        private void FillSeverities()
        {
            int selected = Math.Max(0, _Severity.SelectedIndex);
            _Severity.ItemsSource = new string[] { HarborText.T("All levels"), HarborText.T("Info and up"), HarborText.T("Warn and up"), HarborText.T("Error and up") };
            _Severity.SelectedIndex = selected;
        }

        private void OnLanguageChanged(object? sender, EventArgs e)
        {
            FillSeverities();
            if (_CurrentPath == null) ShowNothing(HarborText.T("Select a log on the left."));
            RefreshSources();
            RefreshList();
        }

        private void OnSessionChanged(object? sender, EventArgs e)
        {
            // Link state changes often (every retry); only a new Admiral log location changes the sources and list.
            string? logDirectory = _Session.Admiral?.IsLocal == true ? _Session.Admiral.LogDirectory : null;
            if (String.Equals(logDirectory, _ListedLogDirectory, StringComparison.Ordinal)) return;
            RefreshSources();
            RefreshList();
        }

        private static string SourceLabel(LogSource source)
        {
            if (source.AdmiralCategory.HasValue) return HarborText.T(HarborMessages.AdmiralLogs, "category", HarborText.T(LogSourceCatalog.CategoryLabel(source.AdmiralCategory.Value)));
            return HarborText.T(source.Label);
        }

        private void RefreshSources()
        {
            // Harbor's own log and the jobs run here are always offered; the Admiral's groups only when it is local.
            List<LogSource> sources = LogSourceCatalog.Discover(_HarborLogs, _Session.Admiral);
            foreach (LogSource source in sources) source.Label = SourceLabel(source);
            LogSource? selected = _Category.SelectedItem as LogSource;
            _UpdatingSources = true;
            try
            {
                _Category.ItemsSource = sources;
                LogSource? again = selected == null ? null : sources.FirstOrDefault(source => source.Kind == selected.Kind && source.AdmiralCategory == selected.AdmiralCategory);
                _Category.SelectedItem = again ?? sources[0];
            }
            finally
            {
                _UpdatingSources = false;
            }
        }

        private void RefreshList()
        {
            LocalAdmiralInfo? admiral = _Session.Admiral;
            _ListedLogDirectory = admiral?.IsLocal == true ? admiral.LogDirectory : null;
            if (_Category.SelectedItem is not LogSource source)
            {
                _Files.ItemsSource = null;
                return;
            }

            List<LogFileEntry> entries = LogSourceCatalog.List(source, _HarborLogs, admiral, _NameFilter.Text, _ListLimit);
            List<string> note = new List<string>
            {
                entries.Count >= _ListLimit ? HarborText.T("{{folder}}  (newest {{count}}; filter to narrow)", "folder", source.Directory, "count", HarborText.Number(_ListLimit)) : source.Directory
            };
            if (source.Kind == LogSourceEnum.HarborJobs && entries.Count == 0) note.Add(HarborText.T("No jobs have run on this computer yet."));
            else if (entries.Count == 0) note.Add(HarborText.T("No files."));
            if (admiral != null && !admiral.IsLocal) note.Add(HarborText.T("The Admiral's own logs are on its machine; open them from the dashboard."));
            _ListNote.Text = String.Join("\n", note);

            string? selected = (_Files.SelectedItem as LogFileEntry)?.Path;
            _Files.ItemsSource = entries;
            if (selected != null)
            {
                LogFileEntry? again = entries.FirstOrDefault(e => e.Path == selected);
                if (again != null) _Files.SelectedItem = again;
            }
        }

        private async Task OpenMissionAsync()
        {
            string id = (_MissionId.Text ?? String.Empty).Trim();
            LocalAdmiralInfo? admiral = _Session.Admiral;
            if (id.Length == 0) return;

            // The Admiral's log when it is on this computer (it holds the whole transcript), else this computer's job log.
            string? path = LogSourceCatalog.ResolveLog(id, _HarborLogs, admiral);
            if (path == null && admiral != null && admiral.IsLocal && !id.StartsWith(Armada.Core.Constants.CaptainIdPrefix, StringComparison.OrdinalIgnoreCase))
            {
                // No session log of its own yet: follow the captain running it, which needs the mission record.
                ArmadaLogPaths logs = admiral.Logs;
                using (ArmadaClient? client = _Session.CreateClient())
                {
                    if (client != null)
                    {
                        try
                        {
                            Armada.Core.Models.Mission? mission = await client.Missions.GetAsync(id).ConfigureAwait(true);
                            if (mission != null) path = logs.ResolveMissionLog(mission.Id, mission.CaptainId);
                        }
                        catch (ArmadaApiException)
                        {
                            // Unknown mission or no access: report below.
                        }
                    }
                }
            }

            if (path == null)
            {
                ShowNothing(admiral != null && !admiral.IsLocal
                    ? HarborText.T("No log found for {{id}}. Only missions run on this computer have a log here; the Admiral's logs are on its machine.", "id", id)
                    : HarborText.T("No log found for {{id}}.", "id", id));
                return;
            }

            _Files.SelectedItem = null;
            Open(path, id);
        }

        private void Open(string path, string? entityId)
        {
            _CurrentPath = path;
            _FileId.Id = entityId;
            _FileId.Label = entityId == null ? "ID" : IdLabel(entityId);
            _FileId.IsVisible = !String.IsNullOrEmpty(entityId);
            _Offset = 0;
            _Lines.Clear();
            _Partial = String.Empty;
            _FileTitle.Text = Path.GetFileName(path);
            _FileInfo.Text = path;
            _Viewer.Text = HarborText.T("Loading...");
            _ = LoadAsync(path);
        }

        private async Task LoadAsync(string path)
        {
            _Reading = true;
            try
            {
                LogReadResult result = await Task.Run(() => LogTailReader.ReadTail(path)).ConfigureAwait(true);
                if (!String.Equals(path, _CurrentPath, StringComparison.Ordinal)) return;
                _StartedMidFile = result.StartedMidFile;
                Apply(result, true);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                if (String.Equals(path, _CurrentPath, StringComparison.Ordinal)) ShowNothing(HarborText.T("Could not read {{path}}: {{error}}", "path", path, "error", ex.Message));
            }
            finally
            {
                _Reading = false;
            }

            UpdateTimer();
        }

        private async Task PollAsync()
        {
            string? path = _CurrentPath;
            if (path == null || _Reading) return;
            _Reading = true;
            try
            {
                long offset = _Offset;
                LogReadResult result = await Task.Run(() => LogTailReader.ReadFrom(path, offset)).ConfigureAwait(true);
                if (!String.Equals(path, _CurrentPath, StringComparison.Ordinal)) return;
                if (result.WasReset)
                {
                    _Lines.Clear();
                    _StartedMidFile = result.StartedMidFile;
                    Apply(result, true);
                }
                else if (result.Text.Length > 0 || !String.Equals(result.PartialLine, _Partial, StringComparison.Ordinal))
                {
                    if (result.StartedMidFile) _StartedMidFile = true;
                    Apply(result, false);
                }
            }
            catch (FileNotFoundException)
            {
                // Rotated away; keep what is shown.
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                _FileInfo.Text = HarborText.T("{{path}}  (read failed: {{error}})", "path", path, "error", ex.Message);
            }
            finally
            {
                _Reading = false;
            }
        }

        private void Apply(LogReadResult result, bool replace)
        {
            if (replace) _Lines.Clear();
            if (result.Text.Length > 0)
            {
                string[] lines = result.Text.Split('\n');
                // Text ends with a newline, so the last element is empty.
                for (int i = 0; i < lines.Length - 1; i++) _Lines.Add(lines[i].TrimEnd('\r'));
            }

            if (_Lines.Count > _MaxViewerLines)
            {
                _Lines.RemoveRange(0, _Lines.Count - _MaxViewerLines);
                _StartedMidFile = true;
            }

            _Partial = result.PartialLine;
            _Offset = result.EndOffset;
            string info = (_CurrentPath ?? "") + "  -  " + DirectoryUsage.FormatBytes(result.FileLength);
            _FileInfo.Text = _StartedMidFile ? HarborText.T("{{file}}  -  showing the end", "file", info) : info;
            Render(replace);
        }

        private void Render(bool scrollToEnd)
        {
            if (_CurrentPath == null) return;
            bool atEnd = scrollToEnd || _Viewer.CaretIndex >= (_Viewer.Text?.Length ?? 0) - 1;

            List<string> visible = _Lines;
            int minimum = _Severity.SelectedIndex <= 0 ? 0 : _Severity.SelectedIndex;
            if (minimum > 0) visible = LogSeverityFilter.Filter(_Lines, minimum);

            string text = String.Join("\n", visible);
            if (_Partial.Length > 0) text += (text.Length > 0 ? "\n" : "") + _Partial;
            if (text.Length == 0) text = minimum > 0 && _Lines.Count > 0 ? HarborText.T("(no lines at this level)") : HarborText.T("(empty)");
            _Viewer.Text = text;
            if (atEnd || (_Follow.IsChecked == true))
            {
                // After layout has measured the new text; setting the caret earlier can leave the view at the top.
                Dispatcher.UIThread.Post(() =>
                {
                    int length = _Viewer.Text?.Length ?? 0;
                    _Viewer.CaretIndex = length;
                    _Viewer.ScrollToLine(Math.Max(0, _Viewer.GetLineCount() - 1));
                }, DispatcherPriority.Background);
            }
        }

        private void ShowNothing(string message)
        {
            _CurrentPath = null;
            _Lines.Clear();
            _Partial = String.Empty;
            _FileTitle.Text = HarborText.T("No log selected");
            _FileId.IsVisible = false;
            _FileInfo.Text = String.Empty;
            _Viewer.Text = message;
            UpdateTimer();
        }

        private static string IdLabel(string id)
        {
            if (id.StartsWith(Armada.Core.Constants.CaptainIdPrefix, StringComparison.Ordinal)) return "Captain ID";
            if (id.StartsWith(Armada.Core.Constants.MissionIdPrefix, StringComparison.Ordinal)) return "Mission ID";
            return "ID";
        }

        private void UpdateTimer()
        {
            if (_Follow.IsChecked == true && _CurrentPath != null && _Attached) _FollowTimer.Start();
            else _FollowTimer.Stop();
        }

        private void FindNext()
        {
            string needle = _Find.Text ?? String.Empty;
            string haystack = _Viewer.Text ?? String.Empty;
            if (needle.Length == 0 || haystack.Length == 0) return;

            // Stop following so the match stays in view.
            _Follow.IsChecked = false;
            int from = Math.Max(_Viewer.SelectionEnd, _Viewer.SelectionStart);
            int index = haystack.IndexOf(needle, Math.Min(from, haystack.Length), StringComparison.OrdinalIgnoreCase);
            if (index < 0) index = haystack.IndexOf(needle, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
            {
                _FileInfo.Text = HarborText.T("\"{{text}}\" not found.", "text", needle);
                return;
            }

            _Viewer.Focus();
            _Viewer.CaretIndex = index;
            _Viewer.SelectionStart = index;
            _Viewer.SelectionEnd = index + needle.Length;
        }

        private async Task CopyAsync()
        {
            TopLevel? top = TopLevel.GetTopLevel(this);
            if (top?.Clipboard == null) return;
            string selected = _Viewer.SelectedText;
            await top.Clipboard.SetTextAsync(String.IsNullOrEmpty(selected) ? _Viewer.Text ?? String.Empty : selected).ConfigureAwait(true);
        }

        private void OpenExternally()
        {
            if (_CurrentPath == null) return;
            if (!PlatformShell.Open(_CurrentPath, out string? error)) _FileInfo.Text = HarborText.T("Could not open: {{error}}", "error", error);
        }

        private void RevealCurrent()
        {
            if (_CurrentPath == null) return;
            if (!PlatformShell.Reveal(_CurrentPath, out string? error)) _FileInfo.Text = HarborText.T("Could not show: {{error}}", "error", error);
        }

        private void OpenCategoryFolder()
        {
            if (_Category.SelectedItem is not LogSource source) return;
            if (source.Kind != LogSourceEnum.Admiral) Directory.CreateDirectory(source.Directory);
            if (!Directory.Exists(source.Directory)) return;
            if (!PlatformShell.Open(source.Directory, out string? error)) _ListNote.Text = HarborText.T("Could not open: {{error}}", "error", error);
        }

        #endregion
    }
}
