namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Linq;
    using System.Text.Json;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Server.Ask;

    /// <summary>
    /// Tools that answer and snooze inbox items, and the one with which an executive explains what it asks for.
    /// </summary>
    public static class McpInboxTools
    {
        /// <summary>
        /// Name of the tool that answers an item.
        /// </summary>
        public const string AnswerTool = "answer_inbox_item";

        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        /// <summary>
        /// Register the tools.
        /// </summary>
        /// <param name="register">Registers one tool.</param>
        /// <param name="inbox">Answers items, or null when the server has none.</param>
        /// <param name="decisions">Explains proposals, or null when the server has none.</param>
        /// <exception cref="ArgumentNullException">Thrown when register is null.</exception>
        public static void Register(RegisterToolDelegate register, InboxAnswers? inbox, ProposalDecisions? decisions)
        {
            if (register == null) throw new ArgumentNullException(nameof(register));
            register(
                AnswerTool,
                "Answer an item of your inbox (enumerate inbox lists them with the options each takes). " + String.Join(" ", InboxKindCatalog.All.Where(k => k.Options.Count > 0).Select(k => k.Name + ": " + String.Join(", ", k.Options.Select(o => o.Name)) + "."))
                    + " An approval works only for a token its owner lent that approval. The answers that allow something from now on are for a person in an Armada client.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        itemId = new { type = "string", description = "Id of the item" },
                        option = new { type = "string", description = "One of the item's options" },
                        reason = new { type = "string", description = "Why; it goes back to the one that asked (optional)" },
                        choice = new { type = "string", description = "For apply on a model alert: which suggested action" },
                        argumentsBasis = new { type = "string", description = "For approve on a proposal: the item's ArgumentsBasis as you read it; refused with ProposalChanged when it asks for something else by now (optional)" }
                    },
                    required = new[] { "itemId", "option" }
                },
                async (args) =>
                {
                    if (inbox == null) return (object)McpToolError.Unavailable("The inbox cannot be answered on this connection.");
                    InboxToolArgs a = Parse(args);
                    InboxAnswerRequest answer = new InboxAnswerRequest { Option = a.Option ?? "", Reason = a.Reason, Choice = a.Choice, ArgumentsBasis = a.ArgumentsBasis };
                    InboxAnswerResult<InboxAnswer> result = await inbox.AnswerAsync(McpToolHelpers.ResolveCallerContext(), a.ItemId ?? "", answer, new AttentionSignals { Client = AttentionClientEnum.Mcp }).ConfigureAwait(false);
                    return result.Value ?? (object)result.ToToolError();
                });

            register(
                "snooze_inbox_item",
                "Hide an item of your inbox for a while. Nobody else's inbox changes.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        itemId = new { type = "string", description = "Id of the item" },
                        minutes = new { type = "integer", minimum = 0, maximum = InboxAnswers.MaxSnoozeMinutes, description = "Minutes to hide it (default 1440); 0 shows it again" }
                    },
                    required = new[] { "itemId" }
                },
                async (args) =>
                {
                    if (inbox == null) return (object)McpToolError.Unavailable("The inbox cannot be changed on this connection.");
                    InboxToolArgs a = Parse(args);
                    InboxAnswerResult<InboxSnooze> result = await inbox.SnoozeAsync(McpToolHelpers.ResolveCallerContext(), a.ItemId ?? "", a.Minutes ?? new InboxSnoozeRequest().Minutes).ConfigureAwait(false);
                    return result.Value ?? (object)result.ToToolError();
                });

            register(
                "explain_proposal",
                "Say why you ask for something you proposed, so the person who decides knows. You can also give the offer a deadline, after which it lapses unanswered. Only for a proposal you made that is still open.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        proposalId = new { type = "string", description = "Proposal ID (aap_ prefix)" },
                        reason = new { type = "string", description = "Why, in one or two sentences" },
                        expiresInMinutes = new { type = "integer", minimum = 1, maximum = 525600, description = "Minutes until the offer lapses (optional; it waits without end otherwise)" }
                    },
                    required = new[] { "proposalId" }
                },
                async (args) =>
                {
                    if (decisions == null) return (object)McpToolError.Unavailable("Proposals cannot be changed on this connection.");
                    InboxToolArgs a = Parse(args);
                    AskProposalDecision decision = await decisions.ExplainAsync(McpToolHelpers.ResolveCallerContext(), a.ProposalId ?? "", a.Reason, a.ExpiresInMinutes).ConfigureAwait(false);
                    return decision.StatusCode == 200 ? (object)decision.Proposal! : new InboxAnswerResult<Proposal> { StatusCode = decision.StatusCode, Message = decision.Message, Code = decision.Code }.ToToolError();
                });
        }

        private static InboxToolArgs Parse(JsonElement? args)
        {
            return args.HasValue ? JsonSerializer.Deserialize<InboxToolArgs>(args.Value, _JsonOptions) ?? new InboxToolArgs() : new InboxToolArgs();
        }
    }
}
