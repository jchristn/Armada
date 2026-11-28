namespace Armada.Runtimes.Logins
{
    using System;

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
        /// by running launches stay valid.
        /// </summary>
        /// <param name="settings">The host's runtime login settings.</param>
        /// <exception cref="ArgumentNullException">settings is null.</exception>
        public static void Configure(Armada.Core.Settings.RuntimeLoginSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            IRuntimeLoginPlatform platform = RuntimeLoginPlatforms.For(RuntimeLoginPlatforms.CurrentPlatform());
            if (platform is RuntimeLoginPlatformBase configurable)
            {
                try { configurable.ManagedRoot = configurable.ExpandPath(settings.ManagedRoot); }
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

        #endregion

        #region Private-Members

        private static RuntimeLoginEnvironmentPlanner _Planner = new RuntimeLoginEnvironmentPlanner();
        private static AntigravityCompatibilityProbe _AntigravityProbe = new AntigravityCompatibilityProbe();

        #endregion
    }
}
