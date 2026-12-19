namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada authority revoke</c>.
    /// </summary>
    public class AuthorityRevokeSettings : EmployeeNameSettings
    {
        /// <summary>
        /// The item.
        /// </summary>
        [Description("Authority item (aui_ prefix), as armada authority show lists it")]
        [CommandArgument(1, "<id>")]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Go ahead without asking.
        /// </summary>
        [Description("Do not ask (required without a terminal, and with --json)")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; } = false;
    }
}
