namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The command policy of an employee and what an unanswered prompt does (AG-2.24): a mission stops with its work kept and
    /// the answer starts it again, also after a restart, while it stops, and with more than one open prompt; who decides for an
    /// executive; and what the settings file of 1.x becomes.
    /// </summary>
    public sealed class CommandPolicySuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.CommandPolicy";
        private const string _Push = "{\"command\":\"git push origin main\",\"description\":\"Push\"}";
        private const string _PushAgain = "{\"description\":\"Push once more\",\"command\":\"git push origin main\"}";
        private static readonly AuthContext _Admin = new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = "usr_policy_admin", IsTenantAdmin = true, AuthMethod = "Session" };

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("mission_waits_and_starts_again", "An unanswered prompt stops the run, keeps the work, frees the captain and uses no recovery; the answer starts the mission with a note and applies once", AnsweredAsync),
                Case("denied_mission_starts_again", "A denial starts the mission too, says so, and holds for the same call", DeniedAsync),
                Case("answer_survives_a_restart", "A decision stored while no Admiral ran resumes the mission at the next sweep", RestartAsync),
                Case("answer_while_the_run_stops", "An answer given while the run is being stopped starts the mission again", RaceAsync),
                Case("run_that_cannot_be_stopped_goes_on", "A run whose stop is not confirmed goes on, and the decision applies when it asks again", UnstoppableAsync),
                Case("every_open_prompt_is_answered_first", "Work that waits for two answers starts after the second", TwoPromptsAsync),
                Case("relaunched_run_asks_again", "A run that asks for a parked call again replaces the parked request", SupersededAsync),
                Case("cancelled_mission_drops_its_request", "Cancelling a waiting mission cancels its request at the next sweep", CancelledAsync),
                Case("stopping_the_caller_never_waits_for_itself", "Parking ends when the call that raised the prompt is ended by it", SelfStopAsync),
                Case("approvers_of_an_executive_decide", "Inside an executive's organization its owner and the admins decide; the owner setting is for the rest", ApproversAsync),
                Case("employee_policy", "Only an admin sets the policy of an employee, saving the employee keeps it, and a rule can be for one employee", EmployeePolicyAsync),
                Case("settings_of_1x_move", "askDefaultPolicy, promptTimeoutSeconds, timeoutDecision and ask.captainAutoApprove become the settings of 2.0", SettingsAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Command policy per employee and parked prompts (AG-2.24)", cases);
        }

        private static async Task AnsweredAsync()
        {
            using TestDatabase database = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            DatabaseDriver db = database.Driver;
            StallTestFixture run = await StallTestFixture.CreateAsync(db, new ArmadaSettings(), DateTime.UtcNow).ConfigureAwait(false);
            CliPermissionService service = Service(run, db);
            List<string> announced = new List<string>();
            service.OnRequestEvent = (type, request) => { lock (announced) announced.Add(type + ":" + request.ParkedUtc.HasValue); };

            CliPermissionPromptOutcome outcome = await service.PromptAsync(Context(run), "Bash", _Push).ConfigureAwait(false);
            AssertFalse(outcome.Allowed, "nothing runs unanswered");
            Mission waiting = (await db.Missions.ReadAsync(run.Mission.Id).ConfigureAwait(false))!;
            AssertEqual(MissionStatusEnum.WaitingForApproval, waiting.Status);
            AssertNull(waiting.CaptainId, "no seat is held");
            AssertNull(waiting.ProcessId);
            AssertEqual(0, waiting.ModelTimeoutRecoveries + waiting.ProcessExitRecoveries + waiting.AdmiralRestartRecoveries + waiting.HostLostRecoveries + waiting.StallRecoveryAttempts, "no recovery is spent");
            AssertNull(waiting.CompletedUtc, "not over");
            AssertEqual(1, run.Stopped.Count, "stopped once");
            AssertEqual(CaptainStateEnum.Idle, (await db.Captains.ReadAsync(run.Captain.Id).ConfigureAwait(false))!.State, "the captain is free");
            AssertTrue((await db.Docks.ReadAsync(run.Mission.DockId!).ConfigureAwait(false))!.Active, "the dock is kept for a while");
            AssertContains("cli_permission.requested:True", String.Join(",", announced), "the clients learn that it is parked");
            AssertEqual(1, (await EventsAsync(db, "mission.waiting_for_approval").ConfigureAwait(false)), "event");
            AssertEqual(0, await service.SweepAsync().ConfigureAwait(false), "the sweep leaves both as they are");

            await service.DecideAsync(_Admin, outcome.Request!.Id, new CliPermissionDecisionRequest { Decision = CliPermissionDecisionEnum.AllowOnce, Message = "once" }).ConfigureAwait(false);
            Mission again = (await db.Missions.ReadAsync(run.Mission.Id).ConfigureAwait(false))!;
            AssertEqual(MissionStatusEnum.Pending, again.Status, "the answer starts it again");
            string note = JsonSerializer.Serialize(again);
            AssertContains("git push origin main", note, "the next run knows what was asked");
            AssertContains("Make the same call again", note, "and that it may");
            AssertContains("once", note, "with the words of the approver");
            AssertFalse((await db.Docks.ReadAsync(run.Mission.DockId!).ConfigureAwait(false))!.Active, "the next run gets a dock of its own");
            AssertEqual(1, (await EventsAsync(db, "mission.approval_answered").ConfigureAwait(false)), "event");

            CliPermissionPromptOutcome applied = await service.PromptAsync(Context(run), "Bash", _PushAgain).ConfigureAwait(false);
            AssertTrue(applied.Allowed, "the same command with another description");
            service.PromptTimeoutOverride = TimeSpan.FromMilliseconds(50);
            AssertFalse((await service.PromptAsync(Context(run), "Bash", _Push).ConfigureAwait(false)).Allowed, "allowed once");
        }

        private static async Task DeniedAsync()
        {
            using TestDatabase database = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            StallTestFixture run = await StallTestFixture.CreateAsync(database.Driver, new ArmadaSettings(), DateTime.UtcNow).ConfigureAwait(false);
            CliPermissionService service = Service(run, database.Driver);
            CliPermissionPromptOutcome outcome = await service.PromptAsync(Context(run), "Bash", _Push).ConfigureAwait(false);
            await service.DecideAsync(_Admin, outcome.Request!.Id, new CliPermissionDecisionRequest { Decision = CliPermissionDecisionEnum.Deny, Message = "open a pull request" }).ConfigureAwait(false);
            Mission again = (await database.Driver.Missions.ReadAsync(run.Mission.Id).ConfigureAwait(false))!;
            AssertEqual(MissionStatusEnum.Pending, again.Status);
            AssertContains("open a pull request", JsonSerializer.Serialize(again));
            CliPermissionPromptOutcome repeated = await service.PromptAsync(Context(run), "Bash", _Push).ConfigureAwait(false);
            AssertFalse(repeated.Allowed, "denied without asking again");
            AssertEqual(CliPermissionRequestStatusEnum.Denied, repeated.Request!.Status);
        }

        private static async Task RestartAsync()
        {
            using TestDatabase database = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            DatabaseDriver db = database.Driver;
            StallTestFixture run = await StallTestFixture.CreateAsync(db, new ArmadaSettings(), DateTime.UtcNow).ConfigureAwait(false);
            CliPermissionPromptOutcome outcome = await Service(run, db).PromptAsync(Context(run), "Bash", _Push).ConfigureAwait(false);
            CliPermissionService restarted = Service(run, db);
            AssertEqual(0, await restarted.SweepAsync().ConfigureAwait(false), "a restart neither denies nor resumes");
            AssertTrue(await db.CliPermissionRequests.TryDecideAsync(outcome.Request!.Id, CliPermissionRequestStatusEnum.Allowed, CliPermissionDecisionSourceEnum.Approver, null, _Admin.UserId, null).ConfigureAwait(false));
            AssertEqual(1, await restarted.SweepAsync().ConfigureAwait(false), "resumed");
            AssertEqual(MissionStatusEnum.Pending, (await db.Missions.ReadAsync(run.Mission.Id).ConfigureAwait(false))!.Status);
            AssertTrue((await restarted.PromptAsync(Context(run), "Bash", _Push).ConfigureAwait(false)).Allowed, "and the answer applies");
        }

        private static async Task RaceAsync()
        {
            using TestDatabase database = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            DatabaseDriver db = database.Driver;
            StallTestFixture run = await StallTestFixture.CreateAsync(db, new ArmadaSettings(), DateTime.UtcNow).ConfigureAwait(false);
            CliPermissionService service = Service(run, db);
            run.Admiral.Captains.OnStopAgent = async captain =>
            {
                CliPermissionRequest open = (await db.CliPermissionRequests.EnumerateAsync(new CliPermissionRequestQuery { MissionId = run.Mission.Id }).ConfigureAwait(false)).Single();
                await service.DecideAsync(_Admin, open.Id, new CliPermissionDecisionRequest { Decision = CliPermissionDecisionEnum.AllowOnce }).ConfigureAwait(false);
            };
            await service.PromptAsync(Context(run), "Bash", _Push).ConfigureAwait(false);
            AssertEqual(MissionStatusEnum.Pending, (await db.Missions.ReadAsync(run.Mission.Id).ConfigureAwait(false))!.Status, "not left waiting for an answer it has");
        }

        private static async Task UnstoppableAsync()
        {
            using TestDatabase database = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            DatabaseDriver db = database.Driver;
            StallTestFixture run = await StallTestFixture.CreateAsync(db, new ArmadaSettings(), DateTime.UtcNow).ConfigureAwait(false);
            CliPermissionService service = Service(run, db);
            run.Admiral.Captains.OnStopAgent = captain => throw new InvalidOperationException("the Harbor is away");
            CliPermissionPromptOutcome outcome = await service.PromptAsync(Context(run), "Bash", _Push).ConfigureAwait(false);
            AssertFalse(outcome.Allowed);
            AssertEqual(MissionStatusEnum.InProgress, (await db.Missions.ReadAsync(run.Mission.Id).ConfigureAwait(false))!.Status, "still running, still owned");
            AssertEqual(CliPermissionRequestStatusEnum.Pending, outcome.Request!.Status, "still open");
            await service.DecideAsync(_Admin, outcome.Request.Id, new CliPermissionDecisionRequest { Decision = CliPermissionDecisionEnum.AllowOnce }).ConfigureAwait(false);
            AssertTrue((await service.PromptAsync(Context(run), "Bash", _Push).ConfigureAwait(false)).Allowed);
        }

        private static async Task TwoPromptsAsync()
        {
            using TestDatabase database = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            DatabaseDriver db = database.Driver;
            StallTestFixture run = await StallTestFixture.CreateAsync(db, new ArmadaSettings(), DateTime.UtcNow).ConfigureAwait(false);
            CliPermissionService service = Service(run, db);
            CliPermissionPromptOutcome[] both = await Task.WhenAll(service.PromptAsync(Context(run), "Bash", _Push), service.PromptAsync(Context(run), "WebFetch", "{\"url\":\"https://example.com/\"}")).ConfigureAwait(false);
            AssertEqual(MissionStatusEnum.WaitingForApproval, (await db.Missions.ReadAsync(run.Mission.Id).ConfigureAwait(false))!.Status);
            await service.DecideAsync(_Admin, both[0].Request!.Id, new CliPermissionDecisionRequest { Decision = CliPermissionDecisionEnum.AllowOnce }).ConfigureAwait(false);
            AssertEqual(MissionStatusEnum.WaitingForApproval, (await db.Missions.ReadAsync(run.Mission.Id).ConfigureAwait(false))!.Status, "one is still open");
            await service.DecideAsync(_Admin, both[1].Request!.Id, new CliPermissionDecisionRequest { Decision = CliPermissionDecisionEnum.Deny }).ConfigureAwait(false);
            AssertEqual(MissionStatusEnum.Pending, (await db.Missions.ReadAsync(run.Mission.Id).ConfigureAwait(false))!.Status);
        }

        private static async Task SupersededAsync()
        {
            using TestDatabase database = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            DatabaseDriver db = database.Driver;
            StallTestFixture run = await StallTestFixture.CreateAsync(db, new ArmadaSettings(), DateTime.UtcNow).ConfigureAwait(false);
            CliPermissionService service = Service(run, db);
            run.Admiral.Captains.OnStopAgent = captain => throw new InvalidOperationException("the Harbor is away");
            CliPermissionPromptOutcome first = await service.PromptAsync(Context(run), "Bash", _Push).ConfigureAwait(false);
            CliPermissionPromptOutcome second = await service.PromptAsync(Context(run), "Bash", _PushAgain).ConfigureAwait(false);
            AssertEqual(CliPermissionRequestStatusEnum.Cancelled, (await db.CliPermissionRequests.ReadAsync(first.Request!.Id).ConfigureAwait(false))!.Status, "one open request for one call");
            AssertEqual(CliPermissionRequestStatusEnum.Pending, second.Request!.Status);
        }

        private static async Task CancelledAsync()
        {
            using TestDatabase database = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            DatabaseDriver db = database.Driver;
            StallTestFixture run = await StallTestFixture.CreateAsync(db, new ArmadaSettings(), DateTime.UtcNow).ConfigureAwait(false);
            CliPermissionService service = Service(run, db);
            CliPermissionPromptOutcome outcome = await service.PromptAsync(Context(run), "Bash", _Push).ConfigureAwait(false);
            await run.Admiral.CancelMissionAsync((await db.Missions.ReadAsync(run.Mission.Id).ConfigureAwait(false))!).ConfigureAwait(false);
            AssertEqual(1, await service.SweepAsync().ConfigureAwait(false));
            AssertEqual(CliPermissionRequestStatusEnum.Cancelled, (await db.CliPermissionRequests.ReadAsync(outcome.Request!.Id).ConfigureAwait(false))!.Status);
            AssertEqual(MissionStatusEnum.Cancelled, (await db.Missions.ReadAsync(run.Mission.Id).ConfigureAwait(false))!.Status, "and stays cancelled");
        }

        private static async Task SelfStopAsync()
        {
            using TestDatabase database = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            StallTestFixture run = await StallTestFixture.CreateAsync(database.Driver, new ArmadaSettings(), DateTime.UtcNow).ConfigureAwait(false);
            CliPermissionService service = Service(run, database.Driver);
            using CancellationTokenSource call = new CancellationTokenSource();
            TaskCompletionSource<bool> ended = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            run.Admiral.Captains.OnStopAgent = async captain =>
            {
                // An API captain: its process is the call that waits here.
                call.Cancel();
                await ended.Task.ConfigureAwait(false);
            };
            CliPermissionPromptOutcome outcome = await service.PromptAsync(Context(run), "Bash", _Push, call.Token).WaitAsync(TimeSpan.FromSeconds(20)).ConfigureAwait(false);
            ended.SetResult(true);
            AssertEqual(CliPermissionRequestStatusEnum.Pending, outcome.Request!.Status, "the request outlives the call");
            AssertTrue(await AskTestHarness.WaitUntilAsync(async () => (await database.Driver.Missions.ReadAsync(run.Mission.Id).ConfigureAwait(false))!.Status == MissionStatusEnum.WaitingForApproval, 10000).ConfigureAwait(false), "and the mission waits");
        }

        private static async Task ApproversAsync()
        {
            using LineageFixture fx = await LineageFixture.CreateAsync().ConfigureAwait(false);
            Employee executive = (await fx.Db.Employees.ReadAsync(fx.Executive.Id).ConfigureAwait(false))!;
            CliPermissionRequest owned = await fx.Db.CliPermissionRequests.CreateAsync(Request(executive.Id)).ConfigureAwait(false);
            CliPermissionRequest direct = await fx.Db.CliPermissionRequests.CreateAsync(Request(null)).ConfigureAwait(false);
            owned = (await fx.Db.CliPermissionRequests.ReadAsync(owned.Id).ConfigureAwait(false))!;
            AssertEqual(executive.OwnerUserId, owned.ApproverUserIds.Single(), "the owner of the executive");

            CliPermissionSettings strict = new CliPermissionSettings();
            CliPermissionSettings open = new CliPermissionSettings { AllowOwnerApproval = true };
            AuthContext approver = User(executive.OwnerUserId!);
            AuthContext requester = User("usr_requester");
            AssertTrue(CliPermissionAccess.CanDecide(approver, owned, strict), "its owner decides");
            AssertTrue(CliPermissionAccess.CanDecide(_Admin, owned, strict), "and an admin");
            AssertTrue(CliPermissionAccess.CanView(requester, owned), "the person it was done for sees it");
            AssertFalse(CliPermissionAccess.CanDecide(requester, owned, open), "but the setting is not for work inside an organization");
            AssertFalse(CliPermissionAccess.CanView(approver, direct), "other work is not the approver's");
            AssertFalse(CliPermissionAccess.CanDecide(requester, direct, strict));
            AssertTrue(CliPermissionAccess.CanDecide(requester, direct, open), "work a person dispatched");
            AuthContext session = User(executive.OwnerUserId!);
            session.MissionId = "msn_1";
            AssertFalse(CliPermissionAccess.CanDecide(session, owned, open), "a captain never decides");

            List<CliPermissionRequest> listed = await fx.Db.CliPermissionRequests.EnumerateAsync(new CliPermissionRequestQuery { TenantId = Constants.DefaultTenantId, UserId = executive.OwnerUserId }).ConfigureAwait(false);
            AssertEqual(owned.Id, listed.Single().Id, "the approver's list has it");

            Lineage lineage = await fx.OpenAsync(executive.Id).ConfigureAwait(false);
            AssertEqual(executive.Id, await CliPermissionOrganization.ExecutiveOfAsync(fx.Db, lineage.Id).ConfigureAwait(false), "the lineage names the executive");
            AssertNull(await CliPermissionOrganization.ExecutiveOfAsync(fx.Db, null).ConfigureAwait(false));
        }

        private static async Task EmployeePolicyAsync()
        {
            using LineageFixture fx = await LineageFixture.CreateAsync().ConfigureAwait(false);
            CliPermissionService service = new CliPermissionService(fx.Db, fx.Settings, fx.Logging) { PromptTimeoutOverride = TimeSpan.FromMilliseconds(50) };
            await AssertThrowsAsync<UnauthorizedAccessException>(() => service.SetEmployeePolicyAsync(User("usr_plain"), fx.Report.Id, CliPermissionPolicyEnum.Bypass), "a plain user").ConfigureAwait(false);
            await AssertThrowsAsync<KeyNotFoundException>(() => service.SetEmployeePolicyAsync(_Admin, "emp_nobody", CliPermissionPolicyEnum.Refuse), "unknown").ConfigureAwait(false);
            Employee set = await service.SetEmployeePolicyAsync(_Admin, fx.Report.Id, CliPermissionPolicyEnum.ApproveInArmada).ConfigureAwait(false);
            AssertEqual(CliPermissionPolicyEnum.ApproveInArmada, set.CliPermissionPolicy);

            set.Description = "changed";
            set.CliPermissionPolicy = CliPermissionPolicyEnum.Bypass;
            await fx.Db.Employees.UpdateAsync(set).ConfigureAwait(false);
            AssertEqual(CliPermissionPolicyEnum.ApproveInArmada, (await fx.Db.Employees.ReadAsync(set.Id).ConfigureAwait(false))!.CliPermissionPolicy, "saving an employee never changes it");

            CliPermissionRule rule = await service.CreateRuleAsync(_Admin, new CliPermissionRule { Pattern = "Bash(git push:*)", Action = CliPermissionRuleActionEnum.Allow, Scope = CliPermissionRuleScopeEnum.Employee, EmployeeId = fx.Report.Id }).ConfigureAwait(false);
            AssertEqual(fx.Report.Id, rule.EmployeeId);
            await AssertThrowsAsync<ArgumentException>(() => service.CreateRuleAsync(_Admin, new CliPermissionRule { Pattern = "Bash", Scope = CliPermissionRuleScopeEnum.Employee }), "an employee rule names its employee").ConfigureAwait(false);
            CliPermissionPromptContext context = new CliPermissionPromptContext { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, MissionId = "msn_rule", EmployeeId = fx.Report.Id };
            AssertTrue((await service.PromptAsync(context, "Bash", _Push).ConfigureAwait(false)).Allowed, "the rule is for this employee");
            context.EmployeeId = fx.Other.Id;
            AssertFalse((await service.PromptAsync(context, "Bash", _Push).ConfigureAwait(false)).Allowed, "and no other");

            AssertNull((await service.SetEmployeePolicyAsync(_Admin, fx.Report.Id, null).ConfigureAwait(false)).CliPermissionPolicy, "cleared");
        }

        private static Task SettingsAsync()
        {
            AssertTrue(SettingsNameMove.TryMove("{\"permissions\":{\"AskDefaultPolicy\":\"Refuse\",\"promptTimeoutSeconds\":90,\"timeoutDecision\":\"Approve\",\"allowOwnerApproval\":true}}", out string moved));
            CliPermissionSettings permissions = Read(moved).Permissions;
            AssertEqual(CliPermissionPolicyEnum.Refuse, permissions.TurnDefaultPolicy);
            AssertEqual(90, permissions.PromptParkSeconds);
            AssertTrue(permissions.AllowOwnerApproval, "kept");
            AssertFalse(moved.Contains("timeoutDecision", StringComparison.OrdinalIgnoreCase), "gone");
            AssertFalse(SettingsNameMove.TryMove(moved, out string _), "nothing left to move");

            AssertTrue(SettingsNameMove.TryMove("{\"ask\":{\"captainAutoApprove\":true,\"historyTurns\":7}}", out moved));
            AssertEqual(CliPermissionPolicyEnum.Bypass, Read(moved).Permissions.TurnDefaultPolicy, "the switch was a Bypass for turns");
            AssertEqual(7, Read(moved).Executives.HistoryTurns, "the rest stays");
            AssertFalse(moved.Contains("captainAutoApprove", StringComparison.OrdinalIgnoreCase), "gone");
            AssertTrue(SettingsNameMove.TryMove("{\"ask\":{\"captainAutoApprove\":false}}", out moved));
            AssertEqual(CliPermissionPolicyEnum.ApproveInArmada, Read(moved).Permissions.TurnDefaultPolicy, "off did nothing");
            AssertFalse(moved.Contains("captainAutoApprove", StringComparison.OrdinalIgnoreCase), "gone as well");
            return Task.CompletedTask;
        }

        private static ArmadaSettings Read(string json)
        {
            return JsonSerializer.Deserialize<ArmadaSettings>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
        }

        private static CliPermissionRequest Request(string? executiveId)
        {
            return new CliPermissionRequest { TenantId = Constants.DefaultTenantId, UserId = "usr_requester", ToolName = "Bash", MissionId = "msn_org", ExecutiveId = executiveId, ExpiresUtc = DateTime.UtcNow.AddMinutes(5) };
        }

        private static AuthContext User(string userId)
        {
            return new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = userId, AuthMethod = "Session" };
        }

        private static CliPermissionService Service(StallTestFixture run, DatabaseDriver db)
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return new CliPermissionService(db, new ArmadaSettings(), logging) { PromptTimeoutOverride = TimeSpan.FromMilliseconds(50), Missions = run.Admiral.ApprovalParking };
        }

        private static CliPermissionPromptContext Context(StallTestFixture run)
        {
            return new CliPermissionPromptContext { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, CaptainId = run.Captain.Id, MissionId = run.Mission.Id, VesselId = run.Mission.VesselId, Runtime = AgentRuntimeEnum.ClaudeCode };
        }

        private static async Task<int> EventsAsync(DatabaseDriver db, string type)
        {
            return (await db.Events.EnumerateByTypeAsync(type, 10).ConfigureAwait(false)).Count;
        }

        private static TestCaseDescriptor Case(string id, string name, Func<Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, (CancellationToken ct) => body(), tags: new List<string> { TestTags.Positive });
        }
    }
}
