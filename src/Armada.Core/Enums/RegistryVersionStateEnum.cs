namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a registry answered about one version of a package (AG-8.9).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RegistryVersionStateEnum
    {
        /// <summary>
        /// The registry does not list the version. On a registry that never lets a deleted version return, this does not prove the version is free.
        /// </summary>
        Absent,

        /// <summary>
        /// The registry holds the version.
        /// </summary>
        Present,

        /// <summary>
        /// The registry holds the version and marks it unlisted, deprecated or yanked.
        /// </summary>
        Withdrawn,

        /// <summary>
        /// The registry does not answer without a credential.
        /// </summary>
        NeedsCredential,

        /// <summary>
        /// The registry could not be reached, or gave an answer that could not be read.
        /// </summary>
        Unreachable
    }
}
