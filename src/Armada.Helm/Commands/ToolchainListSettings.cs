namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of armada toolchain list.
    /// </summary>
    public class ToolchainListSettings : OutputSettings
    {
        /// <summary>
        /// One host.
        /// </summary>
        [Description("One host: admiral or a Harbor ID")]
        [CommandOption("--host <HOST>")]
        public string? Host { get; set; } = null;

        /// <summary>
        /// Whether the hosts are asked again first.
        /// </summary>
        [Description("Ask the connected hosts again first")]
        [CommandOption("--probe")]
        public bool Probe { get; set; } = false;
    }
}
