namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The employee and organization commands of 2.0.0 against a recording Admiral stub: <c>org tree</c>,
    /// <c>employee revisions</c>, <c>employee rollback</c>, and <c>--duty</c> and <c>--json</c> on the commands that create work.
    /// </summary>
    public sealed class HelmEmployeesSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.HelmEmployees";
        private const string TreePath = "/api/v1/organization/tree";

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("org_tree", "org tree draws every level, and --json returns the page", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                HelmCliRun run = await RunAsync(stub, "org", "tree").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                AssertContains("Armada", run.Output, "root");
                AssertContains("Worker", run.Output, "report");
                run = await RunAsync(stub, "org", "tree", "--json").ConfigureAwait(false);
                EnumerationResult<OrganizationTreeNode> page = JsonSerializer.Deserialize<EnumerationResult<OrganizationTreeNode>>(run.StandardOutput, ArmadaJson.Options)!;
                AssertEqual("Worker", page.Objects[0].Reports[0].Employee.Name, "the report in JSON");
            }));

            cases.Add(CaseAsync("org_tree_of_one", "org tree <name> reads that employee's team", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                HelmCliRun run = await RunAsync(stub, "org", "tree", "Worker", "--include-retired").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                AssertTrue(stub.Requests().Any(r => r.Method == "GET" && r.Path.StartsWith(TreePath + "/emp_worker", StringComparison.Ordinal)), "the subtree is read");
            }));

            cases.Add(CaseAsync("revisions", "employee revisions lists them, and --number reads one", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                HelmCliRun run = await RunAsync(stub, "employee", "revisions", "Worker").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                AssertContains("in use", run.Output, "the one in use is marked");
                run = await RunAsync(stub, "employee", "revisions", "Worker", "--number", "2").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                AssertContains("Do the work well.", run.Output, "the prompt text");
                run = await RunAsync(stub, "employee", "revisions", "Worker", "--number", "2", "--json").ConfigureAwait(false);
                AssertEqual(2, JsonSerializer.Deserialize<EmployeeRevision>(run.StandardOutput, ArmadaJson.Options)!.Number, "JSON");
            }));

            cases.Add(CaseAsync("rollback", "employee rollback sends the number, the reason and the evidence", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                HelmCliRun run = await RunAsync(stub, "employee", "rollback", "Worker", "1", "--reason", "Worse", "--evidence", "msn_1", "--evidence", "msn_2", "--json").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                EmployeeChangeNote note = Body<EmployeeChangeNote>(stub, "/api/v1/employees/emp_worker/revisions/1/rollback");
                AssertEqual("Worse", note.Reason, "reason");
                AssertEqual("msn_1,msn_2", String.Join(",", note.Evidence!), "evidence");
                AssertEqual("emp_worker", JsonSerializer.Deserialize<Employee>(run.StandardOutput, ArmadaJson.Options)!.Id, "JSON");
            }));

            cases.Add(CaseAsync("rollback_refuses_zero", "A revision number below 1 is refused before any request", TestTags.Negative, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                HelmCliRun run = await RunAsync(stub, "employee", "rollback", "Worker", "0").ConfigureAwait(false);
                AssertEqual(1, run.ExitCode, "refused");
                AssertFalse(stub.Requests().Any(r => r.Method == "POST"), "nothing sent");
            }));

            cases.Add(CaseAsync("mission_create_duty", "mission create --duty sends the duty, and --json returns the mission", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                stub.MissionCreateReply = ArmadaJson.Serialize(new Mission("Audit", "Find defects") { EmployeeName = "Judge", Duty = DutyEnum.Judge });
                HelmCliRun run = await RunAsync(stub, "mission", "create", "Audit", "--duty", "judge", "--json").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                Mission sent = Body<Mission>(stub, "/api/v1/missions");
                AssertEqual(DutyEnum.Judge, sent.Duty, "duty");
                AssertNull(sent.EmployeeName, "no employee named");
                AssertEqual("Judge", JsonSerializer.Deserialize<Mission>(run.StandardOutput, ArmadaJson.Options)!.EmployeeName, "JSON");
            }));

            cases.Add(CaseAsync("voyage_create_employee_and_duty", "voyage create sends the employee and the duty of every mission", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                Vessel vessel = new Vessel("repo", "https://example.com/repo.git");
                stub.Replies["GET /api/v1/vessels"] = StubAdmiralReply.Json(ArmadaJson.Serialize(Page(vessel)));
                stub.Replies["POST /api/v1/vessels/enumerate"] = StubAdmiralReply.Json(ArmadaJson.Serialize(Page(vessel)));
                stub.Replies["POST /api/v1/voyages"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new Voyage("Reviews")));
                HelmCliRun run = await RunAsync(stub, "voyage", "create", "Reviews", "--vessel", "repo", "--mission", "One", "--mission", "Two", "--employee", "Judge", "--duty", "Judge", "--json").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                Armada.Client.Models.VoyageCreateRequest sent = Body<Armada.Client.Models.VoyageCreateRequest>(stub, "/api/v1/voyages");
                AssertEqual(2, sent.Missions!.Count, "missions");
                AssertTrue(sent.Missions.All(m => m.Employee == "Judge" && m.Duty == DutyEnum.Judge), "each has both");
                AssertEqual("Reviews", JsonSerializer.Deserialize<Voyage>(run.StandardOutput, ArmadaJson.Options)!.Title, "JSON");
            }));

            cases.Add(CaseAsync("unknown_duty", "An unknown --duty is refused before any write", TestTags.Negative, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                HelmCliRun run = await RunAsync(stub, "mission", "create", "X", "--duty", "Cook").ConfigureAwait(false);
                AssertEqual(1, run.ExitCode, "refused");
                AssertFalse(stub.Requests().Any(r => r.Method == "POST" && r.Path == "/api/v1/missions"), "nothing written");
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Helm employee and organization commands", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static RecordingAdmiralStub Stub()
        {
            RecordingAdmiralStub stub = new RecordingAdmiralStub();
            Employee worker = new Employee("Worker", "employee.worker") { Id = "emp_worker", ParentEmployeeId = "emp_root", CurrentRevisionId = "erv_2" };
            OrganizationTreeNode team = new OrganizationTreeNode(worker, 1);
            OrganizationTreeNode root = new OrganizationTreeNode(new Employee("Armada", "employee.worker") { Id = "emp_root" }, 0);
            root.Reports.Add(team);
            EmployeeRevision revision = new EmployeeRevision
            {
                Id = "erv_2",
                EmployeeId = worker.Id,
                Number = 2,
                State = EmployeeRevisionStateEnum.Active,
                Definition = new EmployeeDefinition { PromptTemplateName = "employee.worker", PromptTemplateContent = "Do the work well." }
            };
            stub.Replies["GET /api/v1/employees/by-name/Worker"] = StubAdmiralReply.Json(ArmadaJson.Serialize(worker));
            stub.Replies["GET " + TreePath] = StubAdmiralReply.Json(ArmadaJson.Serialize(Page(root)));
            stub.Replies["GET " + TreePath + "/emp_worker"] = StubAdmiralReply.Json(ArmadaJson.Serialize(team));
            stub.Replies["POST /api/v1/employees/emp_worker/revisions/enumerate"] = StubAdmiralReply.Json(ArmadaJson.Serialize(Page(revision)));
            stub.Replies["GET /api/v1/employees/emp_worker/revisions/2"] = StubAdmiralReply.Json(ArmadaJson.Serialize(revision));
            stub.Replies["POST /api/v1/employees/emp_worker/revisions/1/rollback"] = StubAdmiralReply.Json(ArmadaJson.Serialize(worker));
            return stub;
        }

        private static EnumerationResult<T> Page<T>(T item)
        {
            return new EnumerationResult<T> { Objects = new List<T> { item }, TotalRecords = 1 };
        }

        private static T Body<T>(RecordingAdmiralStub stub, string path) where T : class
        {
            RecordedAdmiralRequest request = stub.Requests().Last(r => r.Method == "POST" && r.Path == path);
            return JsonSerializer.Deserialize<T>(request.Body, ArmadaJson.Options)!;
        }

        private static Task<HelmCliRun> RunAsync(RecordingAdmiralStub stub, params string[] args)
        {
            return HelmCliHarness.RunCapturedAsync(args.Concat(new[] { "--server", stub.BaseUrl, "--token", "employees-token" }).ToArray());
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: (CancellationToken ct) => body(), tags: new List<string> { tag });
        }

        #endregion
    }
}
