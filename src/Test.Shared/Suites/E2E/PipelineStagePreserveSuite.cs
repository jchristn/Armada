namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A pipeline update that resends the stages without a member (for example the Pipelines list saving only the employee
    /// order) keeps each stage's stored description, captain target and review settings on REST, MCP and WebSocket. A sent
    /// member always wins, an explicit null CaptainTarget clears it, and a stage whose employee changed inherits nothing.
    /// </summary>
    public sealed class PipelineStagePreserveSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.PipelineStagePreserve";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            foreach (string surface in new[] { "rest", "mcp", "websocket" })
            {
                string current = surface;
                cases.Add(new TestCaseDescriptor(SuiteId, "omitted_stage_members_kept_" + current,
                    "A " + current + " pipeline update that omits stage descriptions, targets and review settings keeps the stored values",
                    async (CancellationToken ct) => await OmittedKeptAsync(current).ConfigureAwait(false),
                    new List<string> { TestTags.EndToEnd }));
            }

            cases.Add(new TestCaseDescriptor(SuiteId, "sent_members_win_and_employee_change_inherits_nothing",
                "Over REST a sent description wins, an explicit null CaptainTarget clears the target, and a stage with another employee inherits nothing",
                async (CancellationToken ct) => await SentWinsAsync().ConfigureAwait(false),
                new List<string> { TestTags.EndToEnd }));

            cases.Add(new TestCaseDescriptor(SuiteId, "merge_matches_by_id_order_and_position",
                "PipelineStageMerge matches by id, then order, then position, and only for the same employee",
                (CancellationToken ct) => { MergeUnit(); return Task.CompletedTask; },
                new List<string> { TestTags.Positive }));

            return new TestSuiteDescriptor(SuiteId, "Pipeline updates keep omitted stage members", cases);
        }

        private static async Task OmittedKeptAsync(string surface)
        {
            using SecurityTestServer fx = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false);
            await fx.StartAsync().ConfigureAwait(false);
            string name = "preserve-" + surface + "-" + Guid.NewGuid().ToString("N").Substring(0, 6);
            await CreateAsync(fx, name).ConfigureAwait(false);

            switch (surface)
            {
                case "rest":
                {
                    using HttpClient rest = fx.CreateRestClient(true);
                    object body = new { Stages = new object[] { new { Order = 1, EmployeeName = "Worker" }, new { Order = 2, EmployeeName = "Judge" } } };
                    using HttpResponseMessage put = await rest.PutAsync("/api/v1/pipelines/" + name, JsonHelper.ToJsonContent(body)).ConfigureAwait(false);
                    AssertStatusCode(HttpStatusCode.OK, put, "REST update");
                    break;
                }
                case "mcp":
                {
                    using HttpClient mcp = fx.CreateMcpClient(true);
                    string text = await McpTestCalls.CallToolAsync(mcp, "update_pipeline", new { name = name, stages = new object[] { new { employeeName = "Worker" }, new { employeeName = "Judge" } } }).ConfigureAwait(false);
                    AssertFalse(text.Contains("\"errorCode\"", StringComparison.OrdinalIgnoreCase), "MCP update: " + text);
                    break;
                }
                default:
                {
                    Uri rest = new Uri(fx.BaseUrl);
                    using WebSocketTestClient ws = await WebSocketTestClient.ConnectAsync(rest.Port, null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + fx.AdminToken }).ConfigureAwait(false);
                    await ws.SendAsync(new { Route = "command", action = "update_pipeline", id = name, data = new { Stages = new object[] { new { Order = 1, EmployeeName = "Worker" }, new { Order = 2, EmployeeName = "Judge" } } } }).ConfigureAwait(false);
                    string? reply = await ws.WaitForAsync(m => m.Contains("\"update_pipeline\"") && (m.Contains("command.result") || m.Contains("command.error"))).ConfigureAwait(false);
                    AssertNotNull(reply, "WebSocket reply");
                    AssertContains("command.result", reply!, "WebSocket update succeeded");
                    break;
                }
            }

            Pipeline after = await ReadAsync(fx, name).ConfigureAwait(false);
            // Sent under their old names, stored under the names the built-in employees have now.
            PipelineStage worker = after.Stages.Single(s => s.EmployeeName == "Software Engineer");
            PipelineStage judge = after.Stages.Single(s => s.EmployeeName == "Code Reviewer");
            AssertEqual("Write the change", worker.Description, surface + ": the Worker description is kept");
            AssertNotNull(worker.CaptainTarget, surface + ": the Worker target is kept");
            AssertEqual(CaptainTargetKindEnum.Runtime, worker.CaptainTarget!.Kind, surface + ": target kind");
            AssertEqual("Review the change", judge.Description, surface + ": the Judge description is kept");
            AssertTrue(judge.RequiresReview, surface + ": the Judge review flag is kept");
            AssertEqual(ReviewDenyActionEnum.FailPipeline, judge.ReviewDenyAction, surface + ": the deny action is kept");
        }

        private static async Task SentWinsAsync()
        {
            using SecurityTestServer fx = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false);
            await fx.StartAsync().ConfigureAwait(false);
            string name = "preserve-sent-" + Guid.NewGuid().ToString("N").Substring(0, 6);
            await CreateAsync(fx, name).ConfigureAwait(false);
            using HttpClient rest = fx.CreateRestClient(true);
            string body = "{\"Stages\":[{\"Order\":1,\"EmployeeName\":\"Worker\",\"Description\":\"New words\",\"CaptainTarget\":null},{\"Order\":2,\"EmployeeName\":\"Architect\"}]}";
            using HttpResponseMessage put = await rest.PutAsync("/api/v1/pipelines/" + name, new StringContent(body, System.Text.Encoding.UTF8, "application/json")).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.OK, put, "REST update");
            Pipeline after = await ReadAsync(fx, name).ConfigureAwait(false);
            PipelineStage worker = after.Stages.Single(s => s.Order == 1);
            PipelineStage second = after.Stages.Single(s => s.Order == 2);
            AssertEqual("New words", worker.Description, "a sent description wins");
            AssertNull(worker.CaptainTarget, "an explicit null target clears it");
            AssertEqual("Principal Architect", second.EmployeeName);
            AssertNull(second.Description, "a stage with another employee inherits no description");
            AssertFalse(second.RequiresReview, "nor the review flag");
        }

        private static void MergeUnit()
        {
            PipelineStage storedWorker = new PipelineStage(1, "Worker") { Description = "w" };
            PipelineStage storedJudge = new PipelineStage(2, "Judge") { Description = "j", RequiresReview = true };
            List<PipelineStage> stored = new List<PipelineStage> { storedJudge, storedWorker };

            List<PipelineStage> swapped = new List<PipelineStage> { new PipelineStage(1, "Judge"), new PipelineStage(2, "Worker") };
            List<PipelineStageFieldPresence> byId = new List<PipelineStageFieldPresence> { new PipelineStageFieldPresence { Id = storedJudge.Id }, new PipelineStageFieldPresence { Id = storedWorker.Id } };
            PipelineStageMerge.PreserveOmitted(stored, swapped, byId);
            AssertEqual("j", swapped[0].Description, "matched by id across a reorder");
            AssertTrue(swapped[0].RequiresReview, "review kept by id");
            AssertEqual("w", swapped[1].Description);

            List<PipelineStage> positional = new List<PipelineStage> { new PipelineStage(1, "Worker"), new PipelineStage(2, "Judge") };
            PipelineStageMerge.PreserveOmitted(stored, positional, new List<PipelineStageFieldPresence> { new PipelineStageFieldPresence(), new PipelineStageFieldPresence() });
            AssertEqual("w", positional[0].Description, "matched by position");
            AssertEqual("j", positional[1].Description);

            List<PipelineStage> reordered = new List<PipelineStage> { new PipelineStage(1, "Judge") };
            PipelineStageMerge.PreserveOmitted(stored, reordered, new List<PipelineStageFieldPresence> { new PipelineStageFieldPresence() });
            AssertNull(reordered[0].Description, "a position whose employee changed inherits nothing");

            List<PipelineStage> unknown = new List<PipelineStage> { new PipelineStage(1, "Worker") };
            PipelineStageMerge.PreserveOmitted(stored, unknown, null);
            AssertNull(unknown[0].Description, "without presence nothing is merged");

            PipelineStagesPresence parsed = JsonHelper.Deserialize<PipelineStagesPresence>("{\"Stages\":[{\"EmployeeName\":\"Worker\",\"CaptainTarget\":null}]}");
            AssertTrue(parsed.Stages![0].CaptainTargetSent, "an explicit null counts as sent");
            AssertFalse(parsed.Stages[0].DescriptionSent, "an omitted member does not");
        }

        private static async Task CreateAsync(SecurityTestServer fx, string name)
        {
            using HttpClient rest = fx.CreateRestClient(true);
            object body = new
            {
                Name = name,
                Stages = new object[]
                {
                    new { Order = 1, EmployeeName = "Worker", Description = "Write the change", CaptainTarget = new { Kind = "Runtime", Runtime = "ClaudeCode" } },
                    new { Order = 2, EmployeeName = "Judge", Description = "Review the change", RequiresReview = true, ReviewDenyAction = "FailPipeline" }
                }
            };
            using HttpResponseMessage created = await rest.PostAsync("/api/v1/pipelines", JsonHelper.ToJsonContent(body)).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.Created, created, "create the pipeline: " + await created.Content.ReadAsStringAsync().ConfigureAwait(false));
        }

        private static async Task<Pipeline> ReadAsync(SecurityTestServer fx, string name)
        {
            using HttpClient rest = fx.CreateRestClient(true);
            using HttpResponseMessage got = await rest.GetAsync("/api/v1/pipelines/" + name).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.OK, got, "read the pipeline");
            return await JsonHelper.DeserializeAsync<Pipeline>(got).ConfigureAwait(false);
        }
    }
}
