namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the org connect command.
    /// </summary>
    public class OrgConnectSettings : OutputSettings
    {
        /// <summary>
        /// Top of one team.
        /// </summary>
        [Description("Top of one team, by ID or name")]
        [CommandArgument(0, "<first>")]
        public string First { get; set; } = string.Empty;

        /// <summary>
        /// Top of the other team.
        /// </summary>
        [Description("Top of the other team, by ID or name")]
        [CommandArgument(1, "<second>")]
        public string Second { get; set; } = string.Empty;

        /// <summary>
        /// Why.
        /// </summary>
        [Description("Why the teams are connected")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }
    }
}
