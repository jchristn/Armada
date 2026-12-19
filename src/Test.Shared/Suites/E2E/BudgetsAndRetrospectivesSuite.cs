namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Socket;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Budgets (AG-7.16) and retrospectives (AG-7.13) on a running server over REST, the client, the WebSocket and MCP.
    /// </summary>
    public sealed class BudgetsAndRetrospectivesSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.BudgetsAndRetrospectives";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("budget_life", "A person sets, changes, reads and clears a budget; the doctor and the inbox name it only while it is there", TestTags.Positive, LifeAsync),
                Case("budget_refusals", "A token is refused with PersonOnly, a member without approval with 403, and another tenant is told nothing", TestTags.Negative, RefusalsAsync),
                Case("budget_socket_and_mcp", "The WebSocket and MCP list budgets, the WebSocket refuses to set one with a token, and no tool sets one", TestTags.Negative, SocketAsync),
                Case("retrospective", "Closing a lineage stores its retrospective, and only those who see the lineage read it", TestTags.Positive, RetrospectiveAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Budgets and retrospectives over REST, WebSocket and MCP", cases);
        }

        private static async Task LifeAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "bdg").ConfigureAwait(false);
            using HttpClient person = admin.CreateSessionClient(fx);
            AssertFalse((await person.GetStringAsync("/api/v1/doctor").ConfigureAwait(false)).Contains("\"" + DoctorCheckNames.Budgets + "\"", StringComparison.Ordinal), "no row without a budget");
            BudgetRequest request = new BudgetRequest { Scope = BudgetScopeEnum.Tenant, Measure = BudgetMeasureEnum.Tokens, Period = BudgetPeriodEnum.Total, Limit = 1000, Action = BudgetActionEnum.Warn, Reason = "pilot" };
            Budget created = await SendAsync(person, request, 201).ConfigureAwait(false);
            AssertStartsWith("bdg_", created.Id);
            AssertEqual(admin.UserId, created.SetByUserId);
            AssertEqual(0m, created.Status!.Used);
            request.Limit = 2000;
            AssertEqual(created.Id, (await SendAsync(person, request, 200).ConfigureAwait(false)).Id);

            await fx.Server.Components.Database.TokenUsage.CreateAsync(new TokenUsageRecord { TenantId = admin.TenantId, Model = "m", Source = "mission", TotalTokens = 2500 }).ConfigureAwait(false);
            AssertTrue(await fx.Server.Components.LineageContext!.Guard.CheckBudgetsAsync().ConfigureAwait(false) >= 1, "it trips");
            using ArmadaClient client = Client(fx, admin.BearerToken);
            Budget read = (await client.Budgets.GetAsync(created.Id).ConfigureAwait(false))!;
            AssertEqual(2500m, read.Status!.Used);
            AssertTrue(read.Status.Reached);
            AssertContains("2,500 tokens used, used up", await person.GetStringAsync("/api/v1/doctor").ConfigureAwait(false));
            using HttpResponseMessage inbox = await person.PostAsync("/api/v1/inbox/enumerate", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false);
            AssertContains("budget_warning", await inbox.Content.ReadAsStringAsync().ConfigureAwait(false));

            using HttpResponseMessage cleared = await person.DeleteAsync("/api/v1/budgets/" + created.Id).ConfigureAwait(false);
            AssertEqual(200, (int)cleared.StatusCode);
            AssertEqual(0L, (await client.Budgets.EnumerateAsync().ConfigureAwait(false))!.TotalRecords);
            using HttpResponseMessage after = await person.PostAsync("/api/v1/inbox/enumerate", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false);
            AssertFalse((await after.Content.ReadAsStringAsync().ConfigureAwait(false)).Contains("budget_warning", StringComparison.Ordinal), "cleared");
        }

        private static async Task RefusalsAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "bdg-a").ConfigureAwait(false);
            E2ETenantUser member = await E2ETenantUser.CreateAsync(fx.AuthClient, "bdg-m", false, admin.TenantId).ConfigureAwait(false);
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "bdg-b").ConfigureAwait(false);
            using HttpClient person = admin.CreateSessionClient(fx);
            using HttpClient memberPerson = member.CreateSessionClient(fx);
            using ArmadaClient token = Client(fx, admin.BearerToken);
            using ArmadaClient other = Client(fx, stranger.BearerToken);
            BudgetRequest request = new BudgetRequest { Scope = BudgetScopeEnum.Tenant, Measure = BudgetMeasureEnum.Cost, Period = BudgetPeriodEnum.Month, Limit = 5, Action = BudgetActionEnum.Freeze };
            Budget budget = await SendAsync(person, request, 201).ConfigureAwait(false);
            await ExpectAsync(403, "PersonOnly", () => token.Budgets.SetAsync(request)).ConfigureAwait(false);
            await ExpectAsync(403, "PersonOnly", () => token.Budgets.ClearAsync(budget.Id)).ConfigureAwait(false);
            using HttpResponseMessage refused = await memberPerson.PostAsync("/api/v1/budgets", JsonHelper.ToJsonContent(request)).ConfigureAwait(false);
            AssertEqual(403, (int)refused.StatusCode);
            AssertContains("tenant admin", await refused.Content.ReadAsStringAsync().ConfigureAwait(false));
            await ExpectAsync(404, null, () => other.Budgets.GetAsync(budget.Id)).ConfigureAwait(false);
            AssertEqual(0L, (await other.Budgets.EnumerateAsync().ConfigureAwait(false))!.TotalRecords);
            using HttpResponseMessage incomplete = await person.PostAsync("/api/v1/budgets", JsonHelper.ToJsonContent(new { Scope = "Tenant", Measure = "Tokens", Period = "Month", Action = "Warn" })).ConfigureAwait(false);
            AssertEqual(400, (int)incomplete.StatusCode);
            AssertContains("Limit is required", await incomplete.Content.ReadAsStringAsync().ConfigureAwait(false));
            using HttpClient nobody = new HttpClient { BaseAddress = new Uri(fx.BaseUrl) };
            foreach (string path in new[] { "/api/v1/budgets", "/api/v1/budgets/enumerate" })
            {
                using HttpResponseMessage response = await nobody.PostAsync(path, JsonHelper.ToJsonContent(new { })).ConfigureAwait(false);
                AssertEqual(401, (int)response.StatusCode, path);
            }
        }

        private static async Task SocketAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "bdg-ws").ConfigureAwait(false);
            using HttpClient person = admin.CreateSessionClient(fx);
            BudgetRequest request = new BudgetRequest { Scope = BudgetScopeEnum.Tenant, Measure = BudgetMeasureEnum.Tokens, Period = BudgetPeriodEnum.Week, Limit = 100, Action = BudgetActionEnum.Warn };
            Budget budget = await SendAsync(person, request, 201).ConfigureAwait(false);
            using ArmadaSocket socket = await ConnectAsync(fx, admin.BearerToken).ConfigureAwait(false);
            AssertEqual(budget.Id, (await socket.CommandAsync<Budget>("get_budget", new ArmadaSocketCommand(budget.Id)).ConfigureAwait(false))?.Id);
            AssertEqual(1L, (await socket.CommandAsync<EnumerationResult<Budget>>("enumerate", new ArmadaSocketCommand { EntityType = "budgets" }).ConfigureAwait(false))!.TotalRecords);
            string refusal = "";
            try { await socket.CommandAsync<Budget>("set_budget", new ArmadaSocketCommand { Data = request }).ConfigureAwait(false); }
            catch (Exception ex) when (ex is not AssertionException) { refusal = ex.Message; }
            AssertContains("person", refusal, "a token sets none");

            using HttpClient mcp = new HttpClient { BaseAddress = fx.McpClient.BaseAddress };
            mcp.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin.BearerToken);
            AssertContains(budget.Id, await McpTestCalls.CallToolAsync(mcp, "enumerate", new { entityType = "budgets", scope = "Tenant" }).ConfigureAwait(false));
            AssertFalse((await McpTestCalls.CallToolAsync(mcp, "enumerate", new { entityType = "budgets", scope = "Lineage" }).ConfigureAwait(false)).Contains(budget.Id, StringComparison.Ordinal), "filtered");
            AssertContains("InvalidArgument", await McpTestCalls.CallToolAsync(mcp, "enumerate", new { entityType = "budgets", scope = "Server" }).ConfigureAwait(false));
            foreach (string tool in new[] { "set_budget", "clear_budget" })
            {
                string answer = "";
                try { answer = await McpTestCalls.CallToolAsync(mcp, tool, new { }).ConfigureAwait(false); }
                catch (Exception ex) when (ex is not AssertionException) { answer = ex.Message; }
                AssertFalse(answer.Contains("bdg_", StringComparison.Ordinal), tool + " is no tool");
            }
        }

        private static async Task RetrospectiveAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "rtp").ConfigureAwait(false);
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "rtp-b").ConfigureAwait(false);
            using ArmadaClient client = Client(fx, admin.BearerToken);
            using ArmadaClient other = Client(fx, stranger.BearerToken);
            Mission mission = (await client.Missions.CreateAsync(new Mission("retro", "work")).ConfigureAwait(false))!;
            AssertFalse((await client.Lineages.GetRetrospectiveAsync(mission.LineageId!).ConfigureAwait(false))!.Final, "still open");
            await client.Missions.DeleteAsync(mission.Id).ConfigureAwait(false);
            await client.Lineages.CloseAsync(mission.LineageId!).ConfigureAwait(false);
            LineageRetrospective stored = (await client.Lineages.GetRetrospectiveAsync(mission.LineageId!).ConfigureAwait(false))!;
            AssertTrue(stored.Final);
            AssertStartsWith("rtp_", stored.Id);
            AssertEqual(1L, stored.Missions);
            AssertEqual(stored.Id, (await client.Lineages.GetRetrospectiveAsync(mission.LineageId!).ConfigureAwait(false))!.Id, "stored, not counted again");
            using ArmadaSocket socket = await ConnectAsync(fx, admin.BearerToken).ConfigureAwait(false);
            AssertEqual(stored.Id, (await socket.CommandAsync<LineageRetrospective>("get_lineage_retrospective", new ArmadaSocketCommand(mission.LineageId!)).ConfigureAwait(false))?.Id);
            await ExpectAsync(404, null, () => other.Lineages.GetRetrospectiveAsync(mission.LineageId!)).ConfigureAwait(false);
        }

        private static async Task<Budget> SendAsync(HttpClient client, BudgetRequest request, int status)
        {
            using HttpResponseMessage response = await client.PostAsync("/api/v1/budgets", JsonHelper.ToJsonContent(request)).ConfigureAwait(false);
            AssertEqual(status, (int)response.StatusCode, await response.Content.ReadAsStringAsync().ConfigureAwait(false));
            return await JsonHelper.DeserializeAsync<Budget>(response).ConfigureAwait(false);
        }

        private static ArmadaClient Client(E2EServerFixture fx, string token)
        {
            return new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = token });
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
