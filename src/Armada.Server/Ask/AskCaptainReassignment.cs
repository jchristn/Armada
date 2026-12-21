namespace Armada.Server.Ask
{
    using Armada.Core.Models;

    /// <summary>
    /// Outcome of moving a waiting reply to another captain: the HTTP status (200, 404 not found, 409 no reply waits), the
    /// conversation for 200, and a message otherwise.
    /// </summary>
    public class AskCaptainReassignment
    {
        /// <summary>
        /// HTTP status for the route.
        /// </summary>
        public int StatusCode { get; }

        /// <summary>
        /// The conversation with its new captain, or null.
        /// </summary>
        public Conversation? Conversation { get; }

        /// <summary>
        /// Explanation for non-success statuses, or null.
        /// </summary>
        public string? Message { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="statusCode">HTTP status.</param>
        /// <param name="conversation">The conversation, or null.</param>
        /// <param name="message">Message, or null.</param>
        public AskCaptainReassignment(int statusCode, Conversation? conversation, string? message)
        {
            StatusCode = statusCode;
            Conversation = conversation;
            Message = message;
        }
    }
}
