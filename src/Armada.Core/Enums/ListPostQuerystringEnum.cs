namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What the POST form of a list reads from its querystring.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ListPostQuerystringEnum
    {
        /// <summary>
        /// The paging fields and every filter the querystring may carry, as the GET form does.
        /// </summary>
        Filters,

        /// <summary>
        /// The paging fields only.
        /// </summary>
        Paging,

        /// <summary>
        /// Nothing: the body carries the whole query.
        /// </summary>
        Nothing
    }
}
