namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Whether an authority item applies now.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AuthorityItemStateEnum
    {
        /// <summary>It applies.</summary>
        Active,

        /// <summary>Its expiry has passed.</summary>
        Expired,

        /// <summary>A person or a manager revoked it.</summary>
        Revoked,

        /// <summary>The person who granted it lost the right to, or the item it was passed down from no longer applies.</summary>
        Stopped
    }
}
