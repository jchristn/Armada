namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// What Armada does when a stage exceeds its budget or keeps missing its first-response timeout (R17-4.1, decision D2).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum StageOverrunActionEnum
    {
        /// <summary>
        /// Stop the run, keep the dock, and requeue the stage on another eligible captain; escalate one tier when none is eligible; pause for a person when neither is possible.
        /// </summary>
        [EnumMember(Value = "RerouteThenEscalate")]
        RerouteThenEscalate,

        /// <summary>
        /// Record and notify; the run continues.
        /// </summary>
        [EnumMember(Value = "WarnOnly")]
        WarnOnly,

        /// <summary>
        /// Fail the stage with the budget in the reason.
        /// </summary>
        [EnumMember(Value = "Fail")]
        Fail
    }
}
