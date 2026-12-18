namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Freezes and lineages over REST, the WebSocket and MCP (AG-2.19, AG-2.20), and a tenant freeze on a running server.
    /// </summary>
    public sealed class FreezesSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.Freezes";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "freeze_stops_restart_holds_release_starts", "A tenant freeze that cancels stops the agent, holds new work through a restart, and its release starts that work", ct => LifecycleAsync(ct), tags: new List<string> { TestTags.EndToEnd, TestTags.Positive }),
                Case("rest_and_client", "The client places, previews, lists, reads and releases a freeze, and reads and closes a lineage", TestTags.Positive, ClientAsync),
                Case("refusals", "Refusals carry their status and code, and another tenant is told nothing", TestTags.Negative, RefusalsAsync),
                Case("office_members_and_approvers", "A member of an executive's office freezes it, is refused the release in plain words on REST and MCP, and an approver releases it over the WebSocket", TestTags.Negative, OfficeAsync),
                Case("socket", "The commands answer over the WebSocket, and lineage.changed and freeze.changed reach the tenant only", TestTags.Positive, SocketAsync),
                Case("stop_all_is_gone", "The stop-all route is gone", TestTags.Negative, RemovedAsync),
                new TestCaseDescriptor(SuiteId, "mcp_tools", "The MCP tools place, preview and release a freeze and read a lineage, with typed refusals", ct => McpAsync(), tags: new List<string> { TestTags.EndToEnd, TestTags.Positive })
            };
            return new TestSuiteDescriptor(SuiteId, "Freezes and lineages over REST, WebSocket and MCP", cases);
        }

        private static async Task LifecycleAsync(CancellationToken token)
        {
            string data = TestTemp.NewDirectory("freeze_lifecycle");
            using IsolatedTestDatabase database = await IsolatedTestDatabase.CreateAsync("freeze", data, token).ConfigureAwait(false);
            using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(data, database.Settings, settings => settings.HeartbeatIntervalSeconds = 5).ConfigureAwait(false);
            using ArmadaClient first = Key(server);
            string suffix = Guid.NewGuid().ToString("N").Substring(0, 6);
            Fleet fleet = (await first.Fleets.CreateAsync(new Fleet { Name = "freeze-" + suffix }).ConfigureAwait(false))!;
            Vessel vessel = (await first.Vessels.CreateAsync(new Vessel { Name = "freeze-" + suffix, FleetId = fleet.Id, RepoUrl = TestGitRepoHelper.CreateBareRepoCopy(), DefaultBranch = "main" }).ConfigureAwait(false))!;
            await first.Captains.CreateAsync(new Captain("freeze-" + suffix) { Runtime = AgentRuntimeEnum.ClaudeCode }).ConfigureAwait(false);
            Mission running = (await first.Missions.CreateAsync(new Mission("running", "work") { VesselId = vessel.Id }).ConfigureAwait(false))!;
            await E2eBackgroundLaunch.WaitForStatusAsync(server.Client, running.Id, MissionStatusEnum.InProgress, token, 60).ConfigureAwait(false);

            FreezePreview preview = (await first.Freezes.PreviewAsync(new FreezeRequest { Scope = FreezeScopeEnum.Tenant, Cancel = true }).ConfigureAwait(false))!;
            AssertEqual(running.Id, preview.Work.Running.Single().Id);
            FreezeDetail placed = (await first.Freezes.CreateAsync(new FreezeRequest { Scope = FreezeScopeEnum.Tenant, Cancel = true, Reason = "wrong branch" }).ConfigureAwait(false))!;
            AssertEqual(0, placed.Failures.Count, String.Join(" ", placed.Failures));
            AssertEqual(MissionStatusEnum.Cancelled, (await first.Missions.GetAsync(running.Id).ConfigureAwait(false))?.Status);
            Mission waiting = (await first.Missions.CreateAsync(new Mission("waiting", "work") { VesselId = vessel.Id }).ConfigureAwait(false))!;
            AssertEqual(MissionStatusEnum.Pending, waiting.Status);

            server.Stop();
            await server.StartAgainAsync().ConfigureAwait(false);
            using ArmadaClient second = Key(server);
            await Task.Delay(TimeSpan.FromSeconds(8), token).ConfigureAwait(false);
            AssertEqual(MissionStatusEnum.Pending, (await second.Missions.GetAsync(waiting.Id).ConfigureAwait(false))?.Status, "held through the restart");
            FreezeDetail held = (await second.Freezes.GetAsync(placed.Freeze.Id).ConfigureAwait(false))!;
            AssertEqual(waiting.Id, held.Work.Held.Single().Id, "and listed");
            AssertEqual("wrong branch", held.Freeze.Reason);
            AssertContains("REST", held.Freeze.PlacedFrom ?? "", "which client placed it");

            await second.Freezes.ReleaseAsync(placed.Freeze.Id, "fixed").ConfigureAwait(false);
            await E2eBackgroundLaunch.WaitForStatusAsync(server.Client, waiting.Id, MissionStatusEnum.InProgress, token, 60).ConfigureAwait(false);
            await second.Missions.DeleteAsync(waiting.Id).ConfigureAwait(false);
        }

        private static async Task ClientAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "frz").ConfigureAwait(false);
            using ArmadaClient client = Client(fx, admin);
            Mission mission = (await client.Missions.CreateAsync(new Mission("held", "work")).ConfigureAwait(false))!;
            AssertStartsWith("lin_", mission.LineageId ?? "");
            FreezeDetail placed = (await client.Freezes.CreateAsync(new FreezeRequest { Scope = FreezeScopeEnum.Lineage, ScopeId = mission.LineageId, Reason = "look first" }).ConfigureAwait(false))!;
            AssertEqual(admin.TenantId, placed.Freeze.TenantId);
            AssertEqual(admin.UserId, placed.Freeze.PlacedByUserId);
            AssertEqual(mission.Id, placed.Work.Held.Single().Id);
            LineageDetail lineage = (await client.Lineages.GetAsync(mission.LineageId!).ConfigureAwait(false))!;
            AssertEqual(LineageStateEnum.Frozen, lineage.Lineage.State);
            AssertEqual(placed.Freeze.Id, lineage.Hold?.FreezeId);
            AssertEqual(mission.Id, lineage.Missions.Single().Id);
            AssertEqual(1L, (await client.Lineages.EnumerateAsync(new LineageEnumerateRequest { Status = "Frozen" }).ConfigureAwait(false))!.TotalRecords);
            EnumerationResult<Freeze> active = (await client.Freezes.EnumerateAsync(new FreezeEnumerateRequest { Status = "Active", ScopeId = mission.LineageId }).ConfigureAwait(false))!;
            AssertEqual(1, active.Objects.Single().HeldCount);
            AssertEqual(FreezeStateEnum.Released, (await client.Freezes.ReleaseAsync(placed.Freeze.Id, "seen").ConfigureAwait(false))?.State);
            AssertEqual("seen", (await client.Freezes.GetAsync(placed.Freeze.Id).ConfigureAwait(false))?.Freeze.ReleaseReason);

            await ExpectAsync(409, null, () => client.Lineages.CloseAsync(mission.LineageId!)).ConfigureAwait(false);
            await client.Missions.DeleteAsync(mission.Id).ConfigureAwait(false);
            AssertEqual(LineageStateEnum.Closed, (await client.Lineages.CloseAsync(mission.LineageId!).ConfigureAwait(false))?.State);
        }

        private static async Task RefusalsAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "frz-a").ConfigureAwait(false);
            E2ETenantUser person = await E2ETenantUser.CreateAsync(fx.AuthClient, "frz-p", false, admin.TenantId).ConfigureAwait(false);
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "frz-b").ConfigureAwait(false);
            using ArmadaClient boss = Client(fx, admin);
            using ArmadaClient user = Client(fx, person);
            using ArmadaClient other = Client(fx, stranger);
            Vessel vessel = (await boss.Vessels.CreateAsync(new Vessel { Name = "frz-vessel", RepoUrl = TestRepoHelper.GetLocalBareRepoUrl() }).ConfigureAwait(false))!;
            Mission mission = (await boss.Missions.CreateAsync(new Mission("held", "work")).ConfigureAwait(false))!;
            Freeze freeze = (await boss.Freezes.CreateAsync(new FreezeRequest { Scope = FreezeScopeEnum.Tenant, Reason = "stop" }).ConfigureAwait(false))!.Freeze;

            await ExpectAsync(409, "Frozen", () => boss.CheckRuns.RunAsync(new CheckRunRequest { VesselId = vessel.Id, CommandOverride = "echo no" })).ConfigureAwait(false);
            await ExpectAsync(400, null, () => boss.Freezes.CreateAsync(new FreezeRequest { Scope = FreezeScopeEnum.Employee, Reason = "x" })).ConfigureAwait(false);
            await ExpectAsync(400, null, () => boss.Freezes.EnumerateAsync(new FreezeEnumerateRequest { Status = "Melted" })).ConfigureAwait(false);
            await ExpectAsync(403, null, () => boss.Freezes.CreateAsync(new FreezeRequest { Scope = FreezeScopeEnum.Server, Reason = "x" })).ConfigureAwait(false);
            await ExpectAsync(403, null, () => user.Freezes.CreateAsync(new FreezeRequest { Scope = FreezeScopeEnum.Tenant, Reason = "x" })).ConfigureAwait(false);
            await ExpectAsync(403, null, () => user.Freezes.ReleaseAsync(freeze.Id)).ConfigureAwait(false);
            await ExpectAsync(404, null, () => other.Freezes.GetAsync(freeze.Id)).ConfigureAwait(false);
            await ExpectAsync(404, null, () => other.Freezes.ReleaseAsync(freeze.Id)).ConfigureAwait(false);
            await ExpectAsync(404, null, () => other.Lineages.GetAsync(mission.LineageId!)).ConfigureAwait(false);
            await ExpectAsync(404, null, () => user.Lineages.GetAsync(mission.LineageId!)).ConfigureAwait(false);
            await ExpectAsync(404, null, () => other.Lineages.CloseAsync(mission.LineageId!)).ConfigureAwait(false);
            AssertEqual(0L, (await other.Freezes.EnumerateAsync(new FreezeEnumerateRequest { Scope = FreezeScopeEnum.Tenant }).ConfigureAwait(false))!.TotalRecords);
            AssertEqual(0L, (await other.Lineages.EnumerateAsync().ConfigureAwait(false))!.TotalRecords);
            await boss.Freezes.ReleaseAsync(freeze.Id).ConfigureAwait(false);
            await boss.Missions.DeleteAsync(mission.Id).ConfigureAwait(false);

            using HttpClient nobody = new HttpClient { BaseAddress = new Uri(fx.BaseUrl) };
            foreach (string path in new[] { "/api/v1/freezes", "/api/v1/freezes/preview", "/api/v1/freezes/enumerate", "/api/v1/freezes/x/release", "/api/v1/lineages/enumerate", "/api/v1/lineages/x/close" })
            {
                using HttpResponseMessage response = await nobody.PostAsync(path, JsonHelper.ToJsonContent(new { })).ConfigureAwait(false);
                AssertEqual(401, (int)response.StatusCode, path);
            }
        }

        private static async Task OfficeAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "frz-off").ConfigureAwait(false);
            E2ETenantUser member = await E2ETenantUser.CreateAsync(fx.AuthClient, "frz-mem", false, admin.TenantId).ConfigureAwait(false);
            E2ETenantUser approver = await E2ETenantUser.CreateAsync(fx.AuthClient, "frz-apr", false, admin.TenantId).ConfigureAwait(false);
            E2ETenantUser outsider = await E2ETenantUser.CreateAsync(fx.AuthClient, "frz-out", false, admin.TenantId).ConfigureAwait(false);
            using ArmadaClient boss = Client(fx, admin);
            using ArmadaClient mem = Client(fx, member);
            using ArmadaClient outside = Client(fx, outsider);
            using HttpClient session = admin.CreateSessionClient(fx);
            Employee executive = (await boss.Executives.EnumerateAsync().ConfigureAwait(false))!.Objects.Single();
            string members = "/api/v1/executives/" + executive.Id + "/members/";
            foreach (KeyValuePair<string, bool> add in new Dictionary<string, bool> { { member.UserId, false }, { approver.UserId, true } })
            {
                using HttpResponseMessage added = await session.PutAsync(members + add.Key, JsonHelper.ToJsonContent(new { CanApprove = add.Value })).ConfigureAwait(false);
                AssertTrue(added.IsSuccessStatusCode, "office member added: " + (int)added.StatusCode);
            }

            FreezeRequest request = new FreezeRequest { Scope = FreezeScopeEnum.Subtree, ScopeId = executive.Id, Reason = "look first" };
            AssertContains("whose office you belong to", (await RefusedAsync(403, () => outside.Freezes.CreateAsync(request)).ConfigureAwait(false)).Message, "outside the office");
            Freeze placed = (await mem.Freezes.CreateAsync(request).ConfigureAwait(false))!.Freeze;
            AssertEqual(member.UserId, placed.PlacedByUserId);
            AssertContains("approvers of " + executive.Name, (await RefusedAsync(403, () => mem.Freezes.ReleaseAsync(placed.Id)).ConfigureAwait(false)).Message, "a member who may not approve");

            using HttpClient mcp = new HttpClient { BaseAddress = fx.McpClient.BaseAddress };
            mcp.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", member.BearerToken);
            string answer = await CallAsync(mcp, "unfreeze", new { freezeId = placed.Id }).ConfigureAwait(false);
            AssertContains("Forbidden", answer);
            AssertContains("approvers of", answer, "the same refusal over MCP");
            AssertEqual(FreezeStateEnum.Active, (await boss.Freezes.GetAsync(placed.Id).ConfigureAwait(false))?.Freeze.State);

            using ArmadaSocket socket = await ConnectAsync(fx, approver.BearerToken).ConfigureAwait(false);
            AssertEqual(FreezeStateEnum.Released, (await socket.CommandAsync<Freeze>("unfreeze", new ArmadaSocketCommand(placed.Id)).ConfigureAwait(false))?.State, "an approver over the WebSocket");
        }

        private static async Task<ArmadaApiException> RefusedAsync(int status, Func<Task> call)
        {
            try
            {
                await call().ConfigureAwait(false);
            }
            catch (ArmadaApiException ex)
            {
                AssertEqual(status, ex.StatusCode, ex.Method + " " + ex.Path + ": " + ex.Message);
                return ex;
            }

            throw new AssertionException("expected HTTP " + status);
        }

        private static async Task SocketAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "frz-ws").ConfigureAwait(false);
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "frz-ws-b").ConfigureAwait(false);
            using ArmadaSocket socket = await ConnectAsync(fx, admin.BearerToken).ConfigureAwait(false);
            using ArmadaSocket foreign = await ConnectAsync(fx, stranger.BearerToken).ConfigureAwait(false);
            ConcurrentQueue<FreezeChange> freezes = new ConcurrentQueue<FreezeChange>();
            ConcurrentQueue<LineageChange> lineages = new ConcurrentQueue<LineageChange>();
            int foreignSaw = 0;
            socket.On<FreezeChange>(ArmadaEventTypes.FreezeChanged, (change, message) => { if (change != null) freezes.Enqueue(change); });
            socket.On<LineageChange>(ArmadaEventTypes.LineageChanged, (change, message) => { if (change != null) lineages.Enqueue(change); });
            foreign.On<FreezeChange>(ArmadaEventTypes.FreezeChanged, (change, message) => Interlocked.Increment(ref foreignSaw));
            foreign.On<LineageChange>(ArmadaEventTypes.LineageChanged, (change, message) => Interlocked.Increment(ref foreignSaw));

            using ArmadaClient client = Client(fx, admin);
            Mission mission = (await client.Missions.CreateAsync(new Mission("socket", "work")).ConfigureAwait(false))!;
            FreezeRequest request = new FreezeRequest { Scope = FreezeScopeEnum.Lineage, ScopeId = mission.LineageId, Reason = "socket" };
            FreezePreview preview = (await socket.CommandAsync<FreezePreview>("preview_freeze", new ArmadaSocketCommand { Data = request }).ConfigureAwait(false))!;
            AssertEqual(1, preview.Work.HeldCount);
            FreezeDetail placed = (await socket.CommandAsync<FreezeDetail>("freeze", new ArmadaSocketCommand { Data = request }).ConfigureAwait(false))!;
            AssertEqual(placed.Freeze.Id, (await socket.CommandAsync<FreezeDetail>("get_freeze", new ArmadaSocketCommand(placed.Freeze.Id)).ConfigureAwait(false))?.Freeze.Id);
            AssertEqual(1L, (await socket.CommandAsync<EnumerationResult<Freeze>>("enumerate", new ArmadaSocketCommand { EntityType = "freezes" }).ConfigureAwait(false))!.TotalRecords);
            AssertEqual(1L, (await socket.CommandAsync<EnumerationResult<Lineage>>("enumerate", new ArmadaSocketCommand { EntityType = "lineages" }).ConfigureAwait(false))!.TotalRecords);
            AssertEqual(placed.Freeze.Id, (await socket.CommandAsync<LineageDetail>("get_lineage", new ArmadaSocketCommand(mission.LineageId!)).ConfigureAwait(false))?.Hold?.FreezeId);
            await socket.CommandAsync<Freeze>("unfreeze", new ArmadaSocketCommand(placed.Freeze.Id)).ConfigureAwait(false);
            await client.Missions.DeleteAsync(mission.Id).ConfigureAwait(false);
            await socket.CommandAsync<Lineage>("close_lineage", new ArmadaSocketCommand(mission.LineageId!)).ConfigureAwait(false);

            AssertTrue(SpinWait.SpinUntil(() => lineages.Any(l => l.State == LineageStateEnum.Closed), 15000), "the last change arrives");
            AssertEqual("Active,Released", String.Join(",", freezes.Select(f => f.State)));
            AssertEqual(mission.LineageId, freezes.First().ScopeId);
            AssertEqual("Open,Frozen,Open,Closed", String.Join(",", lineages.Select(l => l.State)));
            AssertEqual(0, foreignSaw, "another tenant is told nothing");
        }

        private static async Task RemovedAsync(E2EServerFixture fx)
        {
            using HttpResponseMessage response = await fx.AuthClient.PostAsync("/api/v1/captains/stop-all", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false);
            AssertFalse(response.IsSuccessStatusCode, "removed");
            using ArmadaSocket socket = await ConnectAsync(fx, fx.AdminToken).ConfigureAwait(false);
            string refusal = "";
            try { await socket.CommandAsync<object>("stop_all").ConfigureAwait(false); }
            catch (Exception ex) when (ex is not AssertionException) { refusal = ex.Message; }
            AssertContains("freeze", refusal, "the refusal names the replacement");
        }

        private static async Task McpAsync()
        {
            using SecurityTestServer fx = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false);
            await fx.StartAsync().ConfigureAwait(false);
            using HttpClient rest = fx.CreateRestClient(true);
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(rest, "frz-mcp").ConfigureAwait(false);
            using HttpClient mcp = fx.CreateMcpClient(false);
            mcp.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", owner.BearerToken);
            using HttpClient person = owner.CreateClient(rest.BaseAddress!.ToString().TrimEnd('/'));
            using HttpResponseMessage created = await person.PostAsync("/api/v1/missions", JsonHelper.ToJsonContent(new { Title = "held", Description = "work" })).ConfigureAwait(false);
            Mission mission = await JsonHelper.DeserializeAsync<Mission>(created).ConfigureAwait(false);

            AssertContains(mission.Id, await CallAsync(mcp, "preview_freeze", new { scope = "Tenant" }).ConfigureAwait(false));
            AssertFalse((await CallAsync(mcp, "enumerate", new { entityType = "freezes" }).ConfigureAwait(false)).Contains("frz_", StringComparison.Ordinal), "a preview places nothing");
            AssertContains("InvalidArgument", await CallAsync(mcp, "freeze", new { scope = "Lineage", reason = "x" }).ConfigureAwait(false));
            AssertContains("Forbidden", await CallAsync(mcp, "freeze", new { scope = "Server", reason = "x" }).ConfigureAwait(false));
            AssertContains(mission.Id, await CallAsync(mcp, "freeze", new { scope = "Tenant", reason = "over mcp" }).ConfigureAwait(false));
            using HttpResponseMessage listed = await person.PostAsync("/api/v1/freezes/enumerate", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false);
            Freeze freeze = (await JsonHelper.DeserializeAsync<EnumerationResult<Freeze>>(listed).ConfigureAwait(false)).Objects.Single();
            AssertEqual("MCP", freeze.PlacedFrom);
            AssertContains(freeze.Id, await CallAsync(mcp, "enumerate", new { entityType = "freezes", status = "Active", scope = "Tenant" }).ConfigureAwait(false));
            AssertContains(mission.LineageId!, await CallAsync(mcp, "enumerate", new { entityType = "lineages", rootKind = "Person" }).ConfigureAwait(false));
            AssertContains(freeze.Id, await CallAsync(mcp, "get_lineage", new { lineageId = mission.LineageId }).ConfigureAwait(false));
            AssertContains("NotFound", await CallAsync(mcp, "get_lineage", new { lineageId = "lin_missing" }).ConfigureAwait(false));
            AssertContains("missing required property", await CallAsync(mcp, "unfreeze", new { }).ConfigureAwait(false));
            AssertContains("\"Released\"", await CallAsync(mcp, "unfreeze", new { freezeId = freeze.Id, reason = "done" }).ConfigureAwait(false));
        }

        private static async Task<string> CallAsync(HttpClient mcp, string tool, object arguments)
        {
            // Tool results are JSON inside a JSON string.
            return (await McpTestCalls.CallToolAsync(mcp, tool, arguments).ConfigureAwait(false)).Replace("\\u0022", "\"").Replace("\\\"", "\"");
        }

        private static ArmadaClient Client(E2EServerFixture fx, E2ETenantUser user)
        {
            return new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = user.BearerToken });
        }

        private static ArmadaClient Key(InProcessArmadaServer server)
        {
            return new ArmadaClient(new ArmadaClientOptions(server.BaseUrl) { BearerToken = server.AdminToken });
        }

        private static async Task<ArmadaSocket> ConnectAsync(E2EServerFixture fx, string token)
        {
            ArmadaSocket socket = new ArmadaSocket(new ArmadaSocketOptions(fx.BaseUrl, () => token));
            TaskCompletionSource snapshot = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            socket.MessageReceived += (sender, message) => { if (message.Type == ArmadaEventTypes.StatusSnapshot) snapshot.TrySetResult(); };
            socket.Start();
            AssertTrue(await Task.WhenAny(snapshot.Task, Task.Delay(15000)).ConfigureAwait(false) == snapshot.Task, "the socket is connected and subscribed");
            return socket;
        }

        private static async Task ExpectAsync(int status, string? code, Func<Task> call)
        {
            try
            {
                await call().ConfigureAwait(false);
            }
            catch (ArmadaApiException ex)
            {
                AssertEqual(status, ex.StatusCode, ex.Method + " " + ex.Path + ": " + ex.Message);
                if (code != null) AssertEqual(code, ex.Code);
                return;
            }

            throw new AssertionException("expected HTTP " + status);
        }

        private TestCaseDescriptor Case(string id, string name, string tag, Func<E2EServerFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct => await body(await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false)).ConfigureAwait(false),
                tags: new List<string> { TestTags.EndToEnd, tag });
        }
    }
}
