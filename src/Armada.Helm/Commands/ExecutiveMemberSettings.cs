namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the commands that change one member of an office.
    /// </summary>
    public class ExecutiveMemberSettings : EmployeeNameSettings
    {
        /// <summary>
        /// The person.
        /// </summary>
        [Description("User ID (usr_ prefix), or an email when you administer the tenant")]
        [CommandArgument(1, "<user>")]
        public string User { get; set; } = string.Empty;
    }
}
