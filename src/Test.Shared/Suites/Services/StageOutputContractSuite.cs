namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The one output contract source (RS-6.1): every generated contract matches the parser that reads it. The Architect
    /// example parses as a valid v4 plan, every Judge verdict line parses to its verdict, every result contract ends with
    /// the line the completion check reads, and no contract shows a marker in backticks.
    /// </summary>
    public sealed class StageOutputContractSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.StageOutputContract";

        private static readonly string[] _ResultEmployees = new[]
        {
            LegacyPersonaDuties.Worker, LegacyPersonaDuties.TestEngineer, LegacyPersonaDuties.Linter, LegacyPersonaDuties.ProductManager, LegacyPersonaDuties.UsabilityEngineer
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("architect_example_parses_as_a_valid_v4_plan", "The Architect contract's example is a complete plan the real parser accepts", TestTags.Positive, () =>
            {
                string contract = StageOutputContract.For(DutyEnum.Plan);
                AssertEqual(1, StageOutputContract.CountContracts(contract), "one heading");
                AssertTrue(ArchitectPlanParser.TryParse(contract, out ArchitectPlan? plan, out string? error), "the contract parses: " + error);
                AssertEqual(StageOutputContract.PlanContractVersion, plan!.ContractVersion, "contract version");
                AssertEqual(2, plan.Missions.Count, "two slices");
                AssertEqual("integration", plan.Missions.Last().Kind, "the last slice is integration");
                AssertTrue(plan.Missions.Last().WaitForOtherMissions, "the integration slice waits");
                AssertEqual(0, plan.Warnings.Count, "no warnings: " + String.Join("; ", plan.Warnings));
            }));

            cases.Add(Case("single_slice_plan_needs_no_integration", "A one-slice plan is valid without an integration slice; a lone integration slice, or two slices ending in another kind, is rejected", TestTags.Negative, () =>
            {
                AssertTrue(ArchitectPlanParser.TryParse(StageOutputContract.For(DutyEnum.Plan), out ArchitectPlan? example, out string? _));
                ArchitectPlan single = Reparse(example!);
                single.Missions.RemoveAt(1);
                AssertTrue(ArchitectPlanParser.TryParse(Fence(single), out ArchitectPlan? parsed, out string? singleError), "one implementation slice is a complete plan: " + singleError);
                AssertEqual(1, parsed!.Missions.Count);

                ArchitectPlan loneIntegration = Reparse(example!);
                loneIntegration.Missions.RemoveAt(0);
                loneIntegration.Missions[0].AcceptanceCriteria = Reparse(example!).Missions[0].AcceptanceCriteria;
                loneIntegration.Missions[0].DecisionIndexes = new List<int> { 1 };
                AssertFalse(ArchitectPlanParser.TryParse(Fence(loneIntegration), out ArchitectPlan? _, out string? loneError), "a lone integration slice has nothing to integrate");
                AssertContains("nothing to integrate", loneError ?? "");

                ArchitectPlan twoImplementations = Reparse(example!);
                twoImplementations.Missions[1].Kind = "implementation";
                twoImplementations.Missions[1].WaitForOtherMissions = false;
                AssertFalse(ArchitectPlanParser.TryParse(Fence(twoImplementations), out ArchitectPlan? _, out string? twoError), "two slices still need a final integration slice");
                AssertContains("last mission must be integration", twoError ?? "");
            }));

            cases.Add(Case("sections_written_as_text", "Required sections are found as headings, bold names and names with a colon, and need text of their own; a sentence, a code block or the summary is none", TestTags.Negative, () =>
            {
                string line = "\n" + StageOutputContract.ResultCompleteLine + "\nDone.";
                foreach (string complete in new[]
                {
                    "## Commands Run\n### Push\ndocker push\n## Outcome\nPushed.\n## Verification\nRead back.\n## Residual Risks\nNone.",
                    "**Commands Run**\r\n```\n# docker push\n```\r\n**Outcome:** Pushed.\r\n**Verification**: Read back.\r\n__Residual Risks__\r\n- None.",
                    "1. Commands Run: docker push\n2. Outcome: Pushed.\n3. Verification: Read back.\n4. Residual Risks: None.",
                    "- ## COMMANDS RUN\ndocker push\n- ## Outcome\nPushed.\n**## Verification**\nRead back.\nResidual Risks\nNone."
                })
                    AssertEqual("", String.Join("|", StageOutputContract.MissingSections(complete + line, DutyEnum.Operate)), complete);

                AssertEqual("Commands Run|Outcome|Verification|Residual Risks", String.Join("|", StageOutputContract.MissingSections(null, DutyEnum.Operate)), "no output");
                string quoted = "```\n## Commands Run\nx\n## Outcome\nx\n## Verification\nx\n## Residual Risks\nx\n```";
                AssertEqual(4, StageOutputContract.MissingSections(quoted + line, DutyEnum.Operate).Count, "a quoted template is no result");
                string prose = "## Commands Run\ndocker push\nOutcome was good.\nVerification was skipped.\n## Residual Risks";
                AssertEqual("Outcome|Verification|Residual Risks", String.Join("|", StageOutputContract.MissingSections(prose + line, DutyEnum.Operate)), "sentences open no section, and the summary fills none");
                AssertEqual("Commands Run", String.Join("|", StageOutputContract.MissingSections("## Commands Run\n## Notes\nx\n## Outcome\nx\n## Verification\nx\n## Residual Risks\nx", DutyEnum.Operate)), "text of another section");
                AssertEqual(0, StageOutputContract.MissingSections("Done.", DutyEnum.Build).Count, "Build requires none");
            }));

            cases.Add(Case("empty_integration_of_one_slice_is_dropped", "Fan-out drops an integration slice that follows a single slice and owns no files, and keeps one that owns files or follows two slices", TestTags.Positive, () =>
            {
                AssertTrue(ArchitectPlanParser.TryParse(StageOutputContract.For(DutyEnum.Plan), out ArchitectPlan? example, out string? _));
                ArchitectPlan owning = Reparse(example!);
                AssertFalse(ArchitectFanOutService.IsEmptyIntegrationOfOneSlice(owning.Missions), "the example's integration slice owns CHANGELOG.md and does real work");
                ArchitectPlan empty = Reparse(example!);
                empty.Missions[1].OwnedPaths = new List<string>();
                AssertTrue(ArchitectFanOutService.IsEmptyIntegrationOfOneSlice(empty.Missions), "one slice plus an integration slice that changes nothing");
                ArchitectPlan three = Reparse(example!);
                three.Missions.Insert(0, Reparse(example!).Missions[0]);
                three.Missions[2].OwnedPaths = new List<string>();
                AssertFalse(ArchitectFanOutService.IsEmptyIntegrationOfOneSlice(three.Missions), "with two slices there is something to integrate");
            }));

            cases.Add(Case("architect_field_table_covers_the_model", "The field table lists every prompted model field, and the example writes every one except the optional choices", TestTags.Positive, () =>
            {
                string contract = StageOutputContract.For(DutyEnum.Plan);
                string example = StageOutputContract.ArchitectPlanExample();
                IReadOnlyList<string> paths = StageOutputContract.PlanFieldPaths();
                AssertTrue(paths.Contains("missions[].ownedPaths"), "nested fields are listed");
                AssertTrue(paths.Contains("missions[].acceptanceCriteria[].negativeCases"), "criterion fields are listed");
                foreach (string hidden in StageOutputContract.PlanFieldsNotPrompted)
                {
                    AssertFalse(paths.Contains(hidden), hidden + " is not prompted");
                    string name = hidden.Substring(hidden.LastIndexOf('.') + 1);
                    AssertFalse(example.Contains("\"" + name + "\"", StringComparison.Ordinal), hidden + " is not in the example");
                }
                foreach (string path in paths)
                {
                    AssertContains("| " + path + " |", contract, path + " has a table row");
                    string name = path.Substring(path.LastIndexOf('.') + 1).Replace("[]", String.Empty);
                    // Naming an employee, a captain or a tier in the example would lead planners to copy it.
                    if (name == "branchStrategy" || name == "employee" || name == "captainTarget" || name == "tier" || name == "verifier") continue;
                    AssertContains("\"" + name + "\"", example, path + " appears in the example");
                }
            }));

            cases.Add(Case("judge_verdict_lines_parse_to_their_verdicts", "Every verdict line the Judge contract lists parses to that verdict, and every verdict except None is listed", TestTags.Positive, () =>
            {
                string contract = StageOutputContract.For(DutyEnum.Judge);
                List<JudgeVerdictEnum> all = Enum.GetValues(typeof(JudgeVerdictEnum)).Cast<JudgeVerdictEnum>().Where(v => v != JudgeVerdictEnum.None).ToList();
                AssertEqual(String.Join(",", all), String.Join(",", StageOutputContract.AcceptedVerdicts), "accepted verdicts follow the enum");
                foreach (JudgeVerdictEnum verdict in all)
                {
                    string line = StageOutputContract.VerdictLine(verdict);
                    AssertContains("\n" + line + "\n", contract, verdict + " is a standalone line");
                    AssertEqual(verdict, JudgeVerdictParser.ParseLine(line), verdict + " parses");
                    AssertEqual(line, ContractRepair.CanonicalVerdictLine(verdict), verdict + " repair writes the same line");
                    AssertEqual(verdict, JudgeVerdictParser.Parse("## Verdict\nok\n" + line), verdict + " parses as the last line of an output");
                }
                AssertEqual("NEEDS_REVISION", StageOutputContract.VerdictToken(JudgeVerdictEnum.NeedsRevision), "underscored token");
                AssertEqual("SPEC_CONFLICT", StageOutputContract.VerdictToken(JudgeVerdictEnum.SpecConflict), "underscored token");
                foreach (string section in StageOutputContract.RequiredSections(DutyEnum.Judge))
                    AssertContains("- ## " + section + "\n", contract, section + " section");
                AssertContains(JudgeContract.AffectedCaseSection, contract, "affected case rule");
                AssertContains(JudgeContract.SpecConflictSection, contract, "spec conflict rule");
                AssertFalse(contract.Contains(StageOutputContract.ResultMarker, StringComparison.Ordinal), "a Judge never reports a result line");
            }));

            cases.Add(Case("none_verdict_has_no_line", "None and undefined verdicts have no canonical line", TestTags.Negative, () =>
            {
                AssertThrows<ArgumentOutOfRangeException>(() => StageOutputContract.VerdictLine(JudgeVerdictEnum.None), "None");
                AssertThrows<ArgumentOutOfRangeException>(() => ContractRepair.CanonicalVerdictLine(JudgeVerdictEnum.None), "repair None");
                AssertThrows<ArgumentOutOfRangeException>(() => StageOutputContract.VerdictToken((JudgeVerdictEnum)99), "undefined");
            }));

            cases.Add(Case("result_contracts_end_with_the_completion_line", "Every result contract ends with the standalone completion line the completion check reads, after its sections", TestTags.Positive, () =>
            {
                foreach (string employee in _ResultEmployees)
                {
                    string contract = StageOutputContract.For(DutyResolver.OfName(employee));
                    AssertEqual(1, StageOutputContract.CountContracts(contract), employee + " one heading");
                    AssertTrue(contract.EndsWith("\n" + StageOutputContract.ResultCompleteLine + "\n", StringComparison.Ordinal), employee + " ends with the completion line");
                    AssertTrue(CaptainBlockedContract.HasResultLine(contract), employee + " completion line is read by the completion check");
                    AssertFalse(contract.Contains(StageOutputContract.VerdictMarker, StringComparison.Ordinal), employee + " has no verdict line");
                    foreach (string section in StageOutputContract.RequiredSections(DutyResolver.OfName(employee)))
                        AssertContains("- ## " + section + "\n", contract, employee + " " + section);
                }
                AssertContains(VerifierContract.BlockedMarker, StageOutputContract.For(DutyEnum.Test), "verifiers may block");
                AssertFalse(StageOutputContract.For(DutyEnum.Build).Contains(VerifierContract.BlockedMarker, StringComparison.Ordinal), "the Worker is not a verifier");
                AssertEqual(String.Empty, StageOutputContract.For(DutyEnum.Record), "the Recorder has no contract");
                AssertEqual(String.Empty, StageOutputContract.For(DutyEnum.General), "an unknown employee has no contract");
            }));

            cases.Add(Case("contracts_show_markers_plainly", "No contract or role summary shows a marker in backticks or uses an em dash", TestTags.Negative, () =>
            {
                foreach (string employee in _ResultEmployees.Concat(new[] { LegacyPersonaDuties.Judge, LegacyPersonaDuties.Architect }))
                {
                    foreach (string text in new[] { StageOutputContract.For(DutyResolver.OfName(employee)), StageOutputContract.RoleSummary(DutyResolver.OfName(employee)) })
                    {
                        AssertFalse(text.Contains("`[ARMADA:", StringComparison.Ordinal), employee + " marker in backticks");
                        AssertFalse(text.Contains("\u2014", StringComparison.Ordinal), employee + " em dash");
                    }
                }
            }));

            cases.Add(Case("append_states_the_contract_once", "Appending adds the contract after the prompt once, and leaves an employee without one unchanged", TestTags.Positive, () =>
            {
                string prompt = StageOutputContract.AppendTo(DutyEnum.Build, "You are a worker.\n\n");
                AssertEqual("You are a worker.\n\n" + StageOutputContract.For(DutyEnum.Build), prompt, "contract after one blank line");
                AssertEqual(StageOutputContract.For(DutyEnum.Judge), StageOutputContract.AppendTo(DutyEnum.Judge, null), "an empty prompt is the contract");
                AssertEqual("notes", StageOutputContract.AppendTo(DutyEnum.Record, "notes"), "the Recorder prompt is unchanged");
                AssertEqual(0, StageOutputContract.CountContracts(null), "null text");
            }));

            cases.Add(Case("dotnet_validation_advice_comes_from_the_workflow_profile", "The .NET restore advice comes from an active .NET workflow profile, not from any employee contract", TestTags.Positive, () =>
            {
                WorkflowProfile dotnet = new WorkflowProfile { SourceTemplate = WorkflowProfileTemplates.DotNet, Active = true };
                WorkflowProfile hinted = new WorkflowProfile { SourceTemplate = "custom", LanguageHints = new List<string> { ".NET" }, Active = true };
                WorkflowProfile inactive = new WorkflowProfile { SourceTemplate = WorkflowProfileTemplates.DotNet, Active = false };
                WorkflowProfile node = new WorkflowProfile { SourceTemplate = WorkflowProfileTemplates.Node, Active = true };
                AssertEqual(WorkflowProfileTemplates.DotNetValidationGuidance, WorkflowProfileTemplates.ValidationGuidance(new[] { dotnet }), "template key");
                AssertEqual(WorkflowProfileTemplates.DotNetValidationGuidance, WorkflowProfileTemplates.ValidationGuidance(new[] { hinted }), "language hint");
                AssertEqual(String.Empty, WorkflowProfileTemplates.ValidationGuidance(new[] { inactive, node }), "inactive or other toolchains");
                AssertEqual(String.Empty, WorkflowProfileTemplates.ValidationGuidance(null), "no profiles");
                foreach (string employee in _ResultEmployees.Concat(new[] { LegacyPersonaDuties.Judge, LegacyPersonaDuties.Architect }))
                    AssertFalse(StageOutputContract.For(DutyResolver.OfName(employee)).Contains("--no-restore", StringComparison.Ordinal), employee + " contract is toolchain neutral");
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Stage Output Contract",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static ArchitectPlan Reparse(ArchitectPlan plan)
        {
            return System.Text.Json.JsonSerializer.Deserialize<ArchitectPlan>(System.Text.Json.JsonSerializer.Serialize(plan, _PlanJson), _PlanJson)!;
        }

        private static string Fence(ArchitectPlan plan)
        {
            return "```armada-plan\n" + System.Text.Json.JsonSerializer.Serialize(plan, _PlanJson) + "\n```";
        }

        private static readonly System.Text.Json.JsonSerializerOptions _PlanJson = new System.Text.Json.JsonSerializerOptions
        {
            PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Action body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => { body(); return Task.CompletedTask; },
                tags: new List<string> { tag });
        }

        #endregion
    }
}
