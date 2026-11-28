namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Field a runtime login page is ordered by. The direction comes from the enumeration query's order, and the id
    /// breaks ties so pages never overlap.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RuntimeLoginSortEnum
    {
        /// <summary>Creation time (the default).</summary>
        CreatedUtc,
        /// <summary>Display name.</summary>
        Name,
        /// <summary>When the login was last verified.</summary>
        LastVerifiedUtc
    }
}
