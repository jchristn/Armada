namespace Armada.Runtimes.Logins
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// macOS: POSIX permissions, case-insensitive path comparison (the default APFS volume format), and the OS-managed
    /// /var, /tmp and /etc links trusted by the link check. Thread safe once configured.
    /// </summary>
    public class MacOsRuntimeLoginPlatform : UnixRuntimeLoginPlatform
    {
        #region Public-Members

        /// <inheritdoc />
        public override HostPlatformEnum Platform => HostPlatformEnum.MacOs;

        /// <summary>
        /// Case-insensitive by default, matching default APFS volumes. Set <see cref="CaseSensitiveVolume"/> for a
        /// case-sensitive volume.
        /// </summary>
        public override StringComparison PathComparison => CaseSensitiveVolume ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

        /// <summary>
        /// Whether login directories live on a case-sensitive volume. Default false.
        /// </summary>
        public bool CaseSensitiveVolume { get; set; } = false;

        #endregion

        #region Private-Methods

        /// <inheritdoc />
        protected override List<string> DefaultTrustedLinkPaths()
        {
            return new List<string> { "/var", "/tmp", "/etc" };
        }

        #endregion
    }
}
