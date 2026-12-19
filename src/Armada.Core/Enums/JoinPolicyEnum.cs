namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// When the assignments of one fan-out count as done together.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum JoinPolicyEnum
    {
        /// <summary>
        /// Every assignment completes. One that fails or is cancelled ends the fan-out as failed.
        /// </summary>
        All,

        /// <summary>
        /// The first assignment that completes. The others are cancelled.
        /// </summary>
        Any,

        /// <summary>
        /// A number of assignments complete (the quorum). The others are cancelled.
        /// </summary>
        Quorum
    }
}
