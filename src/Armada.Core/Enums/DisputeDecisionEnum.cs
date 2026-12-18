namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What the one who holds a dispute may decide.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum DisputeDecisionEnum
    {
        /// <summary>The finding stands. Its addressee fixes it.</summary>
        Uphold,

        /// <summary>The finding does not stand.</summary>
        Overrule,

        /// <summary>The plan is at fault and is amended.</summary>
        AmendPlan,

        /// <summary>The specification is at fault and is amended.</summary>
        AmendSpecification,

        /// <summary>It goes one level up. A person cannot pass it on.</summary>
        Escalate
    }
}
