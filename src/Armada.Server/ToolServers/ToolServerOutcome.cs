namespace Armada.Server.ToolServers
{
    /// <summary>
    /// The answer of a tool server act (AG-6.10): a value, or a status and a message for REST, MCP and WebSocket alike.
    /// </summary>
    public sealed class ToolServerOutcome
    {
        /// <summary>
        /// The value, or null on failure.
        /// </summary>
        public object? Value { get; set; } = null;

        /// <summary>
        /// HTTP status: 200, 201, 400, 403, 404 or 409.
        /// </summary>
        public int Status { get; set; } = 200;

        /// <summary>
        /// Why it failed, or null.
        /// </summary>
        public string? Message { get; set; } = null;

        /// <summary>
        /// Code of a refusal (PersonOnly, ElevationRequired or AccountHeld), with 403.
        /// </summary>
        public string? Code { get; set; } = null;

        /// <summary>
        /// A success.
        /// </summary>
        /// <param name="value">Value.</param>
        /// <param name="status">Status.</param>
        /// <returns>Outcome.</returns>
        public static ToolServerOutcome Ok(object value, int status = 200)
        {
            return new ToolServerOutcome { Value = value, Status = status };
        }

        /// <summary>
        /// A failure.
        /// </summary>
        /// <param name="status">Status.</param>
        /// <param name="message">Why.</param>
        /// <returns>Outcome.</returns>
        public static ToolServerOutcome Fail(int status, string message)
        {
            return new ToolServerOutcome { Status = status, Message = message };
        }
    }
}
