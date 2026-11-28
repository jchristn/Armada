namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada runtime-login import</c>.
    /// </summary>
    public class RuntimeLoginImportSettings : OutputSettings
    {
        /// <summary>
        /// Login ID or name.
        /// </summary>
        [Description("Runtime login ID (rlg_...) or name")]
        [CommandArgument(0, "<login>")]
        public string Login { get; set; } = string.Empty;

        /// <summary>
        /// Credential file on the login's host; omit to copy the host's current login.
        /// </summary>
        [Description("Credential file on the login's host to copy (default: the host's current login)")]
        [CommandOption("--file <PATH>")]
        public string? File { get; set; }
    }
}
