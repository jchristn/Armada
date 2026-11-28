namespace Armada.Runtimes.Logins
{
    using System;
    using System.IO;

    /// <summary>
    /// Resolves a runtime login's config directory on its own host: a leading <c>~</c>, <c>$HOME</c> or
    /// <c>%USERPROFILE%</c> becomes this host's home directory and the result is made absolute with this host's path rules.
    /// Launch and usage code must resolve with this one method so the value given to <c>CLAUDE_CONFIG_DIR</c> and the value
    /// hashed into Claude Code's Keychain service name are the same string. Thread safe.
    /// </summary>
    public static class RuntimeLoginDirectory
    {
        #region Public-Methods

        /// <summary>
        /// Resolve a configured directory on this host.
        /// </summary>
        /// <param name="configured">Directory as the host wrote it, or null.</param>
        /// <returns>The absolute directory, or null when none is configured.</returns>
        public static string? Resolve(string? configured)
        {
            if (String.IsNullOrWhiteSpace(configured)) return null;
            string value = configured.Trim();
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (value == "~") value = home;
            else if (value.StartsWith("~/", StringComparison.Ordinal) || value.StartsWith("~\\", StringComparison.Ordinal)) value = Path.Combine(home, value.Substring(2));
            else if (value.StartsWith("$HOME", StringComparison.Ordinal)) value = home + value.Substring(5);
            else if (value.StartsWith("%USERPROFILE%", StringComparison.OrdinalIgnoreCase)) value = home + value.Substring(13);
            string full = Path.GetFullPath(value);
            string trimmed = Path.TrimEndingDirectorySeparator(full);
            return trimmed.Length == 0 ? full : trimmed;
        }

        #endregion
    }
}
