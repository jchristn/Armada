namespace Armada.Core.Harbor
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// Harbor-to-server reply to a <see cref="HarborRuntimeLoginSignInRequest"/> (wire type <c>runtimeLoginSignInResult</c>).
    /// </summary>
    public class HarborRuntimeLoginSignInResult : HarborRuntimeLoginReply
    {
        #region Public-Members

        /// <summary>
        /// The login directory on the host, or null for a host default login. Since 1.6.0 the host does not create it here:
        /// the commands create a missing directory owner-only when they run (UX2-T20).
        /// </summary>
        public string? ConfigDirectory { get; set; } = null;

        /// <summary>
        /// Whether the host created the directory for this request. Always false from a 1.6.0 host, which writes nothing
        /// when it only shows sign-in commands; an older Harbor may still report true.
        /// </summary>
        public bool CreatedDirectory { get; set; } = false;

        /// <summary>
        /// Commands per shell, the host's preferred shell first.
        /// </summary>
        public List<RuntimeLoginShellCommand> Commands { get; set; } = new List<RuntimeLoginShellCommand>();

        /// <summary>
        /// Operator-facing notes.
        /// </summary>
        public List<string> Notes { get; set; } = new List<string>();

        /// <summary>
        /// The notes with their stable keys and templates (1.6.0), in the same order as <see cref="Notes"/>. Empty from a
        /// Harbor that predates note keys; the Admiral then recognizes what it can from the English text.
        /// </summary>
        public List<RuntimeLoginSignInNote> NoteDetails { get; set; } = new List<RuntimeLoginSignInNote>();

        #endregion
    }
}
