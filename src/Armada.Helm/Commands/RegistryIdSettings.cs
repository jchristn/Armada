namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings that name a registry.
    /// </summary>
    public class RegistryIdSettings : OutputSettings
    {
        /// <summary>
        /// Registry: its name or ID (reg_ prefix)
        /// </summary>
        [Description("Registry: its name or ID (reg_ prefix)")]
        [CommandArgument(0, "<REGISTRY>")]
        public string Registry { get; set; } = "";
    }
}
