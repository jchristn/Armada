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
    using Armada.Helm.Commands;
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

            cases.Add(CaseAsync("revisions_diff", "employee revisions --diff shows the fields a revision changed from the one before it", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                HelmCliRun run = await RunAsync(stub, "employee", "revisions", "Worker", "--number", "2", "--diff").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                AssertContains("Instructions", run.Output, "the field in words");
                AssertContains("- Do the work.", run.Output, "the old text");
                AssertContains("+ Do the work well.", run.Output, "the new text");
                run = await RunAsync(stub, "employee", "revisions", "Worker", "--diff", "--json").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                EmployeeRevisionDiff diff = JsonSerializer.Deserialize<EmployeeRevisionDiff>(run.StandardOutput, ArmadaJson.Options)!;
                AssertEqual(1, diff.FromNumber, "without --number the newest is compared with the one before it");
                AssertEqual(2, diff.ToNumber);
                AssertEqual("PromptTemplateContent", diff.Changes.Single().Field);
                run = await RunAsync(stub, "employee", "revisions", "Worker", "--number", "1", "--diff").ConfigureAwait(false);
                AssertTrue(run.ExitCode != 0, "revision 1 has nothing before it");
            }));

            cases.Add(CaseAsync("say", "employee say starts a conversation with any employee, on the vessel --vessel names", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                Vessel vessel = new Vessel("my-app", "https://example.com/my-app.git") { Id = "vsl_app" };
                stub.Replies["GET /api/v1/vessels"] = StubAdmiralReply.Json(ArmadaJson.Serialize(Page(vessel)));
                stub.Replies["POST /api/v1/conversations"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new Conversation { Id = "ath_worker" }));
                stub.Replies["POST /api/v1/conversations/ath_worker/messages"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new ConversationMessageSendResponse { MessageId = "cmg_1", TurnId = "trn_1" }));
                HelmCliRun run = await RunAsync(stub, "employee", "say", "Worker", "Why do the tests fail?", "--vessel", "my-app", "--json").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                ConversationCreateRequest created = Body<ConversationCreateRequest>(stub, "/api/v1/conversations");
                AssertEqual("emp_worker", created.EmployeeId, "with the employee");
                AssertEqual("vsl_app", created.VesselId, "on the vessel");
                AssertNull(created.Shared, "private unless asked");
                AssertEqual("Why do the tests fail?", Body<ConversationMessageSendRequest>(stub, "/api/v1/conversations/ath_worker/messages").Content, "the message");
                AssertContains("ath_worker", run.StandardOutput, "the conversation is printed");
                run = await HelmCliHarness.RunHandledAsync("employee", "say", "Worker", "Hello", "--vessel", "no-such-vessel", "--server", stub.BaseUrl, "--token", "employees-token").ConfigureAwait(false);
                AssertTrue(run.ExitCode != 0, "an unknown vessel is refused");
                AssertEqual(1, stub.Requests().Count(r => r.Method == "POST" && r.Path == "/api/v1/conversations"), "and starts nothing");
                run = await HelmCliHarness.RunHandledAsync("employee", "say", "Worker", "Hello", "--shared", "--conversation", "ath_worker", "--server", stub.BaseUrl, "--token", "employees-token").ConfigureAwait(false);
                AssertTrue(run.ExitCode != 0, "--shared is for a new conversation");
            }));

            cases.Add(CaseAsync("say_shared", "say --shared starts a shared conversation, the only kind an employee keeps notes of", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                stub.Replies["POST /api/v1/conversations"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new Conversation { Id = "ath_worker" }));
                stub.Replies["POST /api/v1/conversations/ath_worker/messages"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new ConversationMessageSendResponse { MessageId = "cmg_1", TurnId = "trn_1" }));
                HelmCliRun run = await RunAsync(stub, "employee", "say", "Worker", "Watch the page.", "--shared", "--json").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                AssertEqual(true, Body<ConversationCreateRequest>(stub, "/api/v1/conversations").Shared, "shared");
            }));

            cases.Add(CaseAsync("say_remote", "employee say sends a remote employee a task, prints the answer without its marks, and refuses a conversation or a vessel", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                Employee partner = new Employee("Partner", "employee.worker") { Id = "emp_partner", RuntimeKind = EmployeeRuntimeKindEnum.Remote };
                stub.Replies["GET /api/v1/employees/by-name/Partner"] = StubAdmiralReply.Json(ArmadaJson.Serialize(partner));
                stub.Replies["POST /api/v1/agent-tasks"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new AgentTask { Id = "tsk_7", State = AgentTaskStateEnum.Submitted }));
                AgentTask done = new AgentTask { Id = "tsk_7", State = AgentTaskStateEnum.Completed, ResultText = Armada.Core.Services.Remote.RemoteResultText.Wrap("Ship it.", "partner") };
                stub.Replies["GET /api/v1/agent-tasks/tsk_7"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new AgentTaskDetail { Task = done }));
                HelmCliRun run = await RunAsync(stub, "employee", "say", "Partner", "Is it ready?", "--follow").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                AgentTaskCreateRequest sent = Body<AgentTaskCreateRequest>(stub, "/api/v1/agent-tasks");
                AssertEqual("emp_partner", sent.Employee);
                AssertEqual("Is it ready?", sent.Text);
                AssertContains("Ship it.", run.Output, "the answer");
                AssertFalse(run.Output.Contains("UNTRUSTED", StringComparison.Ordinal), "without marks: " + run.Output);
                await AssertThrowsAsync<ArgumentException>(() => RunAsync(stub, "employee", "say", "Partner", "Is it ready?", "--vessel", "my-app"), "no vessel").ConfigureAwait(false);
                AssertEqual(1, stub.Requests().Count(r => r.Method == "POST" && r.Path == "/api/v1/agent-tasks"), "and nothing sent");
                AssertEqual(0, stub.Requests().Count(r => r.Path == "/api/v1/conversations"), "no conversation");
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

            cases.Add(CaseAsync("envelope_show_and_set", "employee envelope show draws both kinds, and set sends the scope and its limits", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                HelmCliRun run = await RunAsync(stub, "employee", "envelope", "show", "Worker").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                AssertContains("Build on Economy", run.Output, "the configured scope");
                run = await RunAsync(stub, "employee", "envelope", "set", "Worker", "--duty", "Build", "--tier", "Economy", "--files", "3", "--capability", "tools", "--reason", "Local", "--json").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                RecordedAdmiralRequest sent = stub.Requests().Last(r => r.Method == "PUT");
                EmployeeEnvelopeRequest body = JsonSerializer.Deserialize<EmployeeEnvelopeRequest>(sent.Body, ArmadaJson.Options)!;
                AssertEqual("/api/v1/employees/emp_worker/envelopes", sent.Path);
                AssertEqual(CaptainTierEnum.Economy, body.Tier);
                AssertEqual(3, body.MaxFiles);
                AssertEqual("tools", body.Capabilities!.Single());
            }));

            cases.Add(CaseAsync("envelope_set_needs_a_limit", "employee envelope set without a limit, --accept-measured or --clear is refused and sends nothing", TestTags.Negative, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                HelmCliRun run = await RunAsync(stub, "employee", "envelope", "set", "Worker", "--duty", "Build").ConfigureAwait(false);
                AssertEqual(1, run.ExitCode, "refused");
                AssertFalse(stub.Requests().Any(r => r.Method == "PUT"), "a scope is cleared only when asked");
                run = await RunAsync(stub, "employee", "envelope", "set", "Worker", "--duty", "Build", "--clear").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
            }));

            cases.Add(CaseAsync("plan_fit_exit_code", "plan fit exits 0 for a plan that fits and 1 for one that does not or cannot be read, so CI can run it", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                string file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "armada-plan-fit-" + Guid.NewGuid().ToString("N") + ".json");
                try
                {
                    await System.IO.File.WriteAllTextAsync(file, "{\n  \"contractVersion\": 5,\n  \"missions\": [ { \"title\": \"One\", \"description\": \"Do\" } ]\n}").ConfigureAwait(false);
                    PlanFitReport report = new PlanFitReport { Fits = true, Result = SliceFitResultEnum.Fits, Summary = "1 of 1 slice(s) fit." };
                    stub.Replies["POST /api/v1/plans/fit/preview"] = StubAdmiralReply.Json(ArmadaJson.Serialize(report));
                    HelmCliRun run = await RunAsync(stub, "plan", "fit", file, "--vessel", "vsl_1").ConfigureAwait(false);
                    AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                    AssertEqual("vsl_1", Body<PlanFitPreviewRequest>(stub, "/api/v1/plans/fit/preview").VesselId);

                    report.Fits = false;
                    report.Findings.Add(new PlanSliceFinding { Slice = 1, Field = "missions[1].estimate", Code = PlanSliceFindingCodeEnum.TooLarge, Message = "too large" });
                    stub.Replies["POST /api/v1/plans/fit/preview"] = StubAdmiralReply.Json(ArmadaJson.Serialize(report));
                    run = await RunAsync(stub, "plan", "fit", file).ConfigureAwait(false);
                    AssertEqual(1, run.ExitCode, "does not fit");
                    AssertContains("missions[1].estimate", run.StandardError + run.Output, "the slice and the field");
                    AssertEqual(1, (await RunAsync(stub, "plan", "fit", file, "--json").ConfigureAwait(false)).ExitCode, "JSON keeps the exit code");

                    int sent = stub.Requests().Count;
                    await System.IO.File.WriteAllTextAsync(file, "{\n  \"contractVersion\": 5,\n  \"mission\": []\n}").ConfigureAwait(false);
                    run = await RunAsync(stub, "plan", "fit", file).ConfigureAwait(false);
                    AssertEqual(1, run.ExitCode, "an unknown field");
                    AssertContains("line 3", (run.StandardError + run.Output).ToLowerInvariant(), "its line");
                    AssertEqual(sent, stub.Requests().Count, "nothing sent");
                }
                finally
                {
                    System.IO.File.Delete(file);
                }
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
            EmployeeRevision first = new EmployeeRevision
            {
                Id = "erv_1",
                EmployeeId = worker.Id,
                Number = 1,
                State = EmployeeRevisionStateEnum.Superseded,
                Definition = new EmployeeDefinition { PromptTemplateName = "employee.worker", PromptTemplateContent = "Do the work." }
            };
            stub.Replies["GET /api/v1/employees/emp_worker/revisions/1"] = StubAdmiralReply.Json(ArmadaJson.Serialize(first));
            stub.Replies["POST /api/v1/employees/emp_worker/revisions/1/rollback"] = StubAdmiralReply.Json(ArmadaJson.Serialize(worker));
            EmployeeEnvelopeView envelopes = new EmployeeEnvelopeView { EmployeeId = worker.Id, EmployeeName = worker.Name };
            envelopes.Configured.Add(new EmployeeEnvelope { EmployeeId = worker.Id, Duty = DutyEnum.Build, Tier = CaptainTierEnum.Economy, MaxFiles = 3 });
            stub.Replies["GET /api/v1/employees/emp_worker/envelopes"] = StubAdmiralReply.Json(ArmadaJson.Serialize(envelopes));
            stub.Replies["PUT /api/v1/employees/emp_worker/envelopes"] = StubAdmiralReply.Json(ArmadaJson.Serialize(envelopes));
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
