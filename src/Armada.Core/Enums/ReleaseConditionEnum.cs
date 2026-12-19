namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A condition that must hold before a key is delivered or a package is pushed (AG-8.12). A refusal names the first that does not.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ReleaseConditionEnum
    {
        /// <summary>
        /// The employee holds Publish for the registry and the vessel.
        /// </summary>
        PublishAuthority,

        /// <summary>
        /// A person approved the version.
        /// </summary>
        ApprovedVersion,

        /// <summary>
        /// An independent employee verified this commit.
        /// </summary>
        VerifyPass,

        /// <summary>
        /// Who publishes did not verify, and who verified did not build.
        /// </summary>
        SeparateEmployees,

        /// <summary>
        /// The artifacts are the ones that were verified.
        /// </summary>
        ArtifactHashes,

        /// <summary>
        /// The registry is inside the scope of a secret grant of the employee.
        /// </summary>
        RegistryGrant,

        /// <summary>
        /// The release holds the publish intent.
        /// </summary>
        PublishIntent,

        /// <summary>
        /// The registry is enabled, its key has not expired and it belongs to the vessel.
        /// </summary>
        RegistryUsable,

        /// <summary>
        /// The stage runs where the key and the artifacts are.
        /// </summary>
        PublishingHost,

        /// <summary>
        /// The captain can be held to the release commands.
        /// </summary>
        CommandPolicy,

        /// <summary>
        /// The release is not a dry run.
        /// </summary>
        NotDryRun
    }
}
