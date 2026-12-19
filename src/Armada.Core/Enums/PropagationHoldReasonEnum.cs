namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Why a propagation left a repository for a person (AG-8.16).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum PropagationHoldReasonEnum
    {
        /// <summary>It and another repository depend on each other, directly or through others.</summary>
        Cycle,

        /// <summary>It was already released earlier in the same chain of releases, so updating it would start the chain again.</summary>
        PropagatesBack,

        /// <summary>Its default pipeline publishes, and an update may never release a dependent.</summary>
        PipelinePublishes
    }
}
