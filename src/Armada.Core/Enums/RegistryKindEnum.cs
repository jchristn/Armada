namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What kind of registry packages are published to (AG-8.9). Its rules are code, in <see cref="Armada.Core.Services.Releases.RegistryKindRules"/>.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RegistryKindEnum
    {
        /// <summary>
        /// A NuGet v3 feed, or a folder that serves as one.
        /// </summary>
        NuGet,

        /// <summary>
        /// An npm registry.
        /// </summary>
        Npm,

        /// <summary>
        /// A Python package index.
        /// </summary>
        PyPi,

        /// <summary>
        /// A container registry that speaks the OCI distribution protocol.
        /// </summary>
        Oci,

        /// <summary>
        /// The releases of a GitHub repository.
        /// </summary>
        GitHubReleases,

        /// <summary>
        /// The Visual Studio Code Marketplace.
        /// </summary>
        VsCodeMarketplace,

        /// <summary>
        /// An Open VSX registry.
        /// </summary>
        OpenVsx
    }
}
