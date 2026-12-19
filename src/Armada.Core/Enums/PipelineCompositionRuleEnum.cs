namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The rule of <see cref="Armada.Core.Services.Routing.PipelineCompositionPolicy"/> that a composed stage list breaks (AG-6.6).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum PipelineCompositionRuleEnum
    {
        /// <summary>The list has no stages.</summary>
        Empty,
        /// <summary>The list has more stages than the policy allows (twelve).</summary>
        TooManyStages,
        /// <summary>Work that lands has no verifying stage after its last work stage.</summary>
        NoVerifierBeforeLanding,
        /// <summary>The verifying stage is held by the employee that built the work.</summary>
        VerifierNotIndependent,
        /// <summary>A duty repeats with no work stage between the two.</summary>
        DutyRepeats,
        /// <summary>No employee the caller can reach holds the stage's duty.</summary>
        DutyUnreachable,
        /// <summary>The stage names a duty that runs as turns, never as a stage.</summary>
        DutyNotAStage
    }
}
