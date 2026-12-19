namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// What a person reads from the organization commands in an 80 column terminal: names instead of IDs, plain words, IDs that
    /// can be copied, and a move or retirement that is shown and confirmed before it happens.
    /// </summary>
    public sealed class HelmOrganizationSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.HelmOrganization";
        private const string LongId = "abcdefghijklmnopqrst";

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("retire_shows_and_asks", "employee retire shows what stops and needs a yes; --yes goes ahead", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                HelmCliRun run = await RunAsync(stub, "employee", "retire", "Worker").ConfigureAwait(false);
                AssertEqual(1, run.ExitCode, "not confirmed");
                AssertContains("Mission: Fix the login (In progress)", run.Output, "open work in words");
                AssertContains("Worker: Start work", run.Output, "a permission in words");
                AssertContains("--yes", run.StandardError, "how to confirm");
                AssertFalse(Sent(stub, "/api/v1/employees/emp_worker/retire"), "nothing happened");
                run = await RunAsync(stub, "employee", "retire", "Worker", "--dry-run").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                AssertContains("Nothing was changed", run.Output);
                AssertFalse(Sent(stub, "/api/v1/employees/emp_worker/retire"), "a dry run changes nothing");
                run = await RunAsync(stub, "employee", "retire", "Worker", "--yes").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                AssertContains("armada employee restore emp_worker", run.Output, "how to undo it");
                AssertTrue(Sent(stub, "/api/v1/employees/emp_worker/retire"), "retired");
            }));

            cases.Add(CaseAsync("move_shows_and_asks", "employee move shows the permissions it loses and needs a yes; --json does not ask", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                HelmCliRun run = await RunAsync(stub, "employee", "move", "Worker", "--manager", "Lead").ConfigureAwait(false);
                AssertEqual(1, run.ExitCode, "not confirmed");
                AssertContains("Worker moves from Boss to Lead.", run.Output, "from where to where");
                AssertContains("Permissions taken back", run.Output, "what it loses");
                AssertFalse(Sent(stub, "/api/v1/employees/emp_worker/move"), "nothing happened");
                run = await RunAsync(stub, "employee", "move", "Worker", "--manager", "Lead", "--json").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                AssertTrue(Sent(stub, "/api/v1/employees/emp_worker/move"), "a script moves it");
            }));

            cases.Add(CaseAsync("retire_refused", "An executive that cannot be retired says why and is not retired", TestTags.Negative, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                RetirePreview refused = new RetirePreview { EmployeeId = "emp_lead", EmployeeName = "Lead", Refusals = new List<OrganizationRefusal> { new OrganizationRefusal { Code = "NeedsSuccessor", Message = "Name a successor for its reports." } } };
                stub.Replies["POST /api/v1/employees/emp_lead/retire/preview"] = Json(refused);
                HelmCliRun run = await RunAsync(stub, "executive", "retire", "Lead").ConfigureAwait(false);
                AssertEqual(1, run.ExitCode, "refused");
                AssertContains("Name a successor for its reports.", run.Output, "why");
                AssertFalse(stub.Requests().Any(r => r.Method == "DELETE"), "not retired");
            }));

            cases.Add(CaseAsync("freeze_by_name", "freeze employee takes a name and says what it does", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                stub.Replies["POST /api/v1/freezes"] = Json(new FreezeDetail { Freeze = new Freeze { Id = "frz_" + LongId, Scope = FreezeScopeEnum.Subtree, ScopeId = "emp_worker" } });
                HelmCliRun run = await RunAsync(stub, "freeze", "subtree", "Worker").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                AssertContains("An employee and everyone below it: Worker", run.Output);
                AssertContains("\"emp_worker\"", stub.Requests().Last(r => r.Method == "POST" && r.Path == "/api/v1/freezes").Body, "the ID is sent");
            }));

            cases.Add(CaseAsync("lists_at_80_columns", "The lists name people and employees, fit 80 columns and keep IDs whole", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                await ReadsAsync(stub, new[] { "trial", "list", "--all" }, "trl_" + LongId, "Worker", "Better", "8/10").ConfigureAwait(false);
                await ReadsAsync(stub, new[] { "freeze", "list" }, "frz_" + LongId, "One employee: Worker", "Three bad reviews", "boss@example.com").ConfigureAwait(false);
                await ReadsAsync(stub, new[] { "lineage", "list" }, "lin_" + LongId, "A person").ConfigureAwait(false);
                await ReadsAsync(stub, new[] { "a2a", "tasks" }, "tsk_" + LongId, "Lead", "Worker", "Input required").ConfigureAwait(false);
                await ReadsAsync(stub, new[] { "authority", "show", "Worker" }, "aui_" + LongId, "Start work", "my-app", "boss@example.com").ConfigureAwait(false);
                await ReadsAsync(stub, new[] { "audit", "agents" }, "aap_" + LongId, "Worker", "Had to ask").ConfigureAwait(false);
                await ReadsAsync(stub, new[] { "executive", "list" }, "emp_lead", "Lead", "boss@example.com").ConfigureAwait(false);
                await ReadsAsync(stub, new[] { "employee", "list" }, null, "Worker", "Release engineer", "Lead").ConfigureAwait(false);
                await ReadsAsync(stub, new[] { "employee", "revisions", "Worker" }, null, "Lead, asked by", "Stricter").ConfigureAwait(false);
                await ReadsAsync(stub, new[] { "lineage", "show", "lin_" + LongId }, null, "In progress: Add tests, Worker").ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("show_provenance", "employee show says who it reports to and who hired it", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                await ReadsAsync(stub, new[] { "employee", "show", "Worker" }, null, "reports to: Lead", "Hired by Lead on").ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("names_unreadable", "A caller who may not read the users sees the ID instead", TestTags.Negative, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                stub.Replies["GET /api/v1/users"] = new StubAdmiralReply { Status = 403, Body = "{\"Error\":\"Forbidden\"}" };
                await ReadsAsync(stub, new[] { "executive", "list" }, null, "Lead", "usr_boss").ConfigureAwait(false);
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Helm organization commands for a person at 80 columns", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task ReadsAsync(RecordingAdmiralStub stub, string[] command, string? id, params string[] texts)
        {
            HelmCliRun run = await RunAsync(stub, command).ConfigureAwait(false);
            string? folder = Environment.GetEnvironmentVariable("ARMADA_TUI_UX_DIR");
            if (!String.IsNullOrEmpty(folder)) await File.AppendAllTextAsync(Path.Combine(folder, "cli.txt"), "\n$ armada " + String.Join(" ", command) + "\n" + run.Output + run.StandardError).ConfigureAwait(false);
            string name = String.Join(" ", command);
            AssertEqual(0, run.ExitCode, name + "\n" + run.StandardError + run.Output);
            foreach (string text in texts) AssertContains(text, run.Output, name);
            if (id != null) AssertContains(id, run.Output, name + " keeps the ID whole");
            foreach (string line in run.Output.Split('\n')) AssertTrue(line.TrimEnd().Length <= 80, name + " fits 80 columns: " + line);
        }

        private static RecordingAdmiralStub Stub()
        {
            RecordingAdmiralStub stub = new RecordingAdmiralStub();
            Employee worker = new Employee("Worker", "employee.worker") { Id = "emp_worker", Title = "Release engineer", ParentEmployeeId = "emp_lead", CreatedByEmployeeId = "emp_lead", CurrentRevisionId = "erv_2", Duties = new List<DutyEnum> { DutyEnum.Build } };
            Employee lead = new Employee("Lead", "employee.worker") { Id = "emp_lead", Title = "Team lead", OwnerUserId = "usr_boss", HasOffice = true };
            stub.Replies["GET /api/v1/employees/by-name/Worker"] = Json(worker);
            stub.Replies["GET /api/v1/employees/by-name/Lead"] = Json(lead);
            stub.Replies["POST /api/v1/employees/enumerate"] = Page(lead, worker);
            stub.Replies["GET /api/v1/users"] = Page(new UserMaster { Id = "usr_boss", Email = "boss@example.com" });
            stub.Replies["GET /api/v1/vessels"] = Page(new Vessel("my-app", "https://example.com/my-app.git") { Id = "vsl_app" });
            AuthorityChange dispatch = new AuthorityChange { EmployeeId = worker.Id, EmployeeName = "Worker", Kind = AuthorityKindEnum.Dispatch };
            stub.Replies["POST /api/v1/employees/emp_worker/retire/preview"] = Json(new RetirePreview
            {
                EmployeeId = worker.Id,
                EmployeeName = "Worker",
                OpenWork = new List<OpenWorkItem> { new OpenWorkItem { Kind = "Mission", Id = "msn_1", Title = "Fix the login", Status = "InProgress" } },
                Authority = new List<AuthorityChange> { dispatch }
            });
            stub.Replies["POST /api/v1/employees/emp_worker/retire"] = Json(new TreeOperationResult { Employee = worker });
            stub.Replies["POST /api/v1/employees/emp_worker/move/preview"] = Json(new MovePreview { EmployeeId = worker.Id, EmployeeName = "Worker", FromManagerName = "Boss", ToManagerName = "Lead", Moving = 1, AuthorityLost = new List<AuthorityChange> { dispatch } });
            stub.Replies["POST /api/v1/employees/emp_worker/move"] = Json(new TreeOperationResult { Employee = worker });
            stub.Replies["POST /api/v1/trials/enumerate"] = Page(new RetuneTrial { Id = "trl_" + LongId, EmployeeId = worker.Id, RevisionNumber = 2, State = RetuneTrialStateEnum.Finished, Outcome = RetuneTrialOutcomeEnum.Better, CandidatePassed = 8, CandidateRuns = 10, BaselinePassed = 6, BaselineRuns = 10 });
            stub.Replies["POST /api/v1/freezes/enumerate"] = Page(new Freeze { Id = "frz_" + LongId, Scope = FreezeScopeEnum.Employee, ScopeId = worker.Id, Reason = "Three bad reviews in a row, until somebody has read them", PlacedByUserId = "usr_boss", HeldCount = 3, RunningCount = 1 });
            Lineage lineage = new Lineage { Id = "lin_" + LongId, RootEmployeeId = lead.Id, MissionCount = 2, TurnCount = 5 };
            stub.Replies["POST /api/v1/lineages/enumerate"] = Page(lineage);
            stub.Replies["GET /api/v1/lineages/lin_" + LongId] = Json(new LineageDetail { Lineage = lineage, Missions = new List<LineageMission> { new LineageMission { Id = "msn_1", Title = "Add tests", Status = MissionStatusEnum.InProgress, EmployeeId = worker.Id, Hop = 1 } } });
            stub.Replies["POST /api/v1/agent-tasks/enumerate"] = Page(new AgentTask { Id = "tsk_" + LongId, Title = "Write the release notes", State = AgentTaskStateEnum.InputRequired, CallerEmployeeId = lead.Id, EmployeeId = worker.Id });
            stub.Replies["GET /api/v1/employees/emp_worker/next-wake"] = Json(new NextWake());
            stub.Replies["GET /api/v1/employees/emp_worker/track-record"] = Json(new EmployeeTrackRecordReport { EmployeeId = worker.Id });
            stub.Replies["POST /api/v1/employees/emp_worker/authority/preview"] = Json(new AuthorityPreview());
            stub.Replies["POST /api/v1/employees/emp_worker/authority/enumerate"] = Page(new AuthorityItem { Id = "aui_" + LongId, EmployeeId = worker.Id, Kind = AuthorityKindEnum.Dispatch, Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Vessel, "vsl_app") }, GrantedByUserId = "usr_boss" });
            stub.Replies["POST /api/v1/audit/agents/enumerate"] = Page(new AgentAct { EmployeeId = worker.Id, Tool = "dispatch", Decision = AgentActDecisionEnum.NeedsApproval, Result = AgentActResultEnum.NotPerformed, ProposalId = "aap_" + LongId, LineageId = lineage.Id });
            stub.Replies["POST /api/v1/executives/enumerate"] = Page(lead);
            stub.Replies["POST /api/v1/employees/emp_worker/revisions/enumerate"] = Page(new EmployeeRevision { Id = "erv_2", EmployeeId = worker.Id, Number = 2, AuthorEmployeeId = lead.Id, DirectedByUserId = "usr_boss", Origin = EmployeeRevisionOriginEnum.PersonDirected, Reason = "Stricter about missing tests" });
            return stub;
        }

        private static StubAdmiralReply Json(object value)
        {
            return StubAdmiralReply.Json(ArmadaJson.Serialize(value));
        }

        private static StubAdmiralReply Page<T>(params T[] items)
        {
            return Json(new EnumerationResult<T> { Objects = items.ToList(), TotalRecords = items.Length });
        }

        private static bool Sent(RecordingAdmiralStub stub, string path)
        {
            return stub.Requests().Any(r => r.Method == "POST" && r.Path == path);
        }

        private static Task<HelmCliRun> RunAsync(RecordingAdmiralStub stub, params string[] args)
        {
            return HelmCliHarness.RunCapturedAsync(args.Concat(new[] { "--server", stub.BaseUrl, "--token", "organization-token" }).ToArray());
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: (CancellationToken ct) => body(), tags: new List<string> { tag });
        }

        #endregion
    }
}
