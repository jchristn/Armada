namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// The kind of stage a recovery decision applies to (R17-2.2): only stages that do the work tier up to another captain.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RecoveryDutyKindEnum
    {
        /// <summary>
        /// A stage that changes the repository: Worker, TestEngineer, or a custom employee.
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
        Planning,

        /// <summary>
        /// A stage that prepares or publishes a release. A push cannot be undone, so it is never started again as it was (AG-8.13).
        /// </summary>
        [EnumMember(Value = "Release")]
        Release,

        /// <summary>
        /// A stage that runs operations: a deployment, an image push, a script. Its commands may have taken effect before it
        /// stopped, so it is never started again on its own and waits for a person.
        /// </summary>
        [EnumMember(Value = "Operate")]
        Operate
    }
}
