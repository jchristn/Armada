namespace Armada.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text.Json;
    using Armada.Core;
    using Armada.Core.Harbor;
    using Armada.Core.Hosting;

    /// <summary>
    /// Configuration for the Harbor host runner: where to reach the Admiral, the dashboard URL to open, the
    /// Harbor's identity and advertised capabilities, and the credential material presented on the link.
    /// Loaded from a JSON file under the user profile; missing values fall back to sensible defaults.
    /// </summary>
    public class HarborAppSettings
    {
        #region Public-Members

        /// <summary>
        /// WebSocket URL of the Admiral's Harbor link (ws:// or wss://). The link is served on the main
        /// Admiral port (default 7890), not the MCP port.
        /// </summary>
        public string ServerLinkUrl { get; set; } = "ws://127.0.0.1:7890/v1.0/harbor/connect";

        /// <summary>
        /// Dashboard URL opened by the "Open Dashboard" action.
        /// </summary>
        public string DashboardUrl { get; set; } = "http://127.0.0.1:7890/dashboard";

        /// <summary>
        /// Harbor identifier (hbr_ prefix). Generated on first run when empty.
        /// </summary>
        public string HarborId { get; set; } = string.Empty;

        /// <summary>
        /// Human-facing Harbor name. Defaults to the machine name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// User identifier sent as x-user-guid at connect. Informational only: the Admiral ignores it and takes
        /// the Harbor's owning user from the AccessKey credential (a Harbor without one has no owner). To make
        /// this "your" Harbor for user-scoped launch policies (requireHarborForLaunch), set AccessKey to a
        /// Harbor credential you own.
        /// </summary>
        public string UserId { get; set; } = string.Empty;

        /// <summary>
        /// Owning tenant identifier this Harbor registers under (sent as x-tenant-guid at connect). Empty
        /// registers the Harbor with no tenant.
        /// </summary>
        public string TenantId { get; set; } = string.Empty;

        /// <summary>
        /// Capabilities advertised at handshake (runtimes and tools available on this host).
        /// </summary>
        public List<string> Capabilities { get; set; } = new List<string> { "git" };

        /// <summary>
        /// Window color scheme: System (default, follows the operating system), Light, or Dark.
        /// </summary>
        public HarborAppearanceEnum Appearance { get; set; } = HarborAppearanceEnum.System;

        /// <summary>
        /// The app's language: "auto" (default, the system's language) or the code of a shipped language, such as "de".
        /// </summary>
        public string Language { get; set; } = Armada.Client.Localization.LocaleChoice.Auto;

        /// <summary>
        /// Whether the main window's Activity log shows every request and result (with request IDs and full paths)
        /// instead of the summary. Set by its Show details box.
        /// </summary>
        public bool ShowActivityDetails { get; set; } = false;

        /// <summary>
        /// Heartbeat interval in milliseconds; 0 disables heartbeats.
        /// </summary>
        public int HeartbeatIntervalMs { get; set; } = 15000;

        /// <summary>
        /// Maximum concurrent jobs this Harbor will accept.
        /// </summary>
        public int MaxConcurrentJobs { get; set; } = 16;

        /// <summary>
        /// Credential access key presented on the link, or empty for an unauthenticated local link.
        /// </summary>
        public string AccessKey { get; set; } = string.Empty;

        /// <summary>
        /// Credential secret presented on the link. Never logged.
        /// </summary>
        public string Secret { get; set; } = string.Empty;

        /// <summary>
        /// Folder mission docks (git worktrees) are created in, as &lt;vessel&gt;/&lt;mission&gt;. Empty means docks/ in
        /// <see cref="SettingsDirectory"/>. Must not be inside one of your checkouts.
        /// </summary>
        public string DocksDirectory { get; set; } = string.Empty;

        /// <summary>
        /// Folder the Harbor keeps its own bare clones in, for vessels with no checkout on this machine. Empty means
        /// repos/ in <see cref="SettingsDirectory"/>.
        /// </summary>
        public string ReposDirectory { get; set; } = string.Empty;

        /// <summary>
        /// The checkout on this machine for each vessel named here (by vessel name or ID). Mission docks are worktrees of
        /// that checkout, and LocalMerge lands into it.
        /// </summary>
        public List<HarborRepositoryMapping> Repositories { get; set; } = new List<HarborRepositoryMapping>();

        /// <summary>
        /// Folders searched (up to three levels deep) for checkouts whose remote matches a vessel's repository URL, for
        /// vessels not named in <see cref="Repositories"/>.
        /// </summary>
        public List<string> RepositoryRoots { get; set; } = new List<string>();

        /// <summary>
        /// Runtime login settings for the logins this Harbor hosts (managed root, launch variables, renewal, Antigravity
        /// capability check), the same tree as the Admiral's <c>RuntimeLogins</c>. Read at startup. Null restores the
        /// defaults.
        /// </summary>
        public Armada.Core.Settings.RuntimeLoginSettings RuntimeLogins
        {
            get => _RuntimeLogins;
            set => _RuntimeLogins = value ?? new Armada.Core.Settings.RuntimeLoginSettings();
        }

        #endregion

        #region Private-Members

        private Armada.Core.Settings.RuntimeLoginSettings _RuntimeLogins = new Armada.Core.Settings.RuntimeLoginSettings();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Load settings from the default path, applying defaults for any missing values and generating an
        /// identity on first run. A file that cannot be read gives the newest saved version that can, so this Harbor
        /// keeps its identity and its credential.
        /// </summary>
        /// <returns>The loaded settings.</returns>
        public static HarborAppSettings Load()
        {
            HarborAppSettings settings = new HarborAppSettings();
            string path = DefaultPath();

            try
            {
                string? json = SettingsFileStore.ReadNewestReadable(path, text => Parse(text) != null);
                if (json != null) settings = Parse(json)!;
            }
            catch
            {
                settings = new HarborAppSettings();
            }

            if (string.IsNullOrWhiteSpace(settings.HarborId))
                settings.HarborId = Constants.IdGenerator.GenerateKSortable(Constants.HarborIdPrefix, 24);
            if (string.IsNullOrWhiteSpace(settings.Name))
                settings.Name = Environment.MachineName;

            return settings;
        }

        /// <summary>
        /// Read settings from a file (such as a backup) exactly as written, without defaults for an identity.
        /// </summary>
        /// <param name="path">Settings file.</param>
        /// <param name="error">Why it could not be read, or null.</param>
        /// <returns>The settings, or null when the file could not be read or is not Harbor settings JSON.</returns>
        public static HarborAppSettings? TryLoadFile(string path, out string? error)
        {
            return SettingsFileStore.TryRead<HarborAppSettings>(path, out error);
        }

        /// <summary>
        /// Persist the settings to the default path. Best-effort; failures are swallowed (used at startup, where
        /// there is nobody to tell). Editors use <see cref="TrySave"/>.
        /// </summary>
        public void Save()
        {
            TrySave(out string? _);
        }

        /// <summary>
        /// Persist the settings to the default path atomically, keeping the previous file as a backup.
        /// </summary>
        /// <param name="error">Why the save failed, or null.</param>
        /// <returns>True when saved.</returns>
        public bool TrySave(out string? error)
        {
            try
            {
                SettingsFileStore.Save(DefaultPath(), JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }), 3);
                error = null;
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException)
            {
                error = ex.Message;
                return false;
            }
        }

        /// <summary>
        /// Check the settings for values Harbor cannot run with.
        /// </summary>
        /// <returns>One message per problem; empty when valid.</returns>
        public List<string> Validate()
        {
            List<string> errors = new List<string>();
            if (string.IsNullOrWhiteSpace(Name)) errors.Add(HarborText.T("Name is required."));
            if (!Uri.TryCreate(ServerLinkUrl, UriKind.Absolute, out Uri? link) || (link.Scheme != "ws" && link.Scheme != "wss"))
                errors.Add(HarborText.T("Admiral address must be an absolute ws:// or wss:// URL, for example ws://127.0.0.1:7890/v1.0/harbor/connect."));
            if (!Uri.TryCreate(DashboardUrl, UriKind.Absolute, out Uri? dashboard) || (dashboard.Scheme != Uri.UriSchemeHttp && dashboard.Scheme != Uri.UriSchemeHttps))
                errors.Add(HarborText.T("Dashboard address must be an absolute http:// or https:// URL."));
            if (HeartbeatIntervalMs < 0) errors.Add(HarborText.T("Heartbeat cannot be negative (0 turns heartbeats off)."));
            if (HeartbeatIntervalMs > 0 && HeartbeatIntervalMs < 1000) errors.Add(HarborText.T("Heartbeat must be at least 1000 ms, or 0 to turn heartbeats off."));
            if (MaxConcurrentJobs < 1 || MaxConcurrentJobs > 64) errors.Add(HarborText.T("Jobs at once must be between 1 and 64."));
            if (!string.IsNullOrWhiteSpace(Secret) && string.IsNullOrWhiteSpace(AccessKey)) errors.Add(HarborText.T("A secret needs a Harbor token."));
            if (!Armada.Client.Localization.LocaleChoice.IsValid(Language, HarborText.Languages)) errors.Add(HarborText.T("Language must be auto or a language Harbor ships."));
            errors.AddRange(BuildDockSettings().Validate());
            return errors;
        }

        /// <summary>
        /// A copy of these settings, for an editor to change without touching the live ones.
        /// </summary>
        /// <returns>The copy.</returns>
        public HarborAppSettings Clone()
        {
            HarborAppSettings copy = new HarborAppSettings();
            copy.CopyFrom(this);
            return copy;
        }

        /// <summary>
        /// Overwrite every value with another instance's.
        /// </summary>
        /// <param name="other">Source.</param>
        public void CopyFrom(HarborAppSettings other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            ServerLinkUrl = other.ServerLinkUrl;
            DashboardUrl = other.DashboardUrl;
            HarborId = other.HarborId;
            Name = other.Name;
            UserId = other.UserId;
            TenantId = other.TenantId;
            Capabilities = new List<string>(other.Capabilities ?? new List<string>());
            Appearance = other.Appearance;
            Language = String.IsNullOrWhiteSpace(other.Language) ? Armada.Client.Localization.LocaleChoice.Auto : other.Language;
            ShowActivityDetails = other.ShowActivityDetails;
            HeartbeatIntervalMs = other.HeartbeatIntervalMs;
            MaxConcurrentJobs = other.MaxConcurrentJobs;
            AccessKey = other.AccessKey;
            Secret = other.Secret;
            DocksDirectory = other.DocksDirectory;
            ReposDirectory = other.ReposDirectory;
            Repositories = new List<HarborRepositoryMapping>();
            foreach (HarborRepositoryMapping mapping in other.Repositories ?? new List<HarborRepositoryMapping>())
                if (mapping != null) Repositories.Add(new HarborRepositoryMapping(mapping.Vessel, mapping.Path));
            RepositoryRoots = new List<string>(other.RepositoryRoots ?? new List<string>());
        }

        /// <summary>
        /// The repository and dock settings the Harbor serves mission docks with, with the default folders filled in.
        /// </summary>
        /// <returns>The dock settings.</returns>
        public HarborDockSettings BuildDockSettings()
        {
            HarborDockSettings settings = new HarborDockSettings();
            settings.DocksDirectory = string.IsNullOrWhiteSpace(DocksDirectory) ? DefaultDocksDirectory() : DocksDirectory.Trim();
            settings.ReposDirectory = string.IsNullOrWhiteSpace(ReposDirectory) ? DefaultReposDirectory() : ReposDirectory.Trim();
            foreach (HarborRepositoryMapping mapping in Repositories ?? new List<HarborRepositoryMapping>())
                if (mapping != null) settings.Repositories.Add(new HarborRepositoryMapping((mapping.Vessel ?? string.Empty).Trim(), (mapping.Path ?? string.Empty).Trim()));
            foreach (string root in RepositoryRoots ?? new List<string>())
                if (!string.IsNullOrWhiteSpace(root)) settings.RepositoryRoots.Add(root.Trim());
            return settings;
        }

        /// <summary>
        /// The default docks folder (docks/ in <see cref="SettingsDirectory"/>).
        /// </summary>
        /// <returns>Full path.</returns>
        public static string DefaultDocksDirectory()
        {
            return Path.Combine(SettingsDirectory(), "docks");
        }

        /// <summary>
        /// The default folder for the Harbor's own clones (repos/ in <see cref="SettingsDirectory"/>).
        /// </summary>
        /// <returns>Full path.</returns>
        public static string DefaultReposDirectory()
        {
            return Path.Combine(SettingsDirectory(), "repos");
        }

        /// <summary>
        /// The Harbor settings file: settings.json in <see cref="SettingsDirectory"/>.
        /// </summary>
        /// <returns>Full path.</returns>
        public static string DefaultPath()
        {
            return Path.Combine(SettingsDirectory(), "settings.json");
        }

        /// <summary>
        /// Harbor's own log folder (logs/ in <see cref="SettingsDirectory"/>).
        /// </summary>
        /// <returns>Full path.</returns>
        public static string LogDirectory()
        {
            return Path.Combine(SettingsDirectory(), "logs");
        }

        /// <summary>
        /// The Harbor settings folder: ~/.armada-harbor, or the folder named by the ARMADA_HARBOR_HOME environment
        /// variable (to run a second Harbor on one computer, for example against a test Admiral, without touching the
        /// first one's settings, docks, and logs).
        /// </summary>
        /// <returns>Full path.</returns>
        public static string SettingsDirectory()
        {
            string? overrideDir = Environment.GetEnvironmentVariable("ARMADA_HARBOR_HOME");
            if (!String.IsNullOrWhiteSpace(overrideDir)) return Path.GetFullPath(overrideDir.Trim());
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return Path.Combine(home, ".armada-harbor");
        }

        /// <summary>
        /// The secrets that live only on this computer (AG-8.33). Their key is in the operating system's credential store, or in
        /// an owner-only file for a Harbor with a folder of its own (ARMADA_HARBOR_HOME) and where there is no such store.
        /// </summary>
        /// <returns>The store.</returns>
        public static Armada.Core.Harbor.HostSecretStore OpenHeldSecrets()
        {
            return Armada.Core.Harbor.HostSecretStore.ForHarbor(SettingsDirectory(), String.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ARMADA_HARBOR_HOME")));
        }

        /// <summary>
        /// The folder this Harbor resolves the default runtime login root under (UX2-T20): the ARMADA_HARBOR_HOME folder when
        /// that variable is set, so a relocated Harbor creates its logins in <c>&lt;ARMADA_HARBOR_HOME&gt;/logins</c> and
        /// nothing under the real home; null otherwise, which keeps the 1.6.0 default <c>~/.armada/logins</c>.
        /// </summary>
        /// <returns>Full path, or null.</returns>
        public static string? LoginDataDirectory()
        {
            string? overrideDir = Environment.GetEnvironmentVariable("ARMADA_HARBOR_HOME");
            return String.IsNullOrWhiteSpace(overrideDir) ? null : SettingsDirectory();
        }

        #endregion

        #region Private-Methods

        private static HarborAppSettings? Parse(string json)
        {
            try
            {
                return JsonSerializer.Deserialize<HarborAppSettings>(json);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        #endregion
    }
}
