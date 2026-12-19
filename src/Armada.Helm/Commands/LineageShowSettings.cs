namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada lineage show</c>.
    /// </summary>
    public class LineageShowSettings : OutputSettings
    {
        /// <summary>
        /// Lineage ID.
        /// </summary>
        [Description("Lineage ID (lin_...)")]
        [CommandArgument(0, "<lineage>")]
        public string Id { get; set; } = string.Empty;
    }
}
