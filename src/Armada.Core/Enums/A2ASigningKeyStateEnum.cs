namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a key that signs Agent Cards stands.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum A2ASigningKeyStateEnum
    {
        /// <summary>
        /// Signs every card the tenant serves.
        /// </summary>
        Active,

        /// <summary>
        /// Replaced by a rotation; still published, so cards it signed verify until its end.
        /// </summary>
        Previous,

        /// <summary>
        /// Past its end, no longer published.
        /// </summary>
        Retired
    }
}
