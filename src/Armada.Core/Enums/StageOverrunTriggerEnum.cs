namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// What made a stage overrun (R17-4.5).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum StageOverrunTriggerEnum
    {
        /// <summary>
        /// The stage used its budget.
        /// </summary>
        [EnumMember(Value = "Budget")]
        Budget,

        /// <summary>
        /// The captain missed the first-response timeout the configured number of times.
        /// </summary>
        [EnumMember(Value = "FirstResponse")]
        FirstResponse
    }
}
