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
    /// Parallel slices (R17-5.11, R17-5.14): the disjointness check as a table, and the admission gate that holds a
    /// slice back while its plan runs MaxParallelSlices slices or while an overlapping sibling is unfinished.
    /// </summary>
    public sealed class SliceDisjointnessSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.SliceDisjointness";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "disjointness_table", "Dependency, empty owned paths, owned overlap (globs, case), owned-read overlap and disjoint slices", TableAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "disjoint_slices_admitted_together", "Two disjoint slices both start while the plan runs fewer than MaxParallelSlices", DisjointAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "overlapping_slices_run_in_plan_order", "An overlapping later slice waits for the earlier one's whole pipeline; the earlier slice is never held by a later one", OverlapAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "parallel_limit", "A third disjoint slice waits at MaxParallelSlices 2; 0 is no limit; a finished slice frees its place", LimitAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "started_slice_and_non_slice_never_gated", "A slice that already started, a later stage of a slice and a mission that is not a slice are never gated", NotGatedAsync, tags: new List<string> { TestTags.Positive })
            };
            return new TestSuiteDescriptor(SuiteId, "Parallel slices (R17-5.11, R17-5.14)", cases);
        }

        private static Task TableAsync(CancellationToken ct)
        {
            List<Row> rows = new List<Row>
            {
                new Row("disjoint files", F("a", "src/a.py"), F("b", "src/b.py"), false, SliceOverlapKindEnum.None),
                new Row("same file", F("a", "src/a.py"), F("b", "src/a.py"), false, SliceOverlapKindEnum.OwnedPaths),
                new Row("directory owns file", F("a", "src/"), F("b", "src/a.py"), false, SliceOverlapKindEnum.OwnedPaths),
                new Row("glob owns file", F("a", "src/*.py"), F("b", "src/a.py"), false, SliceOverlapKindEnum.OwnedPaths),
                new Row("glob misses file", F("a", "docs/*.md"), F("b", "src/a.py"), false, SliceOverlapKindEnum.None),
                new Row("case differs, case-sensitive host", F("a", "src/A.py"), F("b", "src/a.py"), false, SliceOverlapKindEnum.None),
                new Row("case differs, case-insensitive host", F("a", "src/A.py"), F("b", "src/a.py"), true, SliceOverlapKindEnum.OwnedPaths),
                new Row("empty owned paths", F("a"), F("b", "src/b.py"), false, SliceOverlapKindEnum.EmptyOwnedPaths),
                new Row("both empty", F("a"), F("b"), false, SliceOverlapKindEnum.EmptyOwnedPaths),
                new Row("a owns what b reads", F("a", "src/money.py"), Reads(F("b", "src/orders.py"), "src/money.py"), false, SliceOverlapKindEnum.OwnedRead),
                new Row("b owns what a reads", Reads(F("a", "src/orders.py"), "src/"), F("b", "src/money.py"), false, SliceOverlapKindEnum.OwnedRead),
                new Row("both read the same file", Reads(F("a", "src/a.py"), "src/shared.py"), Reads(F("b", "src/b.py"), "src/shared.py"), false, SliceOverlapKindEnum.None),
                new Row("b depends on a", F("a", "src/a.py"), Child(F("b", "src/b.py"), "a"), false, SliceOverlapKindEnum.Dependency),
                new Row("transitive dependency", F("a", "src/a.py"), Child(F("c", "src/c.py"), "b", "a"), false, SliceOverlapKindEnum.Dependency)
            };

            foreach (Row row in rows)
            {
                SliceDisjointnessResult forward = SliceDisjointness.Check(row.A, row.B, row.IgnoreCase);
                SliceDisjointnessResult backward = SliceDisjointness.Check(row.B, row.A, row.IgnoreCase);
                AssertEqual(row.Expected, forward.Kind, row.Name);
                AssertEqual(row.Expected, backward.Kind, row.Name + " (reversed)");
                AssertEqual(row.Expected == SliceOverlapKindEnum.None, forward.Disjoint, row.Name + " disjoint flag");
            }

            AssertFalse(SliceDisjointness.HostIgnoresCase(false) == OperatingSystem.IsLinux(), "Linux compares with case, macOS and Windows without");
            AssertTrue(SliceDisjointness.HostIgnoresCase(true), "a Harbor host is checked without case");
            return Task.CompletedTask;
        }

        private static Task DisjointAsync(CancellationToken ct)
        {
            List<MissionAdmissionSnapshot> plan = new List<MissionAdmissionSnapshot>
            {
                Root("s0", 0, MissionStatusEnum.InProgress, "tally/discounts.py")
            };
            Mission second = Candidate("s1", 1, "tally/cli.py");
            AssertNull(SliceAdmission.Evaluate(second, plan, 2, false), "a disjoint slice starts beside a running one");
            return Task.CompletedTask;
        }

        private static Task OverlapAsync(CancellationToken ct)
        {
            MissionAdmissionSnapshot first = Root("s0", 0, MissionStatusEnum.WorkProduced, "tally/orders.py");
            List<MissionAdmissionSnapshot> plan = new List<MissionAdmissionSnapshot>
            {
                first,
                Stage("s0-te", "s0", MissionStatusEnum.InProgress)
            };
            Mission later = Candidate("s1", 1, "tally/*.py");
            MissionAssignmentBlocker? blocker = SliceAdmission.Evaluate(later, plan, 4, false);
            AssertNotNull(blocker, "an overlapping slice waits");
            AssertEqual(MissionAssignmentBlockerReasonEnum.SliceOverlap, blocker!.Reason, "reason");
            AssertTrue(blocker.BlockingMissionIds.Contains("s0-te"), "names the running stage of the earlier slice");
            AssertContains("slice 1", blocker.Summary ?? "", "names the earlier slice");

            // The earlier slice's whole pipeline finishing frees the later one. WorkProduced is finished: the Worker keeps it
            // after its handoff until the voyage settles, and the last stage keeps it while it lands.
            plan[1].Status = MissionStatusEnum.WorkProduced;
            AssertNull(SliceAdmission.Evaluate(later, plan, 4, false), "starts once every stage of the earlier slice has produced its work");
            plan[1].Status = MissionStatusEnum.Complete;
            first.Status = MissionStatusEnum.Complete;
            AssertNull(SliceAdmission.Evaluate(later, plan, 4, false), "and once it is complete");

            // Plan order: an unstarted later slice never holds an earlier one back, but an unstarted earlier one does.
            List<MissionAdmissionSnapshot> unstarted = new List<MissionAdmissionSnapshot> { Root("s1", 1, MissionStatusEnum.Pending, "tally/orders.py") };
            AssertNull(SliceAdmission.Evaluate(Candidate("s0", 0, "tally/orders.py"), unstarted, 4, false), "the earlier slice goes first");
            List<MissionAdmissionSnapshot> earlierWaiting = new List<MissionAdmissionSnapshot> { Root("s0", 0, MissionStatusEnum.Pending, "tally/orders.py") };
            AssertEqual(MissionAssignmentBlockerReasonEnum.SliceOverlap, SliceAdmission.Evaluate(Candidate("s1", 1, "tally/orders.py"), earlierWaiting, 4, false)?.Reason, "the later slice waits for an unstarted earlier one");

            // A slice without owned paths never runs beside another.
            AssertEqual(MissionAssignmentBlockerReasonEnum.SliceOverlap,
                SliceAdmission.Evaluate(Candidate("s1", 1), new List<MissionAdmissionSnapshot> { Root("s0", 0, MissionStatusEnum.InProgress, "a.py") }, 4, false)?.Reason, "empty owned paths");
            return Task.CompletedTask;
        }

        private static Task LimitAsync(CancellationToken ct)
        {
            List<MissionAdmissionSnapshot> plan = new List<MissionAdmissionSnapshot>
            {
                Root("s0", 0, MissionStatusEnum.InProgress, "a.py"),
                Root("s1", 1, MissionStatusEnum.InProgress, "b.py")
            };
            Mission third = Candidate("s2", 2, "c.py");
            MissionAssignmentBlocker? blocker = SliceAdmission.Evaluate(third, plan, 2, false);
            AssertEqual(MissionAssignmentBlockerReasonEnum.SliceParallelLimit, blocker?.Reason, "the third slice waits at 2");
            AssertEqual(2, blocker!.BlockingMissionIds.Count, "names both running slices");
            AssertNull(SliceAdmission.Evaluate(third, plan, 0, false), "0 is no limit");
            AssertNull(SliceAdmission.Evaluate(third, plan, 3, false), "room at 3");
            plan[0].Status = MissionStatusEnum.Complete;
            AssertNull(SliceAdmission.Evaluate(third, plan, 2, false), "a finished slice frees its place");
            plan[0].Status = MissionStatusEnum.Cancelled;
            AssertNull(SliceAdmission.Evaluate(third, plan, 2, false), "a cancelled slice is not counted");
            return Task.CompletedTask;
        }

        private static Task NotGatedAsync(CancellationToken ct)
        {
            List<MissionAdmissionSnapshot> plan = new List<MissionAdmissionSnapshot>
            {
                Root("s0", 0, MissionStatusEnum.InProgress, "a.py"),
                Root("s1", 1, MissionStatusEnum.InProgress, "a.py")
            };
            Mission restarted = Candidate("s2", 2, "a.py");
            restarted.StartedUtc = DateTime.UtcNow.AddMinutes(-5);
            AssertNull(SliceAdmission.Evaluate(restarted, plan, 1, false), "a slice that already started is never held back");

            Mission laterStage = new Mission("s0 [Test Engineer]") { EmployeeName = "Test Engineer", DependsOnMissionId = "s0" };
            AssertNull(SliceAdmission.Evaluate(laterStage, plan, 1, false), "a later stage of a slice is not gated");
            AssertNull(SliceAdmission.Evaluate(new Mission("plain") { OwnedPathsJson = Json("a.py") }, plan, 1, false), "a mission that is not a slice is not gated");
            return Task.CompletedTask;
        }

        private static SliceFootprint F(string key, params string[] owned)
        {
            return new SliceFootprint { Key = key, OwnedPaths = owned.ToList() };
        }

        private static SliceFootprint Reads(SliceFootprint footprint, params string[] reads)
        {
            footprint.ReadsPaths = reads.ToList();
            return footprint;
        }

        private static SliceFootprint Child(SliceFootprint footprint, params string[] ancestors)
        {
            foreach (string ancestor in ancestors) footprint.Ancestors.Add(ancestor);
            return footprint;
        }

        private static MissionAdmissionSnapshot Root(string id, int index, MissionStatusEnum status, params string[] owned)
        {
            return new MissionAdmissionSnapshot
            {
                Id = id,
                VoyageId = "vyg_plan",
                ArchitectSourceMissionId = "msn_architect",
                ArchitectPlanIndex = index,
                Status = status,
                Started = status != MissionStatusEnum.Pending,
                OwnedPathsJson = owned.Length == 0 ? null : Json(owned)
            };
        }

        private static MissionAdmissionSnapshot Stage(string id, string dependsOn, MissionStatusEnum status)
        {
            return new MissionAdmissionSnapshot { Id = id, VoyageId = "vyg_plan", DependsOnMissionId = dependsOn, Status = status, Started = status != MissionStatusEnum.Pending };
        }

        private static Mission Candidate(string id, int index, params string[] owned)
        {
            Mission mission = new Mission("slice " + index);
            mission.Id = id;
            mission.VoyageId = "vyg_plan";
            mission.EmployeeName = "Worker";
            mission.ArchitectSourceMissionId = "msn_architect";
            mission.ArchitectPlanIndex = index;
            mission.OwnedPathsJson = owned.Length == 0 ? null : Json(owned);
            return mission;
        }

        private static string Json(params string[] paths)
        {
            return JsonSerializer.Serialize(paths.ToList());
        }

        private sealed class Row
        {
            public Row(string name, SliceFootprint a, SliceFootprint b, bool ignoreCase, SliceOverlapKindEnum expected)
            {
                Name = name;
                A = a;
                B = b;
                IgnoreCase = ignoreCase;
                Expected = expected;
            }

            public string Name { get; }
            public SliceFootprint A { get; }
            public SliceFootprint B { get; }
            public bool IgnoreCase { get; }
            public SliceOverlapKindEnum Expected { get; }
        }
    }
}
