namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where an effective stage time setting came from (R17-4.2), narrowest first.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum StageTimeSourceEnum
    {
        /// <summary>
        /// The pipeline stage (copied onto the mission when the voyage was created).
        /// </summary>
        [EnumMember(Value = "Stage")]
        Stage,

        /// <summary>
        /// The employee.
        /// </summary>
        [EnumMember(Value = "Employee")]
        Employee,

        /// <summary>
        /// The captain.
        /// </summary>
        [EnumMember(Value = "Captain")]
        Captain,

        /// <summary>
        /// The captain's model endpoint.
        /// </summary>
        [EnumMember(Value = "Endpoint")]
        Endpoint,

        /// <summary>
        /// The server default in ArmadaSettings.
        /// </summary>
        [EnumMember(Value = "Server")]
        Server,

        /// <summary>
        /// Not set anywhere: 1.6.0 behavior.
        /// </summary>
        [EnumMember(Value = "None")]
        None
    }
}
