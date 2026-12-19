namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a trigger listens to (AG-5.7). A schedule is never a trigger: it belongs to a standing order.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum TriggerKindEnum
    {
        /// <summary>
        /// A signed request to the trigger's own endpoint, checked against X-Armada-Signature.
        /// </summary>
        Webhook,

        /// <summary>
        /// An Armada event of the types the trigger names, inside the Admiral.
        /// </summary>
        Event,

        /// <summary>
        /// A GitHub webhook delivery to the trigger's endpoint, checked against GitHub's own signature.
        /// </summary>
        GitHub,

        /// <summary>
        /// Messages in a chat channel that is linked as an office.
        /// </summary>
        Chat
    }
}
