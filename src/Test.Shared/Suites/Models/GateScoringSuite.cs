namespace Test.Shared.Suites.Models
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Gate;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The acceptance gate's scoring (archive/V1_5_0_RELIABILITY_SIMPLICITY_PLAN.md RS-1.5): G1 from graded battery tasks, G4 and G5
    /// from repair dispositions, G6 from runtime failure kinds; measures checked elsewhere are NotMeasured, never Pass.
    /// </summary>
    public sealed class GateScoringSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Models.GateScoring";

        /// <summary>
        /// Build the descriptor for the gate scoring suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("thresholds_pass_and_fail", "G1 passes at 99% and fails below; G4 fails on any full rerun; G5 and G6 use their thresholds", () =>
                {
                    GateReport good = new GateReport { Pipelines = new List<GatePipelineResult> { new GatePipelineResult { Pipeline = "Gate-A", Passed = 99, Failed = 1, CouldNotRun = 5 } } };
                    List<GateMeasure> measures = GateRunner.Score(good, new List<StageOutcome>
                    {
                        new StageOutcome { Disposition = StageDispositionEnum.Completed, ContractRepairKind = ContractRepairKindEnum.VerdictNonCanonical, RuntimeFailureKind = RuntimeFailureKindEnum.Clean }
                    });
                    AssertEqual(GateMeasureStatusEnum.Pass, Measure(measures, "G1").Status, "99 of 100 is 99%; could-not-run tasks are excluded");
                    AssertEqual(GateMeasureStatusEnum.Pass, Measure(measures, "G4").Status);
                    AssertEqual(GateMeasureStatusEnum.Pass, Measure(measures, "G5").Status);
                    AssertEqual(GateMeasureStatusEnum.Pass, Measure(measures, "G6").Status, "a clean exit is not a runtime failure");

                    GateReport bad = new GateReport { Pipelines = new List<GatePipelineResult> { new GatePipelineResult { Pipeline = "Gate-D", Passed = 97, Failed = 3 } } };
                    List<StageOutcome> outcomes = new List<StageOutcome>
                    {
                        new StageOutcome { Disposition = StageDispositionEnum.OutputRepair },
                        new StageOutcome { Disposition = StageDispositionEnum.Failed, RuntimeFailureKind = RuntimeFailureKindEnum.Unclassified },
                        new StageOutcome { Disposition = StageDispositionEnum.Relaunched, RuntimeFailureKind = RuntimeFailureKindEnum.Transient }
                    };
                    List<GateMeasure> failing = GateRunner.Score(bad, outcomes);
                    AssertEqual(GateMeasureStatusEnum.Fail, Measure(failing, "G1").Status);
                    AssertEqual(GateMeasureStatusEnum.Fail, Measure(failing, "G4").Status, "one full rerun fails G4");
                    AssertEqual(GateMeasureStatusEnum.Fail, Measure(failing, "G5").Status, "no format failure was repaired in place");
                    AssertEqual(GateMeasureStatusEnum.Fail, Measure(failing, "G6").Status, "one of two runtime failures is unclassified");
                }),
                Case("by_workspace_kind", "Stage attempts are counted for each workspace kind and written to the report", () =>
                {
                    List<GateWorkspaceResult> kinds = GateRunner.ByWorkspace(new List<StageOutcome>
                    {
                        new StageOutcome { WorkspaceKind = WorkspaceKindEnum.Scratch, Disposition = StageDispositionEnum.Failed },
                        new StageOutcome { Disposition = StageDispositionEnum.Completed },
                        new StageOutcome { WorkspaceKind = WorkspaceKindEnum.Scratch, Disposition = StageDispositionEnum.Completed }
                    });
                    AssertEqual("Dock 1/1/0,Scratch 2/1/1", String.Join(",", kinds.Select(k => k.WorkspaceKind + " " + k.Attempts + "/" + k.Completed + "/" + k.Failed)));
                    AssertContains("| Scratch | 2 | 1 | 1 |", GateReportWriter.ToMarkdown(new GateReport { Workspaces = kinds }));
                }),
                Case("example_endpoints_parse", "The example endpoint file reads as the gate reads it and names a model for every open-model role of the reference pipelines", () =>
                {
                    string config = Path.Combine(DashboardSource.RepoRoot(), "benchmarks", "config");
                    GatePresetFile preset = JsonSerializer.Deserialize<GatePresetFile>(File.ReadAllText(Path.Combine(config, "reference-pipelines.json")))!;
                    GateEndpointsFile endpoints = JsonSerializer.Deserialize<GateEndpointsFile>(File.ReadAllText(Path.Combine(config, "gate-endpoints.example.json")))!;
                    foreach (GateRole role in preset.Roles.Where(r => r.Source != null))
                    {
                        bool named = role.Source == "conductor"
                            ? endpoints.Conductor != null && endpoints.Conductor.Models.ContainsKey(role.ModelKey!)
                            : endpoints.OllamaCloud != null && endpoints.OllamaCloud.Models.ContainsKey(role.ModelKey!);
                        AssertTrue(named, role.Name + " (" + role.Source + ", " + role.ModelKey + ") has a model in gate-endpoints.example.json");
                    }
                }),
                Case("unmeasured_are_never_pass", "Measures checked by other suites are NotMeasured and name where they are checked", () =>
                {
                    List<GateMeasure> measures = GateRunner.Score(new GateReport(), new List<StageOutcome>());
                    AssertEqual(12, measures.Count, "G1 to G12");
                    AssertEqual(GateMeasureStatusEnum.NotMeasured, Measure(measures, "G1").Status, "no graded task, no G1");
                    foreach (string id in new[] { "G3", "G7", "G8", "G9", "G10", "G11", "G12" })
                    {
                        GateMeasure measure = Measure(measures, id);
                        AssertEqual(GateMeasureStatusEnum.NotMeasured, measure.Status, id);
                        AssertContains("Measured elsewhere", measure.Detail, id);
                    }
                })
            };

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Gate scoring", cases: cases);
        }

        private static GateMeasure Measure(List<GateMeasure> measures, string id)
        {
            return measures.Single(m => m.Id == id);
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Action body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => { body(); return Task.CompletedTask; },
                tags: new List<string> { TestTags.Positive });
        }
    }
}
