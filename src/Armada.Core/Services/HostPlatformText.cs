namespace Armada.Core.Services
{
    using Armada.Core.Enums;

    /// <summary>
    /// The name people know a host platform by ("macOS", never the enum name "MacOs"), for messages the server builds.
    /// </summary>
    public static class HostPlatformText
    {
        #region Public-Methods

        /// <summary>
        /// Display name of <paramref name="platform"/>: macOS, Windows or Linux, or "unknown" for an unreported platform.
        /// </summary>
        /// <param name="platform">Host platform.</param>
        /// <returns>Display name.</returns>
        public static string Display(HostPlatformEnum platform)
        {
            switch (platform)
            {
                case HostPlatformEnum.MacOs: return "macOS";
                case HostPlatformEnum.Windows: return "Windows";
                case HostPlatformEnum.Linux: return "Linux";
                default: return "unknown";
            }
        }

        #endregion
    }
}
