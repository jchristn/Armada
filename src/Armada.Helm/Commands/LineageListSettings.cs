namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada lineage list</c>.
    /// </summary>
    public class LineageListSettings : BaseSettings
    {
        /// <summary>
        /// State to list.
        /// </summary>
        [Description("Open, Frozen or Closed (default: all)")]
        [CommandOption("--status <STATE>")]
        public string? Status { get; set; }
    }
}
