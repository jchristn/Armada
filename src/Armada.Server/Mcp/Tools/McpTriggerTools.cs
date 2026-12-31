namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Triggers;

    /// <summary>
    /// MCP tools for triggers (AG-5.7, AG-5.19). Only a person changes a trigger: an employee's call becomes a proposal,
    /// because what a trigger starts runs with part of that employee's authority. The lists are the enumerate types triggers
    /// and trigger_fires.
    /// </summary>
    public static class McpTriggerTools
    {
        #region Private-Members

        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        private static readonly object _TriggerId = new { type = "string", description = "Trigger ID (trg_ prefix) or name" };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the tools.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="triggers">Trigger service, or null when triggers are not available on this server.</param>
        /// <exception cref="ArgumentNullException">Thrown when the delegate is null.</exception>
        public static void Register(RegisterToolDelegate register, TriggerService? triggers)
        {
            ArgumentNullException.ThrowIfNull(register);
            object fields = new
            {
                triggerId = _TriggerId,
                name = new { type = "string" },
                kind = new { type = "string", @enum = Enum.GetNames<TriggerKindEnum>(), description = "Webhook (a signed POST), Event (Armada events), GitHub (a GitHub webhook) or Chat (messages in a linked Slack or Teams channel). Fixed once made." },
                enabled = new { type = "boolean" },
                targetKind = new { type = "string", @enum = Enum.GetNames<TriggerTargetKindEnum>() },
                employee = new { type = "string", description = "The employee it wakes or dispatches as: ID (emp_ prefix) or name" },
                standingOrderId = new { type = "string", description = "The standing order a StandingOrder target wakes" },
                pipeline = new { type = "string", description = "The pipeline a Pipeline target dispatches: ID (ppl_ prefix) or name" },
                workEmployee = new { type = "string", description = "Instead of pipeline: the employee that does the work, ID or name" },
                workDuty = new { type = "string", @enum = Enum.GetNames<DutyEnum>(), description = "Instead of pipeline: the duty of the work, for example Operate for deployments" },
                vesselId = new { type = "string", description = "The vessel of a Pipeline target, or of the objectives of an intake rule (vsl_ prefix)" },
                intakeAction = new { type = "string", @enum = Enum.GetNames<TriggerIntakeActionEnum>() },
                authorityKinds = new { type = "array", items = new { type = "string", @enum = Enum.GetNames<AuthorityKindEnum>() }, description = "The part of the employee's authority what it starts may use; each must be one the employee holds" },
                eventTypes = new { type = "array", items = new { type = "string" }, description = "Event: the Armada event types, prefix.* for a family. GitHub: a subset of issues, pull_request, issue_comment, release, workflow_run" },
                filter = new { type = "string", description = "Event: only events of this vessel ID. GitHub: only deliveries of this repository (owner/name). Chat: only messages with one of these words or phrases, with commas between them" },
                chatLinkId = new { type = "string", description = "Chat: the channel, linked as an Office (chl_ prefix, or its name)" },
                chatSender = new { type = "string", description = "Chat: only messages of this person (usr_ prefix) or of this account at the chat service. Left out, everybody whom the link allows" },
                labelMappings = new { type = "array", items = new { type = "object", properties = new { label = new { type = "string" }, kind = new { type = "string", @enum = Enum.GetNames<ObjectiveKindEnum>() }, priority = new { type = "string", @enum = Enum.GetNames<ObjectivePriorityEnum>() } } } },
                ratePerMinute = new { type = "integer", description = "Deliveries accepted per minute, 1 to 600" },
                rotateSecret = new { type = "boolean", description = "Replace the signing secret; the answer shows the new one once" }
            };

            register("create_trigger",
                "Create a trigger: what starts work when a webhook, an Armada event, GitHub or a chat channel delivers something. A person's act; your call becomes a proposal for a person to approve. The answer shows a Webhook or GitHub trigger's signing secret once.",
                new { type = "object", properties = fields, required = new[] { "name", "kind", "targetKind", "employee" } },
                async args =>
                {
                    if (triggers == null) return McpToolError.Unavailable("Triggers are not available on this server.");
                    TriggerToolArgs request = Read(args);
                    return await triggers.CreateAsync(McpToolHelpers.ResolveCallerContext(), request.ToWriteRequest(), McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("update_trigger",
                "Change a trigger; a field left out is kept. A person's act; your call becomes a proposal.",
                new { type = "object", properties = fields, required = new[] { "triggerId" } },
                async args =>
                {
                    if (triggers == null) return McpToolError.Unavailable("Triggers are not available on this server.");
                    TriggerToolArgs request = Read(args);
                    if (String.IsNullOrWhiteSpace(request.TriggerId)) return McpToolError.InvalidArgument("triggerId is required");
                    TriggerWriteResult? result = await triggers.UpdateAsync(McpToolHelpers.ResolveCallerContext(), request.TriggerId, request.ToWriteRequest(), McpToolHelpers.CallToken).ConfigureAwait(false);
                    return result != null ? result : McpToolError.NotFound("Trigger not found: " + request.TriggerId + ". List them with enumerate entityType triggers.");
                });

            register("delete_trigger",
                "Delete a trigger and its signing secret. Its fires stay. A person's act; your call becomes a proposal.",
                new { type = "object", properties = new { triggerId = _TriggerId }, required = new[] { "triggerId" } },
                async args =>
                {
                    if (triggers == null) return McpToolError.Unavailable("Triggers are not available on this server.");
                    TriggerToolArgs request = Read(args);
                    if (String.IsNullOrWhiteSpace(request.TriggerId)) return McpToolError.InvalidArgument("triggerId is required");
                    bool deleted = await triggers.DeleteAsync(McpToolHelpers.ResolveCallerContext(), request.TriggerId, McpToolHelpers.CallToken).ConfigureAwait(false);
                    return deleted ? new { deleted = request.TriggerId } : McpToolError.NotFound("Trigger not found: " + request.TriggerId);
                });

            register("test_trigger",
                "Test a trigger with a sample payload: what it would start, for which employee, with which authority, and the objective an intake rule would write. It fires only when fire is true.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        triggerId = _TriggerId,
                        payload = new { type = "string", description = "The sample body, as a sender would post it" },
                        eventName = new { type = "string", description = "The X-GitHub-Event of a GitHub sample, or the event type of an Event sample" },
                        fire = new { type = "boolean", description = "Fire it, skipping the signature, rate and replay checks" }
                    },
                    required = new[] { "triggerId" }
                },
                async args =>
                {
                    if (triggers == null) return McpToolError.Unavailable("Triggers are not available on this server.");
                    TriggerToolArgs request = Read(args);
                    if (String.IsNullOrWhiteSpace(request.TriggerId)) return McpToolError.InvalidArgument("triggerId is required");
                    TriggerTestResult? result = await triggers.TestAsync(McpToolHelpers.ResolveCallerContext(), request.TriggerId,
                        new TriggerTestRequest { Payload = request.Payload, EventName = request.EventName, Fire = request.Fire ?? false }, McpToolHelpers.CallToken).ConfigureAwait(false);
                    return result != null ? result : McpToolError.NotFound("Trigger not found: " + request.TriggerId);
                });
        }

        #endregion

        #region Private-Methods

        private static TriggerToolArgs Read(JsonElement? args)
        {
            return args.HasValue ? JsonSerializer.Deserialize<TriggerToolArgs>(args.Value, _JsonOptions) ?? new TriggerToolArgs() : new TriggerToolArgs();
        }

        #endregion
    }
}
