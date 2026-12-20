namespace Armada.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Metrics;
    using Armada.Core.Hosting;
    using Avalonia.Threading;

    /// <summary>
    /// What the Harbor windows share: the live settings, the link (through the main window), where the linked
    /// Admiral's files are on this machine, and a REST client for that Admiral. Raises <see cref="Changed"/> on the UI
    /// thread whenever any of them changes, so menus and views can refresh.
    /// </summary>
    public class HarborSession
    {
        #region Public-Members

        /// <summary>
        /// Raised on the UI thread when the link state, settings, or Admiral paths change.
        /// </summary>
        public event EventHandler? Changed;

        /// <summary>
        /// The live Harbor settings. Edit a <see cref="HarborAppSettings.Clone"/> and apply it with
        /// <see cref="ApplySettings"/>.
        /// </summary>
        public HarborAppSettings Settings { get; }

        /// <summary>
        /// The main window, which runs the link.
        /// </summary>
        public MainWindow Window { get; }

        /// <summary>
        /// Where the linked Admiral's files are on this machine; null until first resolved.
        /// </summary>
        public LocalAdmiralInfo? Admiral { get; private set; } = null;

        /// <summary>
        /// This computer's harness logins (the Logins tab and the tray warning).
        /// </summary>
        public HarborLoginMonitor Logins { get; }

        /// <summary>
        /// The person signed in to the Admiral from this app, for what a Harbor credential may not do.
        /// </summary>
        public HarborPersonSession Person { get; }

        /// <summary>
        /// What waits for the signed-in person.
        /// </summary>
        public HarborNeedsYouMonitor NeedsYou { get; }

        /// <summary>
        /// The Admiral's REST base URL derived from the link URL, or null when the link URL is invalid.
        /// </summary>
        public string? RestBaseUrl
        {
            get { return LocalAdmiralInfo.RestBaseUrl(Settings.ServerLinkUrl); }
        }

        /// <summary>
        /// True when the Admiral's files on this machine are its own (see <see cref="LocalAdmiralInfo.IsLocal"/>).
        /// </summary>
        public bool IsAdmiralLocal
        {
            get { return Admiral != null && Admiral.IsLocal; }
        }

        #endregion

        #region Private-Members

        private int _ResolveGeneration = 0;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Live settings.</param>
        /// <param name="window">Main window.</param>
        public HarborSession(HarborAppSettings settings, MainWindow window)
        {
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Window = window ?? throw new ArgumentNullException(nameof(window));
            Window.StateChanged += (sender, args) => RaiseChanged();
            Person = new HarborPersonSession(() => RestBaseUrl, token => Dispatcher.UIThread.InvokeAsync(() => HarborSignInDialog.AskPasswordAsync(Window)), "Armada.Harbor/" + HarborDiagnostics.Version());
            Person.Changed += (sender, args) => RaiseChanged();
            NeedsYou = new HarborNeedsYouMonitor(() => Person.CreateClient());
            NeedsYou.Changed += (sender, args) => RaiseChanged();
            Logins = new HarborLoginMonitor(this);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Find the linked Admiral's files again (after the link URL changed, or to pick up a settings file that
        /// appeared). Raises <see cref="Changed"/> when done.
        /// </summary>
        /// <returns>Task.</returns>
        public async Task ResolveAdmiralAsync()
        {
            int generation = Interlocked.Increment(ref _ResolveGeneration);
            string url = Settings.ServerLinkUrl;
            LocalAdmiralInfo info = await Task.Run(() => LocalAdmiralInfo.ResolveAsync(url)).ConfigureAwait(false);
            Dispatcher.UIThread.Post(() =>
            {
                // A newer resolve (the URL changed again) wins.
                if (generation != _ResolveGeneration) return;
                Admiral = info;
                RaiseChanged();
            });
        }

        /// <summary>
        /// Validate and save edited settings, make them live, and reconnect when anything the link uses changed.
        /// </summary>
        /// <param name="edited">Edited copy of the settings.</param>
        /// <param name="errors">Validation or save errors.</param>
        /// <returns>True when applied.</returns>
        public bool ApplySettings(HarborAppSettings edited, out List<string> errors)
        {
            if (edited == null) throw new ArgumentNullException(nameof(edited));
            errors = edited.Validate();
            if (errors.Count > 0) return false;

            // The settings editor does not edit the Activity log's Show details choice; keep the live one, which the
            // main window may have changed while the editor was open.
            edited.ShowActivityDetails = Settings.ShowActivityDetails;
            bool linkChanged = LinkSettingsDiffer(Settings, edited);
            HarborAppSettings previous = Settings.Clone();
            Settings.CopyFrom(edited);
            if (!Settings.TrySave(out string? error))
            {
                Settings.CopyFrom(previous);
                errors.Add(HarborText.T("Could not save {{path}}: {{error}}", "path", HarborAppSettings.DefaultPath(), "error", error));
                return false;
            }

            if (Avalonia.Application.Current is App app) app.ApplyAppearance(Settings.Appearance);
            if (!String.Equals(previous.Language, Settings.Language, StringComparison.Ordinal)) ApplyLanguage();
            Window.RefreshSettingsDisplay();
            Window.ReportActivity("Settings saved");
            if (linkChanged && Window.IsLinkRunning) Window.Reconnect();
            if (!String.Equals(previous.ServerLinkUrl, Settings.ServerLinkUrl, StringComparison.Ordinal)) _ = ResolveAdmiralAsync();
            RaiseChanged();
            return true;
        }

        /// <summary>
        /// Show the app in the language its settings choose, now: the text on screen is translated again, the Admiral is
        /// told the language with each request (Accept-Language), and what waits in Needs You is worded in it.
        /// </summary>
        public void ApplyLanguage()
        {
            string locale = HarborText.Apply(Settings.Language);
            Person.AcceptLanguage = locale;
            NeedsYou.Localizer = HarborText.Localizer;
            Window.ReportActivity("Language: " + LanguageName(locale));
        }

        /// <summary>
        /// The name of a language in that language, such as "Deutsch".
        /// </summary>
        /// <param name="locale">Locale code.</param>
        /// <returns>Its name, or the code.</returns>
        public static string LanguageName(string locale)
        {
            foreach (Armada.Client.Models.I18nLocaleMeta meta in HarborText.Languages)
                if (String.Equals(meta.Code, locale, StringComparison.Ordinal)) return String.IsNullOrEmpty(meta.NativeLabel) ? meta.Code : meta.NativeLabel;
            return locale;
        }

        /// <summary>
        /// A REST client for the linked Admiral with this Harbor's own credential, which reads the Admiral's status and this
        /// Harbor, and nothing else. Dispose it after use.
        /// </summary>
        /// <param name="timeoutMs">Request timeout.</param>
        /// <returns>The client, or null when the link URL has no REST equivalent.</returns>
        public ArmadaClient? CreateClient(int timeoutMs = 10000)
        {
            string? baseUrl = RestBaseUrl;
            if (baseUrl == null) return null;

            ArmadaClientOptions options = new ArmadaClientOptions(baseUrl);
            options.TimeoutMs = timeoutMs;
            options.UserAgent = "Armada.Harbor/" + HarborDiagnostics.Version();
            options.AcceptLanguage = HarborText.Locale;
            if (!String.IsNullOrWhiteSpace(Settings.AccessKey)) options.BearerToken = Settings.AccessKey.Trim();
            return new ArmadaClient(options);
        }

        /// <summary>
        /// A feed of this Harbor's own metrics from the linked Admiral, read with <see cref="CreateClient"/>'s credential
        /// and the current Harbor ID.
        /// </summary>
        /// <returns>The feed.</returns>
        public HarborMetricsFeed CreateMetricsFeed()
        {
            return new HarborMetricsFeed(() => CreateClient(8000), () => Settings.HarborId, () => IsAdmiralLocal);
        }

        /// <summary>
        /// Raise <see cref="Changed"/> (on the UI thread).
        /// </summary>
        public void RaiseChanged()
        {
            if (Dispatcher.UIThread.CheckAccess()) Changed?.Invoke(this, EventArgs.Empty);
            else Dispatcher.UIThread.Post(() => Changed?.Invoke(this, EventArgs.Empty));
        }

        #endregion

        #region Private-Methods

        private static bool LinkSettingsDiffer(HarborAppSettings a, HarborAppSettings b)
        {
            return !String.Equals(a.ServerLinkUrl, b.ServerLinkUrl, StringComparison.Ordinal)
                || !String.Equals(a.Name, b.Name, StringComparison.Ordinal)
                || !String.Equals(a.TenantId, b.TenantId, StringComparison.Ordinal)
                || !String.Equals(a.UserId, b.UserId, StringComparison.Ordinal)
                || !String.Equals(a.AccessKey, b.AccessKey, StringComparison.Ordinal)
                || !String.Equals(a.Secret, b.Secret, StringComparison.Ordinal)
                || a.HeartbeatIntervalMs != b.HeartbeatIntervalMs
                || a.MaxConcurrentJobs != b.MaxConcurrentJobs
                || !String.Equals(String.Join(",", a.Capabilities), String.Join(",", b.Capabilities), StringComparison.Ordinal);
        }

        #endregion
    }
}
