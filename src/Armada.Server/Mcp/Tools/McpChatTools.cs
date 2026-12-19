namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Text.Json;
    using Armada.Core.Models;
    using Armada.Core.Services.Chat;

    /// <summary>
    /// MCP tool with which an employee writes first in a channel of Slack or Teams (AG-16.6).
    /// </summary>
    public static class McpChatTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        /// <summary>
        /// Register the tool.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="voice">Reads the service that posts, which is there once chat was composed.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Register(RegisterToolDelegate register, Func<ChatVoice?> voice)
        {
            ArgumentNullException.ThrowIfNull(register);
            ArgumentNullException.ThrowIfNull(voice);
            register(ChatVoice.Tool,
                "Write in a linked channel of Slack or Teams: report, ask or warn, when somebody there has to know. Your answer to a message from a channel goes back by itself; do not repeat it here. Needs UseChat for the channel, or PostOutward where people from outside the organization read it. The text is redacted and queued; State says Waiting, Sent or Undelivered (enumerate chat_posts). What people answer in its thread reaches the office of that channel.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        channel = new { type = "string", description = "The linked channel: link ID (chl_ prefix), or the channel's name when one link has it. enumerate chat_links lists them" },
                        text = new { type = "string", maxLength = ChatVoice.MaxTextLength, description = "Markdown. Short: the important thing first" },
                        mention = new { type = "array", items = new { type = "string" }, maxItems = ChatVoice.MaxMentions, description = "People to notify, by user ID or email. Only those you need; each must have linked an account" },
                        to = new { type = "array", items = new { type = "string" }, description = "Employees you say it to, by ID, name or handle: each gets it as a message, and what they answer is shown in the thread. Whom you may reach is as for send_message" },
                        replyTo = new { type = "string", description = "What this answers, in its thread: a message you were woken for (che_ prefix), or a post of yours (cho_ prefix)" }
                    },
                    required = new[] { "channel", "text" }
                },
                async args =>
                {
                    ChatVoice? service = voice();
                    if (service == null) return McpToolError.Unavailable("Chat is not available on this Admiral.");
                    ChatSpeakRequest request = args.HasValue ? JsonSerializer.Deserialize<ChatSpeakRequest>(args.Value, _JsonOptions) ?? new ChatSpeakRequest() : new ChatSpeakRequest();
                    return await service.SpeakAsync(McpToolHelpers.ResolveCallerContext(), request, McpToolHelpers.CallToken).ConfigureAwait(false);
                });
        }
    }
}
