namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where one part of a publish with several parts stands (AG-8.13).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum PublishIntentPartStateEnum
    {
        /// <summary>
        /// It was not pushed.
        /// </summary>
        Waiting,

        /// <summary>
        /// The registry holds it.
        /// </summary>
        Pushed
    }
}
