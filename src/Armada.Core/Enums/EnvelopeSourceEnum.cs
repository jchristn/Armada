namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a configured employee envelope came from (AG-6.1).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EnvelopeSourceEnum
    {
        /// <summary>
        /// A person or the employee's manager wrote the limits.
        /// </summary>
        [EnumMember(Value = "Configured")]
        Configured,

        /// <summary>
        /// Someone accepted the measured envelope, which the Admiral took from the employee's track record.
        /// </summary>
        [EnumMember(Value = "AcceptedMeasured")]
        AcceptedMeasured
    }
}
