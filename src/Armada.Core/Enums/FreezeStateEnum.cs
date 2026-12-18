namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Whether a freeze still holds.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum FreezeStateEnum
    {
        /// <summary>
        /// It holds its scope.
        /// </summary>
        Active,

        /// <summary>
        /// It was released.
        /// </summary>
        Released
    }
}
