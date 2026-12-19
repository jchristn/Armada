namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Whether a secret grant still gives anything.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SecretGrantStateEnum
    {
        /// <summary>
        /// It is in force.
        /// </summary>
        Active,

        /// <summary>
        /// Its expiry has passed.
        /// </summary>
        Expired,

        /// <summary>
        /// Somebody took it away.
        /// </summary>
        Revoked,

        /// <summary>
        /// It was passed down, and the grant it came from no longer gives it or its manager no longer stands above its holder.
        /// </summary>
        Ended
    }
}
