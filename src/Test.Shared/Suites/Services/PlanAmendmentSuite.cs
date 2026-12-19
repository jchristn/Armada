namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Findings against a plan (AG-7.3): the planner's extra run, the slices that wait for it, what the run may change, and the
    /// limit of two.
    /// </summary>
    public sealed class PlanAmendmentSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.PlanAmendment";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("blocking_finding_starts_run", "A blocking finding about a slice goes to the planner and gives it a run; a second one joins the run that waits", TestTags.Positive, StartsAsync),
                Case("nonblocking_starts_nothing", "A non-blocking finding about the plan is filed and starts no run", TestTags.Negative, NonBlockingAsync),
                Case("dependents_wait", "The slice, the slices built on it and the integration wait with AwaitingAmendment; an unrelated slice goes on", TestTags.Positive, HoldAsync),
                Case("amend_changes_unstarted", "The run changes every stage of a slice that has not started, which answers the finding and frees the slices", TestTags.Positive, AmendAsync),
                Case("amend_refusals", "Only the run of the finding may amend, only slices that have not started, and only with a reason and a change", TestTags.Negative, RefusedAsync),
                Case("reject_frees_slices", "The planner may reject the finding instead, and cannot claim a fix without the tool", TestTags.Positive, RejectAsync),
                Case("third_amendment_escalates", "A plan is amended twice; the next finding is handed on instead of starting a run", TestTags.Negative, ThirdAsync),
                Case("run_that_dies_says_so", "When the run ends without an answer, the waiting slices say that nobody is working on it", TestTags.Negative, DeadRunAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Plan amendment", cases);
        }

        private sealed class Plan
        {
            internal Mission Planner { get; set; } = null!;

            internal Mission First { get; set; } = null!;

            internal Mission Second { get; set; } = null!;

            internal Mission SecondReview { get; set; } = null!;

            internal Mission Third { get; set; } = null!;

            internal Mission Last { get; set; } = null!;
        }

        // Slice 1 runs. Slice 2 is built on it. Slice 3 stands alone. Slice 4 integrates.
        private static async Task<Plan> PlanAsync(FindingRig rig)
        {
            Plan plan = new Plan();
            plan.Planner = await rig.MissionAsync(rig.Fx.Director, DutyEnum.Plan, m => { m.Status = MissionStatusEnum.Complete; m.FanOutCompletedUtc = DateTime.UtcNow; });
            async Task<Mission> Slice(int number, MissionStatusEnum status, string? parent, bool last = false) => await rig.MissionAsync(rig.Fx.Builder, DutyEnum.Build, m =>
            {
                m.Title = "Slice " + number; m.Status = status; m.ArchitectSourceMissionId = plan.Planner.Id; m.ArchitectPlanIndex = number - 1; m.ParentMissionId = parent; m.WaitForVoyageWorkers = last;
                m.DependsOnMissionId = plan.Planner.Id; m.OwnedPathsJson = "[\"src/" + number + ".cs\"]";
            });
            plan.First = await Slice(1, MissionStatusEnum.InProgress, null);
            plan.Second = await Slice(2, MissionStatusEnum.Pending, plan.First.Id);
            plan.SecondReview = await rig.MissionAsync(rig.Fx.Vp, DutyEnum.Judge, m => { m.Title = "Slice 2 [VP]"; m.DependsOnMissionId = plan.Second.Id; });
            plan.Third = await Slice(3, MissionStatusEnum.Pending, null);
            plan.Last = await Slice(4, MissionStatusEnum.Pending, null, true);
            return plan;
        }

        private static Task<Finding> FileAsync(FindingRig rig, Plan plan, HandoffFindingSeverityEnum severity = HandoffFindingSeverityEnum.Blocking, int? slice = null)
        {
            return rig.Findings.FileAsync(rig.RunOf(rig.Fx.Builder, plan.First), new FindingFileRequest { SubjectKind = FindingSubjectKindEnum.Plan, Severity = severity, Slice = slice, Scenario = "The slice names a file that does not exist.", RequiredFix = "Name src/Parser.cs." });
        }

        private static async Task StartsAsync(FindingRig rig)
        {
            Plan plan = await PlanAsync(rig);
            Finding finding = await FileAsync(rig, plan);
            AssertEqual(plan.Planner.Id, finding.SubjectMissionId);
            AssertEqual(1, finding.SubjectSlice, "the slice of the run that raised it");
            AssertEqual(rig.Fx.Director.Id, finding.AddresseeEmployeeId);
            Mission run = (await rig.Db.Missions.ReadAsync(finding.AmendmentMissionId!))!;
            AssertEqual(DutyEnum.Plan, DutyResolver.Of(run));
            AssertEqual(rig.Fx.Director.Id, run.EmployeeId);
            AssertEqual(MissionStatusEnum.Pending, run.Status);
            AssertEqual(MissionModeEnum.Research, run.Mode, "it changes no file");
            AssertEqual(rig.Voyage.Id, run.VoyageId);
            AssertEqual(rig.Lineage.Id, run.LineageId);
            AssertNull(run.DependsOnMissionId);
            AssertContains("Slice 2 (not started", run.Description ?? "");
            Finding second = await FileAsync(rig, plan, slice: 3);
            AssertEqual(run.Id, second.AmendmentMissionId, "one run answers both");
            AssertEqual(2, (await rig.Findings.Contract.OwedAsync(run)).Count);
            AssertContains(PlanAmendmentService.ToolName, (await rig.Findings.Contract.PromptSectionAsync(run))!);
            AssertEqual(FindingActEnum.AmendmentStarted, (await rig.Findings.ReadAsync(rig.Fx.Admin, finding.Id)).Events.Last().Act);
            ArgumentException noSlice = await ThrowsAsync<ArgumentException>(() => FileAsync(rig, plan, slice: 9), "no such slice");
            AssertContains("slice 9", noSlice.Message);
        }

        private static async Task NonBlockingAsync(FindingRig rig)
        {
            Plan plan = await PlanAsync(rig);
            Finding finding = await FileAsync(rig, plan, HandoffFindingSeverityEnum.NonBlocking);
            AssertNull(finding.AmendmentMissionId);
            AssertNull(await rig.Missions.PlanAmendments.FindHoldAsync(plan.Second, default));
            AssertEqual(6, (await rig.Db.Missions.EnumerateByVoyageAsync(rig.Voyage.Id)).Count);
        }

        private static async Task HoldAsync(FindingRig rig)
        {
            Plan plan = await PlanAsync(rig);
            AssertNull(await rig.Missions.PlanAmendments.FindHoldAsync(plan.Second, default), "no finding, no hold");
            Finding finding = await FileAsync(rig, plan);
            foreach (Mission held in new[] { plan.Second, plan.Last })
            {
                MissionAssignmentBlocker blocker = (await rig.Missions.PlanAmendments.FindHoldAsync(held, default)) ?? throw new AssertionException(held.Title + " goes on");
                AssertEqual(MissionAssignmentBlockerReasonEnum.AwaitingAmendment, blocker.Reason);
                AssertContains(finding.Id, blocker.Summary ?? "");
                AssertContains(finding.AmendmentMissionId!, blocker.Summary ?? "", "and who works on it");
            }

            AssertNull(await rig.Missions.PlanAmendments.FindHoldAsync(plan.Third, default), "an unrelated slice goes on");
            MissionAssignmentBlocker? admission = await rig.Missions.GetAssignmentBlockerAsync(plan.Second);
            AssertEqual(MissionAssignmentBlockerReasonEnum.AwaitingAmendment, admission?.Reason, "admission asks the same question");
        }

        private static async Task AmendAsync(FindingRig rig)
        {
            Plan plan = await PlanAsync(rig);
            Finding finding = await FileAsync(rig, plan, slice: 2);
            Mission run = (await rig.Db.Missions.ReadAsync(finding.AmendmentMissionId!))!;
            PlanAmendmentResult result = await rig.Missions.PlanAmendments.AmendAsync(rig.RunOf(rig.Fx.Director, run), new PlanAmendmentRequest
            {
                FindingId = finding.Id, Reason = "The file has another name.",
                Changes = new List<PlanSliceChange> { new PlanSliceChange { Slice = 2, Title = "Parser", Description = "Change src/Parser.cs.", OwnedPaths = new List<string> { "src/Parser.cs" } } }
            });
            AssertEqual(FindingStateEnum.Answered, result.Finding.State);
            AssertEqual(FindingDispositionEnum.Fixed, result.Finding.Disposition);
            AssertEqual(2, result.ChangedMissionIds.Count, "the build and its review");
            Mission build = (await rig.Db.Missions.ReadAsync(plan.Second.Id))!;
            AssertContains("Parser", build.Title);
            AssertStartsWith("Change src/Parser.cs.", build.Description ?? "");
            AssertEqual("[\"src/Parser.cs\"]", build.OwnedPathsJson);
            AssertContains("Parser", (await rig.Db.Missions.ReadAsync(plan.SecondReview.Id))!.Title);
            AssertEqual("Slice 3", (await rig.Db.Missions.ReadAsync(plan.Third.Id))!.Title);
            AssertNull(await rig.Missions.PlanAmendments.FindHoldAsync(build, default), "the slices go on");
            run.AgentOutput = "[ARMADA:RESULT] COMPLETE";
            AssertNull(await rig.Findings.SettleOwedAsync(run), "the run owes nothing more");
        }

        private static async Task RefusedAsync(FindingRig rig)
        {
            Plan plan = await PlanAsync(rig);
            Finding finding = await FileAsync(rig, plan);
            Mission run = (await rig.Db.Missions.ReadAsync(finding.AmendmentMissionId!))!;
            PlanAmendmentRequest request = new PlanAmendmentRequest { FindingId = finding.Id, Reason = "x", Changes = new List<PlanSliceChange> { new PlanSliceChange { Slice = 2, Title = "New" } } };
            await ThrowsAsync<UnauthorizedAccessException>(() => rig.Missions.PlanAmendments.AmendAsync(rig.RunOf(rig.Fx.Director, plan.Planner), request), "another run of the planner");
            await ThrowsAsync<UnauthorizedAccessException>(() => rig.Missions.PlanAmendments.AmendAsync(rig.Fx.Admin, request), "a person");
            AuthContext planner = rig.RunOf(rig.Fx.Director, run);
            async Task Refused(string says, Action<PlanAmendmentRequest> change)
            {
                PlanAmendmentRequest copy = new PlanAmendmentRequest { FindingId = finding.Id, Reason = "x", Changes = new List<PlanSliceChange> { new PlanSliceChange { Slice = 2, Title = "New" } } };
                change(copy);
                AssertContains(says, (await ThrowsAsync<ArgumentException>(() => rig.Missions.PlanAmendments.AmendAsync(planner, copy), says)).Message);
            }

            await Refused("reason", r => r.Reason = " ");
            await Refused("changes is required", r => r.Changes.Clear());
            await Refused("not started", r => r.Changes[0].Slice = 1);
            await Refused("no slice 9", r => r.Changes[0].Slice = 9);
            await Refused("empty", r => r.Changes[0].Title = null);
            AssertEqual("Slice 2", (await rig.Db.Missions.ReadAsync(plan.Second.Id))!.Title, "nothing was changed");
        }

        private static async Task RejectAsync(FindingRig rig)
        {
            Plan plan = await PlanAsync(rig);
            Finding finding = await FileAsync(rig, plan);
            Mission run = (await rig.Db.Missions.ReadAsync(finding.AmendmentMissionId!))!;
            AuthContext planner = rig.RunOf(rig.Fx.Director, run);
            ArgumentException claim = await ThrowsAsync<ArgumentException>(() => rig.Findings.DisposeAsync(planner, finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Fixed }), "a claim");
            AssertContains(PlanAmendmentService.ToolName, claim.Message);
            run.AgentOutput = "[ARMADA:FINDING] " + finding.Id + " FIXED\n[ARMADA:RESULT] COMPLETE";
            AssertContains(PlanAmendmentService.ToolName, (await rig.Findings.SettleOwedAsync(run)) ?? "");
            run.AgentOutput = "[ARMADA:FINDING] " + finding.Id + " REJECTED The file exists on main.\n[ARMADA:RESULT] COMPLETE";
            AssertNull(await rig.Findings.SettleOwedAsync(run));
            AssertEqual(FindingStateEnum.Answered, (await rig.Db.Findings.ReadAsync(finding.Id))!.State);
            AssertNull(await rig.Missions.PlanAmendments.FindHoldAsync(plan.Second, default), "the slices go on");
        }

        private static async Task ThirdAsync(FindingRig rig)
        {
            Plan plan = await PlanAsync(rig);
            for (int i = 0; i < PlanAmendmentService.MaxAmendments; i++)
            {
                Finding finding = await FileAsync(rig, plan);
                Mission run = (await rig.Db.Missions.ReadAsync(finding.AmendmentMissionId!))!;
                await rig.Findings.DisposeAsync(rig.RunOf(rig.Fx.Director, run), finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Rejected, Reason = "It is there." });
                run.Status = MissionStatusEnum.Complete;
                await rig.Db.Missions.UpdateAsync(run);
            }

            Finding third = await FileAsync(rig, plan);
            AssertNull(third.AmendmentMissionId);
            AssertEqual(third.Id, rig.Escalations.Refused.Single());
            AssertEqual(FindingActEnum.AmendmentRefused, (await rig.Findings.ReadAsync(rig.Fx.Admin, third.Id)).Events.Last().Act);
            AssertContains("No planner is working on it", (await rig.Missions.PlanAmendments.FindHoldAsync(plan.Second, default))?.Summary ?? "");
        }

        private static async Task DeadRunAsync(FindingRig rig)
        {
            Plan plan = await PlanAsync(rig);
            Finding finding = await FileAsync(rig, plan);
            Mission run = (await rig.Db.Missions.ReadAsync(finding.AmendmentMissionId!))!;
            run.Status = MissionStatusEnum.Cancelled;
            await rig.Db.Missions.UpdateAsync(run);
            AssertContains("No planner is working on it", (await rig.Missions.PlanAmendments.FindHoldAsync(plan.Second, default))?.Summary ?? "");
            await rig.Findings.DisposeAsync(rig.Fx.Admin, finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Rejected, Reason = "Go on." });
            AssertNull(await rig.Missions.PlanAmendments.FindHoldAsync(plan.Second, default), "a person can let the work go on");
        }

        private static async Task<T> ThrowsAsync<T>(Func<Task> act, string because) where T : Exception
        {
            try { await act(); }
            catch (T ex) { return ex; }
            throw new AssertionException("expected " + typeof(T).Name + ": " + because);
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<FindingRig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using FindingRig rig = await FindingRig.CreateAsync().ConfigureAwait(false);
                await body(rig).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }
    }
}
