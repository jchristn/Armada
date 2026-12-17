namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Threading.Tasks;

    /// <summary>
    /// A reply of the WebSocket command route with its data, matched to the command by request id.
    /// </summary>
    public sealed class CommandReplyFrame
    {
        #region Public-Members

        /// <summary>
        /// command.result or command.error.
        /// </summary>
        public string? Type { get; set; } = null;

        /// <summary>
        /// Command name.
        /// </summary>
        public string? Action { get; set; } = null;

        /// <summary>
        /// Request id of the command.
        /// </summary>
        public string? RequestId { get; set; } = null;

        /// <summary>
        /// HTTP status of the route, or null.
        /// </summary>
        public int? StatusCode { get; set; } = null;

        /// <summary>
        /// Error text.
        /// </summary>
        public string? Error { get; set; } = null;

        /// <summary>
        /// Error category.
        /// </summary>
        public string? Code { get; set; } = null;

        /// <summary>
        /// Data, or the details of an error.
        /// </summary>
        public JsonNode? Data { get; set; } = null;

        #endregion

        #region Private-Members

        private static readonly JsonSerializerOptions _Options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Send a command and wait for its reply.
        /// </summary>
        /// <param name="client">Connected client.</param>
        /// <param name="action">Command name.</param>
        /// <param name="arguments">Further message fields.</param>
        /// <param name="timeoutMs">Time to wait.</param>
        /// <returns>The reply.</returns>
        public static async Task<CommandReplyFrame> CallAsync(WebSocketTestClient client, string action, Dictionary<string, object>? arguments = null, int timeoutMs = 30000)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            string requestId = "t_" + Guid.NewGuid().ToString("N");
            Dictionary<string, object> message = new Dictionary<string, object>(arguments ?? new Dictionary<string, object>())
            {
                ["route"] = "command",
                ["action"] = action,
                ["requestId"] = requestId
            };
            await client.SendAsync(message).ConfigureAwait(false);
            string? text = await client.WaitForAsync(m => m.Contains("\"requestId\":\"" + requestId + "\"", StringComparison.Ordinal), timeoutMs).ConfigureAwait(false);
            if (text == null) throw new AssertionException("No reply to " + action + ".");
            return JsonSerializer.Deserialize<CommandReplyFrame>(text, _Options)!;
        }

        #endregion
    }
}
