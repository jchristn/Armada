namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Hosting;
    using Armada.Core.Services.Routing;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The fair queue (AG-6.12): waiting work of one priority is tried in turn by lineage root, and the parallel limit of an
    /// employee's Dispatch authority holds work that is already queued.
    /// </summary>
    public sealed class FairQueueSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.FairQueue";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Fair queue by lineage root", new List<TestCaseDescriptor>
            {
                Case("turns_by_root", "One root with many missions does not hold back another root's first", TurnsAsync),
                Case("priority_first", "A more urgent mission goes first whatever its root", PriorityAsync),
                Case("child_lineages_share_a_root", "Lineages with one root take one turn together", RootsAsync),
                Case("dispatch_pass_takes_turns", "One dispatch pass of the Admiral starts the first work of two roots, not two of the older root", DispatchPassAsync),
                Case("parallel_limit_waits", "Queued work over the Dispatch parallel limit waits with DispatchParallelLimit and starts when a place frees", LimitAsync)
            });
        }

        private static Task TurnsAsync(AuthorityFixture fx)
        {
            List<Mission> waiting = new List<Mission> { New("a1", "lin_a"), New("a2", "lin_a"), New("a3", "lin_a"), New("b1", "lin_b"), New("c1", null), New("c2", null) };
            waiting[4].VoyageId = "vyg_c";
            waiting[5].VoyageId = "vyg_c";
            AssertEqual("a1,b1,c1,a2,c2,a3", Titles(FairQueue.Order(waiting)));
            return Task.CompletedTask;
        }

        private static Task PriorityAsync(AuthorityFixture fx)
        {
            List<Mission> waiting = new List<Mission> { New("a1", "lin_a"), New("a2", "lin_a"), New("b1", "lin_b"), New("a-urgent", "lin_a") };
            waiting[3].Priority = 1;
            AssertEqual("a-urgent,a1,b1,a2", Titles(FairQueue.Order(waiting)));
            return Task.CompletedTask;
        }

        private static async Task RootsAsync(AuthorityFixture fx)
        {
            Lineage root = await fx.Db.Lineages.CreateAsync(new Lineage { TenantId = EmployeeFixture.TenantA }).ConfigureAwait(false);
            Lineage other = await fx.Db.Lineages.CreateAsync(new Lineage { TenantId = EmployeeFixture.TenantA }).ConfigureAwait(false);
            Lineage child = new Lineage { TenantId = EmployeeFixture.TenantA };
            child.RootLineageId = root.Id;
            child = await fx.Db.Lineages.CreateAsync(child).ConfigureAwait(false);
            List<Mission> waiting = new List<Mission> { New("root", root.Id), New("child", child.Id), New("other", other.Id) };
            AssertEqual("root,other,child", Titles(await FairQueue.OrderAsync(fx.Db, waiting).ConfigureAwait(false)));
        }

        private static async Task DispatchPassAsync(AuthorityFixture fx)
        {
            LoggingModule logging = BlackBoxTestKit.Logging();
            ArmadaSettings settings = new ArmadaSettings { DocksDirectory = TestTemp.NewDirectory("fair_docks"), ReposDirectory = TestTemp.NewDirectory("fair_repos") };
            DirCreatingGitService git = new DirCreatingGitService();
            DockService docks = new DockService(logging, fx.Db, settings, git);
            CaptainService captains = new CaptainService(logging, fx.Db, settings, git, docks) { OnLaunchAgent = (_, _, _) => Task.FromResult(8001) };
            MissionService missions = new MissionService(logging, fx.Db, settings, docks, captains, git: git);
            AdmiralService admiral = new AdmiralService(logging, fx.Db, settings, captains, missions, new VoyageService(logging, fx.Db), docks,
                hosts: new AdmiralHosts { Processes = new TestAgentProcessMonitor { Tracked = _ => true } });
            fx.Vessel1.MaxParallelVoyages = 0;
            await fx.Db.Vessels.UpdateAsync(fx.Vessel1).ConfigureAwait(false);
            for (int i = 0; i < 2; i++)
            {
                Captain captain = await fx.Employees.CaptainAsync("pool-" + i).ConfigureAwait(false);
                captain.MaxConcurrency = 1;
                await fx.Db.Captains.UpdateAsync(captain).ConfigureAwait(false);
            }

            Lineage busy = await fx.Db.Lineages.CreateAsync(new Lineage { TenantId = EmployeeFixture.TenantA }).ConfigureAwait(false);
            Lineage quiet = await fx.Db.Lineages.CreateAsync(new Lineage { TenantId = EmployeeFixture.TenantA }).ConfigureAwait(false);
            DateTime start = DateTime.UtcNow.AddMinutes(-10);
            string[] titles = new[] { "a1", "a2", "a3", "b1" };
            for (int i = 0; i < titles.Length; i++)
                await fx.Db.Missions.CreateAsync(new Mission(titles[i], "read it")
                {
                    TenantId = EmployeeFixture.TenantA, UserId = fx.Admin.UserId, VesselId = fx.Vessel1.Id, Mode = MissionModeEnum.Research,
                    LineageId = titles[i].StartsWith("a", StringComparison.Ordinal) ? busy.Id : quiet.Id, CreatedUtc = start.AddMinutes(i)
                }).ConfigureAwait(false);

            AssertTrue(await admiral.DispatchOnceAsync().ConfigureAwait(false), "the pass tried pending work");
            List<Mission> waiting = await fx.Db.Missions.EnumerateByStatusAsync(MissionStatusEnum.Pending).ConfigureAwait(false);
            AssertEqual("a2,a3", String.Join(",", waiting.Select(m => m.Title).OrderBy(x => x, StringComparer.Ordinal)), "a1 and b1 started");

            MissionAssignmentBlocker? last = await missions.GetAssignmentBlockerAsync(waiting.Single(m => m.Title == "a3")).ConfigureAwait(false);
            AssertEqual(1, last?.WaitingAheadCount, "a2 is tried before a3; " + last?.Reason + " " + last?.Summary);
            AssertContains("1 mission is tried before it.", last!.Summary);
            MissionAssignmentBlocker? next = await missions.GetAssignmentBlockerAsync(waiting.Single(m => m.Title == "a2")).ConfigureAwait(false);
            AssertEqual(0, next?.WaitingAheadCount, "nothing is tried before a2");
        }

        private static async Task LimitAsync(AuthorityFixture fx)
        {
            await fx.GrantAsync(fx.Vp, AuthorityKindEnum.Dispatch, r => r.ParallelLimit = 1, new AuthorityScope(AuthorityScopeKindEnum.Vessel, fx.Vessel1.Id)).ConfigureAwait(false);
            fx.Vessel1.MaxParallelVoyages = 0;
            await fx.Db.Vessels.UpdateAsync(fx.Vessel1).ConfigureAwait(false);
            Mission running = await fx.Db.Missions.CreateAsync(Work(fx, "running", MissionStatusEnum.InProgress)).ConfigureAwait(false);
            Mission waiting = await fx.Db.Missions.CreateAsync(Work(fx, "waiting", MissionStatusEnum.Pending)).ConfigureAwait(false);
            await fx.Employees.CaptainAsync("idle").ConfigureAwait(false);

            MissionService missions = Missions(fx);
            AssertFalse(await missions.TryAssignAsync(waiting, fx.Vessel1).ConfigureAwait(false), "over the limit");
            MissionAssignmentBlocker? blocker = await missions.GetAssignmentBlockerAsync(waiting).ConfigureAwait(false);
            AssertEqual(MissionAssignmentBlockerReasonEnum.DispatchParallelLimit, blocker!.Reason, blocker.Summary);
            AssertContains("VP", blocker.Summary);

            running.Status = MissionStatusEnum.Complete;
            await fx.Db.Missions.UpdateAsync(running).ConfigureAwait(false);
            blocker = await missions.GetAssignmentBlockerAsync(waiting).ConfigureAwait(false);
            AssertTrue(blocker == null || blocker.Reason != MissionAssignmentBlockerReasonEnum.DispatchParallelLimit, "the place is free: " + blocker?.Summary);
        }

        private static Mission Work(AuthorityFixture fx, string title, MissionStatusEnum status)
        {
            return new Mission(title, "do it") { TenantId = EmployeeFixture.TenantA, UserId = fx.Admin.UserId, VesselId = fx.Vessel1.Id, RequestedByEmployeeId = fx.Vp.Id, Status = status };
        }

        private static Mission New(string title, string? lineageId)
        {
            return new Mission(title, "d") { LineageId = lineageId };
        }

        private static string Titles(List<Mission> missions)
        {
            return String.Join(",", missions.Select(m => m.Title));
        }

        private static MissionService Missions(AuthorityFixture fx)
        {
            LoggingModule logging = BlackBoxTestKit.Logging();
            ArmadaSettings settings = new ArmadaSettings();
            StubGitService git = new StubGitService();
            DockService docks = new DockService(logging, fx.Db, settings, git);
            return new MissionService(logging, fx.Db, settings, docks, new CaptainService(logging, fx.Db, settings, git, docks));
        }

        private static TestCaseDescriptor Case(string id, string name, Func<AuthorityFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using AuthorityFixture fx = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
                fx.Vessel1.UserId = fx.Admin.UserId;
                await fx.Db.Vessels.UpdateAsync(fx.Vessel1, ct).ConfigureAwait(false);
                await body(fx).ConfigureAwait(false);
            }, tags: new List<string> { TestTags.Positive });
        }
    }
}
