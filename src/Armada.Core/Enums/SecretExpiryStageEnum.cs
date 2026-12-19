namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How close a secret is to its expiry (AG-8.1, AG-8.9).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SecretExpiryStageEnum
    {
        /// <summary>
        /// No expiry is known, or more than a quarter of the value's life remains.
        /// </summary>
        None,

        /// <summary>
        /// A quarter of the value's life remains, or less.
        /// </summary>
        Notice,

        /// <summary>
        /// Three days remain, or less.
        /// </summary>
        Urgent,

        /// <summary>
        /// The expiry has passed.
        /// </summary>
        Expired
    }
}
