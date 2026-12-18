namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada executive members add</c>.
    /// </summary>
    public class ExecutiveMemberAddSettings : ExecutiveMemberSettings
    {
        /// <summary>
        /// Whether the member may answer what the executive asks.
        /// </summary>
        [Description("The member may also answer what the executive and everyone below it ask")]
        [CommandOption("--can-approve")]
        public bool CanApprove { get; set; } = false;
    }
}
