namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a list reads one of its filters (<see cref="Armada.Core.ApiSurface.ListFilterCatalog"/>).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ListFilterCarrierEnum
    {
        /// <summary>
        /// The querystring of either form and the JSON body of the POST form.
        /// </summary>
        Both,

        /// <summary>
        /// The querystring only.
        /// </summary>
        Query,

        /// <summary>
        /// The JSON body of the POST form only.
        /// </summary>
        Body
    }
}
