namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for asking a registry about a version.
    /// </summary>
    public class RegistryProbeSettings : RegistryIdSettings
    {
        /// <summary>
        /// Package to ask about. Without one, only whether the registry answers
        /// </summary>
        [Description("Package to ask about. Without one, only whether the registry answers")]
        [CommandOption("--package <NAME>")]
        public string? Package { get; set; } = null;

        /// <summary>
        /// Version to ask about
        /// </summary>
        [Description("Version to ask about")]
        [CommandOption("--version <VERSION>")]
        public string? Version { get; set; } = null;
    }
}
