namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a trial or a shadow run stands.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RetuneTrialStateEnum
    {
        /// <summary>
        /// Missions are running under the revision, or replays are under way.
        /// </summary>
        Running,

        /// <summary>
        /// The window or the replays are done and the outcome is decided.
        /// </summary>
        Finished,

        /// <summary>
        /// A manager or a person stopped it before it finished.
        /// </summary>
        Stopped
    }
}
