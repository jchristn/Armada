namespace Armada.Core.Harbor
{
    using System.Collections.Generic;

    /// <summary>
    /// Harbor-to-server reply to a <see cref="HarborRuntimeLoginImportRequest"/> (wire type <c>runtimeLoginImportResult</c>).
    /// Names what was written, never its contents.
    /// </summary>
    public class HarborRuntimeLoginImportResult : HarborRuntimeLoginReply
    {
        #region Public-Members

        /// <summary>
        /// Files written in the login directory, relative to it.
        /// </summary>
        public List<string> ImportedFiles { get; set; } = new List<string>();

        /// <summary>
        /// Whether a macOS Keychain item was written for the login.
        /// </summary>
        public bool WroteKeychainItem { get; set; } = false;

        /// <summary>
        /// Warning (for example the directory's access, or a Keychain item that could not be written), or null.
        /// </summary>
        public string? Warning { get; set; } = null;

        #endregion
    }
}
