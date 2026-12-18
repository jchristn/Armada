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
    }
}
