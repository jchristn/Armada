namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada runtime-login remove</c>.
    /// </summary>
    public class RuntimeLoginRemoveSettings : OutputSettings
    {
        /// <summary>
        /// Login ID or name.
        /// </summary>
        [Description("Runtime login ID (rlg_...) or name")]
        [CommandArgument(0, "<login>")]
        public string Login { get; set; } = string.Empty;

        /// <summary>
        /// Move bound captains to this login.
        /// </summary>
        [Description("Move the bound captains to this login (same runtime and host)")]
        [CommandOption("--replacement <LOGIN>")]
        public string? Replacement { get; set; }

        /// <summary>
        /// Return bound captains to the host default login.
        /// </summary>
        [Description("Return the bound captains to the host default login")]
        [CommandOption("--unbind")]
        public bool Unbind { get; set; } = false;

        /// <summary>
        /// Skip the confirmation.
        /// </summary>
        [Description("Do not ask for confirmation (required without a terminal)")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; } = false;
    }
}
