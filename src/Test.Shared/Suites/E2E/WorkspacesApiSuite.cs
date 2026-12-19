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
    using Armada.Client.Models;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Runtimes.Mcp;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Work without a repository on a running Admiral with a stub captain (AG-6.7 to AG-6.9): a Scratch and a None mission
    /// go from dispatch to Complete with no vessel, dock, branch or landing; the workspace is browsed and cleaned; a run
    /// uploads with its run token and that token opens nothing else; artifacts over the .NET client, MCP and the socket.
    /// </summary>
    public sealed class WorkspacesApiSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.Workspaces";
        private readonly StubCaptainBehavior _Behavior = new StubCaptainBehavior();

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Workspaces and artifacts", new List<TestCaseDescriptor>
            {
                Case("scratch_mission_completes_without_landing", "A Scratch mission runs with no vessel, uploads with its run token, completes without a dock or landing, and its workspace is browsed, edited and cleaned", TestTags.Positive, ScratchAsync),
                Case("none_mission_leaves_nothing", "A None mission completes with its answer and its directory is gone", TestTags.Positive, NoneAsync),
                Case("in_a_voyage_nothing_lands", "A Scratch mission in a voyage of a vessel that merges and pushes completes, the voyage completes, and nothing is queued or changed", TestTags.Positive, VoyageAsync),
                Case("a_workspace_that_does_not_fit_is_refused", "A workspace request on a Dock or None mission, and a template outside the templates folder, are refused", TestTags.Negative, RefusalAsync),
                Case("artifacts_over_every_surface", "Upload, list, read, download, attach and delete over REST, MCP and the socket; a credential is refused with its code", TestTags.Positive, ArtifactsAsync),
                Case("another_tenant_sees_nothing", "Another tenant finds neither artifact nor workspace; a colleague browses a workspace and does not change it", TestTags.Negative, TenantsAsync)
            });
        }

        private async Task ScratchAsync(E2EServerFixture fx, ArmadaClient admin, CancellationToken token)
        {
            TaskCompletionSource<bool> started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            TaskCompletionSource<bool> release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            string prompt = "";
            _Behavior.MissionExitGate = release.Task;
            _Behavior.OnMission = launch =>
            {
                prompt = launch.Prompt;
                AssertEqual("a,b", File.ReadAllText(Path.Combine(launch.WorkingDirectory, "seed.csv")));
                Directory.CreateDirectory(Path.Combine(launch.WorkingDirectory, "out"));
                File.WriteAllText(Path.Combine(launch.WorkingDirectory, "out", "summary.md"), "The total is 42.");
                started.TrySetResult(true);
                return Answer("Summary written; the total is 42.");
            };
            string vesselsBefore = (await admin.Vessels.ListAsync().ConfigureAwait(false))!.TotalRecords.ToString();
            Artifact seed = (await admin.Artifacts.UploadAsync("seed.csv", Encoding.UTF8.GetBytes("a,b")).ConfigureAwait(false))!;
            Mission mission = await CreateAsync(admin, new Mission("Summarize the table") { WorkspaceKind = WorkspaceKindEnum.Scratch, Workspace = new ScratchWorkspaceRequest { SeedArtifactIds = new List<string> { seed.Id } } }).ConfigureAwait(false);
            try
            {
                AssertTrue(await Task.WhenAny(started.Task, Task.Delay(60000, token)).ConfigureAwait(false) == started.Task, "launched; " + String.Join("; ", _Behavior.Errors) + " " + (await admin.Missions.GetAsync(mission.Id).ConfigureAwait(false))!.Status);

                // While it runs: its token stores an artifact of the mission and opens no other route.
                string runToken = await RunTokenFixture.ForMissionAsync(fx, mission.Id).ConfigureAwait(false);
                using HttpClient run = new HttpClient { BaseAddress = new Uri(fx.BaseUrl) };
                using MultipartFormDataContent form = new MultipartFormDataContent();
                form.Add(new ByteArrayContent(new byte[] { 0, 1, 2, 255 }), "file", "chart.png");
                HttpRequestMessage upload = new HttpRequestMessage(HttpMethod.Post, "/api/v1/artifacts") { Content = form };
                upload.Headers.TryAddWithoutValidation("Authorization", "Bearer " + runToken);
                HttpResponseMessage uploaded = await run.SendAsync(upload, token).ConfigureAwait(false);
                CredentialApi.AssertStatus(201, uploaded, "a run uploads");
                Artifact chart = await JsonHelper.DeserializeAsync<Artifact>(uploaded).ConfigureAwait(false);
                AssertEqual(mission.Id, chart.MissionId);
                AssertTrue(chart.WrittenByAgent);
                AssertEqual("image/png", chart.MediaType);
                AssertEqual(401, (int)(await CredentialApi.SendAsync(run, HttpMethod.Get, "/api/v1/missions/" + mission.Id, null, runToken).ConfigureAwait(false)).StatusCode, "the run token opens no other route");
                AssertNotEqual(204, (int)(await CredentialApi.SendAsync(run, HttpMethod.Delete, "/api/v1/artifacts/" + chart.Id, null, runToken).ConfigureAwait(false)).StatusCode, "a run deletes nothing");

                ScratchWorkspace busy = await WorkspaceOfAsync(admin, mission.Id).ConfigureAwait(false);
                ArmadaApiException refused = await RefusedAsync(() => admin.ScratchWorkspaces.CleanAsync(busy.Id)).ConfigureAwait(false);
                AssertEqual(409, refused.StatusCode, "not while it runs");
            }
            finally
            {
                release.TrySetResult(true);
            }

            Mission done = await FinishedAsync(admin, mission.Id).ConfigureAwait(false);
            AssertEqual(MissionStatusEnum.Complete, done.Status, done.FailureReason);
            AssertEqual(WorkspaceKindEnum.Scratch, done.WorkspaceKind);
            AssertNull(done.DockId, "no dock");
            AssertNull(done.BranchName, "no branch");
            AssertNull(done.CommitHash, "nothing to land");
            AssertFalse(prompt.Contains("git commit", StringComparison.OrdinalIgnoreCase), "no git instructions");
            AssertEqual(vesselsBefore, (await admin.Vessels.ListAsync().ConfigureAwait(false))!.TotalRecords.ToString(), "no vessel was made for it");

            ScratchWorkspace workspace = await WorkspaceOfAsync(admin, mission.Id).ConfigureAwait(false);
            AssertTrue(workspace.BytesUsed > 0, "measured when the mission ended");
            AssertTrue((await admin.ScratchWorkspaces.GetTreeAsync(workspace.Id).ConfigureAwait(false))!.Entries.Any(e => e.Name == "out" && e.IsDirectory));
            AssertEqual("The total is 42.", (await admin.ScratchWorkspaces.GetFileAsync(workspace.Id, "out/summary.md").ConfigureAwait(false))!.Content);
            AssertEqual("out/summary.md", (await admin.ScratchWorkspaces.SearchAsync(workspace.Id, "total is").ConfigureAwait(false))!.Matches.Single().Path);
            foreach (string outside in new[] { "../../armada.db", "/etc/hosts" })
                AssertTrue((await RefusedAsync(() => admin.ScratchWorkspaces.GetFileAsync(workspace.Id, outside)).ConfigureAwait(false)).StatusCode is 400 or 403 or 404, outside);
            await admin.ScratchWorkspaces.SaveFileAsync(workspace.Id, new WorkspaceSaveRequest { Path = "note.txt", Content = "mine" }).ConfigureAwait(false);
            AssertEqual("mine", File.ReadAllText(Path.Combine(workspace.Path!, "note.txt")));
            AssertEqual(ScratchWorkspaceStatusEnum.Cleaned, (await admin.ScratchWorkspaces.CleanAsync(workspace.Id).ConfigureAwait(false))!.Status);
            AssertFalse(Directory.Exists(workspace.Path!));
        }

        private async Task NoneAsync(E2EServerFixture fx, ArmadaClient admin, CancellationToken token)
        {
            string directory = "";
            _Behavior.OnMission = launch =>
            {
                directory = launch.WorkingDirectory;
                return Answer("The answer is yes.");
            };
            Mission mission = await CreateAsync(admin, new Mission("Is it so?") { WorkspaceKind = WorkspaceKindEnum.None }).ConfigureAwait(false);
            Mission done = await FinishedAsync(admin, mission.Id).ConfigureAwait(false);
            AssertEqual(MissionStatusEnum.Complete, done.Status, done.FailureReason);
            AssertNull(done.DockId);
            AssertTrue(directory.StartsWith(Path.Combine(fx.TempDir, "scratch"), StringComparison.Ordinal) || directory.Contains(Path.DirectorySeparatorChar + "scratch" + Path.DirectorySeparatorChar, StringComparison.Ordinal), directory);
            AssertTrue(await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(!Directory.Exists(directory)), 20000).ConfigureAwait(false), "its directory went with it");
        }

        private static async Task RefusalAsync(E2EServerFixture fx, ArmadaClient admin, CancellationToken token)
        {
            AssertEqual(400, (await RefusedAsync(() => admin.Missions.CreateAsync(new Mission("Dock with workspace") { Workspace = new ScratchWorkspaceRequest() })).ConfigureAwait(false)).StatusCode, "a Dock mission has no scratch workspace");
            AssertEqual(400, (await RefusedAsync(() => admin.Missions.CreateAsync(new Mission("Bad template") { WorkspaceKind = WorkspaceKindEnum.Scratch, Workspace = new ScratchWorkspaceRequest { Template = "../x" } })).ConfigureAwait(false)).StatusCode, "template");
            AssertEqual(400, (await RefusedAsync(() => admin.Missions.CreateAsync(new Mission("None with workspace") { WorkspaceKind = WorkspaceKindEnum.None, Workspace = new ScratchWorkspaceRequest() })).ConfigureAwait(false)).StatusCode, "None has no workspace");
        }

        private static async Task ArtifactsAsync(E2EServerFixture fx, ArmadaClient admin, CancellationToken token)
        {
            byte[] bytes = new byte[] { 0, 13, 10, 255, 45, 45 };
            Artifact stored = (await admin.Artifacts.UploadAsync("data \u00e9.bin", bytes, new ArtifactPutRequest { RetentionDays = 5 }).ConfigureAwait(false))!;
            AssertEqual("data \u00e9.bin", stored.Name);
            AssertNotNull(stored.ExpiresUtc);
            AssertTrue(Enumerable.SequenceEqual(bytes, await admin.Artifacts.DownloadAsync(stored.Id).ConfigureAwait(false)), "the same bytes");
            AssertTrue((await admin.Artifacts.EnumerateAsync().ConfigureAwait(false))!.Objects.Any(a => a.Id == stored.Id));
            AssertEqual(404, (await RefusedAsync(() => admin.Artifacts.AttachAsync(stored.Id, ArtifactAttachmentKindEnum.Report, "rpt_none")).ConfigureAwait(false)).StatusCode, "a report that does not exist");
            Mission reader = await CreateAsync(admin, new Mission("Read the data") { WorkspaceKind = WorkspaceKindEnum.None }).ConfigureAwait(false);
            AssertEqual(1, (await admin.Artifacts.AttachAsync(stored.Id, ArtifactAttachmentKindEnum.Mission, reader.Id).ConfigureAwait(false))!.Attachments!.Count);
            AssertEqual(1, (await admin.Artifacts.AttachAsync(stored.Id, ArtifactAttachmentKindEnum.Mission, reader.Id).ConfigureAwait(false))!.Attachments!.Count, "attaching again changes nothing");

            string credential = "ghp_" + "Ab3dEf6hIj9kLm2nOp5qRs8tUv1wXy4zAb3d";
            ArmadaApiException secret = await RefusedAsync(() => admin.Artifacts.UploadAsync("env.txt", Encoding.UTF8.GetBytes("T=" + credential))).ConfigureAwait(false);
            AssertEqual(400, secret.StatusCode);
            AssertContains("SecretInContent", secret.ToString() + secret.Code);
            AssertFalse(secret.ToString().Contains(credential, StringComparison.Ordinal), "not repeated");

            using HttpResponseMessage page = await fx.AuthClient.GetAsync("/api/v1/artifacts/" + stored.Id + "/content", token).ConfigureAwait(false);
            AssertContains("attachment", page.Content.Headers.ContentDisposition!.ToString());
            AssertEqual("nosniff", page.Headers.GetValues("X-Content-Type-Options").Single());

            using (McpToolClient mcp = new McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + fx.AdminToken }))
            {
                await mcp.InitializeAsync(token).ConfigureAwait(false);
                AssertContains("SecretInContent", await mcp.CallToolAsync("put_artifact", "{\"name\":\"x.txt\",\"text\":\"" + credential + "\"}", token).ConfigureAwait(false));
                string put = await mcp.CallToolAsync("put_artifact", "{\"name\":\"tool.md\",\"text\":\"from a tool\"}", token).ConfigureAwait(false);
                AssertContains("atf_", put);
                Artifact made = (await admin.Artifacts.EnumerateAsync().ConfigureAwait(false))!.Objects.Single(a => a.Name == "tool.md");
                string got = await mcp.CallToolAsync("get_artifact", "{\"artifactId\":\"" + made.Id + "\",\"maxBytes\":6}", token).ConfigureAwait(false);
                AssertContains("from a", got);
                AssertContains("NextOffset", got);
                AssertContains(made.Id, await mcp.CallToolAsync("enumerate", "{\"entityType\":\"artifacts\",\"maxResults\":10}", token).ConfigureAwait(false));
            }

            using (WebSocketTestClient socket = await WebSocketTestClient.ConnectAsync(fx.RestPort, fx.AdminToken).ConfigureAwait(false))
            {
                await socket.SendAsync(new { Route = "command", action = "list_artifacts" }).ConfigureAwait(false);
                AssertNotNull(await socket.WaitForAsync(m => m.Contains(stored.Id, StringComparison.Ordinal)).ConfigureAwait(false), "listed over the socket");
                Artifact live = (await admin.Artifacts.UploadAsync("live.txt", Encoding.UTF8.GetBytes("x")).ConfigureAwait(false))!;
                AssertNotNull(await socket.WaitForAsync(m => m.Contains("artifact.created", StringComparison.Ordinal) && m.Contains(live.Id, StringComparison.Ordinal)).ConfigureAwait(false), "announced");
            }

            await admin.Artifacts.DeleteAsync(stored.Id).ConfigureAwait(false);
            AssertEqual(404, (await RefusedAsync(() => admin.Artifacts.DownloadAsync(stored.Id)).ConfigureAwait(false)).StatusCode);
        }

        private static async Task TenantsAsync(E2EServerFixture fx, ArmadaClient admin, CancellationToken token)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "wsowner").ConfigureAwait(false);
            E2ETenantUser colleague = await E2ETenantUser.CreateAsync(fx.AuthClient, "wscolleague", false, owner.TenantId).ConfigureAwait(false);
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "wsstranger").ConfigureAwait(false);
            string path = Path.Combine(fx.Server.Components.Settings.DataDirectory, "scratch", "swk_tenants_case");
            Directory.CreateDirectory(path);
            await File.WriteAllTextAsync(Path.Combine(path, "a.txt"), "shared", token).ConfigureAwait(false);
            ScratchWorkspace workspace = await fx.Server.Components.Database.ScratchWorkspaces.CreateAsync(new ScratchWorkspace { TenantId = owner.TenantId, UserId = owner.UserId, Status = ScratchWorkspaceStatusEnum.Ready, Path = path }, token).ConfigureAwait(false);
            using HttpClient mine = owner.CreateClient(fx.BaseUrl);
            using HttpClient theirs = colleague.CreateClient(fx.BaseUrl);
            using HttpClient outside = stranger.CreateClient(fx.BaseUrl);
            HttpResponseMessage made = await mine.PostAsync("/api/v1/artifacts", JsonHelper.ToJsonContent(new { Name = "own.txt", Text = "own" }), token).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, made, "upload");
            string artifactId = (await JsonHelper.DeserializeAsync<Artifact>(made).ConfigureAwait(false)).Id;

            string root = "/api/v1/workspace/scratch/" + workspace.Id;
            foreach (string route in new[] { "/api/v1/artifacts/" + artifactId, "/api/v1/artifacts/" + artifactId + "/content", "/api/v1/scratch-workspaces/" + workspace.Id, root + "/tree", root + "/file?path=a.txt", root + "/search?q=shared" })
            {
                CredentialApi.AssertStatus(404, await outside.GetAsync(route, token).ConfigureAwait(false), "a stranger: " + route);
                CredentialApi.AssertStatus(200, await theirs.GetAsync(route, token).ConfigureAwait(false), "a colleague: " + route);
            }

            CredentialApi.AssertStatus(404, await outside.PostAsync("/api/v1/scratch-workspaces/" + workspace.Id + "/clean", null, token).ConfigureAwait(false), "a stranger cleans nothing");
            CredentialApi.AssertStatus(403, await theirs.PostAsync("/api/v1/scratch-workspaces/" + workspace.Id + "/clean", null, token).ConfigureAwait(false), "nor does a colleague");
            CredentialApi.AssertStatus(403, await theirs.PutAsync(root + "/file", JsonHelper.ToJsonContent(new { Path = "a.txt", Content = "changed" }), token).ConfigureAwait(false), "who changes nothing either");
            AssertEqual("shared", await File.ReadAllTextAsync(Path.Combine(path, "a.txt"), token).ConfigureAwait(false));
            CredentialApi.AssertStatus(200, await mine.PostAsync("/api/v1/scratch-workspaces/" + workspace.Id + "/clean", null, token).ConfigureAwait(false), "the owner does");
            AssertFalse(Directory.Exists(path));
        }

        private static StubMissionScript Answer(string text)
        {
            return new StubMissionScript { Commit = false, Lines = new List<string> { text, "[ARMADA:RESULT] COMPLETE" }, FinalMessage = text + "\n[ARMADA:RESULT] COMPLETE" };
        }

        private async Task VoyageAsync(E2EServerFixture fx, ArmadaClient admin, CancellationToken token)
        {
            _Behavior.OnMission = launch =>
            {
                File.WriteAllText(Path.Combine(launch.WorkingDirectory, "notes.md"), "Notes");
                return Answer("Notes written.");
            };
            VesselSetup setup = await LiveServerSetup.CreateVesselAsync(admin, "ws-voyage").ConfigureAwait(false);
            VoyageCreateRequest request = new VoyageCreateRequest { Title = "Notes", VesselId = setup.Vessel.Id, Pipeline = "WorkerOnly" };
            request.Missions.Add(new DispatchRequest { Title = "Write notes", Description = "Write notes", WorkspaceKind = WorkspaceKindEnum.Scratch });
            string voyageId = (await admin.Voyages.CreateAsync(request).ConfigureAwait(false))!.Id;
            Voyage voyage = null!;
            await LiveServerSetup.WaitUntilAsync(async () =>
            {
                voyage = (await fx.Server.Database.Voyages.ReadAsync(voyageId).ConfigureAwait(false))!;
                return voyage.Status != VoyageStatusEnum.Open && voyage.Status != VoyageStatusEnum.InProgress;
            }, 60000).ConfigureAwait(false);
            Mission mission = (await fx.Server.Database.Missions.EnumerateByVoyageAsync(voyageId).ConfigureAwait(false)).Single();
            AssertEqual(MissionStatusEnum.Complete, mission.Status, mission.FailureReason);
            AssertEqual(VoyageStatusEnum.Complete, voyage.Status);
            AssertNull(mission.DockId, "no dock of the vessel");
            AssertNull(mission.CommitHash, "nothing committed");
            AssertFalse((await fx.Server.Database.MergeEntries.EnumerateAsync().ConfigureAwait(false)).Any(m => m.MissionId == mission.Id), "nothing queued to land");
        }

        private static async Task<Mission> CreateAsync(ArmadaClient admin, Mission mission)
        {
            mission.Description = mission.Title;
            return (await admin.Missions.CreateAsync(mission).ConfigureAwait(false))!;
        }

        private static async Task<Mission> FinishedAsync(ArmadaClient admin, string missionId)
        {
            Mission mission = null!;
            await LiveServerSetup.WaitUntilAsync(async () =>
            {
                mission = (await admin.Missions.GetAsync(missionId).ConfigureAwait(false))!;
                return MissionStateMachine.IsTerminal(mission.Status);
            }, 60000).ConfigureAwait(false);
            return mission;
        }

        private static async Task<ScratchWorkspace> WorkspaceOfAsync(ArmadaClient admin, string missionId)
        {
            return (await admin.ScratchWorkspaces.EnumerateAsync(new EnumerationQuery { MissionId = missionId }).ConfigureAwait(false))!.Objects.Single();
        }

        private static async Task<ArmadaApiException> RefusedAsync(Func<Task> act)
        {
            try
            {
                await act().ConfigureAwait(false);
            }
            catch (ArmadaApiException refused)
            {
                return refused;
            }

            throw new AssertionException("expected a refusal");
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
                if ((await admin.Captains.ListAsync().ConfigureAwait(false))!.TotalRecords == 0) await LiveServerSetup.CreateCaptainAsync(admin, "ws-stub").ConfigureAwait(false);
                await body(fx, admin, token).ConfigureAwait(false);
            }, tags: new List<string> { tag, TestTags.EndToEnd });
        }
    }
}
