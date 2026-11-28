namespace Armada.Runtimes.Logins
{
    using System.Collections.Generic;

    /// <summary>
    /// What an import wrote into a login directory: file names relative to it, whether a macOS Keychain item was written,
    /// and any warning. Never the credential. Not thread safe.
    /// </summary>
    public sealed class RuntimeLoginImportOutcome
    {
        /// <summary>
        /// The resolved login directory.
        /// </summary>
        public string Directory { get; set; } = "";

        /// <summary>
        /// Files written, relative to the login directory.
        /// </summary>
        public List<string> ImportedFiles { get; } = new List<string>();

        /// <summary>
        /// Whether the login's scoped Keychain item was written (Claude Code on macOS).
        /// </summary>
        public bool WroteKeychainItem { get; set; } = false;

        /// <summary>
        /// A warning, or null.
        /// </summary>
        public string? Warning { get; set; } = null;
    }
}
