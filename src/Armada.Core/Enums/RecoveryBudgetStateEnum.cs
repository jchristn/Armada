namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Whether a mission has recovery allowance left for the cause at hand (R17-2.2).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RecoveryBudgetStateEnum
    {
        /// <summary>
        /// Attempts used for the cause are below its limit.
        /// </summary>
        [EnumMember(Value = "Within")]
        Within,

        /// <summary>
        /// Attempts used for the cause reached its limit.
        /// </summary>
        [EnumMember(Value = "Exhausted")]
        Exhausted
    }
}
