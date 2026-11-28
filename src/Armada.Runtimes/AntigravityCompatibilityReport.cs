namespace Armada.Runtimes
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Outcome of <see cref="AntigravityCompatibilityProbe.CheckAsync"/> for one <c>agy</c> executable: the version it
    /// reported, the isolation capabilities a Google-account login needs that it lacks, and a warning for a version Armada
    /// has not verified. Only <see cref="MissingCapabilities"/> or a version below the minimum refuse a launch.
    /// </summary>
    public sealed class AntigravityCompatibilityReport
    {
        #region Public-Members

        /// <summary>
        /// The executable the report is for.
        /// </summary>
        public string Executable { get; set; } = "agy";

        /// <summary>
        /// The version <c>agy --version</c> printed (trimmed), or null when it printed nothing usable.
        /// </summary>
        public string? Version { get; set; } = null;

        /// <summary>
        /// True when the version is below <see cref="AntigravityCompatibilityProbe.MinimumVersion"/>.
        /// </summary>
        public bool BelowMinimumVersion { get; set; } = false;

        /// <summary>
        /// Capabilities the login needs that this executable lacks, each named for the user (empty when none).
        /// </summary>
        public List<string> MissingCapabilities { get; } = new List<string>();

        /// <summary>
        /// Warning for a version not in <see cref="AntigravityCompatibilityProbe.KnownGoodVersions"/>, or null.
        /// </summary>
        public string? Warning { get; set; } = null;

        /// <summary>
        /// True the first time this probe instance reports <see cref="Warning"/> for an executable and version, so the
        /// caller logs it once rather than on every launch.
        /// </summary>
        public bool WarningIsNew { get; set; } = false;

        /// <summary>
        /// True when the isolation check ran (Google-account logins), false when only the version was read.
        /// </summary>
        public bool IsolationChecked { get; set; } = false;

        /// <summary>
        /// True when a launch may proceed.
        /// </summary>
        public bool CanLaunch => !BelowMinimumVersion && MissingCapabilities.Count == 0;

        /// <summary>
        /// Why a launch is refused, naming what is missing, or null when it may proceed.
        /// </summary>
        public string? RefusalReason
        {
            get
            {
                if (CanLaunch) return null;
                string version = Version ?? "unknown version";
                List<string> parts = new List<string>();
                if (BelowMinimumVersion) parts.Add("version " + version + " is older than the minimum Armada supports for Google-account logins");
                foreach (string missing in MissingCapabilities) parts.Add(missing);
                return "Antigravity (" + Executable + ", " + version + ") cannot isolate this login: " + String.Join("; ", parts) + ". No session was started.";
            }
        }

        #endregion
    }
}
