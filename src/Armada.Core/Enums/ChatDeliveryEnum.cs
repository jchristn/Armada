namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How messages of a chat connection reach the Admiral.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ChatDeliveryEnum
    {
        /// <summary>
        /// Over a connection the Admiral opens, so it needs no public address. The only way of Slack, and for Teams a preview of Microsoft.
        /// </summary>
        Socket,

        /// <summary>
        /// The provider calls the Admiral over public HTTPS, and every call is checked by its signature. The standard way of Teams.
        /// </summary>
        Https
    }
}
