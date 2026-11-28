namespace Armada.Helm.Commands
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Parses <c>--mode</c> values for runtime logins: <c>host-default</c>, <c>config-directory</c> (or <c>dir</c>) and
    /// <c>api-key</c>, or the enum names, in any case.
    /// </summary>
    public static class RuntimeLoginModeParser
    {
        #region Public-Members

        /// <summary>
        /// Accepted spellings, for help and error text.
        /// </summary>
        public static string AcceptedValues
        {
            get { return "host-default, config-directory, api-key"; }
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Parse a mode.
        /// </summary>
        /// <param name="value">Value to parse.</param>
        /// <param name="mode">The parsed mode.</param>
        /// <returns>True when the value is known.</returns>
        public static bool TryParse(string? value, out RuntimeLoginModeEnum mode)
        {
            mode = RuntimeLoginModeEnum.ConfigDirectory;
            if (String.IsNullOrWhiteSpace(value)) return false;
            string key = value.Trim().Replace("-", "", StringComparison.Ordinal).Replace("_", "", StringComparison.Ordinal).ToLowerInvariant();
            switch (key)
            {
                case "hostdefault":
                case "default":
                    mode = RuntimeLoginModeEnum.HostDefault;
                    return true;
                case "configdirectory":
                case "directory":
                case "dir":
                    mode = RuntimeLoginModeEnum.ConfigDirectory;
                    return true;
                case "apikey":
                case "key":
                    mode = RuntimeLoginModeEnum.ApiKey;
                    return true;
                default:
                    return false;
            }
        }

        #endregion
    }
}
