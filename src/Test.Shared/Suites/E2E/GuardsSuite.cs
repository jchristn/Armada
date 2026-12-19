namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The guards over REST, the WebSocket, MCP and the CLI (AG-7.10), and a guard's freeze settled from the inbox (AG-7.12).
    /// </summary>
    public sealed class GuardsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.Guards";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("rest_set_explain_clear", "A signed-in admin sets, explains and clears a limit; a token may read and is refused the rest with PersonOnly", TestTags.Positive, RestAsync),
                Case("same_answer_everywhere", "REST, the WebSocket, MCP and the CLI give the same explanation", TestTags.Positive, SameAsync),
                Case("trip_is_told_listed_and_settled", "A trip arrives as guard.tripped, is listed with its chain, and its freeze is settled from the inbox with a higher limit or a close", TestTags.Positive, TripAsync),
                Case("refusals", "Bad input, an unknown setting and another tenant are refused", TestTags.Negative, RefusalsAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Guards over REST, WebSocket, MCP and the CLI", cases);
        }

        private static async Task RestAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "grd").ConfigureAwait(false);
            using HttpClient session = admin.CreateSessionClient(fx);
            using ArmadaClient token = Client(fx, admin);
            using HttpResponseMessage set = await session.PutAsync("/api/v1/guards", JsonHelper.ToJsonContent(new { Setting = "lineageWork", Limit = 300 })).ConfigureAwait(false);
            AssertEqual(200, (int)set.StatusCode);
            GuardLimit stored = await JsonHelper.DeserializeAsync<GuardLimit>(set).ConfigureAwait(false);
            AssertEqual(GuardLimitScopeEnum.Tenant, stored.Scope);
            AssertEqual(admin.UserId, stored.SetByUserId);
            GuardTable table = (await token.Guards.GetAsync().ConfigureAwait(false))!;
            AssertEqual(300L, table.Set.Single().Limit);
            AssertEqual(200L, table.Server.Single(g => g.Guard == GuardEnum.LineageWork).Limits.Single().Limit, "the server's own");
            AssertEqual(300L, (await token.Guards.ExplainAsync("LineageWork").ConfigureAwait(false))!.Guards.Single().Limits.Single().Limit);

            await ExpectAsync(403, "PersonOnly", () => token.Guards.SetAsync(new GuardSetRequest { Setting = "lineageWork", Limit = 5000 })).ConfigureAwait(false);
            await ExpectAsync(403, "PersonOnly", () => token.Guards.ClearAsync("lineageWork")).ConfigureAwait(false);
            using HttpResponseMessage cleared = await session.DeleteAsync("/api/v1/guards/lineageWork").ConfigureAwait(false);
            AssertEqual(200, (int)cleared.StatusCode);
            AssertEqual(200L, (await JsonHelper.DeserializeAsync<GuardLimitInForce>(cleared).ConfigureAwait(false)).Limit);
            using HttpResponseMessage again = await session.DeleteAsync("/api/v1/guards/lineageWork").ConfigureAwait(false);
            AssertEqual(404, (int)again.StatusCode);
        }

        private static async Task SameAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "grd-same").ConfigureAwait(false);
            using ArmadaClient client = Client(fx, admin);
            Mission mission = (await client.Missions.CreateAsync(new Mission("counted", "work")).ConfigureAwait(false))!;
            string expected = Text((await client.Guards.ExplainAsync("LineageWork", null, mission.LineageId).ConfigureAwait(false))!);
            AssertContains("LineageWork", expected);
            using ArmadaSocket socket = await ConnectAsync(fx, admin.BearerToken).ConfigureAwait(false);
            AssertEqual(expected, Text((await socket.CommandAsync<GuardsInForce>("explain_guard", new ArmadaSocketCommand { Data = new { guard = "LineageWork", lineageId = mission.LineageId } }).ConfigureAwait(false))!), "WebSocket");

            HelmCliRun run = await HelmCliHarness.RunHandledAsync("guard", "explain", "LineageWork", "--lineage", mission.LineageId!, "--json", "--server", fx.BaseUrl, "--token", admin.BearerToken).ConfigureAwait(false);
            AssertEqual(0, run.ExitCode, run.Output + run.StandardError);
            AssertEqual(expected, Text(JsonHelper.Deserialize<GuardsInForce>(run.StandardOutput)), "CLI");
            HelmCliRun read = await HelmCliHarness.RunHandledAsync("guard", "show", "--server", fx.BaseUrl, "--token", admin.BearerToken).ConfigureAwait(false);
            AssertEqual(0, read.ExitCode, read.Output + read.StandardError);
            AssertContains("lineageWork", read.Output);
            HelmCliRun refused = await HelmCliHarness.RunHandledAsync("guard", "set", "lineageWork", "--server", fx.BaseUrl, "--token", admin.BearerToken).ConfigureAwait(false);
            AssertEqual(1, refused.ExitCode, "no limit given");
            AssertContains("armada guard set lineageWork 100", refused.StandardError + refused.Output);

            using HttpClient mcp = new HttpClient { BaseAddress = fx.McpClient.BaseAddress };
            mcp.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin.BearerToken);
            string told = (await McpTestCalls.CallToolAsync(mcp, "explain_guard", new { guard = "LineageWork", lineageId = mission.LineageId }).ConfigureAwait(false)).Replace("\\u0022", "\"").Replace("\\\"", "\"");
            AssertContains("\"Limit\":200", told.Replace(" ", ""), "MCP");
            AssertContains("\"LineageWork\"", told);
            await client.Missions.DeleteAsync(mission.Id).ConfigureAwait(false);
        }

        private static async Task TripAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "grd-trip").ConfigureAwait(false);
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "grd-other").ConfigureAwait(false);
            using HttpClient session = admin.CreateSessionClient(fx);
            using ArmadaClient client = Client(fx, admin);
            using ArmadaSocket socket = await ConnectAsync(fx, admin.BearerToken).ConfigureAwait(false);
            using ArmadaSocket foreign = await ConnectAsync(fx, stranger.BearerToken).ConfigureAwait(false);
            ConcurrentQueue<GuardTripped> told = new ConcurrentQueue<GuardTripped>();
            int foreignSaw = 0;
            socket.On<GuardTripped>(ArmadaEventTypes.GuardTripped, (trip, message) => { if (trip != null) told.Enqueue(trip); });
            foreign.On<GuardTripped>(ArmadaEventTypes.GuardTripped, (trip, message) => Interlocked.Increment(ref foreignSaw));
            using HttpResponseMessage set = await session.PutAsync("/api/v1/guards", JsonHelper.ToJsonContent(new { Setting = "lineageWork", Limit = 2 })).ConfigureAwait(false);
            AssertEqual(200, (int)set.StatusCode);

            // Work an executive runs, counted as the server counts its turns.
            Employee executive = (await client.Executives.EnumerateAsync().ConfigureAwait(false))!.Objects.First();
            LineageContext context = fx.Server.Components.LineageContext!;
            LineageOpening opening = new LineageOpening { TenantId = admin.TenantId, RootKind = LineageRootKindEnum.Schedule, RootEmployeeId = executive.Id };
            opening.UserIds.Add(admin.UserId);
            Lineage lineage = await context.OpenAsync(opening).ConfigureAwait(false);
            LineagePosition at = new LineagePosition { LineageId = lineage.Id };
            await context.CountAsync(at, 3, 0).ConfigureAwait(false);

            AssertTrue(SpinWait.SpinUntil(() => told.Count > 0, 15000), "guard.tripped arrives");
            AssertTrue(told.TryPeek(out GuardTripped? first), "told");
            AssertEqual(lineage.Id, first!.LineageId);
            AssertEqual(3L, first.Used);
            GuardEvent trip = (await client.Guards.EnumerateEventsAsync(new GuardEventEnumerateRequest { Guard = GuardEnum.LineageWork, LineageId = lineage.Id }).ConfigureAwait(false))!.Objects.Single();
            AssertEqual(first.Id, trip.Id);
            AssertEqual(lineage.Id, trip.Chain.First().Id);
            AssertEqual(1L, (await socket.CommandAsync<EnumerationResult<GuardEvent>>("enumerate", new ArmadaSocketCommand { EntityType = "guard_events" }).ConfigureAwait(false))!.TotalRecords);
            using ArmadaClient other = Client(fx, stranger);
            AssertEqual(0L, (await other.Guards.EnumerateEventsAsync().ConfigureAwait(false))!.TotalRecords);

            string answer = "/api/v1/inbox/" + trip.FreezeId + "/answer";
            using HttpClient bearer = admin.CreateClient(fx.BaseUrl);
            using HttpResponseMessage refused = await bearer.PostAsync(answer, JsonHelper.ToJsonContent(new { Option = "release" })).ConfigureAwait(false);
            AssertEqual(403, (int)refused.StatusCode, "a token");
            using HttpResponseMessage low = await session.PostAsync(answer, JsonHelper.ToJsonContent(new { Option = "raise_limit", Choice = "3" })).ConfigureAwait(false);
            AssertEqual(400, (int)low.StatusCode, await low.Content.ReadAsStringAsync().ConfigureAwait(false));
            using HttpResponseMessage raised = await session.PostAsync(answer, JsonHelper.ToJsonContent(new { Option = "raise_limit", Choice = "4", Reason = "worth it" })).ConfigureAwait(false);
            AssertEqual(200, (int)raised.StatusCode, await raised.Content.ReadAsStringAsync().ConfigureAwait(false));
            GuardLimitInForce now = (await client.Guards.ExplainAsync("LineageWork", null, lineage.Id).ConfigureAwait(false))!.Guards.Single().Limits.Single();
            AssertEqual(4L, now.Limit);
            AssertEqual(GuardLimitScopeEnum.Lineage, now.Source);
            AssertEqual((long?)3L, now.Used);

            await context.CountAsync(at, 2, 0).ConfigureAwait(false);
            Freeze second = (await client.Freezes.EnumerateAsync(new FreezeEnumerateRequest { Status = "Active", ScopeId = lineage.Id }).ConfigureAwait(false))!.Objects.Single();
            using HttpResponseMessage closed = await session.PostAsync("/api/v1/inbox/" + second.Id + "/answer", JsonHelper.ToJsonContent(new { Option = "close_lineage" })).ConfigureAwait(false);
            AssertEqual(200, (int)closed.StatusCode, await closed.Content.ReadAsStringAsync().ConfigureAwait(false));
            AssertEqual(LineageStateEnum.Closed, (await client.Lineages.GetAsync(lineage.Id).ConfigureAwait(false))?.Lineage.State);
            AssertEqual(0, foreignSaw, "another tenant is told nothing");
        }

        private static async Task RefusalsAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "grd-bad").ConfigureAwait(false);
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "grd-bad-b").ConfigureAwait(false);
            E2ETenantUser person = await E2ETenantUser.CreateAsync(fx.AuthClient, "grd-user", false, admin.TenantId).ConfigureAwait(false);
            using ArmadaClient client = Client(fx, admin);
            using ArmadaClient other = Client(fx, stranger);
            Employee executive = (await client.Executives.EnumerateAsync().ConfigureAwait(false))!.Objects.First();
            await ExpectAsync(400, null, () => client.Guards.ExplainAsync("Speed")).ConfigureAwait(false);
            await ExpectAsync(404, null, () => client.Guards.ExplainAsync(null, "emp_missing")).ConfigureAwait(false);
            await ExpectAsync(404, null, () => other.Guards.ExplainAsync(null, executive.Id)).ConfigureAwait(false);
            await ExpectAsync(404, null, () => client.Guards.ExplainAsync(null, null, "lin_missing")).ConfigureAwait(false);
            using HttpClient session = admin.CreateSessionClient(fx);
            foreach (object bad in new object[] { new { Setting = "speed", Limit = 1 }, new { Setting = "span" }, new { Setting = "span", Limit = 0 }, new { Setting = "span", Limit = 99, EmployeeId = executive.Id } })
            {
                using HttpResponseMessage response = await session.PutAsync("/api/v1/guards", JsonHelper.ToJsonContent(bad)).ConfigureAwait(false);
                AssertEqual(400, (int)response.StatusCode, await response.Content.ReadAsStringAsync().ConfigureAwait(false));
            }

            Mission mission = (await client.Missions.CreateAsync(new Mission("held", "work")).ConfigureAwait(false))!;
            FreezeDetail placed = (await client.Freezes.CreateAsync(new FreezeRequest { Scope = FreezeScopeEnum.Lineage, ScopeId = mission.LineageId, Reason = "by hand" }).ConfigureAwait(false))!;
            await ExpectAsync(400, null, () => client.Freezes.SettleAsync(placed.Freeze.Id, new FreezeReleaseRequest { Limit = 500 })).ConfigureAwait(false);
            await ExpectAsync(400, null, () => client.Freezes.SettleAsync(placed.Freeze.Id, new FreezeReleaseRequest { Action = FreezeReleaseActionEnum.CloseLineage })).ConfigureAwait(false);
            await client.Freezes.ReleaseAsync(placed.Freeze.Id).ConfigureAwait(false);
            await client.Missions.DeleteAsync(mission.Id).ConfigureAwait(false);

            using HttpClient user = person.CreateSessionClient(fx);
            using HttpResponseMessage denied = await user.PutAsync("/api/v1/guards", JsonHelper.ToJsonContent(new { Setting = "span", Limit = 3 })).ConfigureAwait(false);
            AssertEqual(403, (int)denied.StatusCode, "not an admin");
            using HttpClient nobody = new HttpClient { BaseAddress = new Uri(fx.BaseUrl) };
            using HttpResponseMessage anonymous = await nobody.GetAsync("/api/v1/guards").ConfigureAwait(false);
            AssertEqual(401, (int)anonymous.StatusCode);
        }

        private static string Text(GuardsInForce guards)
        {
            return JsonSerializer.Serialize(guards);
        }

        private static ArmadaClient Client(E2EServerFixture fx, E2ETenantUser user)
        {
            return new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = user.BearerToken });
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
