namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of the employee-template commands that name one template or library role.
    /// </summary>
    public class EmployeeTemplateNameSettings : OutputSettings
    {
        /// <summary>
        /// Template id or name.
        /// </summary>
        [Description("Template ID or name")]
        [CommandArgument(0, "<template>")]
        public string Name { get; set; } = "";
    }
}
