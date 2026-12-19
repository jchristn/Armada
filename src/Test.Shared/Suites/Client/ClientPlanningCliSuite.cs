namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Tui;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The Phase 6 CLI commands as a person reads them in a terminal of 80 columns (AG-6.32): plans, sizes, artifacts, tool
    /// servers and scratch workspaces. Output is written to ARMADA_TUI_UX_DIR when it is set.
    /// </summary>
    public sealed class ClientPlanningCliSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.PlanningCli";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(Suite, "CLI plans, artifacts, tool servers and scratch workspaces", new List<TestCaseDescriptor>
            {
                Case("lists", "Every list fits 80 columns and keeps each ID whole", ListsAsync),
                Case("empty", "An empty list says so and how to fill it", EmptyAsync),
                Case("plan", "A plan says in words who does each slice and whether it fits", PlanAsync),
                Case("pipelines", "Suggestions and objections read as sentences", PipelinesAsync)
            });
        }

        private static async Task ListsAsync()
        {
            // Ids as long as real ones: they have to stay on one line to be copied.
            StubHttpHandler stub = TuiPlanningFixtures.Server();
            Artifact artifact = TuiPlanningFixtures.Report();
            artifact.Id = "atf_mju2k9x1q8z7w6v5u4t3s2r1";
            artifact.Name = "Comparison of the two offers for the office move, with the totals.md";
            stub.Page("/api/v1/artifacts/enumerate", "[" + ArmadaJson.Serialize(artifact) + "]");
            ToolServer tool = TuiPlanningFixtures.Tickets();
            tool.Id = "tsv_mju2k9x1q8z7w6v5u4t3s2r1";
            stub.Page("/api/v1/tool-servers/enumerate", "[" + ArmadaJson.Serialize(tool) + "]");
            ScratchWorkspace workspace = TuiPlanningFixtures.Scratch();
            workspace.Id = "swk_mju2k9x1q8z7w6v5u4t3s2r1";
            workspace.MissionId = "msn_mju2k9x1q8z7w6v5u4t3s2r1";
            stub.Page("/api/v1/scratch-workspaces/enumerate", "[" + ArmadaJson.Serialize(workspace) + "]");
            using HelmStubServer server = new HelmStubServer(stub);
            AssertContains(artifact.Id, await server.FitsAsync("artifacts", "artifact", "list").ConfigureAwait(false));
            string tools = await server.FitsAsync("toolservers", "toolserver", "list").ConfigureAwait(false);
            AssertContains(tool.Id, tools);
            string scratch = await server.FitsAsync("scratch", "scratch", "list").ConfigureAwait(false);
            AssertContains(workspace.Id, scratch);
            AssertContains(workspace.MissionId, scratch);
            await server.FitsAsync("scratch-show", "scratch", "show", "swk_1").ConfigureAwait(false);
            await server.FitsAsync("envelope", "employee", "envelope", "show", "emp_eng").ConfigureAwait(false);
            await server.FitsAsync("probe", "toolserver", "probe", "tsv_docs").ConfigureAwait(false);
        }

        private static async Task EmptyAsync()
        {
            StubHttpHandler stub = TuiPlanningFixtures.Server();
            foreach (string kind in new[] { "artifacts", "tool-servers", "scratch-workspaces" }) stub.Page("/api/v1/" + kind + "/enumerate", "[]");
            using HelmStubServer server = new HelmStubServer(stub);
            foreach (string command in new[] { "artifact", "toolserver", "scratch" })
                AssertTrue((await server.FitsAsync("empty-" + command, command, "list").ConfigureAwait(false)).Trim().Length > 20, command + " says what an empty list means");
        }

        private static async Task PlanAsync()
        {
            StubHttpHandler stub = TuiPlanningFixtures.Server();
            stub.Json("POST", "/api/v1/plans/fit/preview", ArmadaJson.Serialize(TuiPlanningFixtures.Plan()));
            using HelmStubServer server = new HelmStubServer(stub);
            string path = Path.Combine(Path.GetTempPath(), "armada-plan-" + Guid.NewGuid().ToString("N") + ".json");
            await File.WriteAllTextAsync(path, "{\"contractVersion\":5,\"missions\":[{\"title\":\"Add the export button\",\"description\":\"d\",\"estimate\":{\"files\":2,\"steps\":8}}]}").ConfigureAwait(false);
            try
            {
                HelmCliRun run = await server.RunAsync("plan-fit", "plan", "fit", path, "--vessel", "vsl_1").ConfigureAwait(false);
                AssertEqual(1, run.ExitCode, "it does not fit");
                string said = String.Join(" ", run.Output.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
                AssertContains("Slice 3: No captain can take it; Small one: is Economy and the slice asks for Premium", said);
                AssertFalse(said.Contains("NoCandidate", StringComparison.Ordinal), "words, not enum names");
                foreach (string line in run.Output.Split('\n')) AssertTrue(line.TrimEnd().Length <= 80, "over 80 columns: " + line);
            }
            finally
            {
                File.Delete(path);
            }
        }

        private static async Task PipelinesAsync()
        {
            StubHttpHandler stub = TuiPlanningFixtures.Server();
            stub.Json("POST", "/api/v1/pipelines/suggest", ArmadaJson.Serialize(new PipelineSuggestions { Suggestions = new List<PipelineSuggestion> { new PipelineSuggestion { PipelineId = "ppl_old", PipelineName = "Reviewed by two people and a security check", SimilarVoyages = 4, SimilarCompleted = 3, Reason = "3 of 4 similar voyages completed with it, and all of them needed only one review round." } } }));
            stub.Json("POST", "/api/v1/pipelines/compose", ArmadaJson.Serialize(new PipelineComposition { Findings = new List<PipelineCompositionFinding> { new PipelineCompositionFinding { Rule = PipelineCompositionRuleEnum.NoVerifierBeforeLanding, StageOrder = 1, Message = "Stage 1 (Build) lands work that no verifying stage by another employee has checked. Add a Judge stage after it." } } }));
            using HelmStubServer server = new HelmStubServer(stub);
            AssertContains("Reviewed by two people", await server.FitsAsync("suggest", "pipeline", "suggest", "Add retry to the parser").ConfigureAwait(false));
            HelmCliRun run = await server.RunAsync("compose", "pipeline", "compose", "--stage", "Build", "--preview").ConfigureAwait(false);
            AssertContains("Add a Judge stage", String.Join(" ", (run.Output + run.StandardError).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)));
            foreach (string line in run.Output.Split('\n')) AssertTrue(line.TrimEnd().Length <= 80, "over 80 columns: " + line);
        }

        private static TestCaseDescriptor Case(string id, string name, Func<Task> body)
        {
            return new TestCaseDescriptor(Suite, id, name, _ => body(), tags: new[] { TestTags.Positive });
        }
    }
}
