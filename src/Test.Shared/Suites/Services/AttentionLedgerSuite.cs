namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Server.Records;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using Voltaic.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-2.26: one ledger row per act of a person, with what it answered, how long that waited, the client and what the
    /// client told; none for agents, for acts on nothing open, or for an act that did not succeed.
    /// </summary>
    public sealed class AttentionLedgerSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.AttentionLedger";
        private static readonly DateTime _Now = new DateTime(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "rules_name_real_routes", "Every rule names a route and a tool that exist, with the parameter that names its item", ct => { RulesExist(); return Task.CompletedTask; }, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "signals", "What a client tells is optional, and a value that does not read is left out", ct => { Signals(); return Task.CompletedTask; }, tags: new List<string> { TestTags.Negative }),
                Case("review_waited", "An answered review holds its wait, its work, the client and the time on screen", TestTags.Positive, ReviewAsync),
                Case("decision_from_the_store", "A permission request that was denied is recorded as rejected", TestTags.Positive, PermissionAsync),
                Case("interventions", "A retry, a cancellation and an edit of open work count, and a change before the first dispatch or after the end does not", TestTags.Positive, InterventionsAsync),
                Case("messages", "A message counts while work of its conversation is open, and gives direction otherwise", TestTags.Positive, MessagesAsync),
                Case("agents_write_none", "An employee, a captain, a conversation and a machine write no row", TestTags.Negative, AgentsAsync),
                Case("harness_is_not_attention", "An approval a harness token gave has its credential on the row and does not count as attention", TestTags.Positive, HarnessAsync),
                Case("mcp_writes_after_success", "The MCP wrapper writes a row for a call that succeeded and none for one that failed", TestTags.Negative, McpAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Attention ledger (AG-2.26)", cases);
        }

        private static void RulesExist()
        {
            foreach (AttentionRule rule in AttentionRules.All)
            {
                AssertTrue(RouteAuthorizationRegistry.TryGetByTemplate(rule.Method, rule.Route, out AuthorizationRequirement? _), rule.Method + " " + rule.Route);
                AssertContains("{" + rule.ItemParameter + "}", rule.Route);
                if (rule.Tool != null) AssertTrue(McpToolAuthorizationRegistry.TryGet(rule.Tool, out AuthorizationRequirement? _), rule.Tool);
                AssertEqual(rule.Tool == null, rule.ToolArgument == null, rule.Route);
            }

            AssertEqual("prp 1", AttentionRules.FindRoute("POST", "/api/v1/conversations/{id}/proposals/{pid}/approve")!.ItemOf("/api/v1/conversations/ath_1/proposals/prp%201/approve"));
            AssertNull(AttentionRules.FindRoute("GET", "/api/v1/missions/{id}"));
        }

        private static void Signals()
        {
            AssertEqual("Mobile|1200|True", Read("attentionClient=mobile&attentionOpenMs=1200&attentionFollowedLink=true", "Mozilla/5.0"));
            AssertEqual("Dashboard||", Read("attentionClient=Toaster&attentionOpenMs=-5&attentionFollowedLink=maybe", "Mozilla/5.0"));
            AssertEqual("Unknown||", Read("attentionOpenMs=99999999999999", null));
            AssertEqual("Tui||", Read("", "Armada.Tui/2.0"));
            AssertEqual("Cli||", Read("", "Armada.Helm"));
            AssertEqual("Api||", Read("", "Armada.Client"));
        }

        private static string Read(string query, string? agent)
        {
            Dictionary<string, string> values = query.Split('&', StringSplitOptions.RemoveEmptyEntries).ToDictionary(p => p.Split('=')[0], p => p.Split('=')[1]);
            AttentionSignals signals = AttentionSignals.Read(name => values.GetValueOrDefault(name), agent);
            return signals.Client + "|" + signals.OpenMs + "|" + signals.FollowedLink;
        }

        private static async Task ReviewAsync(EmployeeFixture fx)
        {
            Employee employee = await fx.HireAsync(fx.AdminA, "Worker");
            Mission mission = await fx.Db.Missions.CreateAsync(new Mission("reviewed", "d")
            {
                TenantId = EmployeeFixture.TenantA, EmployeeId = employee.Id, Status = MissionStatusEnum.Review, RequiresReview = true, ReviewRequestedUtc = _Now.AddMinutes(-90)
            });
            AttentionSignals signals = new AttentionSignals { Client = AttentionClientEnum.Mobile, OpenMs = 4000, FollowedLink = true };
            AttentionEvent row = await ActAsync(fx, fx.AdminA, "approve_mission_review", mission.Id, signals);
            AssertEqual("Answer|Approved|MissionReview|" + mission.Id, row.Class + "|" + row.Act + "|" + row.ItemKind + "|" + row.ItemId);
            AssertEqual(90L * 60 * 1000, row.WaitedMs);
            AssertEqual("4000|True|Mobile|True", row.OpenMs + "|" + row.FollowedLink + "|" + row.Client + "|" + row.CountsAsAttention);
            AssertEqual(mission.Id + "|" + employee.Id + "|" + fx.AdminA.UserId, row.MissionId + "|" + row.EmployeeId + "|" + row.UserId, "the employee comes from the mission");
            mission.Status = MissionStatusEnum.Complete;
            await fx.Db.Missions.UpdateAsync(mission);
            AssertNull(await BeginAsync(fx, fx.AdminA, "approve_mission_review", mission.Id), "answered already");
            AssertNull(await BeginAsync(fx, fx.AdminA, "approve_mission_review", "msn_none"), "no such item");
        }

        private static async Task PermissionAsync(EmployeeFixture fx)
        {
            CliPermissionRequest request = await fx.Db.CliPermissionRequests.CreateAsync(new CliPermissionRequest { TenantId = EmployeeFixture.TenantA, ToolName = "Bash", InputText = "{}", SummaryText = "ls", CreatedUtc = _Now.AddSeconds(-30) });
            AttentionService attention = Attention(fx);
            AttentionEvent? row = await attention.BeginAsync(fx.AdminA, AttentionRules.FindTool("decide_cli_permission_request")!, request.Id, new AttentionSignals());
            AssertTrue(await fx.Db.CliPermissionRequests.TryDecideAsync(request.Id, CliPermissionRequestStatusEnum.Denied, CliPermissionDecisionSourceEnum.Approver, null, fx.AdminA.UserId, null));
            await attention.CommitAsync(row);
            AttentionEvent stored = (await RowsAsync(fx)).Single();
            AssertEqual("Rejected|30000", stored.Act + "|" + stored.WaitedMs);
        }

        private static async Task InterventionsAsync(EmployeeFixture fx)
        {
            Mission pending = await MissionAsync(fx, MissionStatusEnum.Pending, false);
            Mission running = await MissionAsync(fx, MissionStatusEnum.InProgress, true);
            Mission failed = await MissionAsync(fx, MissionStatusEnum.Failed, true);
            AssertNull(await BeginAsync(fx, fx.AdminA, "update_mission", pending.Id), "an edit before the first dispatch is direction");
            AssertNotNull(await BeginAsync(fx, fx.AdminA, "cancel_mission", pending.Id));
            AssertNotNull(await BeginAsync(fx, fx.AdminA, "update_mission", running.Id));
            AssertNull(await BeginAsync(fx, fx.AdminA, "update_mission", failed.Id), "nothing is open");
            AttentionEvent retry = (await BeginAsync(fx, fx.AdminA, "restart_mission", failed.Id))!;
            AssertEqual("Intervention|Retried||" + failed.Id, retry.Class + "|" + retry.Act + "|" + retry.WaitedMs + "|" + retry.MissionId);
            Voyage open = await fx.Db.Voyages.CreateAsync(new Voyage("v", "d") { TenantId = EmployeeFixture.TenantA });
            Voyage done = await fx.Db.Voyages.CreateAsync(new Voyage("w", "d") { TenantId = EmployeeFixture.TenantA, Status = VoyageStatusEnum.Complete });
            AssertNotNull(await BeginAsync(fx, fx.AdminA, "cancel_voyage", open.Id));
            AssertNull(await BeginAsync(fx, fx.AdminA, "cancel_voyage", done.Id));
        }

        private static async Task MessagesAsync(EmployeeFixture fx)
        {
            Conversation thread = await fx.Db.Conversations.CreateAsync(new Conversation { TenantId = EmployeeFixture.TenantA, UserId = fx.AdminA.UserId, Title = "t" });
            AssertNull(await BeginAsync(fx, fx.AdminA, "send_conversation_message", thread.Id));
            TrackedWork work = await fx.Db.TrackedWork.CreateOrGetAsync(new TrackedWork { TenantId = EmployeeFixture.TenantA, UserId = fx.AdminA.UserId, ConversationId = thread.Id, EntityType = TrackedEntityTypeEnum.Voyage, EntityId = "vyg_1", Title = "v" });
            AssertEqual(AttentionActEnum.Messaged, (await BeginAsync(fx, fx.AdminA, "send_conversation_message", thread.Id))!.Act);
            work.State = TrackedWorkStateEnum.Succeeded;
            await fx.Db.TrackedWork.UpdateAsync(work);
            AssertNull(await BeginAsync(fx, fx.AdminA, "send_conversation_message", thread.Id));
        }

        private static async Task AgentsAsync(EmployeeFixture fx)
        {
            Mission running = await MissionAsync(fx, MissionStatusEnum.InProgress, true);
            foreach (Action<AuthContext> make in new Action<AuthContext>[]
            {
                c => c.EmployeeId = "emp_1", c => c.RunTokenId = "rtk_1", c => c.MissionId = "msn_1", c => c.ConversationId = "ath_1",
                c => c.CredentialKind = CredentialKindEnum.Harbor, c => c.CredentialKind = CredentialKindEnum.Provisioning, c => c.IsAuthenticated = false
            })
            {
                AuthContext caller = AuthContext.Authenticated(EmployeeFixture.TenantA, fx.AdminA.UserId!, false, true, "Test");
                make(caller);
                AssertNull(await BeginAsync(fx, caller, "cancel_mission", running.Id));
            }
        }

        private static async Task HarnessAsync(EmployeeFixture fx)
        {
            Mission mission = await MissionAsync(fx, MissionStatusEnum.Review, true);
            AuthContext harness = AuthContext.Authenticated(EmployeeFixture.TenantA, fx.AdminA.UserId!, false, true, "Bearer", "crd_harness");
            harness.CredentialKind = CredentialKindEnum.Harness;
            AttentionEvent row = await ActAsync(fx, harness, "approve_mission_review", mission.Id, new AttentionSignals { Client = AttentionClientEnum.Api });
            AssertEqual("Harness|crd_harness|False", row.CredentialKind + "|" + row.CredentialId + "|" + row.CountsAsAttention);
        }

        private static async Task McpAsync(EmployeeFixture fx)
        {
            Mission running = await MissionAsync(fx, MissionStatusEnum.InProgress, true);
            await using AgentAuditService audit = new AgentAuditService(fx.Db, Quiet());
            McpCallRecords records = new McpCallRecords(audit, Attention(fx), new IdempotencyService(fx.Db));
            object answer = McpToolError.Conflict("no");
            Func<JsonElement?, Task<object>> cancel = records.Wrap("cancel_mission", args => Task.FromResult(answer));
            JsonElement arguments = JsonSerializer.SerializeToElement(new { missionId = running.Id });
            using (RpcCallContext.Push(McpCaller.Context(fx.AdminA)))
            {
                await cancel(arguments);
                AssertEqual(0, (await RowsAsync(fx)).Count, "the call failed");
                answer = "done";
                await cancel(arguments);
            }

            AttentionEvent row = (await RowsAsync(fx)).Single();
            AssertEqual("Cancelled|Mcp|False", row.Act + "|" + row.Client + "|" + row.CountsAsAttention, "a coding agent is not its person's attention");
        }

        private static async Task<AttentionEvent> ActAsync(EmployeeFixture fx, AuthContext caller, string tool, string itemId, AttentionSignals signals)
        {
            AttentionService attention = Attention(fx);
            await attention.CommitAsync(await attention.BeginAsync(caller, AttentionRules.FindTool(tool)!, itemId, signals));
            return (await RowsAsync(fx)).Single();
        }

        private static Task<AttentionEvent?> BeginAsync(EmployeeFixture fx, AuthContext caller, string tool, string itemId)
        {
            return Attention(fx).BeginAsync(caller, AttentionRules.FindTool(tool)!, itemId, new AttentionSignals());
        }

        private static Task<List<AttentionEvent>> RowsAsync(EmployeeFixture fx)
        {
            return fx.Db.AttentionEvents.EnumerateAsync(EmployeeFixture.TenantA, DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1));
        }

        private static Task<Mission> MissionAsync(EmployeeFixture fx, MissionStatusEnum status, bool started)
        {
            return fx.Db.Missions.CreateAsync(new Mission("m", "d") { TenantId = EmployeeFixture.TenantA, Status = status, StartedUtc = started ? DateTime.UtcNow.AddMinutes(-5) : null });
        }

        private static AttentionService Attention(EmployeeFixture fx)
        {
            return new AttentionService(fx.Db, Quiet(), () => _Now);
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
