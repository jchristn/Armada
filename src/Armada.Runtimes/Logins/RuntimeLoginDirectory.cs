namespace Armada.Runtimes.Logins
{
    using System;

    /// <summary>
    /// Resolves a runtime login's config directory on its own host with the host's <see cref="IRuntimeLoginPlatform"/>: a
    /// leading <c>~</c>, <c>$HOME</c>, <c>%USERPROFILE%</c> and other environment variables are expanded on this host, and
    /// the result is made absolute and normalized with this host's path rules. Launches (through
    /// <see cref="RuntimeLoginEnvironmentPlanner.Plan(Armada.Core.Enums.AgentRuntimeEnum, Armada.Core.Models.RuntimeLogin?)"/>)
    /// and usage probes resolve with the same platform method, so the value given to <c>CLAUDE_CONFIG_DIR</c> and the
    /// value hashed into Claude Code's Keychain service name are the same string. Thread safe.
    /// </summary>
    public static class RuntimeLoginDirectory
    {
        #region Public-Methods

        /// <summary>
        /// Resolve a configured directory on this host with the platform of <see cref="RuntimeLoginHost.Planner"/>.
        /// </summary>
        /// <param name="configured">Directory as the host wrote it, or null.</param>
        /// <returns>The absolute directory, or null when none is configured or it is not a usable local path.</returns>
        public static string? Resolve(string? configured)
        {
            return Resolve(configured, RuntimeLoginHost.Planner.Platform);
        }

        /// <summary>
        /// Resolve a configured directory with a given platform.
        /// </summary>
        /// <param name="configured">Directory as the host wrote it, or null.</param>
        /// <param name="platform">The host platform.</param>
        /// <returns>The absolute directory, or null when none is configured or it is not a usable local path.</returns>
        /// <exception cref="ArgumentNullException">platform is null.</exception>
        public static string? Resolve(string? configured, IRuntimeLoginPlatform platform)
        {
            if (platform == null) throw new ArgumentNullException(nameof(platform));
            if (String.IsNullOrWhiteSpace(configured)) return null;
            try
            {
                return platform.ResolveDirectory(configured);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        #endregion
    }
}
