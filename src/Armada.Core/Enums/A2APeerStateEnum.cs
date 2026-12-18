namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Whether a peer may call (AG-4.12).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum A2APeerStateEnum
    {
        /// <summary>
        /// Its credential works and its tasks are accepted.
        /// </summary>
        Active,

        /// <summary>
        /// A person paused it. Its credential is refused until a person makes it active again.
        /// </summary>
        Suspended,

        /// <summary>
        /// It was removed. The record stays, because the audit names it, and its credential never works again.
        /// </summary>
        Removed
    }
}
