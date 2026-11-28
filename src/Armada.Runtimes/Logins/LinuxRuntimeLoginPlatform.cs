namespace Armada.Runtimes.Logins
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Linux, including a WSL distribution (its own host with its own home): POSIX permissions and ordinal (case-sensitive)
    /// path comparison. Thread safe once configured.
    /// </summary>
    public class LinuxRuntimeLoginPlatform : UnixRuntimeLoginPlatform
    {
        /// <inheritdoc />
        public override HostPlatformEnum Platform => HostPlatformEnum.Linux;

        /// <summary>
        /// Ordinal: Linux file systems are case-sensitive.
        /// </summary>
        public override StringComparison PathComparison => StringComparison.Ordinal;
    }
}
