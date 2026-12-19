namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Insights;

    /// <summary>
    /// Insight tools for executives and managers (AG-9.6): the Insights API within the caller's subtree, as tables that fit a
    /// prompt.
    /// </summary>
    public static class McpInsightTools
    {
        private const int _MaxRows = 50;
        private const string _Reading = " A cell holds the counts, then the rate and its 95% interval. A rate over fewer than five is withheld, and a value that is unavailable says why: neither is zero.";
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        /// <summary>
        /// Register the tools.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="insights">Insights service.</param>
        /// <param name="lineages">Lineage service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Register(RegisterToolDelegate register, InsightsService insights, LineageService lineages)
        {
            ArgumentNullException.ThrowIfNull(register);
            ArgumentNullException.ThrowIfNull(insights);
            ArgumentNullException.ThrowIfNull(lineages);

            register("get_insights",
                "Read a view of Insights for your own team: Attention, Organization, People, Feedback, Escalations, Guards, Wakes, A2a, Publishing, Capacity or Cost. It answers the headline values, how they compare with the range before, and one table; name another table to read it." + _Reading,
                new
                {
                    type = "object",
                    properties = new
                    {
                        view = new { type = "string", description = "View: " + McpToolHelpers.EnumNames<InsightViewEnum>() },
                        table = new { type = "string", description = "Table of the view (default its first; the answer lists the others)" },
                        range = new { type = "string", description = "Days or weeks up to today, such as 7d or 12w (default 7d)" },
                        from = new { type = "string", description = "First day, yyyy-MM-dd; wins over range" },
                        to = new { type = "string", description = "Last day, yyyy-MM-dd" },
                        bucket = new { type = "string", description = "How trends are cut: " + McpToolHelpers.EnumNames<InsightBucketEnum>() },
                        executiveId = new { type = "string", description = "Only this root executive's organization" },
                        subtreeId = new { type = "string", description = "Only this employee and everyone below it" },
                        employeeId = new { type = "string", description = "Only this employee" },
                        duty = new { type = "string", description = "Only this duty: " + McpToolHelpers.EnumNames<DutyEnum>() },
                        captainId = new { type = "string", description = "Only this captain" },
                        loginId = new { type = "string", description = "Only this runtime login" },
                        vesselId = new { type = "string", description = "Only this vessel" },
                        limit = new { type = "integer", description = "Rows per table, 1 to 50 (default 10)" }
                    },
                    required = new[] { "view" }
                },
                async args =>
                {
                    InsightToolArgs request = Read(args);
                    if (request.View == null) return McpToolError.InvalidArgument("view is required: " + McpToolHelpers.EnumNames<InsightViewEnum>());
                    return await ReadViewAsync(insights, request, request.View.Value, request.Table == null ? 1 : Int32.MaxValue).ConfigureAwait(false);
                });

            register("get_attention_summary",
                "Read what your team's work took from people in a range: acts per shipped change, how long people took and waited, the kinds of item, and which employee caused them." + _Reading,
                new { type = "object", properties = new { range = new { type = "string", description = "Days or weeks up to today (default 7d)" }, subtreeId = new { type = "string", description = "Only this employee and everyone below it" } } },
                async args =>
                {
                    InsightToolArgs request = Read(args);
                    request.Table = "by_kind";
                    InsightToolResult result = await ReadViewAsync(insights, request, InsightViewEnum.Attention, Int32.MaxValue).ConfigureAwait(false);
                    request.Table = "by_employee";
                    result.Tables.AddRange((await ReadViewAsync(insights, request, InsightViewEnum.Attention, Int32.MaxValue).ConfigureAwait(false)).Tables);
                    return result;
                });

            register("get_team_performance",
                "Read how each direct report of a manager does, its own work only: first-pass rate, rework rounds, findings received and upheld, wake yield and the attention it caused. Without employeeId it is your own team." + _Reading,
                new { type = "object", properties = new { employeeId = new { type = "string", description = "Manager (default yourself)" }, range = new { type = "string", description = "Days or weeks up to today (default 7d)" }, limit = new { type = "integer", description = "Rows, 1 to 50 (default 10)" } } },
                async args =>
                {
                    InsightToolArgs request = Read(args);
                    string? manager = request.EmployeeId;
                    if (String.IsNullOrWhiteSpace(manager) && String.IsNullOrEmpty(McpToolHelpers.ResolveCallerContext().EmployeeId)) return McpToolError.InvalidArgument("employeeId is required: the manager whose team you want");
                    return Cut(await insights.ReadTeamAsync(McpToolHelpers.ResolveCallerContext(), String.IsNullOrWhiteSpace(manager) ? null : manager.Trim(), request, McpToolHelpers.CallToken).ConfigureAwait(false), Int32.MaxValue);
                });

            register("compare_revisions",
                "Compare an employee's work under a revision of its definition with its work under the revision before, or under another one. It names a change only when the two 95% intervals do not overlap, and otherwise says that there is no measurable change yet, with both sample sizes. Read it before you retune the employee again.",
                new { type = "object", properties = new { employeeId = new { type = "string", description = "Employee ID (emp_ prefix)" }, revision = new { type = "integer", description = "Revision number" }, against = new { type = "integer", description = "Revision to compare with (default the one before that did work)" } }, required = new[] { "employeeId", "revision" } },
                async args =>
                {
                    InsightToolArgs request = Read(args);
                    if (String.IsNullOrWhiteSpace(request.EmployeeId)) return McpToolError.InvalidArgument("employeeId is required");
                    if (request.Revision == null || request.Revision < 1) return McpToolError.InvalidArgument("revision is required: a number from 1 up");
                    return await insights.ReadEffectAsync(McpToolHelpers.ResolveCallerContext(), request.EmployeeId.Trim(), request.Revision.Value, request.Against, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("get_lineage_summary",
                "Read one lineage in numbers: what opened it, employees, hops, turns, missions, rework rounds, guards, acts of people, tokens, cost and how it ended.",
                new { type = "object", properties = new { lineageId = new { type = "string", description = "Lineage ID (lin_ prefix)" } }, required = new[] { "lineageId" } },
                async args =>
                {
                    InsightToolArgs request = Read(args);
                    if (String.IsNullOrWhiteSpace(request.LineageId)) return McpToolError.InvalidArgument("lineageId is required");
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    Lineage lineage = await lineages.FindAsync(caller, request.LineageId.Trim(), McpToolHelpers.CallToken).ConfigureAwait(false);
                    return await insights.ReadLineageSummaryAsync(caller, lineage, McpToolHelpers.CallToken).ConfigureAwait(false);
                });
        }

        private static InsightToolArgs Read(JsonElement? args)
        {
            InsightToolArgs request = args.HasValue ? JsonSerializer.Deserialize<InsightToolArgs>(args.Value, _JsonOptions) ?? new InsightToolArgs() : new InsightToolArgs();
            request.Limit = Math.Min(request.Limit, _MaxRows);
            return request;
        }

        private static async Task<InsightToolResult> ReadViewAsync(InsightsService insights, InsightToolArgs request, InsightViewEnum view, int tables)
        {
            return Cut(await insights.ReadAsync(McpToolHelpers.ResolveCallerContext(), view, request, McpToolHelpers.CallToken).ConfigureAwait(false), tables);
        }

        private static InsightToolResult Cut(InsightsReport report, int tables)
        {
            InsightToolResult result = new InsightToolResult
            {
                Range = report.Period.From + " to " + report.Period.To + " (" + report.TimeZone + ")",
                Scope = report.Scope.Kind == InsightScopeKindEnum.Tenant ? "the whole tenant" : "the subtree of " + (report.Scope.EmployeeIds.Count == 0 ? "nobody" : String.Join(", ", report.Scope.EmployeeIds)),
                Values = report.Values.ToDictionary(v => v.Key, v => Text(v.Value), StringComparer.Ordinal),
                AgainstBefore = report.Comparisons.Where(c => c.Verdict != InsightVerdictEnum.Unavailable).Select(c => c.Text).ToList(),
                Tables = report.Tables.Take(tables).Select(Cut).ToList(),
                OtherTables = report.Tables.Skip(tables).Select(t => t.Id).ToList(),
                Notes = report.Notes
            };
            return result;
        }

        internal static string Text(InsightValue value)
        {
            return value.Estimated ? value.Text + " (estimate)" : value.Text;
        }

        private static InsightToolTable Cut(InsightTable table)
        {
            bool bucket = table.Rows.Any(r => r.Bucket != null);
            bool group = table.Rows.Any(r => !String.IsNullOrEmpty(r.Group));
            bool name = table.Rows.Any(r => !String.IsNullOrEmpty(r.Name));
            InsightToolTable cut = new InsightToolTable { Table = table.Id, Title = table.Title, Note = table.Note };
            if (bucket) cut.Columns.Add("from");
            if (group) cut.Columns.Add("group");
            cut.Columns.Add("key");
            if (name) cut.Columns.Add("name");
            cut.Columns.AddRange(table.Columns);
            // A trend keeps its newest points.
            List<InsightRow> rows = bucket && table.Rows.Count > _MaxRows ? table.Rows.Skip(table.Rows.Count - _MaxRows).ToList() : table.Rows.Take(_MaxRows).ToList();
            foreach (InsightRow row in rows)
            {
                List<string> cells = new List<string>();
                if (bucket) cells.Add(row.Bucket ?? "");
                if (group) cells.Add(row.Group ?? "");
                cells.Add(row.Key);
                if (name) cells.Add(row.Name ?? "");
                cells.AddRange(table.Columns.Select(c => row.Values.TryGetValue(c, out InsightValue? value) ? Text(value) : ""));
                cut.Rows.Add(cells);
            }

            int dropped = table.TotalRows - cut.Rows.Count;
            if (dropped > 0) cut.Note = (cut.Note == null ? "" : cut.Note + " ") + dropped.ToString(CultureInfo.InvariantCulture) + " more rows were dropped. Narrow the filters or raise limit.";
            return cut;
        }
    }
}
