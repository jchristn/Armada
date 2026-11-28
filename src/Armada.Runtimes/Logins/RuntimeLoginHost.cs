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

        #region Private-Members

        private static RuntimeLoginEnvironmentPlanner _Planner = new RuntimeLoginEnvironmentPlanner();
        private static AntigravityCompatibilityProbe _AntigravityProbe = new AntigravityCompatibilityProbe();

        #endregion
    }
}
