namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Body of POST /api/v1/conversations/{id}/tool-calls/enumerate. Names a message or the running turn.
    /// </summary>
    public class ConversationToolCallQuery : EnumerationQuery
    {
        /// <summary>
        /// Message (amg_ prefix) whose tool calls to return, or null.
        /// </summary>
        public string? MessageId { get; set; } = null;

        /// <summary>
        /// Running turn (trn_ prefix) whose tool calls to return, or null.
        /// </summary>
        public string? TurnId { get; set; } = null;

        /// <summary>
        /// Let the query string override the body.
        /// </summary>
        /// <param name="queryGetter">Reads a query string value by its name.</param>
        /// <exception cref="ArgumentNullException">Thrown when the reader is null.</exception>
        public void ApplyToolCallQuerystring(Func<string, string?> queryGetter)
        {
            ArgumentNullException.ThrowIfNull(queryGetter);
            ApplyQuerystringOverrides(queryGetter);
            MessageId = queryGetter("messageId") is string message && message.Length > 0 ? message : MessageId;
            TurnId = queryGetter("turnId") is string turn && turn.Length > 0 ? turn : TurnId;
        }
    }
}
