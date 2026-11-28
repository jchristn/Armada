namespace Armada.Runtimes.Logins
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Chooses the <see cref="IRuntimeLoginPlatform"/> for a host. Every per-OS difference in login handling goes through the
    /// returned instance instead of scattered OS checks. Thread safe.
    /// </summary>
    public static class RuntimeLoginPlatforms
    {
        #region Private-Members

        private static readonly Lazy<IRuntimeLoginPlatform> _Current = new Lazy<IRuntimeLoginPlatform>(() => For(CurrentPlatform()));

        #endregion

        #region Public-Methods

        /// <summary>
        /// The shared platform for this process's host, created on first use.
        /// </summary>
        /// <returns>The platform.</returns>
        public static IRuntimeLoginPlatform ForCurrentHost()
        {
            return _Current.Value;
        }

        /// <summary>
        /// This process's operating system.
        /// </summary>
        /// <returns>MacOs, Windows or Linux; Linux for any other Unix.</returns>
        public static HostPlatformEnum CurrentPlatform()
        {
            if (OperatingSystem.IsWindows()) return HostPlatformEnum.Windows;
            if (OperatingSystem.IsMacOS()) return HostPlatformEnum.MacOs;
            return HostPlatformEnum.Linux;
        }

        /// <summary>
        /// A new platform instance for an operating system.
        /// </summary>
        /// <param name="platform">The operating system; Unknown means this host's.</param>
        /// <returns>The platform.</returns>
        public static IRuntimeLoginPlatform For(HostPlatformEnum platform)
        {
            switch (platform)
            {
                case HostPlatformEnum.Windows:
                    return new WindowsRuntimeLoginPlatform();
                case HostPlatformEnum.MacOs:
                    return new MacOsRuntimeLoginPlatform();
                case HostPlatformEnum.Linux:
                    return new LinuxRuntimeLoginPlatform();
                default:
                    return For(CurrentPlatform());
            }
        }

        #endregion
    }
}
