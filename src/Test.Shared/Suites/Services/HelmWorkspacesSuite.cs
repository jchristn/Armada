namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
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
    /// <c>armada go --workspace</c>, <c>armada artifact</c> and <c>armada scratch</c> against a recording Admiral stub (AG-6.23).
    /// </summary>
    public sealed class HelmWorkspacesSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.HelmWorkspaces";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                CaseAsync("go_scratch", "go --workspace scratch creates a mission without a vessel", TestTags.Positive, GoScratchAsync),
                CaseAsync("go_refuses", "go refuses a vessel beside scratch, and a workspace that does not exist, before any request", TestTags.Negative, GoRefusesAsync),
                CaseAsync("artifact_put", "artifact put sends the bytes and the file name without its folder, and a missing file is refused", TestTags.Positive, ArtifactPutAsync),
                CaseAsync("artifact_get", "artifact get writes the file inside the folder it is told, and keeps one that exists", TestTags.Positive, ArtifactGetAsync),
                CaseAsync("lists", "artifact list and scratch list print rows, an empty list says so, and --json returns them all", TestTags.Positive, ListsAsync)
            };
            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Helm: workspaces and artifacts", cases: cases);
        }

        private static async Task GoScratchAsync()
        {
            using RecordingAdmiralStub stub = new RecordingAdmiralStub();
            Captain captain = new Captain("one");
            stub.Replies["GET /api/v1/captains"] = Json(Page(captain));
            stub.Replies["POST /api/v1/captains/enumerate"] = Json(Page(captain));
            stub.Replies["POST /api/v1/freezes/enumerate"] = Json(new EnumerationResult<Freeze>());
            stub.MissionCreateReply = ArmadaJson.Serialize(new Mission("Summarize", "Summarize") { WorkspaceKind = WorkspaceKindEnum.Scratch });
            HelmCliRun run = await RunAsync(stub, "go", "Summarize the table", "--workspace", "scratch").ConfigureAwait(false);
            AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
            RecordedAdmiralRequest request = stub.Requests().Last(r => r.Method == "POST" && r.Path == "/api/v1/missions");
            Mission sent = JsonSerializer.Deserialize<Mission>(request.Body, ArmadaJson.Options)!;
            AssertEqual(WorkspaceKindEnum.Scratch, sent.WorkspaceKind);
            AssertNull(sent.VesselId, "no vessel");
            AssertContains("scratch workspace", run.Output);
        }

        private static async Task GoRefusesAsync()
        {
            using RecordingAdmiralStub stub = new RecordingAdmiralStub();
            AssertEqual(1, (await RunAsync(stub, "go", "x", "--workspace", "scratch", "--vessel", "repo").ConfigureAwait(false)).ExitCode, "a vessel");
            AssertTrue((await RunAsync(stub, "go", "x", "--workspace", "elsewhere").ConfigureAwait(false)).ExitCode != 0, "an unknown kind");
            AssertFalse(stub.Requests().Any(r => r.Method == "POST" && r.Path == "/api/v1/missions"), "nothing dispatched");
        }

        private static async Task ArtifactPutAsync()
        {
            using RecordingAdmiralStub stub = new RecordingAdmiralStub();
            string folder = TestTemp.NewDirectory("helm_workspaces");
            string file = Path.Combine(folder, "report.md");
            await File.WriteAllTextAsync(file, "# Report").ConfigureAwait(false);
            stub.Replies["POST /api/v1/artifacts"] = Json(new Artifact { Name = "report.md", SizeBytes = 8 });
            HelmCliRun run = await RunAsync(stub, "artifact", "put", file, "--mission", "msn_1").ConfigureAwait(false);
            AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
            string body = stub.Requests().Single(r => r.Method == "POST").Body;
            AssertEqual("# Report", System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(JsonSerializer.Deserialize<ArtifactPutRequest>(body, ArmadaJson.Options)!.ContentBase64!)));
            AssertContains("msn_1", body);
            AssertFalse(body.Contains(folder), "the local path is not sent");
            AssertEqual(1, (await RunAsync(stub, "artifact", "put", Path.Combine(folder, "none.md")).ConfigureAwait(false)).ExitCode, "a missing file");
        }

        private static async Task ArtifactGetAsync()
        {
            using RecordingAdmiralStub stub = new RecordingAdmiralStub();
            string folder = TestTemp.NewDirectory("helm_workspaces");
            stub.Replies["GET /api/v1/artifacts/atf_1"] = Json(new Artifact { Id = "atf_1", Name = "report.md" });
            stub.Replies["GET /api/v1/artifacts/atf_1/content"] = StubAdmiralReply.Json("\"content\"");
            string target = Path.Combine(folder, "out.md");
            HelmCliRun run = await RunAsync(stub, "artifact", "get", "atf_1", "--output", target).ConfigureAwait(false);
            AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
            AssertEqual("\"content\"", await File.ReadAllTextAsync(target).ConfigureAwait(false));
            await File.WriteAllTextAsync(target, "mine").ConfigureAwait(false);
            AssertEqual(1, (await RunAsync(stub, "artifact", "get", "atf_1", "--output", target).ConfigureAwait(false)).ExitCode, "it exists");
            AssertEqual("mine", await File.ReadAllTextAsync(target).ConfigureAwait(false), "kept");
            AssertEqual(0, (await RunAsync(stub, "artifact", "get", "atf_1", "--output", target, "--force").ConfigureAwait(false)).ExitCode, "forced");
        }

        private static async Task ListsAsync()
        {
            using RecordingAdmiralStub stub = new RecordingAdmiralStub();
            stub.Replies["POST /api/v1/artifacts/enumerate"] = Json(new EnumerationResult<Artifact>());
            stub.Replies["POST /api/v1/scratch-workspaces/enumerate"] = Json(new EnumerationResult<ScratchWorkspace>());
            foreach (string noun in new[] { "artifact", "scratch" })
            {
                HelmCliRun empty = await RunAsync(stub, noun, "list").ConfigureAwait(false);
                AssertEqual(0, empty.ExitCode, empty.StandardError + empty.Output);
                AssertContains("No ", empty.Output, noun);
            }

            stub.Replies["POST /api/v1/artifacts/enumerate"] = Json(Page(new Artifact { Id = "atf_1", Name = "[bold]report.md", SizeBytes = 2048 }));
            stub.Replies["POST /api/v1/scratch-workspaces/enumerate"] = Json(Page(new ScratchWorkspace { Id = "swk_1" }));
            AssertContains("[bold]", (await RunAsync(stub, "artifact", "list").ConfigureAwait(false)).Output, "a name is text, not markup");
            AssertContains("swk_1", (await RunAsync(stub, "scratch", "list").ConfigureAwait(false)).Output);
            HelmCliRun json = await RunAsync(stub, "scratch", "list", "--json").ConfigureAwait(false);
            AssertEqual("swk_1", JsonSerializer.Deserialize<List<ScratchWorkspace>>(json.StandardOutput, ArmadaJson.Options)!.Single().Id);
        }

        private static StubAdmiralReply Json(object value)
        {
            return StubAdmiralReply.Json(ArmadaJson.Serialize(value));
        }

        private static EnumerationResult<T> Page<T>(T item)
        {
            return new EnumerationResult<T> { Objects = new List<T> { item }, TotalRecords = 1 };
        }

        private static Task<HelmCliRun> RunAsync(RecordingAdmiralStub stub, params string[] args)
        {
            return HelmCliHarness.RunCapturedAsync(args.Concat(new[] { "--server", stub.BaseUrl, "--token", "workspaces-token" }).ToArray());
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: (CancellationToken ct) => body(), tags: new List<string> { tag });
        }
    }
}
