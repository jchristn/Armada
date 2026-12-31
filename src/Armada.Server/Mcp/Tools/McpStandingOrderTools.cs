namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// The MCP tools of standing orders (AG-5.5) and wake turns (AG-5.9): create_standing_order, update_standing_order,
    /// pause_standing_order, resume_standing_order, wake_standing_order, armada_submit_wake_outcome, which a wake turn
    /// calls once, and schedule_wake and cancel_wake for one-time wakes (AG-16.11). The lists are the enumerate types standing_orders and wakes.
    /// </summary>
    public static class McpStandingOrderTools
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
        /// <param name="orders">Standing order service.</param>
        /// <param name="outcomes">Wake outcome service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Register(RegisterToolDelegate register, StandingOrderService orders, WakeOutcomeService outcomes)
        {
            ArgumentNullException.ThrowIfNull(register);
            ArgumentNullException.ThrowIfNull(orders);
            ArgumentNullException.ThrowIfNull(outcomes);

            register("create_standing_order",
                "Set a standing order on an employee: what it looks after, what healthy looks like, what it may do without asking, where it escalates, and when it wakes. "
                + "A schedule is Interval (backoff between minIntervalMinutes, default 15 and at least 5, and maxIntervalMinutes, default 1440 and at most 10080) or Cron (cronExpression with timeZone). "
                + "Action Wake starts the employee's turn, which ends with armada_submit_wake_outcome; Dispatch runs a pipeline, or work for workEmployee or workDuty, on vesselId with instructions. "
                + "An employee sets its own orders with SetStandingOrders and those of the employees below it as a retune. A schedule outside the bounds is refused with ScheduleOutOfBounds.",
                new
                {
                    type = "object",
                    properties = OrderProperties(true),
                    required = new[] { "employeeId", "objective" }
                },
                async args =>
                {
                    StandingOrderRequest request = args.HasValue ? JsonSerializer.Deserialize<StandingOrderRequest>(args.Value, _JsonOptions) ?? new StandingOrderRequest() : new StandingOrderRequest();
                    return await orders.CreateAsync(McpToolHelpers.ResolveCallerContext(), request, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("update_standing_order",
                "Change a standing order. Fields left out stay as they are; every change is a revision with its origin. A change of schedule starts the interval again at its minimum. Use pause_standing_order and resume_standing_order for the state.",
                new
                {
                    type = "object",
                    properties = OrderProperties(false),
                    required = new[] { "standingOrderId" }
                },
                async args =>
                {
                    StandingOrderToolArgs named = Read<StandingOrderToolArgs>(args);
                    if (String.IsNullOrWhiteSpace(named.StandingOrderId)) return McpToolError.InvalidArgument("standingOrderId is required");
                    StandingOrderRequest request = Read<StandingOrderRequest>(args);
                    return await orders.UpdateAsync(McpToolHelpers.ResolveCallerContext(), named.StandingOrderId, request, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("pause_standing_order",
                "Pause a standing order: it stops coming due, and a wake that runs finishes.",
                ActSchema("Why"),
                async args =>
                {
                    StandingOrderToolArgs named = Read<StandingOrderToolArgs>(args);
                    if (String.IsNullOrWhiteSpace(named.StandingOrderId)) return McpToolError.InvalidArgument("standingOrderId is required");
                    return await orders.PauseAsync(McpToolHelpers.ResolveCallerContext(), named.StandingOrderId, named.Reason, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("resume_standing_order",
                "Resume a paused standing order or activate a draft. It answers the hold of an order that an Attention or Escalated wake held, clears its failure count and starts its interval again at the minimum.",
                ActSchema("Why"),
                async args =>
                {
                    StandingOrderToolArgs named = Read<StandingOrderToolArgs>(args);
                    if (String.IsNullOrWhiteSpace(named.StandingOrderId)) return McpToolError.InvalidArgument("standingOrderId is required");
                    return await orders.ResumeAsync(McpToolHelpers.ResolveCallerContext(), named.StandingOrderId, named.Reason, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("wake_standing_order",
                "Wake a standing order now. The wake is recorded as manual, runs under the same freeze, guard and concurrency rules as a scheduled one, and does not move the schedule. Refused while a wake of the order runs.",
                ActSchema("A note the wake turn reads"),
                async args =>
                {
                    StandingOrderToolArgs named = Read<StandingOrderToolArgs>(args);
                    if (String.IsNullOrWhiteSpace(named.StandingOrderId)) return McpToolError.InvalidArgument("standingOrderId is required");
                    return await orders.WakeAsync(McpToolHelpers.ResolveCallerContext(), named.StandingOrderId, named.Reason, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register(OneTimeWakeService.ScheduleTool,
                "Be woken once, 1 minute to 30 days from now. Not for a person's answer: approving, denying or answering ask_user starts your turn. "
                + "After three Quiet in a row it comes later: dueUtc tells when. List yours with enumerate: wakes, status Waiting.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        note = new { type = "string", description = "What to do then, with the ids" },
                        afterMinutes = new { type = "integer", description = "Or a delay" },
                        atUtc = new { type = "string", description = "ISO 8601" },
                        forPerson = new { type = "boolean", description = "A person asked and waits for the reply" },
                        employeeId = new { type = "string", description = "For a person: whom to wake" }
                    },
                    required = new[] { "note" }
                },
                async args =>
                {
                    ScheduleWakeRequest request = Read<ScheduleWakeRequest>(args);
                    request.ForPerson = Read<StandingOrderToolArgs>(args).ForPerson;
                    return await orders.Once.ScheduleAsync(McpToolHelpers.ResolveCallerContext(), request, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register(OneTimeWakeService.CancelTool,
                "Cancel a one-time wake of yours that still waits.",
                new
                {
                    type = "object",
                    properties = new { wakeId = new { type = "string", description = "The wake (wak_ prefix)" } },
                    required = new[] { "wakeId" }
                },
                async args =>
                {
                    StandingOrderToolArgs named = Read<StandingOrderToolArgs>(args);
                    if (String.IsNullOrWhiteSpace(named.WakeId)) return McpToolError.InvalidArgument("wakeId is required");
                    return await orders.Once.CancelAsync(McpToolHelpers.ResolveCallerContext(), named.WakeId, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("armada_submit_wake_outcome",
                "End your wake, once, from its turn, when you have checked what it names. Quiet: all is healthy and you did nothing, so the next wake comes later. "
                + "Acted: you found something and dealt with it. Attention: a person needs to look. Escalated: you raised it with your manager. "
                + "Failed: you could not check. Attention and Escalated hold the order until the item is answered. nextWakeMinutes asks for the next wake within the order's interval; after Quiet or Failed only for a sooner one.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        wakeId = new { type = "string", description = "When your turn has several" },
                        outcome = new { type = "string", @enum = new[] { "Quiet", "Acted", "Attention", "Escalated", "Failed" } },
                        summary = new { type = "string", description = "What you found and did" },
                        condition = new { type = "string", description = "What is wrong, for Attention or Escalated" },
                        nextWakeMinutes = new { type = "integer", description = "Minutes from now; not for a one-time wake" }
                    },
                    required = new[] { "outcome", "summary" }
                },
                async args =>
                {
                    WakeOutcomeRequest request = Read<WakeOutcomeRequest>(args);
                    return await outcomes.SubmitAsync(McpToolHelpers.ResolveCallerContext(), request, McpToolHelpers.CallToken).ConfigureAwait(false);
                });
        }

        private static T Read<T>(JsonElement? args) where T : class, new()
        {
            return args.HasValue ? JsonSerializer.Deserialize<T>(args.Value, _JsonOptions) ?? new T() : new T();
        }

        private static object ActSchema(string reason)
        {
            return new
            {
                type = "object",
                properties = new
                {
                    standingOrderId = new { type = "string", description = "Standing order ID (sor_ prefix)" },
                    reason = new { type = "string", description = reason }
                },
                required = new[] { "standingOrderId" }
            };
        }

        private static object OrderProperties(bool create)
        {
            return new
            {
                standingOrderId = new { type = "string", description = create ? "Leave out" : "Standing order ID (sor_ prefix)" },
                employeeId = new { type = "string", description = create ? "The employee that follows the order, by id (emp_ prefix) or name; yourself or one below you" : "Cannot change" },
                title = new { type = "string", description = "Short title; defaults to the first line of the objective" },
                objective = new { type = "string", description = "What the employee looks after" },
                healthy = new { type = "string", description = "What healthy looks like" },
                mayDo = new { type = "string", description = "What it may do about it without asking" },
                escalateTo = new { type = "string", description = "Where it escalates" },
                schedule = new { type = "string", @enum = Enum.GetNames<StandingOrderScheduleEnum>(), description = "Interval (default) or Cron" },
                minIntervalMinutes = new { type = "integer", description = "Shortest interval in minutes, 5 or more" },
                maxIntervalMinutes = new { type = "integer", description = "Longest interval in minutes, 10080 or less" },
                cronExpression = new { type = "string", description = "Cron expression of a Cron order, five fields, for example \"0 7 * * 1-5\"" },
                timeZone = new { type = "string", description = "IANA time zone of the cron expression; UTC by default" },
                action = new { type = "string", @enum = Enum.GetNames<StandingOrderActionEnum>(), description = "Wake (default) or Dispatch" },
                vesselId = new { type = "string", description = "Vessel (vsl_ prefix) of a Dispatch order" },
                pipeline = new { type = "string", description = "Pipeline id (ppl_ prefix) or name of a Dispatch order" },
                workEmployee = new { type = "string", description = "Instead of pipeline: the employee that does the work, ID or name" },
                workDuty = new { type = "string", @enum = Enum.GetNames<DutyEnum>(), description = "Instead of pipeline: the duty of the work, for example Operate for deployments" },
                instructions = new { type = "string", description = "What a Dispatch order's mission is told" },
                catchUp = new { type = "string", @enum = Enum.GetNames<WakeCatchUpEnum>(), description = "After a gap: Skip (default) or RunOnce" },
                state = new { type = "string", @enum = new[] { "Draft", "Active" }, description = create ? "Draft or Active (default)" : "Leave out" },
                reason = new { type = "string", description = "Why, recorded in the revision" }
            };
        }
    }
}
