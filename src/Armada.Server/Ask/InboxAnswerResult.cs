namespace Armada.Server.Ask
{
    using Armada.Core.Models;

    /// <summary>
    /// The result of an inbox call, with the status a route sends.
    /// </summary>
    /// <typeparam name="T">What the call returns.</typeparam>
    public sealed class InboxAnswerResult<T> where T : class
    {
        /// <summary>
        /// What was asked for, or null when it was refused.
        /// </summary>
        public T? Value { get; init; } = null;

        /// <summary>
        /// HTTP status: 200, 400, 403, 404, 409 or 503.
        /// </summary>
        public int StatusCode { get; init; } = 200;

        /// <summary>
        /// Why it was refused, or null.
        /// </summary>
        public string? Message { get; init; } = null;

        /// <summary>
        /// Error code of the refusal, or null when it has none of its own.
        /// </summary>
        public string? Code { get; init; } = null;

        /// <summary>
        /// Who answered the item first, when that is why it was refused.
        /// </summary>
        public AlreadyAnsweredDetail? Answered { get; init; } = null;

        /// <summary>
        /// The refusal as a tool returns it.
        /// </summary>
        /// <returns>The error.</returns>
        public McpToolError ToToolError()
        {
            string text = Message ?? "Request failed";
            switch (StatusCode)
            {
                case 400: return McpToolError.InvalidArgument(text, Code);
                case 403: return McpToolError.Forbidden(text, Code);
                case 404: return McpToolError.NotFound(text, Code);
                case 409: return McpToolError.Conflict(text, Code);
                case 503: return McpToolError.Unavailable(text, Code);
                default: return McpToolError.Failed(text, Code);
            }
        }
    }
}
