namespace Armada.Core.Settings
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Runtime login settings (ArmadaSettings.RuntimeLogins): where managed login directories live on a host, how often
    /// logins are verified and their usage refreshed, and when an idle subscription sign-in is renewed. Out-of-range
    /// values are clamped to the documented bounds so the settings file, the model and every API agree on the effective
    /// value. Not thread safe.
    /// </summary>
    public class RuntimeLoginSettings
    {
        #region Public-Members

        /// <summary>
        /// Root under which Armada creates managed login directories on each host, in that host's form. Default
        /// <c>~/.armada/logins</c>; <c>~</c>, <c>$HOME</c> and <c>%USERPROFILE%</c> are expanded on the host. Null or blank
        /// restores the default.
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

        #endregion

        #region Private-Members

        private static readonly string _DefaultManagedRoot = "~/.armada/logins";

        private string _ManagedRoot = _DefaultManagedRoot;
        private int _VerifyIntervalMinutes = 60;
        private int _ProbeTimeoutSeconds = 20;
        private int _ExpiryWarningDays = 7;
        private int _RenewalLeadMinutes = 30;
        private int _UsageRefreshMinutes = 15;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with defaults.
        /// </summary>
        public RuntimeLoginSettings()
        {
        }

        #endregion

        #region Private-Methods

        private static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        #endregion
    }
}
