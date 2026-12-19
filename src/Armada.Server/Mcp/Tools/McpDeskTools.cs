namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// MCP tools of inboxes and reports (AG-5.3, AG-5.10): a run reads and acknowledges what was filed for it and files reports;
    /// anyone reads a report they may read.
    /// </summary>
    public static class McpDeskTools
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
        /// <param name="database">Database driver.</param>
        /// <param name="inbox">Inbox service.</param>
        /// <param name="reports">Report service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Register(RegisterToolDelegate register, DatabaseDriver database, EmployeeInboxService inbox, ReportService reports)
        {
            ArgumentNullException.ThrowIfNull(register);
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(inbox);
            ArgumentNullException.ThrowIfNull(reports);
            DeskAccess access = new DeskAccess(database);

            register("read_incoming",
                "Read your inbox: what was filed for you that a run has not disposed of, urgent first and then oldest first. Kinds: Note, Assignment, ConsultTicket, FindingNotice, Escalation, "
                + "EscalationAnswer, CompletionNotice, and the place of a person's Message. Your prompt carries at most 50; read the rest here. State lists Pending, Delivered or Done items instead. "
                + "When you have dealt with an item, call ack_incoming_item. A manager may name a direct report's employee to read its inbox.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        employee = new { type = "string", description = "Employee (emp_ prefix or name); yours when left out" },
                        state = new { type = "string", @enum = Enum.GetNames<InboxItemStateEnum>(), description = "Items in this state; open ones when left out" },
                        kind = new { type = "string", @enum = Enum.GetNames<InboxItemKindEnum>(), description = "Items of this kind" },
                        urgency = new { type = "string", @enum = Enum.GetNames<InboxUrgencyEnum>(), description = "Items of this urgency" },
                        maxResults = new { type = "integer", description = "Page size, 1 to 100 (default 25)" },
                        skip = McpPagingSchema.Skip,
                        continuationToken = McpPagingSchema.ContinuationToken
                    }
                },
                async args =>
                {
                    DeskToolArgs request = Read(args);
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    string? name = String.IsNullOrWhiteSpace(request.Employee) ? caller.EmployeeId : request.Employee.Trim();
                    if (String.IsNullOrEmpty(name)) return McpToolError.InvalidArgument("employee is required outside a run");
                    Employee? employee = await access.FindAsync(caller, name, McpToolHelpers.CallToken).ConfigureAwait(false);
                    if (employee == null) return McpToolError.NotFound("Employee not found: " + name);
                    EnumerationQuery query = new EnumerationQuery { MaxResults = Math.Clamp(request.MaxResults ?? 25, 1, 100), Skip = request.Skip.HasValue ? Math.Max(0, request.Skip.Value) : null, ContinuationToken = request.ContinuationToken };
                    EmployeeInboxCriteria criteria = new EmployeeInboxCriteria { OpenOnly = !request.State.HasValue, State = request.State, Kind = request.Kind, Urgency = request.Urgency };
                    return await inbox.ReadIncomingAsync(employee.Id, criteria, query, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("ack_incoming_item",
                "Mark an item of your inbox done (Acknowledged) once you have dealt with it, so no later run is handed it again. Items your run was handed are done when the run ends; acknowledge "
                + "one you read with read_incoming, or one you finished early.",
                new { type = "object", properties = new { itemId = new { type = "string", description = "Item (eib_ prefix)" } }, required = new[] { "itemId" } },
                async args =>
                {
                    DeskToolArgs request = Read(args);
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    if (String.IsNullOrEmpty(caller.EmployeeId)) return McpToolError.Forbidden("Only an employee's run acknowledges its inbox items.");
                    if (String.IsNullOrWhiteSpace(request.ItemId)) return McpToolError.InvalidArgument("itemId is required");
                    EmployeeInboxItem? item = await inbox.AcknowledgeAsync(caller.EmployeeId, request.ItemId.Trim(), McpToolHelpers.CallToken).ConfigureAwait(false);
                    return item == null ? McpToolError.NotFound("No item " + request.ItemId + " in your inbox.") : item;
                });

            register("file_report",
                "File a report. Kinds: Status (how your area is doing), Incident (something went wrong), Decision (what you decided and why), Handoff (what the next one needs to know) and "
                + "Brief (a root executive's report to its owner, written in the owner's language; Armada opens it with counted figures). Health: Healthy, AtRisk, Unhealthy or Unknown. "
                + "Audience: Manager (your manager's desk, the default), Chain (every desk above you) or Owner. A report never changes after it is filed. Metrics you give are shown as your own; "
                + "only figures Armada counted are marked Counted.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        kind = new { type = "string", @enum = Enum.GetNames<ReportKindEnum>(), description = "Kind (default Status)" },
                        health = new { type = "string", @enum = Enum.GetNames<ReportHealthEnum>(), description = "Health (default Unknown)" },
                        audience = new { type = "string", @enum = Enum.GetNames<ReportAudienceEnum>(), description = "Who reads it (default Manager)" },
                        title = new { type = "string", description = "One line, at most 200 characters" },
                        body = new { type = "string", description = "The report, at most 32,000 characters" },
                        metrics = new
                        {
                            type = "array",
                            items = new { type = "object", properties = new { name = new { type = "string" }, label = new { type = "string" }, value = new { type = "number" }, unit = new { type = "string" }, source = new { type = "string" } } },
                            description = "Figures, at most 50"
                        },
                        issues = new { type = "array", items = new { type = "string" }, description = "Open issues, at most 50" },
                        decisions = new { type = "array", items = new { type = "string" }, description = "Decisions taken or needed, at most 50" },
                        wakeId = new { type = "string", description = "The wake this report answers, when a standing order asked for it" }
                    },
                    required = new[] { "title" }
                },
                async args =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    if (String.IsNullOrEmpty(caller.EmployeeId)) return McpToolError.Forbidden("Only an employee's run files a report.");
                    ReportFiling filing = args.HasValue ? JsonSerializer.Deserialize<ReportFiling>(args.Value, _JsonOptions) ?? new ReportFiling() : new ReportFiling();
                    Employee? employee = await database.Employees.ReadAsync(caller.EmployeeId, McpToolHelpers.CallToken).ConfigureAwait(false);
                    if (employee == null) return McpToolError.NotFound("Employee not found: " + caller.EmployeeId);
                    return await reports.FileAsync(employee, filing, caller.TurnId, caller.LineageId, caller.MissionId, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("get_report",
                "Read a report or a brief with its metrics, issues and decisions. A run reads its own, those filed for it as a manager, and those filed for the chain below it.",
                new { type = "object", properties = new { reportId = new { type = "string", description = "Report (rpt_ prefix)" } }, required = new[] { "reportId" } },
                async args =>
                {
                    DeskToolArgs request = Read(args);
                    if (String.IsNullOrWhiteSpace(request.ReportId)) return McpToolError.InvalidArgument("reportId is required");
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    Report? report = await database.Reports.ReadAsync(request.ReportId.Trim(), McpToolHelpers.CallToken).ConfigureAwait(false);
                    if (report == null) return McpToolError.NotFound("Report not found: " + request.ReportId);
                    return await reports.CanReadAsync(caller, report, McpToolHelpers.CallToken).ConfigureAwait(false) ? report : McpToolError.NotFound("Report not found: " + request.ReportId);
                });
        }

        private static DeskToolArgs Read(JsonElement? args)
        {
            return args.HasValue ? JsonSerializer.Deserialize<DeskToolArgs>(args.Value, _JsonOptions) ?? new DeskToolArgs() : new DeskToolArgs();
        }
    }
}
