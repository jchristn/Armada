namespace Armada.Core.Models
{
    /// <summary>
    /// One package that a vessel publishes to a registry (AG-8.9).
    /// </summary>
    public class RegistryPackage
    {
        /// <summary>
        /// The registry.
        /// </summary>
        public string RegistryId { get; set; } = "";

        /// <summary>
        /// The vessel that publishes the package.
        /// </summary>
        public string VesselId { get; set; } = "";

        /// <summary>
        /// Tenant of both.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// Name of the package, as the registry knows it.
        /// </summary>
        public string Package { get; set; } = "";

        /// <summary>
        /// Which built files belong to it, as a file name pattern such as <c>Acme.Widgets.*.nupkg</c>.
        /// </summary>
        public string ArtifactPattern { get; set; } = "*";

        /// <summary>
        /// The command that pushes it, with <c>{version}</c>, <c>{package}</c>, <c>{artifact}</c> and <c>{url}</c>. The key is in the environment variable of the kind. Null uses the command of the kind.
        /// </summary>
        public string? PublishCommand { get; set; } = null;

        /// <summary>
        /// The command that installs it for Confirm, with the same placeholders. Null uses the command of the kind.
        /// </summary>
        public string? InstallCommand { get; set; } = null;

        /// <summary>
        /// The command that withdraws a version, with the same placeholders. Null uses the act of the kind.
        /// </summary>
        public string? WithdrawCommand { get; set; } = null;

        /// <summary>
        /// For a container image of several platforms, the platforms separated by commas. Their images are pushed first and the index last.
        /// </summary>
        public string? Platforms { get; set; } = null;
    }
}
