namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-6.2 and AG-6.33: the v5 slice fields of the plan contract, findings that name the slice and the field, and a plan
    /// written by hand.
    /// </summary>
    public sealed class PlanContractV5Suite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.PlanContractV5";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("documented_plan_validates", "The plan in docs/WORK_BREAKDOWN.md, written by hand, validates as contract v5", TestTags.Positive, DocumentedPlan),
                Case("operate_slice", "A plan may give a slice the duty Operate, and the plan contract offers it; Release stays out", TestTags.Positive, OperateSlice),
                Case("v4_plan_unchanged", "A plan without slice fields validates as v4 and as v5", TestTags.Positive, V4Unchanged),
                Case("fields_need_v5", "A v4 plan that sets a slice field is told to use contractVersion 5", TestTags.Negative, FieldsNeedV5),
                Case("findings_name_slice_and_field", "Each bad field gives one finding naming its slice and field", TestTags.Negative, FindingsNameSliceAndField),
                Case("file_errors_name_the_line", "A plan file that cannot be read is refused with its line, also inside Markdown", TestTags.Negative, FileErrors),
                Case("submit_tool_documents_v5", "armada_submit_plan's schema offers the slice fields", TestTags.Positive, SubmitSchema)
            };
            return new TestSuiteDescriptor(SuiteId, "Plan contract v5 (AG-6.2)", cases);
        }

        private static void DocumentedPlan()
        {
            ArchitectPlan plan = Documented();
            AssertEqual(5, plan.ContractVersion);
            ArchitectPlanParseResult parsed = Parse(plan);
            AssertEqual(ArchitectPlanParseStatusEnum.Parsed, parsed.Status, String.Join("\n", parsed.Errors));
            AssertEqual(AgentRuntimeEnum.Mux, parsed.Plan!.Missions[0].CaptainTarget!.Runtime);
            AssertEqual(8, parsed.Plan.Missions[0].Estimate!.Steps);
            AssertEqual("Code Reviewer", parsed.Plan.Missions[2].Verifier);
        }

        private static void OperateSlice()
        {
            ArchitectPlan plan = Documented();
            plan.Missions[1].Duty = "Operate";
            plan.Missions[1].Employee = null;
            ArchitectPlanParseResult parsed = Parse(plan);
            AssertEqual(ArchitectPlanParseStatusEnum.Parsed, parsed.Status, String.Join("\n", parsed.Errors));
            AssertEqual(DutyEnum.Operate, PlanSliceRules.DutyOf(parsed.Plan!.Missions[1].Duty));
            AssertTrue(PlanSliceRules.SliceDuties().Contains("Operate"));
            AssertFalse(PlanSliceRules.SliceDuties().Contains("Release"));
            AssertContains("Operate", StageOutputContract.For(DutyEnum.Plan), "the planner is told of it");
        }

        private static void V4Unchanged()
        {
            ArchitectPlan plan = Documented();
            foreach (ArchitectPlanMission mission in plan.Missions)
            {
                mission.Employee = null;
                mission.CaptainTarget = null;
                mission.Estimate = null;
                mission.Verifier = null;
            }

            foreach (int version in new[] { 4, 5 })
            {
                plan.ContractVersion = version;
                AssertEqual(ArchitectPlanParseStatusEnum.Parsed, Parse(plan).Status, "v" + version);
            }
        }

        private static void FieldsNeedV5()
        {
            ArchitectPlan plan = Documented();
            plan.ContractVersion = 4;
            ArchitectPlanParseResult parsed = Parse(plan);
            AssertNotEqual(ArchitectPlanParseStatusEnum.Parsed, parsed.Status);
            AssertContains("mission 1: contractVersion: ", String.Join("\n", parsed.Errors));
        }

        private static void FindingsNameSliceAndField()
        {
            ExpectFinding(m => m.Duty = "Cook", "missions[2].duty", PlanSliceFindingCodeEnum.UnknownDuty);
            ExpectFinding(m => m.Duty = "Plan", "missions[2].duty", PlanSliceFindingCodeEnum.UnknownDuty);
            ExpectFinding(m => m.Tier = "Cheap", "missions[2].tier", PlanSliceFindingCodeEnum.InvalidTier);
            ExpectFinding(m => m.Estimate = new SliceEstimate { Files = -1 }, "missions[2].estimate.files", PlanSliceFindingCodeEnum.InvalidEstimate);
            ExpectFinding(m => m.Estimate = new SliceEstimate { ContextTokens = Int32.MaxValue }, "missions[2].estimate.contextTokens", PlanSliceFindingCodeEnum.InvalidEstimate);
            ExpectFinding(m => m.CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Captain }, "missions[2].captainTarget", PlanSliceFindingCodeEnum.InvalidCaptainTarget);
            ExpectFinding(m => m.Verifier = "software engineer", "missions[2].verifier", PlanSliceFindingCodeEnum.VerifierIsBuilder);
        }

        private static void FileErrors()
        {
            AssertContains("line 3", Refused("{\n  \"contractVersion\": 5,\n  \"missions\": [{ \"title\": 7 }]\n}"));
            AssertContains("missions[1].estimat is not a field", Refused("{\"contractVersion\":5,\"missions\":[{\"title\":\"A\",\"estimat\":{}}]}"));
            AssertContains("line 4", Refused("# Plan\n\n```armada-plan\n{\"missions\": nope}\n```\n"));
            AssertContains("holds one plan", Refused("```armada-plan\n{}\n```\n```armada-plan\n{}\n```\n"));
            AssertContains("empty", Refused("  "));
        }

        private static void SubmitSchema()
        {
            string schema = JsonSerializer.Serialize(StageSubmissionSchema.For(StageSubmissionKindEnum.Plan));
            foreach (string field in new[] { "duty", "employee", "captainTarget", "tier", "estimate", "contextTokens", "verifier" }) AssertContains("\"" + field + "\"", schema, field);
        }

        private static string Refused(string text)
        {
            try
            {
                PlanDocument.Read(text);
            }
            catch (ArgumentException ex)
            {
                return ex.Message;
            }

            throw new AssertionException("expected a refusal");
        }

        private static void ExpectFinding(Action<ArchitectPlanMission> change, string field, PlanSliceFindingCodeEnum code)
        {
            ArchitectPlan plan = Documented();
            change(plan.Missions[1]);
            PlanSliceFinding finding = PlanSliceRules.Check(plan).Single();
            AssertEqual(2, finding.Slice);
            AssertEqual(field, finding.Field);
            AssertEqual(code, finding.Code);
            AssertContains("mission 2: " + field + ": ", String.Join("\n", Parse(plan).Errors), "the plan parser reports it too");
        }

        private static ArchitectPlan Documented()
        {
            return PlanDocument.Read(File.ReadAllText(Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "docs", "WORK_BREAKDOWN.md")));
        }

        private static ArchitectPlanParseResult Parse(ArchitectPlan plan)
        {
            return ArchitectPlanParser.Parse("```armada-plan\n" + JsonSerializer.Serialize(plan) + "\n```\n", Constants.DefaultMaxHierarchyDepth);
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Action body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, ct => { body(); return Task.CompletedTask; }, tags: new List<string> { tag });
        }
    }
}
