namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using Armada.Core.Enums;
    using Armada.Core.Settings;

    /// <summary>
    /// The members of a <c>RuntimeLogins</c> settings update that the caller actually sent. Omitted members keep their
    /// current values, so sending only <c>VerifyIntervalMinutes</c> never resets the managed root, the launch settings or
    /// the API key variables. The same rule applies one level down to <see cref="Launch"/>. Numbers are clamped by the
    /// settings setters; an invalid <c>AntigravityMinimumVersion</c> is refused.
    /// </summary>
    public sealed class RuntimeLoginSettingsPatch
    {
        #region Public-Members

        /// <summary>Managed root, when sent (blank restores the default).</summary>
        public string? ManagedRoot { get; set; }

        /// <summary>Verification interval in minutes, when sent.</summary>
        public int? VerifyIntervalMinutes { get; set; }

        /// <summary>Scheduled verification switch, when sent.</summary>
        public bool? VerificationEnabled { get; set; }

        /// <summary>Idle renewal switch, when sent.</summary>
        public bool? RenewalEnabled { get; set; }

        /// <summary>Probe timeout in seconds, when sent.</summary>
        public int? ProbeTimeoutSeconds { get; set; }

        /// <summary>Expiry warning in days, when sent.</summary>
        public int? ExpiryWarningDays { get; set; }

        /// <summary>Identity display, when sent.</summary>
        public RuntimeLoginIdentityDisplayEnum? IdentityDisplay { get; set; }

        /// <summary>Whether the Admiral may open sign-in terminals on its own desktop, when sent.</summary>
        public bool? AdmiralOpensSignInTerminal { get; set; }

        /// <summary>Renewal lead in minutes, when sent.</summary>
        public int? RenewalLeadMinutes { get; set; }

        /// <summary>Usage refresh interval in minutes, when sent.</summary>
        public int? UsageRefreshMinutes { get; set; }

        /// <summary>Sent launch members, when the Launch group was sent.</summary>
        public RuntimeLoginLaunchSettingsPatch? Launch { get; set; }

        /// <summary>Oldest allowed agy version, when sent.</summary>
        public string? AntigravityMinimumVersion { get; set; }

        /// <summary>Verified agy versions, when sent (replaces the list).</summary>
        public List<string>? AntigravityKnownGoodVersions { get; set; }

        /// <summary>agy probe timeout in seconds, when sent.</summary>
        public int? AntigravityProbeTimeoutSeconds { get; set; }

        #endregion

        #region Private-Members

        private static readonly JsonSerializerOptions _CopyOptions = new JsonSerializerOptions();

        #endregion

        #region Public-Methods

        /// <summary>Return a copy of <paramref name="current"/> with every sent member applied; current is not changed.</summary>
        /// <param name="current">Current runtime login settings.</param>
        /// <returns>The merged settings.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="current"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a sent value is invalid (for example a non-numeric AntigravityMinimumVersion).</exception>
        public RuntimeLoginSettings ApplyTo(RuntimeLoginSettings current)
        {
            if (current == null) throw new ArgumentNullException(nameof(current));
            RuntimeLoginSettings merged = JsonSerializer.Deserialize<RuntimeLoginSettings>(JsonSerializer.Serialize(current, _CopyOptions), _CopyOptions)
                ?? new RuntimeLoginSettings();
            if (ManagedRoot != null) merged.ManagedRoot = ManagedRoot;
            if (VerifyIntervalMinutes.HasValue) merged.VerifyIntervalMinutes = VerifyIntervalMinutes.Value;
            if (VerificationEnabled.HasValue) merged.VerificationEnabled = VerificationEnabled.Value;
            if (RenewalEnabled.HasValue) merged.RenewalEnabled = RenewalEnabled.Value;
            if (ProbeTimeoutSeconds.HasValue) merged.ProbeTimeoutSeconds = ProbeTimeoutSeconds.Value;
            if (ExpiryWarningDays.HasValue) merged.ExpiryWarningDays = ExpiryWarningDays.Value;
            if (IdentityDisplay.HasValue) merged.IdentityDisplay = IdentityDisplay.Value;
            if (AdmiralOpensSignInTerminal.HasValue) merged.AdmiralOpensSignInTerminal = AdmiralOpensSignInTerminal.Value;
            if (RenewalLeadMinutes.HasValue) merged.RenewalLeadMinutes = RenewalLeadMinutes.Value;
            if (UsageRefreshMinutes.HasValue) merged.UsageRefreshMinutes = UsageRefreshMinutes.Value;
            if (Launch != null) Launch.ApplyTo(merged.Launch);
            if (AntigravityMinimumVersion != null) merged.AntigravityMinimumVersion = AntigravityMinimumVersion;
            if (AntigravityKnownGoodVersions != null) merged.AntigravityKnownGoodVersions = AntigravityKnownGoodVersions;
            if (AntigravityProbeTimeoutSeconds.HasValue) merged.AntigravityProbeTimeoutSeconds = AntigravityProbeTimeoutSeconds.Value;
            return merged;
        }

        #endregion
    }
}
