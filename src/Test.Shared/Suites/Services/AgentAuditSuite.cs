namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Server.Records;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using Voltaic.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-2.25: one row for each call of an employee, with its decision, its result and the person it was done for; who may
    /// read which rows; the acts of a run; the export; retention; and the actor of a command.
    /// </summary>
    public sealed class AgentAuditSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.AgentAudit";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("act_is_recorded", "An act is written before it runs and completed after it, with its actor, person, run and subject", TestTags.Positive, ActAsync),
                Case("refusal_and_proposal", "A refusal and a proposal are recorded as not performed, with their code and their proposal", TestTags.Negative, RefusalAsync),
                Case("failure_and_exception", "A failed call and one that throws are recorded as failed", TestTags.Negative, FailureAsync),
                Case("authority_item", "The authority item that allowed a call is on its row", TestTags.Positive, AuthorityItemAsync),
                Case("item_use_and_source", "An item's last use counts only acts that went ahead, and the proposal that created it is found by its id", TestTags.Positive, ItemUseAsync),
                Case("reads_are_queued", "Reads are written in the background, without a summary, and listed only when asked for", TestTags.Positive, ReadsAsync),
                Case("acts_of_a_run", "The acts of a turn or a mission are its changes in order, without reads, refusals and proposals", TestTags.Positive, RunAsync),
                Case("unrecorded_act_is_not_made", "An act that cannot be recorded is refused and does not run", TestTags.Negative, UnrecordedAsync),
                Case("readers_keep_to_their_scope", "An administrator reads the tenant, a person what was done for them, an employee its team, and nobody another tenant", TestTags.Negative, ScopeAsync),
                Case("filters_paging_and_export", "Filters and keyset pages are cut in the database, and the export holds every row with harmless cells", TestTags.Positive, ExportAsync),
                Case("retention", "Rows past the retention setting are deleted and newer ones stay", TestTags.Positive, RetentionAsync),
                Case("command_audit_actor", "An audit.command event names the employee, the person or the Admiral that ran the command", TestTags.Positive, CommandAsync),
                Case("mcp_dispatch", "The MCP wrapper audits an employee's call and not a person's", TestTags.Positive, McpAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Agent audit (AG-2.25)", cases);
        }

        private static async Task ActAsync(EmployeeFixture fx)
        {
            await using AgentAuditService audit = Audit(fx);
            AuthContext caller = Agent("emp_worker");
            AgentActResultEnum? during = null;
            await audit.RunAsync(caller, "create_mission", ResourceOperationEnum.Create, "{\"title\":\"t\",\"vesselId\":\"vsl_1\"}", () => "Create mission \"t\"", async () =>
            {
                during = (await fx.Db.AgentActs.EnumerateMadeByRunAsync("trn_1", null, 10)).Single().Result;
                return new { Mission = new { Id = "msn_made" } };
            });
            AgentAct act = (await audit.ReadMadeByRunAsync("trn_1", null)).Single();
            AssertEqual(AgentActResultEnum.Started, during, "written before it runs");
            AssertEqual(AgentActResultEnum.Succeeded, act.Result);
            AssertEqual(AgentActDecisionEnum.Allowed, act.Decision);
            AssertStartsWith("aga_", act.Id);
            AssertEqual("emp_worker|usr_employees_user_a|rtk_1|lin_1|" + EmployeeFixture.TenantA, String.Join("|", act.EmployeeId, act.UserId, act.RunTokenId, act.LineageId, act.TenantId));
            AssertEqual("msn_made", act.SubjectId, "what it made, and not the vessel it names");
            AssertEqual("Create mission \"t\"", act.Summary);
            AssertNotNull(act.DurationMs);
        }

        private static async Task RefusalAsync(EmployeeFixture fx)
        {
            await using AgentAuditService audit = Audit(fx);
            await audit.RunAsync(Agent("emp_1"), "stop_server", ResourceOperationEnum.Admin, null, null, () => Task.FromResult<object>(McpToolError.Forbidden("no", "AuthorityRequired")));
            await audit.RunAsync(Agent("emp_1"), "dispatch", ResourceOperationEnum.Execute, null, null, () =>
            {
                AgentActScope.Proposed("prp_1");
                return Task.FromResult<object>("Proposed as prp_1");
            });
            List<AgentAct> acts = await AllAsync(audit, fx.AdminA);
            AgentAct refused = acts.Single(a => a.Tool == "stop_server");
            AssertEqual("Refused|NotPerformed|AuthorityRequired", refused.Decision + "|" + refused.Result + "|" + refused.ErrorCode);
            AgentAct proposed = acts.Single(a => a.Tool == "dispatch");
            AssertEqual("NeedsApproval|NotPerformed|prp_1", proposed.Decision + "|" + proposed.Result + "|" + proposed.ProposalId);
            AssertNull(AgentActScope.Current, "nothing is left behind");
        }

        private static async Task FailureAsync(EmployeeFixture fx)
        {
            await using AgentAuditService audit = Audit(fx);
            await audit.RunAsync(Agent("emp_1"), "cancel_mission", ResourceOperationEnum.Execute, "{\"missionId\":\"msn_x\"}", null, () => Task.FromResult<object>(McpToolError.NotFound("gone")));
            await AssertThrowsAsync<InvalidOperationException>(() => audit.RunAsync(Agent("emp_1"), "restart_mission", ResourceOperationEnum.Execute, null, null, () => throw new InvalidOperationException("broken")));
            List<AgentAct> acts = await AllAsync(audit, fx.AdminA);
            AgentAct missing = acts.Single(a => a.Tool == "cancel_mission");
            AssertEqual("Allowed|Failed|NotFound|msn_x", missing.Decision + "|" + missing.Result + "|" + missing.ErrorCode + "|" + missing.SubjectId);
            AssertEqual(AgentActResultEnum.Failed, acts.Single(a => a.Tool == "restart_mission").Result);
        }

        private static async Task AuthorityItemAsync(EmployeeFixture fx)
        {
            await using AgentAuditService audit = Audit(fx);
            await audit.RunAsync(Agent("emp_1"), "dispatch", ResourceOperationEnum.Execute, null, null, async () =>
            {
                await Task.Yield();
                AgentActScope.Allowed("eai_1");
                return new { Id = "vyg_1" };
            });
            AgentAct act = (await AllAsync(audit, fx.AdminA)).Single();
            AssertEqual("eai_1", act.AuthorityItemId);
            AssertEqual("vyg_1", act.SubjectId);
        }

        private static async Task ItemUseAsync(EmployeeFixture fx)
        {
            DateTime earlier = DateTime.UtcNow.AddHours(-2);
            DateTime later = DateTime.UtcNow.AddHours(-1);
            AgentAct Act(string item, DateTime when, AgentActDecisionEnum decision, AgentActResultEnum result, string employee = "emp_1") =>
                new AgentAct { TenantId = EmployeeFixture.TenantA, EmployeeId = employee, Tool = "dispatch", AuthorityItemId = item, Decision = decision, Result = result, CreatedUtc = when };
            await fx.Db.AgentActs.CreateAsync(new[]
            {
                Act("aui_used", earlier, AgentActDecisionEnum.Allowed, AgentActResultEnum.Succeeded),
                Act("aui_used", later, AgentActDecisionEnum.Allowed, AgentActResultEnum.Failed),
                Act("aui_waited", later, AgentActDecisionEnum.NeedsApproval, AgentActResultEnum.NotPerformed),
                Act("aui_other", later, AgentActDecisionEnum.Allowed, AgentActResultEnum.Succeeded, "emp_2"),
            });
            Dictionary<string, DateTime> uses = await fx.Db.AgentActs.ReadLastUsesAsync(EmployeeFixture.TenantA, "emp_1", new[] { "aui_used", "aui_waited", "aui_other", "aui_never" });
            AssertEqual("aui_used", String.Join(",", uses.Keys), "an act that waited, another employee's act and an unused item are left out");
            AssertTrue(Math.Abs((uses["aui_used"] - later).TotalSeconds) < 2, "the latest act");
            AssertEqual(0, (await fx.Db.AgentActs.ReadLastUsesAsync(EmployeeFixture.TenantA, "emp_1", Array.Empty<string>())).Count);

            Proposal proposal = await fx.Db.Proposals.CreateAsync(new Proposal { TenantId = EmployeeFixture.TenantA, EmployeeId = "emp_1", ToolName = "dispatch", SummaryText = "Dispatch" });
            proposal.GrantedItemId = "aui_used";
            await fx.Db.Proposals.UpdateAsync(proposal);
            Dictionary<string, string> sources = await fx.Db.Proposals.ReadGrantSourcesAsync(EmployeeFixture.TenantA, "emp_1", new[] { "aui_used", "aui_never" });
            AssertEqual("aui_used=" + proposal.Id, String.Join(",", sources.Select(pair => pair.Key + "=" + pair.Value)));
            AssertEqual(0, (await fx.Db.Proposals.ReadGrantSourcesAsync(EmployeeFixture.TenantB, "emp_1", new[] { "aui_used" })).Count, "another tenant");
        }

        private static async Task ReadsAsync(EmployeeFixture fx)
        {
            await using AgentAuditService audit = Audit(fx);
            bool described = false;
            for (int i = 0; i < 450; i++)
                await audit.RunAsync(Agent("emp_1"), "status", ResourceOperationEnum.Read, null, () => { described = true; return "x"; }, () => Task.FromResult<object>("ok"));
            AssertFalse(described, "a read is not described");
            AssertEqual(0, (await AllAsync(audit, fx.AdminA)).Count, "left out");
            EnumerationResult<AgentAct> reads = await audit.EnumerateAsync(fx.AdminA, new AgentActQuery { IncludeReads = true, MaxResults = 10 });
            AssertEqual(450L, reads.TotalRecords);
            AssertTrue(reads.Objects.All(a => a.ReadOnly && a.Summary == null && a.Result == AgentActResultEnum.Succeeded));

            AgentAuditService closing = Audit(fx);
            await closing.RunAsync(Agent("emp_late"), "status", ResourceOperationEnum.Read, null, null, () => Task.FromResult<object>("ok"));
            await closing.DisposeAsync();
            AssertEqual(1L, (await audit.EnumerateAsync(fx.AdminA, new AgentActQuery { IncludeReads = true, EmployeeId = "emp_late" })).TotalRecords, "what is queued is written when the Admiral stops");
        }

        private static async Task RunAsync(EmployeeFixture fx)
        {
            await using AgentAuditService audit = Audit(fx);
            AuthContext turn = Agent("emp_1");
            AuthContext mission = Agent("emp_1");
            mission.TurnId = null;
            mission.MissionId = "msn_run";
            foreach (string tool in new[] { "first", "second" }) await Act(audit, turn, tool);
            await Act(audit, mission, "elsewhere");
            await audit.RunAsync(turn, "refused", ResourceOperationEnum.Execute, null, null, () => Task.FromResult<object>(McpToolError.Forbidden("no")));
            await audit.RunAsync(turn, "read", ResourceOperationEnum.Read, null, null, () => Task.FromResult<object>("ok"));
            await audit.FlushAsync();
            AssertEqual("first,second", String.Join(",", (await audit.ReadMadeByRunAsync("trn_1", null)).Select(a => a.Tool)));
            AssertEqual("elsewhere", (await audit.ReadMadeByRunAsync(null, "msn_run")).Single().Tool);
            await AssertThrowsAsync<ArgumentException>(() => audit.ReadMadeByRunAsync(null, null));
        }

        private static async Task UnrecordedAsync(EmployeeFixture fx)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("auditdown");
            using DatabaseDriver db = DatabaseDriverFactory.Create(isolated.Settings, Quiet());
            await db.InitializeAsync();
            await isolated.QueryStringsAsync("DROP TABLE agent_audit", default);
            await using AgentAuditService audit = new AgentAuditService(db, Quiet());
            bool ran = false;
            object answer = await audit.RunAsync(Agent("emp_1"), "dispatch", ResourceOperationEnum.Execute, null, null, () => { ran = true; return Task.FromResult<object>("done"); });
            AssertFalse(ran, "not made");
            AssertEqual(McpToolErrorCodeEnum.Unavailable, ((McpToolError)answer).ErrorCode);
            AssertEqual("ok", await audit.RunAsync(Agent("emp_1"), "status", ResourceOperationEnum.Read, null, null, () => Task.FromResult<object>("ok")), "a read still answers");
        }

        private static async Task ScopeAsync(EmployeeFixture fx)
        {
            await using AgentAuditService audit = Audit(fx);
            Employee boss = await fx.HireAsync(fx.AdminA, "Boss");
            Employee report = await fx.HireAsync(fx.AdminA, "Report", boss);
            Employee peer = await fx.HireAsync(fx.AdminA, "Peer");
            await Act(audit, Agent(boss.Id), "by_boss");
            await Act(audit, Agent(report.Id), "by_report");
            AuthContext other = Agent(peer.Id);
            other.UserId = fx.OtherA.UserId;
            await Act(audit, other, "by_peer");
            AssertEqual("by_boss,by_peer,by_report", await NamesAsync(audit, fx.AdminA), "administrator");
            AssertEqual("by_boss,by_report", await NamesAsync(audit, fx.UserA), "what was done for the person");
            AssertEqual("by_peer", await NamesAsync(audit, fx.OtherA));
            AssertEqual("", await NamesAsync(audit, fx.AdminB), "another tenant");
            AssertEqual("by_boss,by_report", await NamesAsync(audit, Agent(boss.Id)), "a manager reads its team");
            AssertEqual("by_report", await NamesAsync(audit, Agent(report.Id)));
            AgentAct act = (await AllAsync(audit, fx.OtherA)).Single();
            AssertNotNull(await audit.ReadAsync(fx.AdminA, act.Id));
            AssertNull(await audit.ReadAsync(fx.UserA, act.Id));
            AssertNull(await audit.ReadAsync(fx.AdminB, act.Id));
        }

        private static async Task ExportAsync(EmployeeFixture fx)
        {
            await using AgentAuditService audit = Audit(fx);
            for (int i = 0; i < 7; i++)
                await audit.RunAsync(Agent("emp_" + (i % 2)), "tool_" + i, ResourceOperationEnum.Execute, null, () => "=HYPERLINK(\"x\"), then\nmore", () => Task.FromResult<object>("ok"));
            List<string> seen = new List<string>();
            AgentActQuery query = new AgentActQuery { MaxResults = 3, Order = EnumerationOrderEnum.CreatedAscending };
            while (true)
            {
                EnumerationResult<AgentAct> page = await audit.EnumerateAsync(fx.AdminA, query);
                AssertEqual(7L, page.TotalRecords);
                seen.AddRange(page.Objects.Select(a => a.Tool));
                if (String.IsNullOrEmpty(page.ContinuationToken)) break;
                query.ContinuationToken = page.ContinuationToken;
            }

            AssertEqual("tool_0,tool_1,tool_2,tool_3,tool_4,tool_5,tool_6", String.Join(",", seen));
            AssertEqual(3L, (await audit.EnumerateAsync(fx.AdminA, new AgentActQuery { EmployeeId = "emp_1" })).TotalRecords);
            AssertEqual(1L, (await audit.EnumerateAsync(fx.AdminA, new AgentActQuery { Tool = "tool_4", Decision = AgentActDecisionEnum.Allowed, Result = AgentActResultEnum.Succeeded })).TotalRecords);
            AssertEqual(0L, (await audit.EnumerateAsync(fx.AdminA, new AgentActQuery { CreatedAfter = DateTime.UtcNow.AddMinutes(5) })).TotalRecords);

            string csv = AgentActCsv.Write(await audit.ExportAsync(fx.AdminA, new AgentActQuery { MaxResults = 1 }));
            AssertEqual(8, csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries).Length, "a header and seven rows");
            AssertContains("\"'=HYPERLINK(\"\"x\"\"), then\nmore\"", csv, "no cell is a formula");
        }

        private static async Task RetentionAsync(EmployeeFixture fx)
        {
            AgentAct old = new AgentAct { TenantId = EmployeeFixture.TenantA, EmployeeId = "emp_1", Tool = "old", CreatedUtc = DateTime.UtcNow.AddDays(-31) };
            AgentAct recent = new AgentAct { TenantId = EmployeeFixture.TenantA, EmployeeId = "emp_1", Tool = "recent", CreatedUtc = DateTime.UtcNow.AddDays(-29) };
            await fx.Db.AgentActs.CreateAsync(new[] { old, recent });
            ArmadaSettings settings = new ArmadaSettings();
            AssertEqual(90, settings.Retention.AgentAuditRetentionDays);
            settings.Retention.AgentAuditRetentionDays = 0;
            AssertEqual(1, settings.Retention.AgentAuditRetentionDays, "an audit is never switched off");
            settings.Retention.AgentAuditRetentionDays = 30;
            AssertEqual(1, (await new RetentionService(fx.Db, settings, Quiet()).PruneAsync()).AgentActsDeleted);
            AssertNull(await fx.Db.AgentActs.ReadAsync(old.Id, new AgentActScopeFilter()));
            AssertNotNull(await fx.Db.AgentActs.ReadAsync(recent.Id, new AgentActScopeFilter()));
        }

        private static async Task CommandAsync(EmployeeFixture fx)
        {
            using (WorkContext.Push(WorkAttribution.Of(Agent("emp_1"))))
                await CommandAudit.RecordAsync(fx.Db, new CommandAuditRecord { Source = "A", Command = "ls", TenantId = EmployeeFixture.TenantA, UserId = fx.AdminA.UserId });
            await CommandAudit.RecordAsync(fx.Db, new CommandAuditRecord { Source = "B", Command = "ls", TenantId = EmployeeFixture.TenantA, UserId = fx.AdminA.UserId });
            await CommandAudit.RecordAsync(fx.Db, new CommandAuditRecord { Source = "C", Command = "ls", TenantId = EmployeeFixture.TenantA });
            List<CommandAuditRecord> records = (await fx.Db.Events.EnumerateByTypeAsync(CommandAudit.EventType, 10))
                .Select(e => JsonSerializer.Deserialize<CommandAuditRecord>(e.Payload!, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!).OrderBy(r => r.Source).ToList();
            AssertEqual("Employee,Person,System", String.Join(",", records.Select(r => r.Actor)));
            AssertEqual("emp_1|rtk_1|lin_1", records[0].EmployeeId + "|" + records[0].RunTokenId + "|" + records[0].LineageId);
            AssertEqual("emp_1", (await fx.Db.Events.EnumerateByTypeAsync(CommandAudit.EventType, 10)).Single(e => e.Message.StartsWith("A ", StringComparison.Ordinal)).EmployeeId, "the event is attributed too");
        }

        private static async Task McpAsync(EmployeeFixture fx)
        {
            await using AgentAuditService audit = Audit(fx);
            McpCallRecords records = new McpCallRecords(audit, new AttentionService(fx.Db, Quiet()), new IdempotencyService(fx.Db));
            WorkAttribution? seen = null;
            Func<JsonElement?, Task<object>> tool = records.Wrap("create_fleet", args => { seen = WorkContext.Current; return Task.FromResult<object>(new { Id = "flt_1" }); });
            JsonElement arguments = JsonSerializer.SerializeToElement(new { name = "Web" });
            using (RpcCallContext.Push(McpCaller.Context(Agent("emp_1")))) await tool(arguments);
            AssertEqual(WorkTriggerKindEnum.Employee, seen!.TriggerKind);
            AssertEqual("emp_1", seen.EmployeeId);
            using (RpcCallContext.Push(McpCaller.Context(fx.AdminA))) await tool(arguments);
            AssertEqual(WorkTriggerKindEnum.Person, seen!.TriggerKind);
            AgentAct act = (await AllAsync(audit, fx.AdminA)).Single();
            AssertEqual("create_fleet|flt_1|emp_1|trn_1", act.Tool + "|" + act.SubjectId + "|" + act.EmployeeId + "|" + act.TurnId);
        }

        private static Task<object> Act(AgentAuditService audit, AuthContext caller, string tool)
        {
            return audit.RunAsync(caller, tool, ResourceOperationEnum.Execute, null, null, () => Task.FromResult<object>("ok"));
        }

        private static async Task<List<AgentAct>> AllAsync(AgentAuditService audit, AuthContext caller)
        {
            return (await audit.EnumerateAsync(caller, new AgentActQuery { MaxResults = 100 })).Objects;
        }

        private static async Task<string> NamesAsync(AgentAuditService audit, AuthContext caller)
        {
            return String.Join(",", (await AllAsync(audit, caller)).Select(a => a.Tool).OrderBy(t => t, StringComparer.Ordinal));
        }

        private static AuthContext Agent(string employeeId)
        {
            AuthContext caller = AuthContext.Authenticated(EmployeeFixture.TenantA, "usr_employees_user_a", false, false, "RunToken");
            caller.EmployeeId = employeeId;
            caller.RunTokenId = "rtk_1";
            caller.TurnId = "trn_1";
            caller.LineageId = "lin_1";
            return caller;
        }

        private static AgentAuditService Audit(EmployeeFixture fx)
        {
            return new AgentAuditService(fx.Db, Quiet());
        }

        private static LoggingModule Quiet()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<EmployeeFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using EmployeeFixture fixture = await EmployeeFixture.CreateAsync();
                await body(fixture);
            }, tags: new List<string> { tag, TestTags.Database });
        }
    }
}
