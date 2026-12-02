namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// The kind of stage a recovery decision applies to (R17-2.2): only stages that do the work escalate to another captain.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RecoveryPersonaKindEnum
    {
        /// <summary>
        /// A stage that changes the repository: Worker, TestEngineer, or a custom persona.
        /// </summary>
        [EnumMember(Value = "Work")]
        Work,

        /// <summary>
        /// A stage that judges work: Judge.
        /// </summary>
        [EnumMember(Value = "Review")]
        Review,

        /// <summary>
        /// A stage that plans or records: Architect, ProductManager, Recorder.
        /// </summary>
        [EnumMember(Value = "Planning")]
        Planning
    }
}
