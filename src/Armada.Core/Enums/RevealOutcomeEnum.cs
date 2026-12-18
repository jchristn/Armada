namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How an attempt to read a stored value back ended.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RevealOutcomeEnum
    {
        /// <summary>
        /// The value was shown.
        /// </summary>
        Revealed,

        /// <summary>
        /// The caller may not read it.
        /// </summary>
        Refused,

        /// <summary>
        /// The Admiral holds no copy it can read.
        /// </summary>
        NotRevealable,

        /// <summary>
        /// The attempt failed.
        /// </summary>
        Failed
    }
}
