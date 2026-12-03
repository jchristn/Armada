namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Descriptors for <see cref="ArchitectPlanParser"/>. Positive cases confirm a fenced armada-plan block
    /// deserializes into a typed plan with dependency indexes and the wait flag; negative cases confirm malformed
    /// JSON, unfenced JSON, echoed placeholder examples, and invalid dependency indexes do not produce a plan or a
    /// dependency.
    /// </summary>
    public sealed class ArchitectPlanParserSuite : IArmadaTestSuite
    {
        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("fenced_plan_is_read", "A fenced armada-plan block deserializes into a typed plan", TestTags.Positive, () =>
            {
                string output =
                    "Plan follows.\n" +
                    "```armada-plan\n" +
                    "{\"missions\":[{\"title\":\"A\",\"description\":\"do a\"},{\"title\":\"B\",\"description\":\"do b\",\"parent\":1},{\"title\":\"C\",\"waitForOtherMissions\":true}]}\n" +
                    "```\n";
                AssertTrue(ArchitectPlanParser.TryParse(output, out ArchitectPlan? plan), "plan found");
                AssertEqual(3, plan!.Missions.Count);
                AssertEqual("A", plan.Missions[0].Title);
                AssertNull(plan.Missions[0].Parent);
                AssertEqual(1, plan.Missions[1].Parent, "parent names an earlier mission");
                AssertTrue(plan.Missions[2].WaitForOtherMissions, "wait flag");
                AssertEqual("C", plan.Missions[2].Description, "a missing description falls back to the title");
            }));

            cases.Add(Case("parse_reports_status_and_error_detail", "Parse returns a status instead of a null error, and a JSON error names the path, line and position", TestTags.Negative, () =>
            {
                AssertEqual(ArchitectPlanParseStatusEnum.NoPlanFound, ArchitectPlanParser.Parse("No plan here.", 5).Status);
                AssertEqual(ArchitectPlanParseStatusEnum.Parsed, ArchitectPlanParser.Parse("~~~armada-plan\n{\"missions\":[{\"title\":\"A\"}]}\n~~~\n", 5).Status, "a tilde fence is a plan block");

                ArchitectPlanParseResult invalid = ArchitectPlanParser.Parse("```armada-plan\n{\"missions\":[{\"title\":\"A\",\n\"parent\":\"x\"}]}\n```\n", 5);
                AssertEqual(ArchitectPlanParseStatusEnum.InvalidJson, invalid.Status);
                AssertContains("$.missions[0].parent", invalid.Error!);
                AssertContains("(line 2, position", invalid.Error!);
                AssertContains("wrong type", invalid.Error!);

                ArchitectPlanParseResult rejected = ArchitectPlanParser.Parse("```armada-plan\n{\"contractVersion\":4,\"missions\":[{\"title\":\"A\",\"description\":\"do a\",\"kind\":\"Implementation\"}]}\n```\n", 5);
                AssertEqual(ArchitectPlanParseStatusEnum.Rejected, rejected.Status, "kind stays case-sensitive (R6)");
                AssertTrue(rejected.Errors.Count > 1, "every contract error is listed in order");
                AssertTrue(rejected.Errors.Count <= ArchitectPlanParseResult.MaxErrors + 1, "the list is capped");
            }));

            cases.Add(Case("error_list_is_capped", "More than the error cap keeps the first errors in order and counts the rest", TestTags.Negative, () =>
            {
                List<string> errors = Enumerable.Range(1, ArchitectPlanParseResult.MaxErrors + 5).Select(i => "e" + i).ToList();
                List<string> capped = ArchitectPlanParseResult.Cap(errors);
                AssertEqual(ArchitectPlanParseResult.MaxErrors + 1, capped.Count);
                AssertEqual("e1", capped[0]);
                AssertEqual("... and 5 more", capped[capped.Count - 1]);
            }));

            cases.Add(Case("last_plan_wins", "When the plan is revised, the last valid block wins", TestTags.Positive, () =>
            {
                string output =
                    "```armada-plan\n{\"missions\":[{\"title\":\"Draft\"}]}\n```\n" +
                    "Revised:\n" +
                    "```ARMADA-PLAN\n{\"missions\":[{\"title\":\"Final\"}]}\n```\n";
                AssertTrue(ArchitectPlanParser.TryParse(output, out ArchitectPlan? plan));
                AssertEqual("Final", plan!.Missions[0].Title);
            }));

            cases.Add(Case("dependency_indexes_survive_dropped_entries", "dependsOn keeps naming the intended mission after untitled or placeholder entries are dropped", TestTags.Positive, () =>
            {
                string output =
                    "```armada-plan\n" +
                    "{\"missions\":[{\"title\":\"<title>\"},{\"title\":\"Core\"},{\"title\":\"\"},{\"title\":\"Backend\",\"parent\":2}]}\n" +
                    "```";
                AssertTrue(ArchitectPlanParser.TryParse(output, out ArchitectPlan? plan));
                AssertEqual(2, plan!.Missions.Count);
                AssertEqual("Core", plan.Missions[0].Title);
                AssertEqual(1, plan.Missions[1].Parent, "original mission 2 (Core) is now mission 1");
            }));

            cases.Add(Case("invalid_dependencies_are_rejected", "An unversioned plan with a self, forward, zero, dropped-mission or too-deep parent is rejected with each mission named (R12)", TestTags.Negative, () =>
            {
                string output =
                    "```armada-plan\n" +
                    "{\"missions\":[{\"title\":\"A\",\"parent\":1},{\"title\":\"B\",\"parent\":3},{\"title\":\"C\",\"parent\":0},{\"title\":\"\"},{\"title\":\"E\",\"parent\":4}]}\n" +
                    "```";
                AssertFalse(ArchitectPlanParser.TryParse(output, out ArchitectPlan? plan, out string? error), "rejected, not flattened");
                AssertNull(plan);
                AssertContains("mission 1: parent cannot refer to the mission itself", error!);
                AssertContains("mission 2: parent must name an earlier mission", error!);
                AssertContains("mission 3: parent must name an earlier mission", error!);
                AssertContains("mission 5: parent 'mission 4 (untitled", error!);

                string deep = "```armada-plan\n{\"missions\":[{\"title\":\"A\"},{\"title\":\"B\",\"parent\":1},{\"title\":\"C\",\"parent\":2}]}\n```";
                AssertFalse(ArchitectPlanParser.TryParse(deep, out _, out string? deepError, 1), "a chain deeper than the limit is rejected, not flattened");
                AssertContains("parent chain is 2 deep; the maximum is 1", deepError!);
                AssertTrue(ArchitectPlanParser.TryParse(deep, out ArchitectPlan? ok, out _, 2), "the same chain within the limit is accepted");
                AssertEqual(2, ok!.Missions[2].Parent);
            }));

            cases.Add(Case("validator_rules_have_typed_codes", "Every dispatch path's hierarchy and ownership rule reports a typed code; overlap rejects only when asked", TestTags.Negative, () =>
            {
                List<PlanNode> nodes = new List<PlanNode>
                {
                    new PlanNode { Key = "a", OwnedPaths = new List<string> { "src/A.cs" } },
                    new PlanNode { Key = "a", ParentKey = "a" },
                    new PlanNode { ParentKey = "missing" },
                    new PlanNode { UnresolvedParent = "Nonexistent mission" },
                    new PlanNode { Parent = 1, DependsOn = 2 },
                    new PlanNode { BranchStrategy = "fork" },
                    new PlanNode { Parent = 1, BranchStrategy = "sideways" }
                };
                PlanValidationResult result = MissionPlanValidator.Validate(nodes, 4, false);
                AssertFalse(result.IsValid);
                List<PlanFindingCodeEnum> codes = result.Errors.Select(e => e.Code).ToList();
                foreach (PlanFindingCodeEnum expected in new[] { PlanFindingCodeEnum.DuplicateKey, PlanFindingCodeEnum.UnknownParentKey, PlanFindingCodeEnum.UnresolvedParent,
                    PlanFindingCodeEnum.DependsOnRemoved, PlanFindingCodeEnum.BranchStrategyNeedsParent, PlanFindingCodeEnum.BranchStrategyInvalid })
                    AssertTrue(codes.Contains(expected), "reports " + expected);
                AssertEqual(2, result.Errors.Single(e => e.Code == PlanFindingCodeEnum.DuplicateKey).Position);

                List<PlanNode> siblings = new List<PlanNode>
                {
                    new PlanNode { OwnedPaths = new List<string> { "src/" } },
                    new PlanNode { OwnedPaths = new List<string> { "src/A.cs" } },
                    new PlanNode { Parent = 1, OwnedPaths = new List<string> { "src/A.cs" } },
                    new PlanNode { Parent = 3 }
                };
                PlanValidationResult warned = MissionPlanValidator.Validate(siblings, 4, false);
                AssertTrue(warned.IsValid, "an overlap only warns by default (R11)");
                AssertTrue(warned.Warnings.Any(w => w.Code == PlanFindingCodeEnum.OwnershipOverlap && w.Message.StartsWith("Missions 1 and 2")), "parallel siblings overlap");
                AssertFalse(warned.Warnings.Any(w => w.Message.StartsWith("Missions 1 and 3")), "a parent and its child may share a path");
                AssertEqual(3, warned.ParentOf(4));
                AssertEqual(2, warned.DepthOf(4));
                AssertFalse(MissionPlanValidator.Validate(siblings, 4, true).IsValid, "contract v4 rejects the overlap");
                AssertFalse(MissionPlanValidator.Validate(siblings, 1, false).IsValid, "depth is checked against the limit");
            }));

            cases.Add(Case("no_plan_without_valid_block", "Malformed JSON, unfenced JSON, other fences, and placeholder-only examples yield no plan", TestTags.Negative, () =>
            {
                AssertFalse(ArchitectPlanParser.TryParse(null, out _));
                AssertFalse(ArchitectPlanParser.TryParse("{\"missions\":[{\"title\":\"A\"}]}", out _), "unfenced JSON");
                AssertFalse(ArchitectPlanParser.TryParse("```json\n{\"missions\":[{\"title\":\"A\"}]}\n```", out _), "other info string");
                AssertFalse(ArchitectPlanParser.TryParse("```armada-plan\n{\"missions\":[{\"title\":\"A\",\"dependsOn\":\"Mission 1\"}]}\n```", out _), "a removed dependsOn with a non-number value is still rejected");
                AssertFalse(ArchitectPlanParser.TryParse("```armada-plan\nnot json\n```", out _), "malformed");
                AssertFalse(ArchitectPlanParser.TryParse("```armada-plan\n{\"missions\":[{\"title\":\"<title>\",\"description\":\"<what to do>\"}]}\n```", out _), "echoed prompt example");
                AssertFalse(ArchitectPlanParser.TryParse("```armada-plan\n{\"missions\":[{\"title\":\"A\"}]}", out _), "unterminated block");
            }));

            cases.Add(Case("format_instructions_name_the_fence", "The prompt contract names the fence and the fields", TestTags.Positive, () =>
            {
                string text = StageOutputContract.For("Architect");
                AssertContains("armada-plan", text);
                AssertContains("\"contractVersion\": 4", text);
                AssertContains("| missions[].parent |", text);
                AssertContains("ownedPaths", text);
                AssertContains("waitForOtherMissions", text);
            }));

            cases.Add(Case("descriptive_requirement_ids_are_rejected_actionably", "An ID plus description cannot match its bare reference; errors name the mismatch once without normalizing the plan", TestTags.Negative, () =>
            {
                ArchitectPlan input = ValidContract();
                input.Requirements[0] = "REQ-READ: handle HTTP errors";
                input.Missions[1].AcceptanceCriteria.Add(input.Missions[0].AcceptanceCriteria[0]);
                input.Missions[1].AcceptanceCriteria[^1] = new ArchitectAcceptanceCriterion
                {
                    Id = "AC-READ-AGAIN", RequirementIds = new List<string> { "REQ-READ" }, Scenario = "Repeat coverage",
                    Expected = "HTTP errors rejected", Verification = "HTTP fixture", NegativeCases = new List<string> { "HTTP 401 fails" }
                };
                AssertFalse(ArchitectPlanParser.TryParse(Fence(input), out ArchitectPlan? parsed, out string? error));
                AssertNull(parsed);
                AssertContains("unknown objective requirement ID \"REQ-READ\"", error!);
                AssertContains("requirements contains IDs only", error!);
                AssertEqual(1, error!.Split("unknown objective requirement ID \"REQ-READ\"").Length - 1, "Repeated references need one actionable ID diagnostic.");
                AssertContains("never \"REQ-1: text\"", StageOutputContract.For("Architect"));
                AssertContains("matched exactly including case", StageOutputContract.For("Architect"));
                AssertEqual("REQ-READ: handle HTTP errors", input.Requirements[0], "Never silently rewrite a rejected plan.");
            }));

            cases.Add(Case("versioned_contract_preserves_evidence", "Versioned plans retain objective traceability and evidence in every slice", TestTags.Positive, () =>
            {
                ArchitectPlan input = ValidContract();
                AssertTrue(ArchitectPlanParser.TryParse(Fence(input), out ArchitectPlan? plan, out string? error));
                AssertNull(error);
                string description = ArchitectPlanParser.DescribeMission(plan!, plan!.Missions[0]);
                AssertContains("AC-READ", description);
                AssertContains("REQ-READ", description);
                AssertContains("HTTP 401 must report disconnected", description);
                AssertContains("Capture before request", description);
                AssertContains("dotnet test", description);
                AssertContains("explicit false is retained", description);
            }));

            cases.Add(Case("slice_decisions_are_scoped", "Explicit decision indexes omit unrelated context without dropping acceptance evidence", TestTags.Positive, () =>
            {
                ArchitectPlan input = ValidContract();
                input.Decisions.Add("Unrelated dashboard design decision");
                input.Missions[0].DecisionIndexes = new List<int> { 1 };
                AssertTrue(ArchitectPlanParser.TryParse(Fence(input), out ArchitectPlan? plan, out _));
                string description = ArchitectPlanParser.DescribeMission(plan!, plan!.Missions[0]);
                AssertContains("explicit false is retained", description);
                AssertFalse(description.Contains("Unrelated dashboard"));
                AssertContains("AC-READ", description);
                AssertContains("HTTP 401 must report disconnected", description);
                AssertContains("Capture before request", description);
                AssertContains("dotnet test", description);
                AssertContains("Unrelated dashboard", ArchitectPlanParser.DescribeMission(plan, plan.Missions[1]), "Omitted indexes preserve older plans");
                plan.Missions[0].DecisionIndexes!.Clear();
                description = ArchitectPlanParser.DescribeMission(plan, plan.Missions[0]);
                AssertFalse(description.Contains("explicit false is retained"));
                AssertContains("AC-READ", description);
            }));

            cases.Add(Case("v4_rejects_parallel_ownership_overlap", "A v4 plan whose parallel siblings own the same file is rejected and the message names both missions", TestTags.Negative, () =>
            {
                ArchitectPlan plan = OwnershipPlan();
                plan.Missions[1].OwnedPaths = new List<string> { "src/Foo.cs" };
                plan.Missions[2].OwnedPaths = new List<string> { "./src/Foo.cs" };
                AssertFalse(ArchitectPlanParser.TryParse(Fence(plan), out ArchitectPlan? parsed, out string? error));
                AssertNull(parsed);
                AssertContains("Missions 2 and 3 can run in parallel but both own src/Foo.cs", error!);
                AssertContains("make one the parent of the other", error!);

                ArchitectPlan prefix = OwnershipPlan();
                prefix.Missions[1].OwnedPaths = new List<string> { "src/" };
                prefix.Missions[2].OwnedPaths = new List<string> { "src/Bar/*.cs" };
                AssertFalse(ArchitectPlanParser.TryParse(Fence(prefix), out _, out error), "a directory prefix overlaps a pattern below it");
                AssertContains("src/ and src/Bar/*.cs", error!);
            }));

            cases.Add(Case("v4_parent_child_overlap_and_disjoint_siblings_accepted", "A parent and its child may own the same file; disjoint siblings and the final integration mission are accepted", TestTags.Positive, () =>
            {
                ArchitectPlan plan = OwnershipPlan();
                plan.Missions[1].Parent = 1;
                plan.Missions[1].BranchStrategy = "fork";
                plan.Missions[1].OwnedPaths = new List<string> { "src/Core/" };
                plan.Missions[3].OwnedPaths = new List<string> { "src/Core/Shared.cs", "CHANGELOG.md" };
                AssertTrue(ArchitectPlanParser.TryParse(Fence(plan), out ArchitectPlan? parsed, out string? error), error ?? "");
                AssertEqual(1, parsed!.Missions[1].Parent);
                AssertEqual("fork", parsed.Missions[1].BranchStrategy);
                AssertContains("## Owned paths (change only these)\n- src/Core/", ArchitectPlanParser.DescribeMission(parsed, parsed.Missions[1]));
            }));

            cases.Add(Case("v4_parent_rules", "Self, forward and too-deep parents and an unknown or parentless branchStrategy are rejected", TestTags.Negative, () =>
            {
                List<Action<ArchitectPlan>> defects = new List<Action<ArchitectPlan>>
                {
                    p => p.Missions[1].Parent = 2,
                    p => p.Missions[1].Parent = 3,
                    p => p.Missions[1].Parent = 0,
                    p => { p.Missions[1].Parent = 1; p.Missions[1].BranchStrategy = "sideways"; },
                    p => p.Missions[2].BranchStrategy = "continue",
                    p => { p.Missions[1].Parent = 1; p.Missions[1].DependsOn = 2; }
                };
                foreach (Action<ArchitectPlan> defect in defects)
                {
                    ArchitectPlan plan = OwnershipPlan();
                    defect(plan);
                    AssertFalse(ArchitectPlanParser.TryParse(Fence(plan), out ArchitectPlan? parsed, out string? error), "defect accepted");
                    AssertNull(parsed);
                }
                ArchitectPlan deep = OwnershipPlan();
                deep.Missions[1].Parent = 1;
                deep.Missions[2].Parent = 2;
                AssertTrue(ArchitectPlanParser.TryParse(Fence(deep), out _, out _, 2), "depth 2 within a maximum of 2");
                AssertFalse(ArchitectPlanParser.TryParse(Fence(deep), out _, out string? depthError, 1), "depth 2 over a maximum of 1");
                AssertContains("the maximum is 1", depthError!);
            }));

            cases.Add(Case("dependsOn_is_rejected", "dependsOn was removed (D-026): a v3 or unversioned plan that uses it is rejected with an error naming parent, never ignored", TestTags.Negative, () =>
            {
                ArchitectPlan plan = OwnershipPlan();
                plan.ContractVersion = 3;
                plan.Missions[1].DependsOn = 1;
                AssertFalse(ArchitectPlanParser.TryParse(Fence(plan), out ArchitectPlan? parsed, out string? error), "v3 plan with dependsOn is rejected");
                AssertNull(parsed);
                AssertContains("dependsOn is no longer supported; write parent 1 instead", error!);

                string unversioned = "```armada-plan\n{\"missions\":[{\"title\":\"A\"},{\"title\":\"B\",\"dependsOn\":1}]}\n```";
                AssertFalse(ArchitectPlanParser.TryParse(unversioned, out _, out string? unversionedError), "unversioned plan with dependsOn is rejected");
                AssertContains("write parent 1 instead", unversionedError!);

                PlanValidationResult result = MissionPlanValidator.Validate(new List<PlanNode> { new PlanNode(), new PlanNode { DependsOn = 1 } }, 4, false);
                AssertTrue(result.Errors.Any(e => e.Code == PlanFindingCodeEnum.DependsOnRemoved && e.Position == 2), "typed code at the mission's position");
            }));

            cases.Add(Case("v3_overlap_only_warns", "A v3 ownership overlap only warns", TestTags.Positive, () =>
            {
                ArchitectPlan plan = OwnershipPlan();
                plan.ContractVersion = 3;
                plan.Missions[1].Parent = 1;
                plan.Missions[2].OwnedPaths = new List<string> { "src/Foo.cs" };
                plan.Missions[0].OwnedPaths = new List<string> { "src/Foo.cs" };
                AssertTrue(ArchitectPlanParser.TryParse(Fence(plan), out ArchitectPlan? parsed, out string? error), error ?? "");
                AssertEqual(1, parsed!.Missions[1].Parent);
                AssertTrue(parsed.Warnings.Any(w => w.Contains("Missions 1 and 3 can run in parallel")), "v3 overlap is a warning");
            }));

            cases.Add(Case("owned_path_matching", "Owned paths overlap on equal files, directory prefixes and patterns, and not otherwise", TestTags.Positive, () =>
            {
                AssertTrue(OwnedPathMatcher.Overlaps("src/a.cs", "src/a.cs"));
                AssertTrue(OwnedPathMatcher.Overlaps("src/", "src/a.cs"));
                AssertTrue(OwnedPathMatcher.Overlaps("src", "src/a.cs"), "a bare directory name covers its files");
                AssertTrue(OwnedPathMatcher.Overlaps("src\\a.cs", "./src/a.cs"), "slashes and ./ are normalized");
                AssertTrue(OwnedPathMatcher.Overlaps("src/*.cs", "src/a.cs"));
                AssertFalse(OwnedPathMatcher.Overlaps("src/*.cs", "src/sub/a.cs"), "* stays within one segment");
                AssertTrue(OwnedPathMatcher.Overlaps("src/**", "src/sub/a.cs"));
                AssertTrue(OwnedPathMatcher.Overlaps("src/*.cs", "src/*.ts"), "two patterns with a shared literal prefix overlap conservatively");
                AssertFalse(OwnedPathMatcher.Overlaps("src/a.cs", "src/ab.cs"));
                AssertFalse(OwnedPathMatcher.Overlaps("docs/", "src/docs/a.md"));
                AssertFalse(OwnedPathMatcher.Overlaps("", "src/a.cs"));
            }));

            cases.Add(Case("versioned_contract_rejects_unsafe_plans", "Incomplete coverage, vacuous checks, invalid dependencies and missing integration never dispatch", TestTags.Negative, () =>
            {
                List<Action<ArchitectPlan>> defects = new List<Action<ArchitectPlan>>
                {
                    p => p.ContractVersion = 99,
                    p => p.Requirements.Add("UNOWNED"),
                    p => p.Decisions.Clear(),
                    p => p.Missions[0].DecisionIndexes = new List<int> { 0 },
                    p => p.Missions[0].DecisionIndexes = new List<int> { 2 },
                    p => p.Missions[0].DecisionIndexes = new List<int> { 1, 1 },
                    p => p.Missions[0].DependsOn = 2,
                    p => p.Missions[0].WaitForOtherMissions = true,
                    p => p.Missions[0].ValidationCommands.Clear(),
                    p => p.Missions[0].AcceptanceCriteria[0].Verification = "",
                    p => p.Missions[0].AcceptanceCriteria[0].NegativeCases.Clear(),
                    p => p.Missions[0].AcceptanceCriteria[0].RequirementIds = new List<string> { "invented" },
                    p => p.Missions[1].AcceptanceCriteria[0].Id = "AC-READ",
                    p => p.Missions[1].WaitForOtherMissions = false,
                    p => p.Missions[1].Kind = "implementation",
                    p => p.Missions.Add(null!),
                    p => p.Missions[0].AcceptanceCriteria.Add(null!),
                    p => p.Missions[0].AcceptanceCriteria[0].NegativeCases = null!,
                    p => p.Missions[0].Title = "<title>",
                    p => p.Missions[1].Title = p.Missions[0].Title
                };
                foreach (Action<ArchitectPlan> defect in defects)
                {
                    ArchitectPlan plan = ValidContract();
                    defect(plan);
                    AssertFalse(ArchitectPlanParser.TryParse(Fence(plan), out ArchitectPlan? parsed, out string? error));
                    AssertNull(parsed);
                    AssertContains("Remediation", error!);
                }
            }));

            cases.Add(Case("invalid_revision_cannot_use_old_plan", "An invalid final plan cannot silently dispatch an earlier valid block", TestTags.Negative, () =>
            {
                string valid = Fence(ValidContract());
                AssertFalse(ArchitectPlanParser.TryParse(valid + "\n```armada-plan\ninvalid\n```", out _, out string? error));
                AssertContains("JSON is invalid", error!);
                ArchitectPlan broken = ValidContract();
                broken.Missions[1].WaitForOtherMissions = false;
                AssertFalse(ArchitectPlanParser.TryParse(valid + "\n" + Fence(broken), out _, out error));
                AssertContains("last mission", error!);
            }));

            cases.Add(Case("decision_checks_are_traceable", "Version 3 links named checks to numbered slice decisions and permits explicit general checks", TestTags.Positive, () =>
            {
                ArchitectPlan input = ValidDecisionContract();
                input.Decisions.Add("Optional transport injection must be available.");
                input.Missions[0].DecisionIndexes = new List<int> { 2 };
                input.Missions[0].AcceptanceCriteria[0].DecisionIndexes = new List<int> { 2 };
                AssertTrue(ArchitectPlanParser.TryParse(Fence(input), out ArchitectPlan? plan, out string? error), error);
                string description = ArchitectPlanParser.DescribeMission(plan!, plan!.Missions[0]);
                AssertContains("- D2: Optional transport injection", description);
                AssertContains("Decisions checked: D2", description);
                AssertFalse(description.Contains("- D1:"), "unrelated decisions stay outside this slice");
                plan.Missions[0].AcceptanceCriteria[0].DecisionIndexes!.Clear();
                AssertContains("none (general check)", ArchitectPlanParser.DescribeMission(plan, plan.Missions[0]));
            }));

            cases.Add(Case("orphaned_or_mislinked_decisions_reject_plan", "Missing, duplicate, invalid, out-of-scope or orphaned decision links reject version 3 with remediation", TestTags.Negative, () =>
            {
                List<Action<ArchitectPlan>> defects = new List<Action<ArchitectPlan>>
                {
                    p => p.Missions[0].AcceptanceCriteria[0].DecisionIndexes = null,
                    p => p.Missions[0].AcceptanceCriteria[0].DecisionIndexes = new List<int> { 0 },
                    p => p.Missions[0].AcceptanceCriteria[0].DecisionIndexes = new List<int> { 2 },
                    p => p.Missions[0].AcceptanceCriteria[0].DecisionIndexes = new List<int> { 1, 1 },
                    p => p.Missions[0].DecisionIndexes = new List<int>(),
                    p => p.Decisions.Add("Missing injection interface"),
                    p => { foreach (ArchitectPlanMission m in p.Missions) m.AcceptanceCriteria[0].DecisionIndexes!.Clear(); }
                };
                foreach (Action<ArchitectPlan> defect in defects)
                {
                    ArchitectPlan input = ValidDecisionContract();
                    defect(input);
                    AssertFalse(ArchitectPlanParser.TryParse(Fence(input), out ArchitectPlan? plan, out string? error));
                    AssertNull(plan);
                    AssertContains("decision", error!);
                    AssertContains("Remediation", error!);
                }
                ArchitectPlan orphaned = ValidDecisionContract();
                orphaned.Decisions.Add("Missing injection interface");
                AssertFalse(ArchitectPlanParser.TryParse(Fence(orphaned), out _, out string? diagnostic));
                AssertContains("decision D2 has no acceptance check", diagnostic!);
                AssertFalse(ArchitectPlanParser.TryParse(Fence(ValidDecisionContract()) + "\n" + Fence(orphaned), out _), "invalid final revision never reuses an older plan");
            }));

            cases.Add(Case("negative_cases_can_be_inapplicable", "A specific non-applicability reason is accepted instead of fabricated failure cases", TestTags.Positive, () =>
            {
                ArchitectPlan input = ValidContract();
                input.Missions[0].AcceptanceCriteria[0].NegativeCases.Clear();
                input.Missions[0].AcceptanceCriteria[0].NegativeCasesNotApplicableReason = "Static manifest-only check; no execution path changes.";
                AssertTrue(ArchitectPlanParser.TryParse(Fence(input), out _, out _));
            }));

            cases.Add(Case("multi_slice_plan_requires_owned_paths", "R17-5.12: with two or more implementation slices, each one must declare ownedPaths; one slice keeps the warning", TestTags.Negative, () =>
            {
                ArchitectPlan input = OwnershipPlan();
                AssertTrue(ArchitectPlanParser.TryParse(Fence(input), out _, out string? okError), okError);
                input.Missions[2].OwnedPaths = new List<string> { " ", "" };
                AssertFalse(ArchitectPlanParser.TryParse(Fence(input), out ArchitectPlan? rejected, out string? error));
                AssertNull(rejected);
                AssertContains("mission 3: ownedPaths required when the plan has more than one implementation slice", error!);

                ArchitectPlan single = ValidDecisionContract();
                single.ContractVersion = 4;
                single.Missions.RemoveAt(1);
                single.Missions[0].OwnedPaths = new List<string>();
                AssertTrue(ArchitectPlanParser.TryParse(Fence(single), out ArchitectPlan? accepted, out string? singleError), singleError);
                AssertTrue(accepted!.Warnings.Any(w => w.Contains("no ownedPaths", StringComparison.Ordinal)), "a lone slice is only warned");
            }));

            cases.Add(Case("declared_paths_stay_in_the_repository", "R17-5.12: ownedPaths and readsPaths may not leave the repository or point into .armada/", TestTags.Negative, () =>
            {
                Dictionary<string, string> bad = new Dictionary<string, string>
                {
                    { "../other/File.cs", "no .." },
                    { "src/../../etc/passwd", "no .." },
                    { "C:/work/File.cs", "relative to the repository root" },
                    { ".armada/handoff/worker.md", ".armada/" },
                    { ".armada", ".armada/" }
                };
                foreach (KeyValuePair<string, string> entry in bad)
                {
                    ArchitectPlan owned = OwnershipPlan();
                    owned.Missions[1].OwnedPaths.Add(entry.Key);
                    AssertFalse(ArchitectPlanParser.TryParse(Fence(owned), out _, out string? ownedError), entry.Key + " owned");
                    AssertContains("mission 2: ownedPaths entry", ownedError!);
                    AssertContains(entry.Value, ownedError!);

                    ArchitectPlan reads = OwnershipPlan();
                    reads.Missions[0].ReadsPaths = new List<string> { entry.Key };
                    AssertFalse(ArchitectPlanParser.TryParse(Fence(reads), out _, out string? readsError), entry.Key + " reads");
                    AssertContains("mission 1: readsPaths entry", readsError!);
                }
                ArchitectPlan fine = OwnershipPlan();
                fine.Missions[0].ReadsPaths = new List<string> { "./docs/", "/src/Shared/Util.cs", "src/**/*.json", ".armadafile" };
                AssertTrue(ArchitectPlanParser.TryParse(Fence(fine), out _, out string? fineError), fineError);
            }));

            cases.Add(Case("sizing_asks_for_ownership_when_the_cap_allows_slices", "R17-5.12: the Sizing block asks for ownedPaths and readsPaths when the cap is above 1 or unlimited, not when it is 1", TestTags.Positive, () =>
            {
                SizeProbeResult probe = new SizeProbeResult { SizeClass = SizeClassEnum.Medium, RecommendedCap = 2, SliceCap = 2, CapSource = SliceCapSourceEnum.Probe };
                AssertContains("Ownership: give every implementation slice ownedPaths", ArchitectPlanText.SizingBlock(probe));
                probe.SliceCap = null;
                probe.CapSource = SliceCapSourceEnum.Unlimited;
                AssertContains("readsPaths", ArchitectPlanText.SizingBlock(probe));
                probe.SliceCap = 1;
                probe.CapSource = SliceCapSourceEnum.Pipeline;
                AssertFalse(ArchitectPlanText.SizingBlock(probe).Contains("Ownership:", StringComparison.Ordinal), "one slice needs no ownership");
                AssertContains("Required on every implementation slice", StageOutputContract.PlanFieldMeaning("missions[].ownedPaths")!);
            }));

            return new TestSuiteDescriptor(
                suiteId: "Services.ArchitectPlanParser",
                displayName: "Architect Plan Parser",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static string Fence(ArchitectPlan plan) => "```armada-plan\n" + JsonSerializer.Serialize(plan) + "\n```";

        // v4: an implementation root, two parallel siblings and the final integration mission, all with disjoint paths.
        private static ArchitectPlan OwnershipPlan()
        {
            ArchitectPlan plan = ValidDecisionContract();
            plan.ContractVersion = 4;
            ArchitectPlanMission integration = plan.Missions[1];
            integration.DependsOn = null;
            ArchitectPlanMission template = plan.Missions[0];
            plan.Missions.Clear();
            string[] titles = { "Core", "Sibling A", "Sibling B" };
            for (int i = 0; i < titles.Length; i++)
            {
                ArchitectPlanMission mission = JsonSerializer.Deserialize<ArchitectPlanMission>(JsonSerializer.Serialize(template))!;
                mission.Title = titles[i];
                mission.DependsOn = null;
                mission.OwnedPaths = new List<string> { "src/" + titles[i].Replace(" ", "") + ".cs" };
                mission.AcceptanceCriteria[0].Id = "AC-" + i;
                plan.Missions.Add(mission);
            }
            integration.OwnedPaths = new List<string> { "CHANGELOG.md" };
            plan.Missions.Add(integration);
            return plan;
        }

        private static ArchitectPlan ValidDecisionContract()
        {
            ArchitectPlan plan = ValidContract();
            plan.ContractVersion = 3;
            foreach (ArchitectPlanMission mission in plan.Missions)
                mission.AcceptanceCriteria[0].DecisionIndexes = new List<int> { 1 };
            return plan;
        }

        private static ArchitectPlan ValidContract()
        {
            ArchitectPlan plan = new ArchitectPlan
            {
                ContractVersion = 2,
                Requirements = new List<string> { "REQ-READ" },
                Decisions = new List<string> { "Defaults only apply when absent; explicit false is retained." }
            };
            for (int i = 0; i < 2; i++) plan.Missions.Add(new ArchitectPlanMission
            {
                Title = i == 0 ? "Discovery" : "Integration",
                Description = "Verify inventory and connection status.",
                Kind = i == 0 ? "implementation" : "integration",
                Parent = i == 0 ? null : 1,
                WaitForOtherMissions = i == 1,
                ValidationCommands = new List<string> { "dotnet test" },
                AcceptanceCriteria = new List<ArchitectAcceptanceCriterion> { new ArchitectAcceptanceCriterion
                {
                    Id = i == 0 ? "AC-READ" : "AC-INTEGRATE",
                    RequirementIds = new List<string> { "REQ-READ" },
                    Scenario = "List inventory through local HTTP",
                    Expected = "Authorized inventory is returned",
                    Verification = "Capture before request; assert request and response",
                    NegativeCases = new List<string> { "HTTP 401 must report disconnected" }
                } }
            });
            return plan;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Action body)
        {
            return new TestCaseDescriptor(
                suiteId: "Services.ArchitectPlanParser",
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) =>
                {
                    body();
                    return Task.CompletedTask;
                },
                tags: new List<string> { tag });
        }

        #endregion
    }
}
