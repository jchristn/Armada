namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How close a registry key is to its expiry (AG-8.9).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RegistryKeyWindowEnum
    {
        /// <summary>
        /// Nothing is known of its expiry.
        /// </summary>
        None,

        /// <summary>
        /// More than a quarter of its life remains.
        /// </summary>
        Fine,

        /// <summary>
        /// At most a quarter of its life remains.
        /// </summary>
        Notice,

        /// <summary>
        /// It expires within three days.
        /// </summary>
        Decision,

        /// <summary>
        /// It has expired.
        /// </summary>
        Expired
    }
}
