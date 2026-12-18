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
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// compose_pipeline, suggest_pipeline and explain_assignment over REST, the .NET client, the WebSocket and MCP (AG-6.5, AG-6.6).
    /// </summary>
    public sealed class RoutingSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.Routing";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Composed pipelines, suggestions and explained assignments", new List<TestCaseDescriptor>
            {
                Case("rest", "Compose, preview, suggest, save into the catalog and explain over REST", TestTags.Positive, RestAsync),
                Case("socket_and_mcp", "The commands and tools answer over the WebSocket and MCP", TestTags.Positive, SocketAndMcpAsync)
            });
        }

        private static async Task RestAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "routing").ConfigureAwait(false);
            using ArmadaClient client = Client(fx, admin);
            PipelineComposition preview = (await client.Pipelines.ComposeAsync(Request(DutyEnum.Build), true).ConfigureAwait(false))!;
            AssertFalse(preview.Valid, "nothing verifies");
            AssertEqual(PipelineCompositionRuleEnum.NoVerifierBeforeLanding, preview.Findings.Single().Rule);
            await ExpectAsync(400, null, () => client.Pipelines.ComposeAsync(Request(DutyEnum.Build))).ConfigureAwait(false);

            Pipeline composed = (await client.Pipelines.ComposeAsync(Request(DutyEnum.Build, DutyEnum.Judge)).ConfigureAwait(false))!.Pipeline!;
            AssertTrue(composed.IsComposed, "composed");
            string saved = "Saved " + composed.Id;
            Pipeline catalog = (await client.Pipelines.UpdateAsync(composed.Name, new Pipeline(saved)).ConfigureAwait(false))!;
            AssertEqual(saved, catalog.Name);
            AssertFalse(catalog.IsComposed, "a person saved it");
            AssertTrue((await client.Pipelines.SuggestAsync(new PipelineSuggestRequest { Title = "Parser", MaxResults = 50 }).ConfigureAwait(false))!.Suggestions.Any(s => s.PipelineId == composed.Id), "suggested");
            await ExpectAsync(400, null, () => client.Pipelines.SuggestAsync(new PipelineSuggestRequest())).ConfigureAwait(false);
            await ExpectAsync(404, null, () => client.Missions.ExplainAssignmentAsync("msn_missing")).ConfigureAwait(false);
        }

        private static async Task SocketAndMcpAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "routing-ws").ConfigureAwait(false);
            using ArmadaClient client = Client(fx, admin);
            Vessel vessel = (await client.Vessels.CreateAsync(new Vessel("routing-ws", "https://example.com/routing/ws.git")).ConfigureAwait(false))!;
            using ArmadaSocket socket = await ConnectAsync(fx, admin.BearerToken).ConfigureAwait(false);
            PipelineComposition composed = (await socket.CommandAsync<PipelineComposition>("compose_pipeline", new ArmadaSocketCommand { Data = Request(DutyEnum.Build, DutyEnum.Judge) }).ConfigureAwait(false))!;
            AssertTrue(composed.Stored, "stored");
            AssertTrue((await socket.CommandAsync<PipelineSuggestions>("suggest_pipeline", new ArmadaSocketCommand { Data = new PipelineSuggestRequest { Title = "Parser" } }).ConfigureAwait(false))!.Suggestions.All(s => s.PipelineId != composed.Pipeline!.Id), "a composed pipeline is not suggested");
            Mission mission = (await socket.CommandAsync<Mission>("create_mission", new ArmadaSocketCommand { Data = new Mission("explain", "why") { VesselId = vessel.Id } }).ConfigureAwait(false))!;
            MissionAssignmentExplanation answer = (await socket.CommandAsync<MissionAssignmentExplanation>("explain_assignment", new ArmadaSocketCommand(mission.Id)).ConfigureAwait(false))!;
            AssertEqual(mission.Id, answer.MissionId);
            AssertEqual(DutyEnum.Build, answer.Duty);

            using HttpClient mcp = new HttpClient { BaseAddress = fx.McpClient.BaseAddress };
            mcp.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin.BearerToken);
            AssertContains(mission.Id, await CallAsync(mcp, "explain_assignment", new { missionId = mission.Id }).ConfigureAwait(false));
            AssertContains("not found", await CallAsync(mcp, "explain_assignment", new { missionId = "msn_missing" }).ConfigureAwait(false));
            AssertContains("NoVerifierBeforeLanding", await CallAsync(mcp, "compose_pipeline", new { stages = new[] { new { duty = "Build" } }, preview = true }).ConfigureAwait(false));
            AssertContains("composed-", await CallAsync(mcp, "compose_pipeline", new { stages = new[] { new { duty = "Build" }, new { duty = "Judge" } } }).ConfigureAwait(false));
            AssertContains("WindowDays", await CallAsync(mcp, "suggest_pipeline", new { title = "Parser" }).ConfigureAwait(false));
        }

        private static PipelineComposeRequest Request(params DutyEnum[] duties)
        {
            return new PipelineComposeRequest { Stages = duties.Select(d => new PipelineStage { Duty = d }).ToList() };
        }

        private static async Task<string> CallAsync(HttpClient mcp, string tool, object arguments)
        {
            return (await McpTestCalls.CallToolAsync(mcp, tool, arguments).ConfigureAwait(false)).Replace("\\u0022", "\"").Replace("\\\"", "\"");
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

        private static async Task<ArmadaApiException> ExpectAsync(int status, string? code, Func<Task> call)
        {
            try
            {
                await call().ConfigureAwait(false);
            }
            catch (ArmadaApiException ex)
            {
                AssertEqual(status, ex.StatusCode, ex.Method + " " + ex.Path + ": " + ex.Message);
                if (code != null) AssertEqual(code, ex.Code);
                return ex;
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
