namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for adding a registry.
    /// </summary>
    public class RegistryAddSettings : RegistryFieldSettings
    {
        /// <summary>
        /// Name of the registry
        /// </summary>
        [Description("Name of the registry")]
        [CommandArgument(0, "<NAME>")]
        public string Name { get; set; } = "";

        /// <summary>
        /// NuGet, Npm, PyPi, Oci, GitHubReleases, VsCodeMarketplace or OpenVsx
        /// </summary>
        [Description("NuGet, Npm, PyPi, Oci, GitHubReleases, VsCodeMarketplace or OpenVsx")]
        [CommandOption("--kind <KIND>")]
        public string Kind { get; set; } = "";

        /// <summary>
        /// Address of the registry, without a user name or password
        /// </summary>
        [Description("Address of the registry, without a user name or password")]
        [CommandOption("--url <URL>")]
        public string Url { get; set; } = "";
    }
}
