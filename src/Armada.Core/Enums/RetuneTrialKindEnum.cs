namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How a draft revision is tried before it is adopted.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RetuneTrialKindEnum
    {
        /// <summary>
        /// The revision takes a share of the employee's real missions for a window.
        /// </summary>
        Trial,

        /// <summary>
        /// Past missions, or a battery pack, are replayed against the revision with every writing tool refused.
        /// </summary>
        Shadow
    }
}
