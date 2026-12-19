namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// The MCP tools an employee reaches others with: consult_employee, get_consult and send_message. The lists are the
    /// enumerate types consults, messages and message_threads.
    /// </summary>
    public static class McpContactTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        /// <summary>
        /// Register the tools.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="consults">Consult service.</param>
        /// <param name="messages">Message service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Register(RegisterToolDelegate register, ConsultService consults, AgentMessageService messages)
        {
            ArgumentNullException.ThrowIfNull(register);
            ArgumentNullException.ThrowIfNull(consults);
            ArgumentNullException.ThrowIfNull(messages);

            register("consult_employee",
                "Ask another employee a question and get its answer. It answers in a read-only turn of its own, so ask for knowledge, a check or an opinion, never for work. "
                + "The call waits up to 90 seconds. If Consult.State is then Queued or Running, go on with other work: the answer is told to you when it comes, and get_consult reads it. After 10 minutes a consult closes as Unanswered. "
                + "You reach your managers, everybody below you, shared employees, teams yours is connected to and employees in the same work (find_employees shows who); anybody else is refused with NoLine, which names the manager to go through. "
                + "Refused with GuardTripped (guard, limit, used) when consults nest too deep or come back to somebody already in the chain, at the hop limit and at the send rate, and with ConsultUnsupported when the employee has no captain that can be held to reading.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        employee = new { type = "string", description = "Who to ask, by id (emp_ prefix), name or handle" },
                        question = new { type = "string", description = "The question, with what it needs to be understood on its own. At most 8000 characters" },
                        references = new { type = "array", items = new { type = "string" }, description = "IDs, branches and file paths the question is about. At most 20" }
                    },
                    required = new[] { "employee", "question" }
                },
                async args => await consults.AskAsync(McpToolHelpers.ResolveCallerContext(), Read<ConsultRequest>(args), McpToolHelpers.CallToken).ConfigureAwait(false));

            register("get_consult",
                "Read a consult: who asked whom, the question, its state (Queued, Running, Answered, Unanswered, Failed, Cancelled) and the answer.",
                new { type = "object", properties = new { consultId = new { type = "string", description = "Consult ID (cns_ prefix)" } }, required = new[] { "consultId" } },
                async args =>
                {
                    ConsultToolArgs request = Read<ConsultToolArgs>(args);
                    if (String.IsNullOrWhiteSpace(request.ConsultId)) return McpToolError.InvalidArgument("consultId is required");
                    return await consults.ReadAsync(McpToolHelpers.ResolveCallerContext(), request.ConsultId, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("send_message",
                "Send a message to other employees, or answer a thread. It goes to their inboxes and is read in their next turn; nothing comes back in this call. Use consult_employee when you need an answer now. "
                + "Use Urgent only when waiting costs something. Write only when the reader has to know or do something, and never only to confirm. "
                + "You reach the employees consult_employee reaches, and everybody in a thread you take part in; anybody else is refused with NoLine, which names the manager to go through. "
                + "Refused with Frozen during a freeze, ThreadClosed on a closed thread, and GuardTripped (guard, limit, used) at the hop limit, at the thread size and at the send rate.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        to = new { type = "array", items = new { type = "string" }, description = "Employees, by id (emp_ prefix), name or handle. Leave it out in an answer to reach everybody else in the thread" },
                        messageThreadId = new { type = "string", description = "The thread you answer (mth_ prefix). Leave it out to start a new one" },
                        subject = new { type = "string", description = "Subject of a new thread. Defaults to the first line of the body" },
                        body = new { type = "string", description = "The text, at most 16000 characters" },
                        urgency = new { type = "string", @enum = Enum.GetNames<InboxUrgencyEnum>(), description = "Normal (default) or Urgent" }
                    },
                    required = new[] { "body" }
                },
                async args => await messages.SendAsync(McpToolHelpers.ResolveCallerContext(), Read<MessageSendRequest>(args), McpToolHelpers.CallToken).ConfigureAwait(false));
        }

        private static T Read<T>(JsonElement? args) where T : class, new()
        {
            return args.HasValue ? JsonSerializer.Deserialize<T>(args.Value, _JsonOptions) ?? new T() : new T();
        }
    }
}
