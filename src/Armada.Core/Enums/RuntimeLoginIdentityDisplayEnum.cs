namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How surfaces show the account identity (email) a runtime login reports.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RuntimeLoginIdentityDisplayEnum
    {
        /// <summary>Show the account email as reported.</summary>
        Full,
        /// <summary>Show a masked form of the account email.</summary>
        Masked
    }
}
