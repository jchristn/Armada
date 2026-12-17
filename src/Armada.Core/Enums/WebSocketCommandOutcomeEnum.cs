namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How a WebSocket command ended, as the <c>outcome</c> label of the command metrics.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum WebSocketCommandOutcomeEnum
    {
        /// <summary>
        /// Answered with <c>command.result</c>.
        /// </summary>
        Succeeded,

        /// <summary>
        /// The request was at fault: an unknown command, a bad argument, no permission, no such entity or a conflict.
        /// </summary>
        Refused,

        /// <summary>
        /// The server was at fault: an error, a timeout or something that was not available.
        /// </summary>
        Failed,

        /// <summary>
        /// The socket closed before the answer was ready.
        /// </summary>
        Cancelled
    }
}
