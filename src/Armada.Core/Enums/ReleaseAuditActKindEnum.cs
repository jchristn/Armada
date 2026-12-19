namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// One kind of act in the record of a release (AG-8.21).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ReleaseAuditActKindEnum
    {
        /// <summary>A person approved the version.</summary>
        Approval,

        /// <summary>A stage that changed or built something.</summary>
        Build,

        /// <summary>A stage that verified.</summary>
        Verify,

        /// <summary>A stage or a workflow that published.</summary>
        Publish,

        /// <summary>Any other stage.</summary>
        OtherStage,

        /// <summary>A granted secret was delivered to a run.</summary>
        SecretDelivery,

        /// <summary>A version was pushed to a registry, under a publish intent.</summary>
        RegistryPush,

        /// <summary>A post where outsiders read.</summary>
        OutwardPost,

        /// <summary>Update work was opened in the repositories that depend on it.</summary>
        DependentUpdates
    }
}
