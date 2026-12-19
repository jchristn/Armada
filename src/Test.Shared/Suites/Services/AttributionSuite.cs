namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-2.26: usage, stage outcomes, events, Harbor jobs and selection decisions name the employee, revision, duty,
    /// trigger and login of their work when they are written, keep them afterwards, and rows from before the upgrade are
    /// attributed or marked.
    /// </summary>
    public sealed class AttributionSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.Attribution";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("mission_rows", "Rows of a mission take its employee, revision, duty and trigger and the login of their captain", TestTags.Positive, MissionRowsAsync),
                Case("never_recomputed", "A later change of the mission leaves the rows as they were written", TestTags.Positive, KeptAsync),
                Case("context_rows", "Rows without a mission take the caller of the request, and rows of the Admiral itself say System", TestTags.Positive, ContextAsync),
                Case("explicit_wins", "What a writer states wins over the mission and the context", TestTags.Positive, ExplicitAsync),
                Case("employee_and_lineage", "The work of an employee names its revision and the root of its tree, and its lineage says what started it", TestTags.Positive, EmployeeWorkAsync),
                Case("mission_keeps_its_trigger", "A mission remembers who started it, so its later rows say so", TestTags.Positive, TriggerAsync),
                new TestCaseDescriptor(SuiteId, "backfill", "Rows from before the upgrade get their mission's employee, the rest are marked, and a second run changes nothing", BackfillAsync, tags: new List<string> { TestTags.Positive, TestTags.Database })
            };
            return new TestSuiteDescriptor(SuiteId, "Attribution of work (AG-2.26)", cases);
        }

        private static async Task MissionRowsAsync(EmployeeFixture fx)
        {
            Employee employee = await fx.HireAsync(fx.AdminA, "Worker");
            Captain captain = await LoginCaptainAsync(fx);
            Mission mission = await MissionAsync(fx.Db, employee);
            string expected = employee.Id + "|" + employee.CurrentRevisionId + "|Judge|Person|rlg_attribution";
            AssertEqual(expected, Text(await UsageAsync(fx.Db, mission.Id, captain.Id)), "usage");
            AssertEqual(expected, Text(await EventAsync(fx.Db, mission.Id, captain.Id)), "event");
            AssertEqual(expected, Text(await HarborJobAsync(fx.Db, mission.Id, captain.Id)), "Harbor job");
            StageOutcome outcome = await OutcomeAsync(fx.Db, mission, captain.Id);
            AssertEqual("Person|rlg_attribution", outcome.TriggerKind + "|" + outcome.LoginId, "stage outcome");
        }

        private static async Task KeptAsync(EmployeeFixture fx)
        {
            Employee first = await fx.HireAsync(fx.AdminA, "First");
            Employee second = await fx.HireAsync(fx.AdminA, "Second");
            Mission mission = await MissionAsync(fx.Db, first);
            TokenUsageRecord usage = await UsageAsync(fx.Db, mission.Id, null);
            mission.EmployeeId = second.Id;
            mission.RevisionId = second.CurrentRevisionId;
            await fx.Db.Missions.UpdateAsync(mission);
            AssertEqual(first.Id, (await fx.Db.TokenUsage.ReadAsync(usage.Id))!.EmployeeId);
        }

        private static async Task ContextAsync(EmployeeFixture fx)
        {
            AuthContext agent = AuthContext.Authenticated(EmployeeFixture.TenantA, "usr_1", false, false, "RunToken");
            agent.EmployeeId = "emp_caller";
            agent.LineageId = "lin_caller";
            using (WorkContext.Push(WorkAttribution.Of(agent)))
            {
                ArmadaEvent evt = await EventAsync(fx.Db, null, null);
                AssertEqual("emp_caller|lin_caller|Employee", evt.EmployeeId + "|" + evt.LineageId + "|" + evt.TriggerKind);
            }

            using (WorkContext.Push(WorkAttribution.Of(fx.AdminA)))
                AssertEqual(WorkTriggerKindEnum.Person, (await EventAsync(fx.Db, null, null)).TriggerKind);
            AssertNull(WorkContext.Current);
            ArmadaEvent own = await EventAsync(fx.Db, null, null);
            AssertEqual(WorkTriggerKindEnum.System, own.TriggerKind);
            AssertNull(own.EmployeeId);
        }

        private static async Task ExplicitAsync(EmployeeFixture fx)
        {
            Mission mission = await MissionAsync(fx.Db, await fx.HireAsync(fx.AdminA, "Worker"));
            using (WorkContext.Push(new WorkAttribution { ExecutiveId = "emp_context", ObjectiveId = "obj_context" }))
            {
                ArmadaEvent evt = new ArmadaEvent("test.attributed", "x")
                {
                    TenantId = EmployeeFixture.TenantA, MissionId = mission.Id, EmployeeId = "emp_stated", RevisionId = "erv_stated", ExecutiveId = "emp_root", LineageId = "lin_stated",
                    Duty = DutyEnum.Plan, TriggerKind = WorkTriggerKindEnum.StandingOrder, LoginId = "rlg_stated"
                };
                await fx.Db.Events.CreateAsync(evt);
                ArmadaEvent read = (await fx.Db.Events.ReadAsync(evt.Id))!;
                AssertEqual("emp_stated|erv_stated|Plan|StandingOrder|rlg_stated", Text(read));
                AssertEqual("emp_root|lin_stated|obj_context", read.ExecutiveId + "|" + read.LineageId + "|" + read.ObjectiveId, "the context fills what is left");
            }
        }

        private static async Task TriggerAsync(EmployeeFixture fx)
        {
            Employee employee = await fx.HireAsync(fx.AdminA, "Worker");
            Mission mission;
            using (WorkContext.Push(new WorkAttribution { TriggerKind = WorkTriggerKindEnum.Employee, ExecutiveId = "emp_root", ObjectiveId = "obj_1" }))
                mission = await MissionAsync(fx.Db, employee);
            TokenUsageRecord usage = await UsageAsync(fx.Db, mission.Id, null);
            AssertEqual("Employee|emp_root|obj_1", usage.TriggerKind + "|" + usage.ExecutiveId + "|" + usage.ObjectiveId);
        }

        private static async Task BackfillAsync(CancellationToken token)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("attribution", token: token);
            string known;
            string unknown;
            string orphan;
            Employee employee;
            using (DatabaseDriver db = Driver(isolated, null))
            {
                await db.InitializeAsync(token);
                employee = new Employee("Worker", "employee.worker") { TenantId = Constants.DefaultTenantId, Duties = new List<DutyEnum> { DutyEnum.General } };
                employee = await db.Employees.CreateAsync(employee, new EmployeeRevision(employee, EmployeeRevisionOriginEnum.Upgrade), null, token);
                known = (await UsageAsync(db, (await MissionAsync(db, employee)).Id, null)).Id;
                unknown = (await UsageAsync(db, (await db.Missions.CreateAsync(new Mission("no employee", "d"), token)).Id, null)).Id;
                orphan = (await EventAsync(db, null, null)).Id;
            }

            // The rows as 1.8.0 left them.
            foreach (string table in new[] { "token_usage", "events" })
                await isolated.QueryStringsAsync("UPDATE " + table + " SET employee_id = NULL, revision_id = NULL, duty = NULL, trigger_kind = NULL", token);

            for (int run = 0; run < 2; run++)
            {
                using DatabaseDriver db = Driver(isolated, 901 + run);
                await db.InitializeAsync(token);
                TokenUsageRecord attributed = (await db.TokenUsage.ReadAsync(known, null, token))!;
                AssertEqual(employee.Id + "|" + employee.CurrentRevisionId + "|Judge||", Text(attributed), "what started it was never recorded");
                AssertEqual(WorkTriggerKindEnum.Unattributed, (await db.TokenUsage.ReadAsync(unknown, null, token))!.TriggerKind);
                AssertEqual(WorkTriggerKindEnum.Unattributed, (await db.Events.ReadAsync(orphan, token))!.TriggerKind);
            }
        }

        private static DatabaseDriver Driver(IsolatedTestDatabase isolated, int? version)
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            DatabaseDriver driver = DatabaseDriverFactory.Create(isolated.Settings, logging);
            SchemaMigrationDefinition[] further = version.HasValue
                ? new[] { new SchemaMigrationDefinition(version.Value, "Test attribution").DataStep(new AttributionDataStep()) }
                : Array.Empty<SchemaMigrationDefinition>();
            driver.SchemaPlan = new SchemaPlan(Array.Empty<SchemaRemoval>(), further);
            return driver;
        }

        private static Task<Mission> MissionAsync(DatabaseDriver db, Employee employee)
        {
            return db.Missions.CreateAsync(new Mission("attributed", "d") { TenantId = employee.TenantId, EmployeeId = employee.Id, RevisionId = employee.CurrentRevisionId, Duty = DutyEnum.Judge });
        }

        private static async Task<Captain> LoginCaptainAsync(EmployeeFixture fx)
        {
            Captain captain = await fx.CaptainAsync("attributed-captain");
            await fx.Db.RuntimeLogins.CreateAsync(new RuntimeLogin { Id = "rlg_attribution", TenantId = captain.TenantId, Name = "attribution", Runtime = captain.Runtime, Mode = RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = "/nowhere" });
            captain.LoginId = "rlg_attribution";
            return await fx.Db.Captains.UpdateAsync(captain);
        }

        private static async Task<TokenUsageRecord> UsageAsync(DatabaseDriver db, string missionId, string? captainId)
        {
            TokenUsageRecord record = await db.TokenUsage.CreateAsync(new TokenUsageRecord { Source = "mission", SourceId = missionId, CaptainId = captainId, Model = "m", InputTokens = 1, OutputTokens = 1, TotalTokens = 2 });
            return (await db.TokenUsage.ReadAsync(record.Id))!;
        }

        private static async Task<ArmadaEvent> EventAsync(DatabaseDriver db, string? missionId, string? captainId)
        {
            ArmadaEvent evt = await db.Events.CreateAsync(new ArmadaEvent("test.attributed", "x") { MissionId = missionId, CaptainId = captainId });
            return (await db.Events.ReadAsync(evt.Id))!;
        }

        private static async Task<HarborJobRecord> HarborJobAsync(DatabaseDriver db, string missionId, string captainId)
        {
            Harbor harbor = await db.Harbors.CreateAsync(new Harbor { Name = "attribution-harbor" });
            await db.HarborJobs.CreateAsync(new HarborJobRecord { JobId = "job-1", HarborId = harbor.Id, MissionId = missionId, CaptainId = captainId, LaunchedUtc = DateTime.UtcNow });
            return (await db.HarborJobs.EnumerateOpenAsync(harbor.Id)).Single();
        }

        private static async Task<StageOutcome> OutcomeAsync(DatabaseDriver db, Mission mission, string captainId)
        {
            StageOutcome outcome = await db.StageOutcomes.CreateAsync(new StageOutcome { TenantId = mission.TenantId, MissionId = mission.Id, CaptainId = captainId });
            return (await db.StageOutcomes.ReadAsync(outcome.Id))!;
        }

        private static string Text(IAttributedRecord record)
        {
            return String.Join("|", record.EmployeeId, record.RevisionId, record.Duty, record.TriggerKind, record.LoginId);
        }

        private static async Task EmployeeWorkAsync(EmployeeFixture fixture)
        {
            Employee root = await fixture.HireAsync(fixture.AdminA, "Root");
            Employee below = await fixture.HireAsync(fixture.AdminA, "Below", root);
            WorkAttribution work = await EmployeeAttribution.OfAsync(fixture.Db, below, EmployeeAttribution.TriggerOf(LineageRootKindEnum.Schedule), "lin_1");
            AssertEqual(below.Id, work.EmployeeId);
            AssertEqual(root.Id, work.ExecutiveId);
            AssertEqual(below.CurrentRevisionId, work.RevisionId);
            AssertEqual("lin_1", work.LineageId);
            AssertEqual(WorkTriggerKindEnum.StandingOrder, work.TriggerKind);
            AssertEqual(WorkTriggerKindEnum.Event, EmployeeAttribution.TriggerOf(LineageRootKindEnum.Trigger));
            AssertEqual(WorkTriggerKindEnum.RemoteTask, EmployeeAttribution.TriggerOf(LineageRootKindEnum.Peer));
            AssertEqual(WorkTriggerKindEnum.Person, EmployeeAttribution.TriggerOf(null));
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
