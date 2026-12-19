namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the remote refresh and accept commands.
    /// </summary>
    public class RemoteEmployeeCommandSettings : OutputSettings
    {
        /// <summary>
        /// Remote employee.
        /// </summary>
        [Description("Remote employee, by ID or name")]
        [CommandArgument(0, "<employee>")]
        public string Employee { get; set; } = string.Empty;

        /// <summary>
        /// The changed card that was read.
        /// </summary>
        [Description("For accept, the changed card you read, as remote refresh names it. Without it, you are shown the changes and asked")]
        [CommandOption("--card <HASH>")]
        public string? Card { get; set; }

        /// <summary>
        /// Manager, for an announced agent.
        /// </summary>
        [Description("For an agent a peer announced: the manager to accept it under, by ID or name")]
        [CommandOption("--manager <EMPLOYEE>")]
        public string? Manager { get; set; }

        /// <summary>
        /// Duties, for an announced agent.
        /// </summary>
        [Description("For an agent a peer announced: a duty; repeat for more")]
        [CommandOption("--duty <DUTY>")]
        public string[]? Duties { get; set; }
    }
}
