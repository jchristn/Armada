namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a fan-out stands.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum FanOutStateEnum
    {
        /// <summary>
        /// Waiting for its assignments.
        /// </summary>
        Open,

        /// <summary>
        /// Its join policy was met.
        /// </summary>
        Met,

        /// <summary>
        /// Too few assignments can still complete to meet the join policy.
        /// </summary>
        Failed,

        /// <summary>
        /// The time limit passed before the join policy was met.
        /// </summary>
        TimedOut
    }
}
