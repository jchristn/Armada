namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Commands;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// <c>armada pipeline compose</c>, <c>armada pipeline suggest</c> and <c>armada mission assignment</c> against a recording
    /// Admiral stub (AG-6.5, AG-6.6).
    /// </summary>
    public sealed class HelmRoutingSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.HelmRouting";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "CLI: composed pipelines, suggestions and assignments", new List<TestCaseDescriptor>
            {
                Case("compose", "compose sends the stages in order and prints the id to dispatch with; a word that is no duty sends nothing", ComposeAsync),
                Case("suggest", "suggest prints the ranking, and says so when there is nothing to suggest", SuggestAsync),
                Case("assignment", "assignment prints the answer, the captains passed over and the record", AssignmentAsync)
            });
        }

        private static async Task ComposeAsync(RecordingAdmiralStub stub)
        {
            AssertNull(PipelineComposeCommand.ParseStage("3"), "a number is not a duty");
            AssertEqual("Backend Builder", PipelineComposeCommand.ParseStage("build:Backend Builder")!.EmployeeName);
            HelmCliRun wrong = await RunAsync(stub, "pipeline", "compose", "--stage", "Sing").ConfigureAwait(false);
            AssertEqual(1, wrong.ExitCode);
            AssertContains("Not a stage: Sing", wrong.StandardError + wrong.Output);
            AssertFalse(stub.Requests().Any(r => r.Method == "POST"), "nothing sent");

            stub.Replies["POST /api/v1/pipelines/compose"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new PipelineComposition { Valid = true, Stored = true, Pipeline = new Pipeline("composed-x") { Id = "ppl_x" } }), 201);
            HelmCliRun run = await RunAsync(stub, "pipeline", "compose", "--stage", "Build", "--stage", "Judge").ConfigureAwait(false);
            AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
            AssertContains("ppl_x", run.Output);
            string body = stub.Requests().Last(r => r.Method == "POST").Body;
            AssertTrue(body.IndexOf("Build", StringComparison.Ordinal) < body.IndexOf("Judge", StringComparison.Ordinal), body);
        }

        private static async Task SuggestAsync(RecordingAdmiralStub stub)
        {
            stub.Replies["POST /api/v1/pipelines/suggest"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new PipelineSuggestions()));
            AssertContains("No pipeline to suggest", (await RunAsync(stub, "pipeline", "suggest", "Parser").ConfigureAwait(false)).Output);
            PipelineSuggestions some = new PipelineSuggestions();
            some.Suggestions.Add(new PipelineSuggestion { PipelineName = "Reviewed", Score = 0.8, Reason = "3 of 3 similar voyages completed." });
            stub.Replies["POST /api/v1/pipelines/suggest"] = StubAdmiralReply.Json(ArmadaJson.Serialize(some));
            HelmCliRun run = await RunAsync(stub, "pipeline", "suggest", "Parser").ConfigureAwait(false);
            AssertContains("Reviewed", run.Output);
            AssertContains("0.80", run.Output);
        }

        private static async Task AssignmentAsync(RecordingAdmiralStub stub)
        {
            MissionAssignmentExplanation answer = new MissionAssignmentExplanation { MissionId = "msn_1", Summary = "Builder (Build) runs this mission on fast.", EmployeeReason = "Builder was named for the work." };
            answer.PassedOver.Add(new AssignmentCandidate { CaptainId = "cpt_slow", CaptainName = "slow [old]", Reason = "AtCapacity" });
            answer.TrackRecord.Add(new FirstPassRate { EmployeeId = "emp_1", Tier = CaptainTierEnum.Economy, Verified = 4, FirstPass = 3 });
            stub.Replies["GET /api/v1/missions/msn_1/assignment"] = StubAdmiralReply.Json(ArmadaJson.Serialize(answer));
            HelmCliRun run = await RunAsync(stub, "mission", "assignment", "msn_1").ConfigureAwait(false);
            AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
            AssertContains("runs this mission on fast", run.Output);
            AssertContains("slow [old]", run.Output);
            AssertContains("(Economy, size unknown): 3 of 4", run.Output);
        }

        private static Task<HelmCliRun> RunAsync(RecordingAdmiralStub stub, params string[] args)
        {
            return HelmCliHarness.RunCapturedAsync(args.Concat(new[] { "--server", stub.BaseUrl, "--token", "routing-token" }).ToArray());
        }

        private static TestCaseDescriptor Case(string id, string name, Func<RecordingAdmiralStub, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using RecordingAdmiralStub stub = new RecordingAdmiralStub();
                await body(stub).ConfigureAwait(false);
            }, tags: new List<string> { TestTags.Positive });
        }
    }
}
