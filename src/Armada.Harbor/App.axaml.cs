namespace Armada.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading.Tasks;
    using Armada.Core.Hosting;
    using Avalonia;
    using Avalonia.Controls;
    using Avalonia.Controls.ApplicationLifetimes;
    using Avalonia.Input.Platform;
    using Avalonia.Markup.Xaml;
    using Avalonia.Platform;
    using Avalonia.Styling;

    /// <summary>
    /// The Armada Harbor Avalonia application. Framework code-behind, so it is a partial class as Avalonia
    /// requires. Owns the shared session, the main, Status, and Settings windows, the menus (macOS application menu, window
    /// menu, tray menu), and the system tray icon, carries out the menu commands, and keeps the runner alive in the tray
    /// when the windows are closed.
    /// </summary>
    public partial class App : Application, IHarborMenuHost
    {
        #region Public-Members

        /// <summary>
        /// One-line link status for the top of the tray menu.
        /// </summary>
        public string StatusLine
        {
            get
            {
                if (_Window == null || _Settings == null) return HarborText.T("Starting...");
                string server = DescribeServer(_Settings.ServerLinkUrl);
                switch (_Window.LinkState)
                {
                    case HarborLinkStateEnum.Connected: return HarborText.T("Connected to {{server}}", "server", server);
                    case HarborLinkStateEnum.Connecting: return HarborText.T("Connecting to {{server}}...", "server", server);
                    case HarborLinkStateEnum.Disconnected: return HarborText.T("Disconnected from {{server}} (retrying)", "server", server);
                    case HarborLinkStateEnum.Error: return HarborText.T("Cannot reach {{server}} (retrying)", "server", server);
                    case HarborLinkStateEnum.Refused: return HarborText.Say(Armada.Core.Harbor.HarborRefusalText.TrayMessage(server, _Window.RefusalReason));
                    default: return HarborText.T("Not connected");
                }
            }
        }

        /// <summary>
        /// The tray's login warning while a login Armada uses on this computer is signed out, else null.
        /// </summary>
        public string? WarningLine
        {
            get { return _Session?.Logins.Warning; }
        }

        /// <inheritdoc />
        public string NeedsYouLine
        {
            get
            {
                if (_Session == null || !_Session.Person.IsSignedIn) return HarborText.T("Sign In to See Needs You...");
                int? count = _Session.NeedsYou.Count;
                return !count.HasValue ? HarborText.T("Needs You") : count.Value == 0 ? HarborText.T("Needs You: nothing waits") : HarborText.T("Needs You: {{count}}", "count", HarborText.Number(count.Value));
            }
        }

        /// <summary>
        /// The Harbor icon for windows, or null when the asset is missing.
        /// </summary>
        public WindowIcon? WindowIcon { get; private set; } = null;

        #endregion

        #region Private-Members

        private const int _DiagnosticsActivityLines = 60;
        private static readonly TimeSpan _NeedsYouInterval = TimeSpan.FromSeconds(30);
        private int _ShownCount = 0;

        private HarborAppSettings? _Settings;
        private MainWindow? _Window;
        private HarborSession? _Session;
        private StatusWindow? _StatusWindow;
        private SettingsWindow? _SettingsWindow;
        private AboutWindow? _About;
        private TrayIcon? _TrayIcon;
        private HarborMenuBuilder? _Menus;
        private IClassicDesktopStyleApplicationLifetime? _Desktop;
        private HarborQuitPrompt? _QuitPrompt;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Initialize the application from XAML and install the macOS application menu, which must be in place before
        /// Avalonia would create its default ("About Avalonia") one.
        /// </summary>
        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);
            HarborText.Install();
            HarborTooltips.Install();
            HarborTabKeyboard.Install();
            _Menus = new HarborMenuBuilder(this);
            NativeMenu.SetMenu(this, _Menus.BuildApplicationMenu());
        }

        /// <summary>
        /// Complete framework initialization: load settings, show the window, and install the tray icon.
        /// </summary>
        public override void OnFrameworkInitializationCompleted()
        {
            Program.UiStarted = true;
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                _Desktop = desktop;
                desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                WindowIcon = LoadIcon();

                _Settings = HarborAppSettings.Load();
                _Settings.Save();
                ApplyAppearance(_Settings.Appearance);
                HarborText.Apply(_Settings.Language);

                _Window = new MainWindow(_Settings);
                _Session = new HarborSession(_Settings, _Window);
                _Session.ApplyLanguage();
                HarborText.Changed += (sender, args) => RefreshMenus();
                _Session.Changed += (sender, args) => RefreshMenus();
                _Session.Logins.Changed += (sender, args) => RefreshMenus();
                // Every Harbor window (main, Status, Settings, About, dialogs) carries the menu bar, so the macOS
                // menu bar keeps its menus whichever window is in front.
                Window.WindowOpenedEvent.AddClassHandler<Window>((window, args) => AttachWindowMenu(window));
                AttachWindowMenu(_Window);

                if (Program.StartMinimized)
                {
                    // Started by the login item: stay in the menu bar / tray, but connect as if the window had opened.
                    MacActivationPolicy.HideFromDock();
                    _Window.StartAutoConnect();
                }
                else
                {
                    MacActivationPolicy.ShowInDock();
                    _Window.Show();
                }

                _QuitPrompt = new HarborQuitPrompt(() => _Window.LiveJobIds().Count, AskToQuitAsync, () => desktop.Shutdown());
                // On macOS the application menu's Quit (Command-Q) and the Dock icon's Quit arrive here, not as a menu command,
                // and so does a log-out, which Avalonia does not tell apart. On Windows and Linux only the end of the
                // session arrives here.
                desktop.ShutdownRequested += (sender, args) => args.Cancel = !_QuitPrompt.AllowShutdown(!OperatingSystem.IsMacOS());

                ApplyDockIcon();
                InstallTray();

                // macOS asks a running app to reopen when it is opened again (Finder, Spotlight, Launchpad, `open -a`)
                // or its Dock icon is clicked. The app allows one copy, so without this a Harbor started minimized by the
                // login item (or with its window closed) would look as though it did not start.
                if (TryGetFeature(typeof(IActivatableLifetime)) is IActivatableLifetime activatable)
                {
                    activatable.Activated += (sender, args) =>
                    {
                        if (args.Kind != ActivationKind.Reopen) return;
                        _Window?.LogInfo("Opened again; showing the window");
                        ShowWindow();
                    };
                }

                _ = _Session.ResolveAdmiralAsync();
                _Session.Logins.Start();
                StartNeedsYou();
            }

            base.OnFrameworkInitializationCompleted();
        }

        /// <summary>
        /// Apply a color scheme to the whole application. System follows the operating system's setting.
        /// </summary>
        /// <param name="appearance">Scheme to apply.</param>
        public void ApplyAppearance(HarborAppearanceEnum appearance)
        {
            if (appearance == HarborAppearanceEnum.Light) RequestedThemeVariant = ThemeVariant.Light;
            else if (appearance == HarborAppearanceEnum.Dark) RequestedThemeVariant = ThemeVariant.Dark;
            else RequestedThemeVariant = ThemeVariant.Default;
        }

        /// <summary>
        /// True when the menu command can run now.
        /// </summary>
        /// <param name="command">Command.</param>
        /// <returns>True when enabled.</returns>
        public bool CanExecute(HarborMenuCommandEnum command)
        {
            switch (command)
            {
                case HarborMenuCommandEnum.ShowWindow:
                case HarborMenuCommandEnum.About:
                case HarborMenuCommandEnum.OpenHarborFolder:
                case HarborMenuCommandEnum.Documentation:
                case HarborMenuCommandEnum.ReportIssue:
                case HarborMenuCommandEnum.Changelog:
                case HarborMenuCommandEnum.Community:
                case HarborMenuCommandEnum.Quit:
                case HarborMenuCommandEnum.BringAllToFront:
                case HarborMenuCommandEnum.Undo:
                case HarborMenuCommandEnum.Redo:
                case HarborMenuCommandEnum.Cut:
                case HarborMenuCommandEnum.Copy:
                case HarborMenuCommandEnum.Paste:
                case HarborMenuCommandEnum.SelectAll:
                    return true;
                case HarborMenuCommandEnum.AppearanceSystem:
                case HarborMenuCommandEnum.AppearanceLight:
                case HarborMenuCommandEnum.AppearanceDark:
                case HarborMenuCommandEnum.Settings:
                case HarborMenuCommandEnum.Status:
                case HarborMenuCommandEnum.Activity:
                case HarborMenuCommandEnum.Logs:
                case HarborMenuCommandEnum.Logins:
                case HarborMenuCommandEnum.CopyHarborId:
                case HarborMenuCommandEnum.CopyDiagnostics:
                case HarborMenuCommandEnum.NeedsYou:
                    return _Session != null;
                case HarborMenuCommandEnum.OpenDashboard:
                    return _Settings != null && !String.IsNullOrEmpty(_Settings.DashboardUrl);
                case HarborMenuCommandEnum.Connect:
                    return _Window != null && !_Window.IsLinkRunning;
                case HarborMenuCommandEnum.Disconnect:
                case HarborMenuCommandEnum.Reconnect:
                    return _Window != null && _Window.IsLinkRunning;
                case HarborMenuCommandEnum.CopyMcpUrl:
                    return !String.IsNullOrEmpty(_Window?.McpUrl);
                case HarborMenuCommandEnum.MinimizeWindow:
                case HarborMenuCommandEnum.CloseWindow:
                case HarborMenuCommandEnum.ZoomWindow:
                    return ActiveWindow() != null;
                default:
                    return false;
            }
        }

        /// <summary>
        /// True when the command is the current choice of a radio group: the saved color scheme.
        /// </summary>
        /// <param name="command">Command.</param>
        /// <returns>True when checked.</returns>
        public bool IsChecked(HarborMenuCommandEnum command)
        {
            if (_Settings == null) return false;
            HarborAppearanceEnum? appearance = AppearanceFor(command);
            return appearance.HasValue && appearance.Value == _Settings.Appearance;
        }

        /// <summary>
        /// Why the menu command is unavailable, or null.
        /// </summary>
        /// <param name="command">Command.</param>
        /// <returns>Reason, or null.</returns>
        public string? DisabledReason(HarborMenuCommandEnum command)
        {
            switch (command)
            {
                case HarborMenuCommandEnum.CopyMcpUrl:
                    return HarborText.T("The Admiral sends its MCP URL when the link connects.");
                default:
                    return null;
            }
        }

        /// <summary>
        /// Run a menu command. Does nothing when <see cref="CanExecute"/> is false.
        /// </summary>
        /// <param name="command">Command.</param>
        public void Execute(HarborMenuCommandEnum command)
        {
            if (!CanExecute(command)) return;

            switch (command)
            {
                case HarborMenuCommandEnum.ShowWindow:
                    ShowWindow();
                    break;
                case HarborMenuCommandEnum.About:
                    ShowAbout();
                    break;
                case HarborMenuCommandEnum.Settings:
                    ShowSettings(SettingsTabEnum.General);
                    break;
                case HarborMenuCommandEnum.Status:
                    ShowStatus(StatusTabEnum.Overview);
                    break;
                case HarborMenuCommandEnum.Activity:
                    ShowStatus(StatusTabEnum.Activity);
                    break;
                case HarborMenuCommandEnum.Logs:
                    ShowStatus(StatusTabEnum.Logs);
                    break;
                case HarborMenuCommandEnum.Logins:
                    ShowStatus(StatusTabEnum.Logins);
                    break;
                case HarborMenuCommandEnum.Connect:
                    _Window?.Connect();
                    break;
                case HarborMenuCommandEnum.Disconnect:
                    _Window?.Disconnect();
                    break;
                case HarborMenuCommandEnum.Reconnect:
                    _Window?.Reconnect();
                    break;
                case HarborMenuCommandEnum.CopyHarborId:
                    _ = CopyAsync(_Settings!.HarborId, "Harbor ID");
                    break;
                case HarborMenuCommandEnum.CopyMcpUrl:
                    _ = CopyAsync(_Window!.McpUrl!, "MCP URL");
                    break;
                case HarborMenuCommandEnum.OpenHarborFolder:
                    Directory.CreateDirectory(HarborAppSettings.SettingsDirectory());
                    Report(PlatformShell.Open(HarborAppSettings.SettingsDirectory(), out string? harborError), "Could not open the Harbor folder: {{error}}", harborError);
                    break;
                case HarborMenuCommandEnum.OpenDashboard:
                    if (_Settings == null || String.IsNullOrEmpty(_Settings.DashboardUrl)) break;
                    Report(PlatformShell.Open(_Settings.DashboardUrl, out string? dashboardError), "Could not open the dashboard: {{error}}", dashboardError);
                    break;
                case HarborMenuCommandEnum.NeedsYou:
                    _ = OpenNeedsYouAsync();
                    break;
                case HarborMenuCommandEnum.Documentation:
                    Report(PlatformShell.Open(HarborLinks.Documentation, out string? docsError), "Could not open the documentation: {{error}}", docsError);
                    break;
                case HarborMenuCommandEnum.Changelog:
                    Report(PlatformShell.Open(HarborLinks.Changelog, out string? changelogError), "Could not open the changelog: {{error}}", changelogError);
                    break;
                case HarborMenuCommandEnum.ReportIssue:
                    Report(PlatformShell.Open(HarborLinks.ReportIssue, out string? issueError), "Could not open the issue tracker: {{error}}", issueError);
                    break;
                case HarborMenuCommandEnum.Community:
                    Report(PlatformShell.Open(HarborLinks.Discord, out string? discordError), "Could not open the Discord server: {{error}}", discordError);
                    break;
                case HarborMenuCommandEnum.CopyDiagnostics:
                    _ = CopyAsync(BuildDiagnostics(), "Diagnostics");
                    break;
                case HarborMenuCommandEnum.MinimizeWindow:
                    ActiveWindow()?.SetValue(Window.WindowStateProperty, WindowState.Minimized);
                    break;
                case HarborMenuCommandEnum.CloseWindow:
                    ActiveWindow()?.Close();
                    break;
                case HarborMenuCommandEnum.ZoomWindow:
                    Zoom(ActiveWindow());
                    break;
                case HarborMenuCommandEnum.BringAllToFront:
                    BringAllToFront();
                    break;
                case HarborMenuCommandEnum.Undo:
                case HarborMenuCommandEnum.Redo:
                case HarborMenuCommandEnum.Cut:
                case HarborMenuCommandEnum.Copy:
                case HarborMenuCommandEnum.Paste:
                case HarborMenuCommandEnum.SelectAll:
                    EditFocusedText(command);
                    break;
                case HarborMenuCommandEnum.AppearanceSystem:
                case HarborMenuCommandEnum.AppearanceLight:
                case HarborMenuCommandEnum.AppearanceDark:
                    SetAppearance(AppearanceFor(command)!.Value);
                    break;
                case HarborMenuCommandEnum.Quit:
                    _ = _QuitPrompt?.RequestAsync();
                    break;
            }

            RefreshMenus();
        }

        #endregion

        #region Private-Methods

        private void InstallTray()
        {
            // On macOS the menu bar icon is a template image: the black logo on transparent, which the system tints to
            // match the other menu bar icons in light and dark mode. Elsewhere the tray keeps the color logo.
            WindowIcon? macTemplate = OperatingSystem.IsMacOS() ? LoadIcon("logo-tray-dark.png") : null;
            _TrayIcon = new TrayIcon
            {
                Icon = macTemplate ?? WindowIcon,
                ToolTipText = "Armada Harbor",
                Menu = _Menus?.BuildTrayMenu(),
                IsVisible = true
            };
            if (macTemplate != null) MacOSProperties.SetIsTemplateIcon(_TrayIcon, true);
            _TrayIcon.Clicked += (sender, args) => ShowWindow();

            TrayIcons icons = new TrayIcons { _TrayIcon };
            TrayIcon.SetIcons(this, icons);
        }

        private void StartNeedsYou()
        {
            HarborSession session = _Session!;
            DesktopNotifier.Initialize(url => Avalonia.Threading.Dispatcher.UIThread.Post(() => OpenPage(url)));
            Avalonia.Threading.DispatcherTimer timer = new Avalonia.Threading.DispatcherTimer { Interval = _NeedsYouInterval };
            timer.Tick += (sender, args) => _ = ReadNeedsYouAsync();
            timer.Start();
            session.Person.Changed += (sender, args) => Avalonia.Threading.Dispatcher.UIThread.Post(() => _ = ReadNeedsYouAsync());
        }

        private async Task ReadNeedsYouAsync()
        {
            Armada.Client.HarborNotice? notice = await _Session!.NeedsYou.RefreshAsync().ConfigureAwait(true);
            if (notice == null) return;
            string? url = Armada.Core.Harbor.HarborRunningJobView.DashboardPage(_Settings!.DashboardUrl, notice.Href);
            if (!DesktopNotifier.Show(notice.Title, notice.Body, url, out string? error)) _Window?.LogInfo("Could not show a desktop notification: " + error);
        }

        private async Task OpenNeedsYouAsync()
        {
            if (!await HarborSignInDialog.EnsureAsync(ActiveWindow(), _Session!.Person).ConfigureAwait(true)) return;
            if (!_Session.NeedsYou.Count.HasValue) await ReadNeedsYouAsync().ConfigureAwait(true);
            OpenPage(Armada.Core.Harbor.HarborRunningJobView.DashboardPage(_Settings!.DashboardUrl, _Session.NeedsYou.Href));
        }

        private void OpenPage(string? url)
        {
            if (url == null) Report(false, "Could not open the dashboard: {{error}}", HarborText.T("the dashboard address in Settings is not an http or https address"));
            else Report(PlatformShell.Open(url, out string? error), "Could not open the dashboard: {{error}}", error);
        }

        private void AttachWindowMenu(Window window)
        {
            if (_Menus == null || NativeMenu.GetMenu(window) != null) return;
            NativeMenu menu = _Menus.BuildWindowMenu();
            NativeMenu.SetMenu(window, menu);
            window.Closed += (sender, args) => _Menus?.Release(menu);
        }

        private static HarborAppearanceEnum? AppearanceFor(HarborMenuCommandEnum command)
        {
            switch (command)
            {
                case HarborMenuCommandEnum.AppearanceSystem: return HarborAppearanceEnum.System;
                case HarborMenuCommandEnum.AppearanceLight: return HarborAppearanceEnum.Light;
                case HarborMenuCommandEnum.AppearanceDark: return HarborAppearanceEnum.Dark;
                default: return null;
            }
        }

        private void SetAppearance(HarborAppearanceEnum appearance)
        {
            if (_Session == null || _Session.Settings.Appearance == appearance) return;
            HarborAppSettings edited = _Session.Settings.Clone();
            edited.Appearance = appearance;
            if (!_Session.ApplySettings(edited, out List<string> errors))
            {
                Report(false, "Could not change the color scheme: {{error}}", String.Join("; ", errors));
            }
        }

        private void EditFocusedText(HarborMenuCommandEnum command)
        {
            // The Edit menu's shortcuts are the menu's key equivalents on macOS, so the menu, not the text field,
            // receives Command-C and the rest; pass them on to whatever text control has focus.
            object? focused = ActiveWindow()?.FocusManager?.GetFocusedElement();
            if (focused is TextBox text)
            {
                switch (command)
                {
                    case HarborMenuCommandEnum.Undo: text.Undo(); break;
                    case HarborMenuCommandEnum.Redo: text.Redo(); break;
                    case HarborMenuCommandEnum.Cut: text.Cut(); break;
                    case HarborMenuCommandEnum.Copy: text.Copy(); break;
                    case HarborMenuCommandEnum.Paste: text.Paste(); break;
                    case HarborMenuCommandEnum.SelectAll: text.SelectAll(); break;
                }
            }
            else if (focused is SelectableTextBlock block)
            {
                if (command == HarborMenuCommandEnum.Copy) block.Copy();
                else if (command == HarborMenuCommandEnum.SelectAll) block.SelectAll();
            }
        }

        private static void Zoom(Window? window)
        {
            if (window == null || !window.CanResize) return;
            window.WindowState = window.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        private void BringAllToFront()
        {
            if (_Desktop == null) return;
            Window? active = ActiveWindow();
            foreach (Window window in _Desktop.Windows)
            {
                if (window.IsVisible && window != active) window.Activate();
            }

            active?.Activate();
        }

        private void RefreshMenus()
        {
            _Menus?.Refresh();
            if (_TrayIcon != null)
            {
                // Windows and Linux users hover the tray icon more than they open its menu, so the login warning shows there too.
                string? warning = WarningLine;
                int count = _Session?.NeedsYou.Count ?? 0;
                if (count != _ShownCount)
                {
                    _ShownCount = count;
                    _TrayIcon.Icon = TrayCountIcon.Draw(TrayIconAsset(), count) ?? _TrayIcon.Icon;
                }

                List<string> parts = new List<string> { StatusLine.TrimEnd('.') };
                if (count > 0) parts.Add(HarborText.T("Needs You: {{count}}", "count", HarborText.Number(count)));
                if (!String.IsNullOrEmpty(warning)) parts.Add(HarborText.T("Warning: {{warning}}", "warning", warning));
                _TrayIcon.ToolTipText = HarborText.T("Armada Harbor - {{status}}", "status", String.Join(". ", parts));
            }
        }

        private static void ApplyDockIcon()
        {
            // Inside the .app bundle the Dock uses Contents/Resources/AppIcon.icns; the runtime icon is only the
            // fallback for dotnet run and the bare executable, which macOS would otherwise show as "exec".
            if (!OperatingSystem.IsMacOS() || MacActivationPolicy.IsRunningFromBundle()) return;

            try
            {
                using (Stream stream = AssetLoader.Open(new Uri("avares://Armada.Harbor/Assets/logo-macos.png")))
                {
                    MacDockIcon.TryApply(stream);
                }
            }
            catch (FileNotFoundException)
            {
                // Missing asset: keep the default Dock icon.
            }
        }

        private static string TrayIconAsset()
        {
            return OperatingSystem.IsMacOS() ? "logo-tray-dark.png" : "logo.png";
        }

        private static WindowIcon? LoadIcon(string asset = "logo.png")
        {
            try
            {
                using (Stream stream = AssetLoader.Open(new Uri("avares://Armada.Harbor/Assets/" + asset)))
                {
                    return new WindowIcon(stream);
                }
            }
            catch
            {
                return null;
            }
        }

        private void ShowWindow()
        {
            if (_Window == null) return;
            MacActivationPolicy.ShowInDock();
            MacActivationPolicy.Activate();
            _Window.Show();
            _Window.WindowState = WindowState.Normal;
            _Window.Activate();
        }

        /// <summary>
        /// Open Status &gt; Logs on a job's log (View Output in the Running now list).
        /// </summary>
        /// <param name="path">The job's log file.</param>
        /// <param name="entityId">The mission the job runs, or null.</param>
        public void ShowJobLog(string path, string? entityId)
        {
            StatusWindow? window = ShowStatus(StatusTabEnum.Logs);
            window?.ShowJobLog(path, entityId);
        }

        private StatusWindow? ShowStatus(StatusTabEnum tab)
        {
            if (_Session == null) return null;
            if (_StatusWindow == null)
            {
                StatusWindow window = new StatusWindow(_Session);
                AttachWindowMenu(window);
                window.Closed += (sender, args) =>
                {
                    _StatusWindow = null;
                    HarborDialog.HideFromDockWhenNoWindows();
                };
                _StatusWindow = window;
            }

            _StatusWindow.ShowTab(tab);
            Present(_StatusWindow);
            return _StatusWindow;
        }

        private SettingsWindow? ShowSettings(SettingsTabEnum tab)
        {
            if (_Session == null) return null;
            if (_SettingsWindow == null)
            {
                SettingsWindow window = new SettingsWindow(_Session);
                AttachWindowMenu(window);
                window.Closed += (sender, args) =>
                {
                    _SettingsWindow = null;
                    HarborDialog.HideFromDockWhenNoWindows();
                };
                _SettingsWindow = window;
            }

            _SettingsWindow.ShowTab(tab);
            Present(_SettingsWindow);
            return _SettingsWindow;
        }

        private static void Present(Window window)
        {
            // On macOS a window only comes forward while the app is a regular (Dock) app.
            MacActivationPolicy.ShowInDock();
            MacActivationPolicy.Activate();
            window.Show();
            if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
            window.Activate();
        }

        private void ShowAbout()
        {
            if (_Settings == null) return;
            if (_About != null)
            {
                _About.Activate();
                return;
            }

            MacActivationPolicy.ShowInDock();
            MacActivationPolicy.Activate();
            _About = new AboutWindow(_Settings, _Session?.Admiral, this);
            AttachWindowMenu(_About);
            _About.Closed += (sender, args) =>
            {
                _About = null;
                HarborDialog.HideFromDockWhenNoWindows();
            };
            _About.Show();
            _About.Activate();
        }

        private Window? ActiveWindow()
        {
            if (_Desktop != null)
            {
                foreach (Window window in _Desktop.Windows)
                {
                    if (window.IsActive) return window;
                }
            }

            return _Window;
        }

        private string BuildDiagnostics()
        {
            List<string> activity = _Window?.RecentActivity(_DiagnosticsActivityLines) ?? new List<string>();
            HarborLinkStateEnum state = _Window?.LinkState ?? HarborLinkStateEnum.Idle;
            return HarborDiagnostics.Build(_Settings!, state, _Window?.McpUrl, _Session?.Admiral, activity, _Window?.RefusalReason);
        }

        private async Task CopyAsync(string text, string what)
        {
            IClipboard? clipboard = (ActiveWindow() ?? _Window)?.Clipboard;
            if (clipboard == null)
            {
                ShowFailure(HarborText.T("Could not copy the {{what}}: {{error}}", "what", HarborText.T(what), "error", HarborText.T("no clipboard is available")), HarborText.English("Could not copy the {{what}}: {{error}}", "what", what, "error", "no clipboard is available"));
                return;
            }

            try
            {
                await clipboard.SetTextAsync(text);
                _Window?.ReportActivity(what + " copied to the clipboard");
            }
            catch (Exception ex)
            {
                ShowFailure(HarborText.T("Could not copy the {{what}}: {{error}}", "what", HarborText.T(what), "error", ex.Message), HarborText.English("Could not copy the {{what}}: {{error}}", "what", what, "error", ex.Message));
            }
        }

        // The sentence is English with an {{error}} placeholder; it is translated here.
        private void Report(bool succeeded, string sentence, string? error)
        {
            if (succeeded) return;
            ShowFailure(HarborText.T(sentence, "error", error ?? HarborText.T("unknown error")), HarborText.English(sentence, "error", error ?? "unknown error"));
        }

        // The Activity log is a record and stays English, as the event logs of the TUI and the dashboard do.
        private void ShowFailure(string message, string english)
        {
            _Window?.ReportActivity(english);
            // Seen even when the command came from the tray with every window closed.
            _ = HarborDialog.ShowMessageAsync(ActiveWindow(), "Armada Harbor", message);
        }

        private async Task<bool> AskToQuitAsync(int jobs)
        {
            string message = HarborText.T("{count, plural, one {One job is running on this computer and would stop.} other {# jobs are running on this computer and would stop.}} Work that is not finished may be lost or repeated.", "count", jobs);
            return await HarborDialog.ConfirmAsync(ActiveWindow(), "Quit Armada Harbor?", message, "Quit Anyway").ConfigureAwait(true);
        }

        private static string DescribeServer(string url)
        {
            if (Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)) return uri.Authority;
            return url;
        }

        #endregion
    }
}
