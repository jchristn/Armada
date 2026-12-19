namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How a closed lineage ended.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum LineageOutcomeEnum
    {
        /// <summary>Its missions ended and none landed a change.</summary>
        Finished = 0,
        /// <summary>At least one change landed.</summary>
        Landed = 1,
        /// <summary>Every mission it had failed or was cancelled.</summary>
        Failed = 2,
        /// <summary>It had turns and no mission.</summary>
        Talked = 3,
        /// <summary>A person closed it.</summary>
        Stopped = 4
    }
}
