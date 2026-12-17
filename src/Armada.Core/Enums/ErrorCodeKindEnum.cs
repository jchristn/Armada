namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a code in the registry says, which decides the field that carries it.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ErrorCodeKindEnum
    {
        /// <summary>
        /// The broad class of a failure, close to an HTTP status.
        /// </summary>
        Category,

        /// <summary>
        /// The exact reason an act was refused.
        /// </summary>
        Refusal,

        /// <summary>
        /// Why work that was accepted has not started or finished yet. Nothing failed.
        /// </summary>
        Wait
    }
}
