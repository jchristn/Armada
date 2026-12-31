namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net.Http;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Runtimes.Mcp;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Work without a repository through a running Admiral (AG-6.7, AG-6.11, AG-6.16): Research and Triage missions that name no
    /// vessel, and the mission that writes a new repository.
    /// </summary>
    public sealed class NoRepositorySuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.NoRepository";
        private readonly StubCaptainBehavior _Behavior = new StubCaptainBehavior();

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Work without a repository", new List<TestCaseDescriptor>
            {
                Case("research_in_scratch", "A Research mission without a vessel works in a scratch workspace; its report names a stored artifact, which ArtifactPresent finds", TestTags.Positive, ResearchAsync),
                Case("triage_needs_nothing", "A Triage mission without a vessel runs with no workspace of its own and its decision is stored", TestTags.Positive, TriageAsync),
                Case("duty_nobody_has", "A mission and a voyage with a Triage stage nobody can do are refused with NoEmployeeForDuty over REST and MCP, and nothing is created", TestTags.Negative, NobodyAsync),
                Case("mission_writes_a_repository", "Instructions for a new repository start a scratch mission seeded from the template, and what it writes is pushed and registered", TestTags.Positive, ScaffoldAsync)
            });
        }

        private async Task ResearchAsync(E2EServerFixture fx, ArmadaClient admin, CancellationToken token)
        {
            Employee researcher = await EmployeeAsync(admin, "Our Researcher", DutyEnum.Research).ConfigureAwait(false);
            researcher = (await fx.Server.Database.Employees.ReadAsync(researcher.Id, token).ConfigureAwait(false))!;
            researcher.OutputChecks = new List<StageOutputCheck> { new StageOutputCheck { Kind = StageOutputCheckKindEnum.ArtifactPresent } };
            await fx.Server.Database.Employees.UpdateAsync(researcher, token).ConfigureAwait(false);
            Mission done = await RunAsync(fx, admin, researcher, WorkspaceKindEnum.Scratch, async (run, mission) =>
            {
                string put = await run.CallToolAsync("put_artifact", "{\"name\":\"table.csv\",\"text\":\"a,b\"}", token).ConfigureAwait(false);
                string artifactId = put.Substring(put.IndexOf("atf_", StringComparison.Ordinal)).Split('"', '\\')[0];
                string accepted = await run.CallToolAsync("armada_submit_report", "{\"summary\":\"The limit is 50.\",\"body\":\"See " + artifactId + ".\",\"sources\":[{\"title\":\"Docs\",\"url\":\"https://example.com/limits\"}],\"confidence\":\"high\"}", token).ConfigureAwait(false);
                AssertContains("true", accepted.ToLowerInvariant());
            }, token).ConfigureAwait(false);
            AssertContains("The limit is 50.", done.AgentOutput ?? "");
        }

        private async Task TriageAsync(E2EServerFixture fx, ArmadaClient admin, CancellationToken token)
        {
            Employee triager = await EmployeeAsync(admin, "Our Triager", DutyEnum.Triage).ConfigureAwait(false);
            Mission done = await RunAsync(fx, admin, triager, WorkspaceKindEnum.None, async (run, mission) =>
            {
                string accepted = await run.CallToolAsync("armada_submit_triage", "{\"summary\":\"The importer crashes.\",\"classification\":\"bug\",\"priority\":\"high\",\"duplicates\":[],\"routing\":{\"decision\":\"route\",\"target\":\"Engineering\",\"reason\":\"It crashes.\"}}", token).ConfigureAwait(false);
                AssertContains("true", accepted.ToLowerInvariant());
            }, token).ConfigureAwait(false);
            AssertContains("It crashes.", done.AgentOutput ?? "");
        }

        private async Task NobodyAsync(E2EServerFixture fx, ArmadaClient admin, CancellationToken token)
        {
            string name = "nobody-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            Employee builtIn = (await fx.Server.Database.Employees.ReadByNameAsync(Constants.DefaultTenantId, "Triager", token).ConfigureAwait(false))!;
            AssertEqual(DutyEnum.Triage, builtIn.Duties.Single(), "a new tenant has a Triager");
            await admin.Employees.UpdateAsync(builtIn.Id, new EmployeeUpdateRequest { Duties = new List<DutyEnum> { DutyEnum.General } }).ConfigureAwait(false);
            HttpResponseMessage mission = await fx.AuthClient.PostAsync("/api/v1/missions", JsonHelper.ToJsonContent(new { Title = name, Description = "Sort it.", Duty = "Triage" }), token).ConfigureAwait(false);
            string answer = await mission.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            AssertEqual(400, (int)mission.StatusCode, answer);
            AssertContains("NoEmployeeForDuty", answer);
            AssertContains("Triage", answer);

            Vessel vessel = await fx.Server.Database.Vessels.CreateAsync(new Vessel(name, "https://example.invalid/" + name + ".git") { TenantId = Constants.DefaultTenantId }, token).ConfigureAwait(false);
            Pipeline pipeline = (await admin.Pipelines.CreateAsync(new Pipeline(name) { Stages = new List<PipelineStage> { new PipelineStage(1, "Sort") { Duty = DutyEnum.Triage }, new PipelineStage(2, "Worker") { Duty = DutyEnum.Build } } }).ConfigureAwait(false))!;
            HttpResponseMessage voyage = await fx.AuthClient.PostAsync("/api/v1/voyages", JsonHelper.ToJsonContent(new
            {
                Title = name, VesselId = vessel.Id, PipelineId = pipeline.Id, Missions = new[] { new { Title = name, Description = "Sort it." } }
            }), token).ConfigureAwait(false);
            answer = await voyage.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            AssertEqual(400, (int)voyage.StatusCode, answer);
            AssertContains("NoEmployeeForDuty", answer);

            using McpToolClient mcp = new McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", fx.AdminToken);
            await mcp.InitializeAsync(token).ConfigureAwait(false);
            AssertContains("NoEmployeeForDuty", await mcp.CallToolAsync("create_mission", "{\"title\":\"" + name + "\",\"description\":\"Sort it.\",\"duty\":\"Triage\"}", token).ConfigureAwait(false));
            AssertContains("NoEmployeeForDuty", await mcp.CallToolAsync("dispatch", "{\"title\":\"" + name + "\",\"vesselId\":\"" + vessel.Id + "\",\"pipelineId\":\"" + pipeline.Id + "\",\"missions\":[{\"title\":\"" + name + "\",\"description\":\"Sort it.\"}]}", token).ConfigureAwait(false));
            AssertFalse((await fx.Server.Database.Missions.EnumerateAsync(token).ConfigureAwait(false)).Any(m => m.Title.Contains(name, StringComparison.Ordinal)), "no mission was made");
            AssertFalse((await fx.Server.Database.Voyages.EnumerateAsync(token).ConfigureAwait(false)).Any(v => v.Title == name), "no voyage was made");
            await admin.Employees.UpdateAsync(builtIn.Id, new EmployeeUpdateRequest { Duties = new List<DutyEnum> { DutyEnum.Triage } }).ConfigureAwait(false);
        }

        private async Task ScaffoldAsync(E2EServerFixture fx, ArmadaClient admin, CancellationToken token)
        {
            string templates = Path.Combine(fx.TempDir, "scaffold-templates");
            Directory.CreateDirectory(Path.Combine(templates, "service", "src"));
            File.WriteAllText(Path.Combine(templates, "service", "src", "start.txt"), "from the template");
            File.WriteAllText(Path.Combine(templates, "service", "CLAUDE.md"), "The template's rules.");
            fx.Settings.Scaffolding.TemplateDirectory = templates;
            fx.Settings.Scaffolding.LocalRepositoryRoot = Path.Combine(fx.TempDir, "remotes");
            _Behavior.OnMission = launch =>
            {
                AssertEqual("from the template", File.ReadAllText(Path.Combine(launch.WorkingDirectory, "src", "start.txt")));
                AssertContains("Add a greeting", File.ReadAllText(Path.Combine(launch.WorkingDirectory, "CLAUDE.md")));
                File.WriteAllText(Path.Combine(launch.WorkingDirectory, "hello.txt"), "Hello.");
                return Answer("Written.");
            };
            string name = "written-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            Fleet fleet = (await admin.Fleets.CreateAsync(new Fleet { Name = name }).ConfigureAwait(false))!;
            HttpResponseMessage response = await fx.AuthClient.PostAsync("/api/v1/vessels/scaffold", JsonHelper.ToJsonContent(new
            {
                Name = name, Account = "acme", Visibility = "Private", FleetId = fleet.Id, Template = "service", Instructions = "Add a greeting."
            }), token).ConfigureAwait(false);
            VesselScaffoldResult started = await JsonHelper.DeserializeAsync<VesselScaffoldResult>(response).ConfigureAwait(false);
            AssertEqual(VesselScaffoldOutcomeEnum.Scaffolding, started.Outcome, started.Message);
            AssertNotNull(started.Scaffold!.MissionId);

            Vessel? vessel = null;
            await LiveServerSetup.WaitUntilAsync(async () =>
            {
                vessel = await fx.Server.Database.Vessels.ReadByNameAsync(started.Scaffold.TenantId!, name, token).ConfigureAwait(false);
                VesselScaffold? state = await fx.Server.Database.VesselScaffolds.ReadByMissionAsync(started.Scaffold.MissionId!, token).ConfigureAwait(false);
                return vessel != null || state?.State == VesselScaffoldStateEnum.Failed;
            }, 60000).ConfigureAwait(false);
            VesselScaffold? ended = await fx.Server.Database.VesselScaffolds.ReadByMissionAsync(started.Scaffold.MissionId!, token).ConfigureAwait(false);
            AssertNotNull(vessel, "registered; " + ended?.State + " " + ended?.ErrorText + " " + String.Join("; ", _Behavior.Errors));
            LiveServerSetup.Git(Path.Combine(fx.TempDir, "remotes", "acme", name + ".git"), out string files, "ls-tree", "-r", "--name-only", "main");
            AssertContains("hello.txt", files);
            AssertContains("src/start.txt", files);
            LiveServerSetup.Git(Path.Combine(fx.TempDir, "remotes", "acme", name + ".git"), out string rules, "show", "main:CLAUDE.md");
            AssertEqual("The template's rules.", rules.Trim(), "the mission's instructions are not published");
        }

        private async Task<Mission> RunAsync(E2EServerFixture fx, ArmadaClient admin, Employee employee, WorkspaceKindEnum expected, Func<McpToolClient, Mission, Task> act, CancellationToken token)
        {
            TaskCompletionSource<bool> started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            TaskCompletionSource<bool> release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            _Behavior.MissionExitGate = release.Task;
            _Behavior.OnMission = launch =>
            {
                started.TrySetResult(true);
                return Answer("Submitted.");
            };
            Mission mission = (await admin.Missions.CreateAsync(new Mission("Look into it", "Look into it") { EmployeeId = employee.Id, EmployeeName = employee.Name }).ConfigureAwait(false))!;
            AssertEqual(expected, mission.WorkspaceKind, "nobody chose a workspace kind, so the duty does");
            try
            {
                AssertTrue(await Task.WhenAny(started.Task, Task.Delay(60000, token)).ConfigureAwait(false) == started.Task, "launched; " + (await admin.Missions.GetAsync(mission.Id).ConfigureAwait(false))!.Status + " " + String.Join("; ", _Behavior.Errors));
                // A submission belongs to the attempt that started at StartedUtc, which is written just after the launch.
                await LiveServerSetup.WaitUntilAsync(async () => (await fx.Server.Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false))!.StartedUtc.HasValue, 60000).ConfigureAwait(false);
                using McpToolClient run = new McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", await RunTokenFixture.ForMissionAsync(fx, mission.Id).ConfigureAwait(false));
                await run.InitializeAsync(token).ConfigureAwait(false);
                await act(run, mission).ConfigureAwait(false);
            }
            finally
            {
                release.TrySetResult(true);
            }

            Mission done = mission;
            await LiveServerSetup.WaitUntilAsync(async () =>
            {
                done = (await fx.Server.Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false))!;
                return MissionStateMachine.IsTerminal(done.Status);
            }, 60000).ConfigureAwait(false);
            AssertEqual(MissionStatusEnum.Complete, done.Status, done.FailureReason);
            AssertEqual(0, done.OutputRepairAttempts, "accepted the first time");
            AssertNull(done.DockId, "no dock");
            AssertNull(done.CommitHash, "nothing to land");
            return done;
        }

        private static async Task<Employee> EmployeeAsync(ArmadaClient admin, string name, DutyEnum duty)
        {
            return (await admin.Employees.CreateAsync(new EmployeeCreateRequest { Name = name, Duties = new List<DutyEnum> { duty } }).ConfigureAwait(false))!;
        }

        private static StubMissionScript Answer(string text)
        {
            return new StubMissionScript { Commit = false, Lines = new List<string> { text, "[ARMADA:RESULT] COMPLETE" }, FinalMessage = text + "\n[ARMADA:RESULT] COMPLETE" };
        }

        private TestCaseDescriptor Case(string id, string name, string tag, Func<E2EServerFixture, ArmadaClient, CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, SuiteId + "." + id, name, async token =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                _Behavior.OnMission = null;
                _Behavior.MissionExitGate = null;
                StubCaptainRuntime.Install(fx.Server, _Behavior);
                using ArmadaClient admin = LiveServerSetup.Admin(fx);
                if ((await admin.Captains.ListAsync().ConfigureAwait(false))!.TotalRecords == 0) await LiveServerSetup.CreateCaptainAsync(admin, "nr-stub").ConfigureAwait(false);
                await body(fx, admin, token).ConfigureAwait(false);
            }, tags: new List<string> { tag, TestTags.EndToEnd });
        }
    }
}
