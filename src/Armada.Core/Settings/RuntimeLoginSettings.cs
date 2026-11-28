namespace Armada.Core.Settings
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using Armada.Core.Enums;

    /// <summary>
    /// Runtime login settings (ArmadaSettings.RuntimeLogins), the one settings tree for runtime logins: where managed login
    /// directories live on a host, how often logins are verified and their usage refreshed, when an idle subscription
    /// sign-in is renewed, how bound captains are launched (<see cref="Launch"/>), and the Antigravity capability check.
    /// Out-of-range values are clamped to the documented bounds so the settings file, the model and every API agree on
    /// the effective value. The Admiral and every Harbor read the same tree. Not thread safe.
    /// </summary>
    public class RuntimeLoginSettings
    {
        #region Public-Members

        /// <summary>
        /// The <see cref="ManagedRoot"/> default as text, <c>~/.armada/logins</c>. While the setting has this value, each host
        /// resolves it under its own data directory: the Admiral to <c>&lt;DataDirectory&gt;/logins</c> (so
        /// <c>ARMADA_DATA_DIR</c> moves it, and with no override it is <c>~/.armada/logins</c>), a Harbor to
        /// <c>&lt;ARMADA_HARBOR_HOME&gt;/logins</c> when that is set and to <c>~/.armada/logins</c> otherwise.
        /// </summary>
        public const string DefaultManagedRoot = "~/.armada/logins";

        /// <summary>
        /// Root under which Armada assigns managed login directories on each host, in that host's form. Default
        /// <see cref="DefaultManagedRoot"/>, resolved under the host's data directory; any other value is used as written,
        /// with <c>~</c>, <c>$HOME</c> and <c>%USERPROFILE%</c> expanded on the host. Null or blank restores the default. A
        /// directory is created only when its sign-in runs (or a terminal is opened for it), an API key is written or a
        /// sign-in is imported, never when sign-in commands are shown or a login is added.
        /// </summary>
        public string ManagedRoot
        {
            get => _ManagedRoot;
            set => _ManagedRoot = String.IsNullOrWhiteSpace(value) ? _DefaultManagedRoot : value.Trim();
        }

        /// <summary>
        /// Minutes between automatic verifications of a login (account, plan, sign-in state). Default 60, clamped to 5..1440.
        /// </summary>
        public int VerifyIntervalMinutes
        {
            get => _VerifyIntervalMinutes;
            set => _VerifyIntervalMinutes = Clamp(value, 5, 1440);
        }

        /// <summary>
        /// Whether the Admiral re-verifies active logins on its own every <see cref="VerifyIntervalMinutes"/>. Default
        /// true. False stops only the scheduled pass: Verify on any surface still probes a login on demand, and launches
        /// are unchanged. Turn it off on a demo or test Admiral whose logins point at directories that do not exist, so
        /// their recorded state is kept.
        /// </summary>
        public bool VerificationEnabled { get; set; } = true;

        /// <summary>
        /// Whether a host renews an idle subscription sign-in before it expires (see <see cref="RenewalLeadMinutes"/>)
        /// during its usage refresh. Default true. False leaves every sign-in as the CLI wrote it; the CLI still renews
        /// it when a captain runs.
        /// </summary>
        public bool RenewalEnabled { get; set; } = true;

        /// <summary>
        /// Deadline in seconds for one verification probe (a CLI status call) on the login's host. Default 20, clamped to
        /// 5..120.
        /// </summary>
        public int ProbeTimeoutSeconds
        {
            get => _ProbeTimeoutSeconds;
            set => _ProbeTimeoutSeconds = Clamp(value, 5, 120);
        }

        /// <summary>
        /// Days before a reported sign-in expiry at which surfaces warn. Default 7, clamped to 1..90.
        /// </summary>
        public int ExpiryWarningDays
        {
            get => _ExpiryWarningDays;
            set => _ExpiryWarningDays = Clamp(value, 1, 90);
        }

        /// <summary>
        /// How surfaces show a login's account email. Default <see cref="RuntimeLoginIdentityDisplayEnum.Full"/>.
        /// </summary>
        public RuntimeLoginIdentityDisplayEnum IdentityDisplay { get; set; } = RuntimeLoginIdentityDisplayEnum.Full;

        /// <summary>
        /// Whether the Admiral may open a sign-in terminal on its own desktop for a login hosted on the Admiral
        /// (<c>POST /api/v1/runtime-logins/{id}/open-terminal</c>). Default false: an Admiral usually runs as a service, in a
        /// container or on a remote server, where a terminal would open on nobody's screen or not at all. Set it true only
        /// when the Admiral runs in a desktop session the operator sits at; even then the terminal opens only when that
        /// session is detected (not a container, a Windows service, or Linux without DISPLAY or WAYLAND_DISPLAY). Harbor
        /// logins ignore this setting; they follow the Harbor's <c>runtime-login-terminal</c> capability.
        /// </summary>
        public bool AdmiralOpensSignInTerminal { get; set; } = false;

        /// <summary>
        /// Minutes before access-token expiry at which an idle subscription sign-in is renewed on its host. Default 30,
        /// clamped to 5..240. A larger value renews earlier; renewal never runs while a mission holds the login.
        /// </summary>
        public int RenewalLeadMinutes
        {
            get => _RenewalLeadMinutes;
            set => _RenewalLeadMinutes = Clamp(value, 5, 240);
        }

        /// <summary>
        /// Longest interval, in minutes, between usage refreshes of each active subscription login, whether or not it has
        /// missions. Default 15, clamped to 5..120. A captain-level capture interval shorter than this still applies.
        /// </summary>
        public int UsageRefreshMinutes
        {
            get => _UsageRefreshMinutes;
            set => _UsageRefreshMinutes = Clamp(value, 5, 120);
        }

        /// <summary>
        /// How a host launches captains bound to a login: inherited credential variables stripped, the API key file and
        /// the per-harness key variables. Null restores the defaults.
        /// </summary>
        public RuntimeLoginLaunchSettings Launch
        {
            get => _Launch;
            set => _Launch = value ?? new RuntimeLoginLaunchSettings();
        }

        /// <summary>
        /// Oldest <c>agy</c> version allowed for Antigravity Google-account logins. Default "1.5.7" (the oldest version whose
        /// account isolation was verified). A numeric major.minor[.patch[.build]] version; null or blank restores the default.
        /// Versions below it are refused at launch with a message naming the minimum.
        /// </summary>
        /// <exception cref="ArgumentException">The value is not a numeric version.</exception>
        public string AntigravityMinimumVersion
        {
            get => _AntigravityMinimumVersion;
            set
            {
                if (String.IsNullOrWhiteSpace(value))
                {
                    _AntigravityMinimumVersion = _DefaultAntigravityMinimumVersion;
                    return;
                }

                string trimmed = value.Trim();
                if (!IsNumericVersion(trimmed))
                    throw new ArgumentException("AntigravityMinimumVersion must be a numeric version such as 1.5.7.", nameof(AntigravityMinimumVersion));
                _AntigravityMinimumVersion = trimmed;
            }
        }

        /// <summary>
        /// <c>agy</c> versions verified with Armada. Default 1.5.7 and 1.5.18. Used only to suppress the one-time "not yet
        /// verified with Armada" warning; a version outside the list still launches. Null restores the defaults; blank
        /// entries are dropped.
        /// </summary>
        [Armada.Core.Services.CollectionBound(64, Reason = "Configured agy versions verified with Armada")]
        public List<string> AntigravityKnownGoodVersions
        {
            get => _AntigravityKnownGoodVersions;
            set => _AntigravityKnownGoodVersions = CleanVersions(value);
        }

        /// <summary>
        /// Time limit in seconds for each <c>agy</c> capability probe process (<c>agy --version</c> and the profile
        /// isolation check). Default 5, clamped to 1..120.
        /// </summary>
        public int AntigravityProbeTimeoutSeconds
        {
            get => _AntigravityProbeTimeoutSeconds;
            set => _AntigravityProbeTimeoutSeconds = Clamp(value, 1, 120);
        }

        #endregion

        #region Private-Members

        private static readonly string _DefaultManagedRoot = DefaultManagedRoot;
        private static readonly string _DefaultAntigravityMinimumVersion = "1.5.7";
        private static readonly string[] _DefaultAntigravityKnownGoodVersions = new string[] { "1.5.7", "1.5.18" };

        private string _ManagedRoot = _DefaultManagedRoot;
        private int _VerifyIntervalMinutes = 60;
        private int _ProbeTimeoutSeconds = 20;
        private int _ExpiryWarningDays = 7;
        private int _RenewalLeadMinutes = 30;
        private int _UsageRefreshMinutes = 15;
        private RuntimeLoginLaunchSettings _Launch = new RuntimeLoginLaunchSettings();
        private string _AntigravityMinimumVersion = _DefaultAntigravityMinimumVersion;
        private List<string> _AntigravityKnownGoodVersions = new List<string>(_DefaultAntigravityKnownGoodVersions);
        private int _AntigravityProbeTimeoutSeconds = 5;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with defaults.
        /// </summary>
        public RuntimeLoginSettings()
        {
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a managed root is the default text (<see cref="DefaultManagedRoot"/>, or null or blank, which the setting
        /// turns into the default), which each host resolves under its own data directory.
        /// </summary>
        /// <param name="managedRoot">The managed root as configured, or null.</param>
        /// <returns>True for the default.</returns>
        public static bool IsDefaultManagedRoot(string? managedRoot)
        {
            return String.IsNullOrWhiteSpace(managedRoot) || String.Equals(managedRoot.Trim(), DefaultManagedRoot, StringComparison.Ordinal);
        }

        #endregion

        #region Private-Methods

        private static bool IsNumericVersion(string value)
        {
            string[] parts = value.Split('.');
            if (parts.Length < 2 || parts.Length > 4) return false;
            foreach (string part in parts)
            {
                if (part.Length == 0 || !Int32.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out int _)) return false;
            }
            return true;
        }

        private static List<string> CleanVersions(List<string>? values)
        {
            if (values == null) return new List<string>(_DefaultAntigravityKnownGoodVersions);
            List<string> cleaned = new List<string>();
            foreach (string value in values)
            {
                if (String.IsNullOrWhiteSpace(value)) continue;
                string trimmed = value.Trim();
                if (!cleaned.Contains(trimmed)) cleaned.Add(trimmed);
            }
            return cleaned;
        }

        private static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        #endregion
    }
}
