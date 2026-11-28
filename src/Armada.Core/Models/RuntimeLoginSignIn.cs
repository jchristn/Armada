namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// How to sign a runtime login in on its host. Armada never runs the command; the operator does.
    /// </summary>
    public class RuntimeLoginSignIn
    {
        /// <summary>
        /// Runtime login identifier.
        /// </summary>
        public string LoginId { get; set; } = "";

        /// <summary>
        /// Platform of the host the commands are for.
        /// </summary>
        public HostPlatformEnum HostPlatform { get; set; } = HostPlatformEnum.Unknown;

        /// <summary>
        /// Login directory on the host, in the host's form.
        /// </summary>
        public string? ConfigDirectory { get; set; } = null;

        /// <summary>
        /// Commands per shell, the host platform's preferred shell first.
        /// </summary>
        [CollectionBound(16, Reason = "One command per shell the host supports")]
        public List<RuntimeLoginShellCommand> Commands { get; set; } = new List<RuntimeLoginShellCommand>();

        /// <summary>
        /// Operator-facing notes (for example: confirm the account in the browser; paste the code into the terminal).
        /// </summary>
        [CollectionBound(32, Reason = "Fixed operator notes built per runtime")]
        public List<string> Notes { get; set; } = new List<string>();

        /// <summary>
        /// The same notes in a localizable form (1.6.0, UX1-27), in the same order as <see cref="Notes"/>: a stable key,
        /// the English template (a phrase key of the shared i18n catalog) and its placeholder values. Older clients keep
        /// reading <see cref="Notes"/>.
        /// </summary>
        [CollectionBound(32, Reason = "Fixed operator notes built per runtime")]
        public List<RuntimeLoginSignInNote> NoteDetails { get; set; } = new List<RuntimeLoginSignInNote>();

        /// <summary>
        /// Whether the Harbor hosting the login can open a terminal with the command ready.
        /// </summary>
        public bool CanOpenTerminal { get; set; } = false;
    }
}
