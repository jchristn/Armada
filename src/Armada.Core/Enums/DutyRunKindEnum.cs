namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How an employee carries out a duty.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum DutyRunKindEnum
    {
        /// <summary>
        /// As a mission run by a captain.
        /// </summary>
        Mission,

        /// <summary>
        /// As a turn of a conversation, with no mission.
        /// </summary>
        Turn
    }
}
