namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for commands that list the records of one vessel.
    /// </summary>
    public class VesselRecordsSettings : BaseSettings
    {
        /// <summary>
        /// Vessel name or id.
        /// </summary>
        [Description("Vessel name or ID")]
        [CommandArgument(0, "<vessel>")]
        public string Vessel { get; set; } = string.Empty;
    }
}
