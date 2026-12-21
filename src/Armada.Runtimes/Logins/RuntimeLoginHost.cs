namespace Armada.Runtimes.Logins
{
    using System;
    using System.IO;
    using Armada.Core.Settings;

    /// <summary>
    /// Process-wide login state of this host (the Admiral process or a Harbor process): the leases every launch, usage
    /// check and exclusive login operation shares, and the planner launches use. Runtimes default to these; a host can
    /// replace the planner at startup (for example with configured settings). Thread safe.
    /// </summary>
    public static class RuntimeLoginHost
    {
        #region Public-Members

        /// <summary>
        /// The host's per-login leases.
        /// </summary>
        public static RuntimeLoginLeases Leases { get; } = new RuntimeLoginLeases();

        /// <summary>
        /// The planner launches use. Default: default settings and this host's platform.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public static RuntimeLoginEnvironmentPlanner Planner
        {
            get => _Planner;
            set => _Planner = value ?? throw new ArgumentNullException(nameof(Planner));
        }

        /// <summary>
        /// The Antigravity capability check run before every Google-account session on this host, cached per executable and
        /// version. Default: default settings; a host replaces it at startup with its configured settings.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public static AntigravityCompatibilityProbe AntigravityProbe
        {
            get => _AntigravityProbe;
            set => _AntigravityProbe = value ?? throw new ArgumentNullException(nameof(AntigravityProbe));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Rebuild <see cref="Planner"/> and <see cref="AntigravityProbe"/> from this host's runtime login settings (the
        /// Admiral at startup and after a settings update, a Harbor at startup). <see cref="Leases"/> is kept, so leases held
        /// by running launches stay valid. The managed root is the setting as written, expanded on this host.
        /// </summary>
        /// <param name="settings">The host's runtime login settings.</param>
        /// <exception cref="ArgumentNullException">settings is null.</exception>
        public static void Configure(RuntimeLoginSettings settings)
        {
            Configure(settings, null);
        }

        /// <summary>
        /// Rebuild <see cref="Planner"/> and <see cref="AntigravityProbe"/> from this host's runtime login settings, with the
        /// default managed root resolved under this host's data directory (UX2-T20): while <c>RuntimeLogins.ManagedRoot</c>
        /// is the default, new login directories go to <c>&lt;dataDirectory&gt;/logins</c>, so an Admiral started with
        /// <c>ARMADA_DATA_DIR</c> writes nothing under the real home. Any other root is used as written. Nothing is created.
        /// </summary>
        /// <param name="settings">The host's runtime login settings.</param>
        /// <param name="dataDirectory">This host's data directory, or null to expand the default root from the home directory.</param>
        /// <exception cref="ArgumentNullException">settings is null.</exception>
        public static void Configure(RuntimeLoginSettings settings, string? dataDirectory)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            IRuntimeLoginPlatform platform = RuntimeLoginPlatforms.For(RuntimeLoginPlatforms.CurrentPlatform());
            if (platform is RuntimeLoginPlatformBase configurable)
            {
                try { configurable.ManagedRoot = ManagedRootFor(configurable, settings.ManagedRoot, dataDirectory); }
                catch (ArgumentException) { }
            }

            _Planner = new RuntimeLoginEnvironmentPlanner(settings.Launch, platform);
            _AntigravityProbe = new AntigravityCompatibilityProbe
            {
                MinimumVersion = settings.AntigravityMinimumVersion,
                KnownGoodVersions = new System.Collections.Generic.List<string>(settings.AntigravityKnownGoodVersions),
                ProbeTimeout = TimeSpan.FromSeconds(settings.AntigravityProbeTimeoutSeconds)
            };
        }

        /// <summary>
        /// The managed root a host uses: <c>&lt;dataDirectory&gt;/logins</c> for the default setting when a data directory is
        /// given, otherwise the setting expanded on the host. Nothing is created.
        /// </summary>
        /// <param name="platform">The host's platform, for expansion.</param>
        /// <param name="managedRoot">The configured managed root, or null for the default.</param>
        /// <param name="dataDirectory">The host's data directory, or null.</param>
        /// <returns>The managed root.</returns>
        /// <exception cref="ArgumentNullException">platform is null.</exception>
        /// <exception cref="ArgumentException">The root cannot be expanded or resolved.</exception>
        public static string ManagedRootFor(RuntimeLoginPlatformBase platform, string? managedRoot, string? dataDirectory)
        {
            if (platform == null) throw new ArgumentNullException(nameof(platform));
            if (RuntimeLoginSettings.IsDefaultManagedRoot(managedRoot) && !String.IsNullOrWhiteSpace(dataDirectory))
                return Path.Combine(Path.GetFullPath(platform.ExpandPath(dataDirectory!)), "logins");
            string expanded = platform.ExpandPath(String.IsNullOrWhiteSpace(managedRoot) ? RuntimeLoginSettings.DefaultManagedRoot : managedRoot!);
            // The default is written with forward slashes: on Windows this turns them into the host's separator.
            return Path.IsPathFullyQualified(expanded) ? Path.GetFullPath(expanded) : expanded;
        }

        #endregion

        #region Private-Members

        private static RuntimeLoginEnvironmentPlanner _Planner = new RuntimeLoginEnvironmentPlanner();
        private static AntigravityCompatibilityProbe _AntigravityProbe = new AntigravityCompatibilityProbe();

        #endregion
    }
}
