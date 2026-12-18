namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of armada artifact list.
    /// </summary>
    public class ArtifactListSettings : OutputSettings
    {
        /// <summary>
        /// Mission filter.
        /// </summary>
        [Description("Only artifacts of this mission (msn_ prefix)")]
        [CommandOption("--mission <ID>")]
        public string? Mission { get; set; } = null;
    }
}
