namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// The MCP tools of escalations and disputes: escalate, for any employee's run, and get_escalation, answer_escalation,
    /// get_dispute and decide_dispute, for the one it waits for. The lists are the enumerate types escalations and disputes.
    /// </summary>
    public static class McpEscalationTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            NumberHandling = JsonNumberHandling.AllowReadingFromString,
            Converters = { new JsonStringEnumConverter() }
        };

        /// <summary>
        /// Register the tools.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="escalations">Escalation service.</param>
        /// <param name="disputes">Dispute service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Register(RegisterToolDelegate register, ManagerEscalationService escalations, DisputeService disputes)
        {
            ArgumentNullException.ThrowIfNull(register);
            ArgumentNullException.ThrowIfNull(escalations);
            ArgumentNullException.ThrowIfNull(disputes);
            object options = new
            {
                type = "array",
                maxItems = ManagerEscalationService.MaxOptions,
                description = "The choices you see, two to " + ManagerEscalationService.MaxOptions + ". Leave it out for an open question",
                items = new { type = "object", properties = new { label = new { type = "string", description = "The choice, short" }, detail = new { type = "string", description = "What it means and costs" } }, required = new[] { "label" } }
            };

            register("escalate",
                "Ask your manager a question you cannot settle yourself. It answers or passes it up, at most to a person. Say what you would do: give options with a recommendation when you see choices. "
                + "blocking true means your work cannot go on without the answer: a mission then ends here with its work kept, and starts again with the answer, so finish what does not depend on it first. "
                + "Without blocking you go on and the answer comes to you as a note. The same question while one is open returns that one. Do not raise an answered question again: the second time it goes over your manager's head. "
                + "Returns the escalation (esc_). When it would go to a person who reads another language the call is refused and names the language to write in.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        question = new { type = "string", description = "The question, complete enough to answer without reading anything else" },
                        context = new { type = "string", description = "What you know, what you tried, and what depends on the answer" },
                        options,
                        recommendation = new { type = "integer", description = "Number of the option you recommend, from 1. Required with options" },
                        severity = new { type = "string", @enum = Enum.GetNames<EscalationSeverityEnum>(), description = "How much goes wrong while it is open. Normal by default" },
                        blocking = new { type = "boolean", description = "Whether your work waits for the answer" },
                        language = new { type = "string", description = "Language you write it in, as a code such as en or de. en by default" }
                    },
                    required = new[] { "question" }
                },
                async args =>
                {
                    EscalateRequest request = args.HasValue ? JsonSerializer.Deserialize<EscalateRequest>(args.Value, _JsonOptions) ?? new EscalateRequest() : new EscalateRequest();
                    return await escalations.RaiseAsync(McpToolHelpers.ResolveCallerContext(), request, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("get_escalation",
                "Read an escalation with its options and its history: who raised it, who held it, who answered what.",
                new { type = "object", properties = new { escalationId = new { type = "string", description = "Escalation ID (esc_ prefix)" } }, required = new[] { "escalationId" } },
                async args =>
                {
                    EscalationToolArgs request = Read(args);
                    if (String.IsNullOrWhiteSpace(request.EscalationId)) return McpToolError.InvalidArgument("escalationId is required");
                    return await escalations.ReadAsync(McpToolHelpers.ResolveCallerContext(), request.EscalationId, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("answer_escalation",
                "Answer an escalation that waits for you, with option (its number), answer (words) or both. If your authority or knowledge does not cover it, pass it up instead: passUp true with a reason, and the question, "
                + "options and recommendation rewritten when the next reader needs it. You have 30 minutes before it goes up by itself. Nobody answers for a person: once it waits for a person, only a person signed in to Armada answers.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        escalationId = new { type = "string", description = "Escalation ID (esc_ prefix)" },
                        option = new { type = "integer", description = "Number of the option you choose, from 1" },
                        answer = new { type = "string", description = "Your answer in words, or what to mind with the option" },
                        passUp = new { type = "boolean", description = "Pass it to the next level instead of answering" },
                        reason = new { type = "string", description = "With passUp: why you cannot answer" },
                        question = new { type = "string", description = "With passUp: the question rewritten" },
                        options,
                        recommendation = new { type = "integer", description = "With passUp: number of the option you recommend" },
                        language = new { type = "string", description = "With passUp: language of the question, as a code" }
                    },
                    required = new[] { "escalationId" }
                },
                async args =>
                {
                    EscalationToolArgs request = Read(args);
                    if (String.IsNullOrWhiteSpace(request.EscalationId)) return McpToolError.InvalidArgument("escalationId is required");
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    if (!request.PassUp) return await escalations.AnswerAsync(caller, request.EscalationId, new EscalationAnswerRequest { Option = request.Option, Answer = request.Answer }, McpToolHelpers.CallToken).ConfigureAwait(false);
                    return await escalations.PassUpAsync(caller, request.EscalationId,
                        new EscalationPassUpRequest { Reason = request.Reason, Question = request.Question, Options = request.Options, Recommendation = request.Recommendation, Language = request.Language }, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("get_dispute",
                "Read a dispute over a finding: both positions with their evidence, who decides, and the decision when there is one.",
                new { type = "object", properties = new { findingId = new { type = "string", description = "ID of the disputed finding (fnd_ prefix)" } }, required = new[] { "findingId" } },
                async args =>
                {
                    EscalationToolArgs request = Read(args);
                    if (String.IsNullOrWhiteSpace(request.FindingId)) return McpToolError.InvalidArgument("findingId is required");
                    return await disputes.ReadAsync(McpToolHelpers.ResolveCallerContext(), request.FindingId, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("decide_dispute",
                "Decide a dispute that waits for you. It is decided once and binds both employees. Uphold: the finding stands and is fixed. Overrule: it does not. AmendPlan or AmendSpecification: the plan or the specification "
                + "is what is wrong. Escalate: you cannot decide, and it goes one level up. Read both positions and their evidence first (get_dispute).",
                new
                {
                    type = "object",
                    properties = new
                    {
                        findingId = new { type = "string", description = "ID of the disputed finding (fnd_ prefix)" },
                        decision = new { type = "string", @enum = Enum.GetNames<DisputeDecisionEnum>(), description = "The decision" },
                        reason = new { type = "string", description = "Why. Both employees read it" }
                    },
                    required = new[] { "findingId", "decision", "reason" }
                },
                async args =>
                {
                    EscalationToolArgs request = Read(args);
                    if (String.IsNullOrWhiteSpace(request.FindingId)) return McpToolError.InvalidArgument("findingId is required");
                    return await disputes.DecideAsync(McpToolHelpers.ResolveCallerContext(), request.FindingId, new DisputeDecisionRequest { Decision = request.Decision, Reason = request.Reason }, McpToolHelpers.CallToken).ConfigureAwait(false);
                });
        }

        private static EscalationToolArgs Read(JsonElement? args)
        {
            return args.HasValue ? JsonSerializer.Deserialize<EscalationToolArgs>(args.Value, _JsonOptions) ?? new EscalationToolArgs() : new EscalationToolArgs();
        }
    }
}
