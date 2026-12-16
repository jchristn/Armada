namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// The one place that says what a hosted Admiral (1.8.0, <see cref="ArmadaSettings.HostedMode"/>) refuses so that no
    /// tenant can make the Admiral's own host run commands, touch its files or reach its network: in hosted mode the
    /// Admiral host is never used for tenant-driven work (commands, git, Workspace files, runtime logins, captain tool
    /// probes), for any tenant; that work runs on a connected Harbor. Vessels may not name paths on the Admiral host
    /// (only a global administrator may set LocalPath or WorkingDirectory), repository URLs must be https or ssh, a
    /// caller-supplied merge queue test command is ignored, and the global GitHub token serves only the default tenant.
    /// Hosted mode is read from the settings on every call, so a settings change takes effect at once. Outside hosted
    /// mode every method allows everything it did before. Thread-safe.
    /// </summary>
    public class HostedModePolicy
    {
        #region Public-Members

        /// <summary>
        /// Whether this Admiral is hosted.
        /// </summary>
        public bool IsHosted => _Settings.HostedMode;

        /// <summary>
        /// Whether tenant-driven work may run on the Admiral's own host: false in hosted mode.
        /// </summary>
        public bool AdmiralHostAllowed => !_Settings.HostedMode;

        #endregion

        #region Private-Members

        private readonly ArmadaSettings _Settings;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Admiral settings (HostedMode is read on every call).</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="settings"/> is null.</exception>
        public HostedModePolicy(ArmadaSettings settings)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Refuse work on the Admiral's own host in hosted mode.
        /// </summary>
        /// <param name="operation">What would run, in words (for example "Workspace commands").</param>
        /// <param name="guidance">What to do instead, or null for the standard guidance (connect a Harbor and set the
        /// vessel's preferred Harbor).</param>
        /// <exception cref="HostedModeRefusedException">Thrown in hosted mode.</exception>
        public void EnsureAdmiralHostAllowed(string operation, string? guidance = null)
        {
            if (!_Settings.HostedMode) return;
            throw guidance == null ? new HostedModeRefusedException(operation) : new HostedModeRefusedException(operation, guidance);
        }

        /// <summary>
        /// Check a vessel about to be created or updated. Always: its repository URL must pass
        /// <see cref="RepoUrlValidator"/> (hosted rules in hosted mode) when it is new or changed. In hosted mode, a caller
        /// other than a global administrator may not set or change LocalPath or WorkingDirectory (paths on the Admiral
        /// host); a value equal to the stored one is accepted, so a full replacement that sends it back still works.
        /// </summary>
        /// <param name="caller">The caller, or null for a system caller (treated as not a global administrator).</param>
        /// <param name="incoming">The vessel as it will be stored.</param>
        /// <param name="existing">The stored vessel for an update (or a copy of its RepoUrl, LocalPath and WorkingDirectory
        /// taken before the incoming values were applied), or null for a create.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="incoming"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the vessel is refused.</exception>
        public void EnsureVesselInputAllowed(AuthContext? caller, Vessel incoming, Vessel? existing = null)
        {
            if (incoming == null) throw new ArgumentNullException(nameof(incoming));
            bool hosted = _Settings.HostedMode;
            if (existing == null || !String.Equals(existing.RepoUrl, incoming.RepoUrl, StringComparison.Ordinal))
                RepoUrlValidator.Validate(incoming.RepoUrl, hosted, "repoUrl");

            if (!hosted || (caller != null && caller.IsAdmin)) return;
            if (SetsPath(incoming.LocalPath, existing?.LocalPath))
                throw new ArgumentException("This Admiral is hosted: a vessel cannot name a LocalPath on the Admiral's host. Leave LocalPath empty; checkouts live on your Harbor.", "localPath");
            if (SetsPath(incoming.WorkingDirectory, existing?.WorkingDirectory))
                throw new ArgumentException("This Admiral is hosted: a vessel cannot name a WorkingDirectory on the Admiral's host. Leave WorkingDirectory empty and map the repository in Harbor > Settings > Repositories.", "workingDirectory");
        }

        /// <summary>
        /// Prepare a merge queue entry a caller submitted: in hosted mode a test command from anyone but a global
        /// administrator is dropped (the vessel's configured commands still apply).
        /// </summary>
        /// <param name="entry">The submitted entry.</param>
        /// <param name="caller">The caller, or null.</param>
        /// <returns>True when a test command was dropped.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="entry"/> is null.</exception>
        public bool ScrubMergeEntry(MergeEntry entry, AuthContext? caller)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            if (!_Settings.HostedMode || (caller != null && caller.IsAdmin)) return false;
            if (entry.TestCommand == null) return false;
            entry.TestCommand = null;
            return true;
        }

        /// <summary>
        /// Whether the Admiral's global GitHub token may serve a vessel of this tenant: always outside hosted mode, and in
        /// hosted mode only for the default tenant (every other tenant sets its own token on the vessel).
        /// </summary>
        /// <param name="tenantId">The vessel's tenant.</param>
        /// <returns>True when the global token may be used.</returns>
        public bool MayUseGlobalGitHubToken(string? tenantId)
        {
            if (!_Settings.HostedMode) return true;
            return String.IsNullOrEmpty(tenantId) || String.Equals(tenantId, Constants.DefaultTenantId, StringComparison.Ordinal);
        }

        #endregion

        #region Private-Methods

        private static bool SetsPath(string? incoming, string? stored)
        {
            if (String.IsNullOrWhiteSpace(incoming)) return false;
            return !String.Equals(incoming, stored, StringComparison.Ordinal);
        }

        #endregion
    }
}
