namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;

    /// <summary>
    /// Settings of <c>armada employee expose</c>.
    /// </summary>
    public class EmployeeExposeSettings : EmployeeNameSettings
    {
        /// <summary>
        /// The exposure.
        /// </summary>
        [Description("Who outside the tree may reach the employee over A2A: None, Tenant or Public")]
        [CommandArgument(1, "<exposure>")]
        public EmployeeExposureEnum Exposure { get; set; } = EmployeeExposureEnum.None;
    }
}
