namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for a command that names one scratch workspace.
    /// </summary>
    public class ScratchIdSettings : OutputSettings
    {
        /// <summary>
        /// Scratch workspace id.
        /// </summary>
        [Description("Scratch workspace id (swk_ prefix)")]
        [CommandArgument(0, "<ID>")]
        public string Id { get; set; } = "";
    }
}
