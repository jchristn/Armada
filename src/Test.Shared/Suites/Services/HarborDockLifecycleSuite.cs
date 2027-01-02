namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Runtimes.Mcp;
    using Armada.Server;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Harbor-hosted mission docks across the Admiral and real in-process Harbors linked over the Harbor protocol, with real
    /// git repositories: routing picks a Harbor that can serve the vessel before the dock is created (skipping one that
    /// cannot, waiting or using the Admiral host when none can); every landing mode runs on the Harbor against a real bare
    /// origin (LocalMerge and MergeAndPush land into the user's checkout there, PullRequest pushes and runs gh there, and a
    /// checkout with uncommitted changes is refused); reclaim removes the dock on the Harbor. The end-to-end case runs a
    /// whole mission with the Admiral's data folder and the Harbor's docks folder apart and checks that no Admiral-side
    /// path is used.
    /// </summary>
    public sealed class HarborDockLifecycleSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.HarborDockLifecycle";
        private const string? UserId = null;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("routing_skips_harbor_that_cannot_serve_vessel", "Routing asks each eligible Harbor and places the dock on the one that can serve the vessel", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor without = await s.ConnectAsync("hbr_a_without", new HarborDockSettings { DocksDirectory = git.HarborDocks, ReposDirectory = git.HarborRepos }).ConfigureAwait(false);
                HarborDockSettings mapped = git.Settings.Clone();
                mapped.Repositories.Add(new HarborRepositoryMapping("app", git.Checkout));
                using InProcessHarbor with = await s.ConnectAsync("hbr_b_with", mapped).ConfigureAwait(false);
                Vessel vessel = await s.CreateVesselAsync(null, LandingModeEnum.LocalMerge).ConfigureAwait(false);
                Captain captain = await s.CreateCaptainAsync().ConfigureAwait(false);
                Mission mission = await s.CreateMissionAsync(vessel).ConfigureAwait(false);

                DockPlacement placement = await s.Handler.Placement.ResolveDockPlacementAsync(mission, captain, vessel).ConfigureAwait(false);

                AssertFalse(placement.Wait, placement.Reason);
                AssertEqual("hbr_b_with", placement.HarborId, "the Harbor with a checkout of the vessel");
            }));

            cases.Add(CaseAsync("admiral_local_repository_is_not_cloned_on_harbor", "A vessel whose repository is a folder on the Admiral host keeps its dock on the Admiral; a Harbor that would only clone it is skipped, one with a mapped checkout is still used", TestTags.Negative, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor cloneOnly = await s.ConnectAsync("hbr_clone_only", new HarborDockSettings { DocksDirectory = git.HarborDocks, ReposDirectory = git.HarborRepos }).ConfigureAwait(false);
                Vessel vessel = await s.CreateVesselAsync(git.Origin, LandingModeEnum.LocalMerge).ConfigureAwait(false);
                Captain captain = await s.CreateCaptainAsync().ConfigureAwait(false);

                DockPlacement placement = await s.Handler.Placement.ResolveDockPlacementAsync(await s.CreateMissionAsync(vessel).ConfigureAwait(false), captain, vessel).ConfigureAwait(false);
                AssertFalse(placement.Wait, placement.Reason);
                AssertNull(placement.HarborId, "a battery fixture or local-path vessel stays on the Admiral host");
                AssertContains("is a path on the Admiral host", placement.Reason, "the reason says why the Harbor was skipped");

                HarborDockSettings mapped = git.Settings.Clone();
                mapped.Repositories.Add(new HarborRepositoryMapping("app", git.Checkout));
                using InProcessHarbor withCheckout = await s.ConnectAsync("hbr_mapped", mapped).ConfigureAwait(false);
                DockPlacement mappedPlacement = await s.Handler.Placement.ResolveDockPlacementAsync(await s.CreateMissionAsync(vessel).ConfigureAwait(false), captain, vessel).ConfigureAwait(false);
                AssertEqual("hbr_mapped", mappedPlacement.HarborId, "a Harbor with its own checkout of the vessel still serves it");
            }));

            cases.Add(CaseAsync("battery_fixture_vessel_runs_on_admiral", "A battery fixture vessel's mission dock goes on the Admiral host without asking any Harbor, even one that maps a checkout to its name; with requireHarborForLaunch on it waits and says why", TestTags.Negative, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                s.Settings.DataDirectory = git.AdmiralData;
                HarborDockSettings mapped = git.Settings.Clone();
                mapped.Repositories.Add(new HarborRepositoryMapping("app", git.Checkout));
                using InProcessHarbor harbor = await s.ConnectAsync("hbr_battery_mapped", mapped).ConfigureAwait(false);
                Vessel vessel = await s.CreateVesselAsync(Path.Combine(BatteryFixtureService.RootFor(git.AdmiralData), "csharp", "origin.git"), LandingModeEnum.None).ConfigureAwait(false);
                Captain captain = await s.CreateCaptainAsync().ConfigureAwait(false);

                DockPlacement placement = await s.Handler.Placement.ResolveDockPlacementAsync(await s.CreateMissionAsync(vessel).ConfigureAwait(false), captain, vessel).ConfigureAwait(false);
                AssertFalse(placement.Wait, placement.Reason);
                AssertNull(placement.HarborId, "a battery run is not routed to a Harbor");
                AssertContains("battery fixture", placement.Reason, "the reason names the battery fixture");

                s.Settings.RequireHarborForLaunch = true;
                DockPlacement required = await s.Handler.Placement.ResolveDockPlacementAsync(await s.CreateMissionAsync(vessel).ConfigureAwait(false), captain, vessel).ConfigureAwait(false);
                AssertTrue(required.Wait, "policy forbids the Admiral host, and no Harbor can serve a battery fixture");
                AssertNull(required.HarborId);
                AssertContains("battery fixture", required.Reason);
            }));

            cases.Add(CaseAsync("harbor_refuses_path_that_does_not_exist_here", "A Harbor asked to serve a vessel whose repository is a path that does not exist on its machine says so instead of offering a clone that cannot work", TestTags.Negative, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectAsync("hbr_remote_path", new HarborDockSettings { DocksDirectory = git.HarborDocks, ReposDirectory = git.HarborRepos }).ConfigureAwait(false);
                string missing = Path.Combine(git.Root, "only-on-another-host", "origin.git");
                Vessel vessel = await s.CreateVesselAsync(missing, LandingModeEnum.LocalMerge).ConfigureAwait(false);

                DockPlacement placement = await s.Handler.Placement.ResolveDockPlacementAsync(await s.CreateMissionAsync(vessel).ConfigureAwait(false), await s.CreateCaptainAsync().ConfigureAwait(false), vessel).ConfigureAwait(false);
                AssertNull(placement.HarborId, "the Harbor cannot serve it");
                AssertContains("does not exist here", placement.Reason, "the Harbor's refusal is in the reason");
            }));

            cases.Add(CaseAsync("branch_on_admiral_keeps_dock_on_admiral", "A later stage whose branch an earlier stage built on the Admiral host stays on the Admiral even when a capable Harbor is connected", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                HarborDockSettings mapped = git.Settings.Clone();
                mapped.Repositories.Add(new HarborRepositoryMapping("app", git.Checkout));
                using InProcessHarbor with = await s.ConnectAsync("hbr_capable", mapped).ConfigureAwait(false);
                Vessel vessel = await s.CreateVesselAsync(null, LandingModeEnum.LocalMerge).ConfigureAwait(false);
                Captain captain = await s.CreateCaptainAsync().ConfigureAwait(false);
                Mission mission = await s.CreateMissionAsync(vessel).ConfigureAwait(false);
                mission.BranchName = "armada/admiral-built";
                await s.Db.Driver.Missions.UpdateAsync(mission).ConfigureAwait(false);
                await s.Db.Driver.Docks.CreateAsync(new Dock(vessel.Id) { BranchName = "armada/admiral-built", WorktreePath = "/admiral/docks/earlier", Active = false }).ConfigureAwait(false);

                DockPlacement placement = await s.Handler.Placement.ResolveDockPlacementAsync(mission, captain, vessel).ConfigureAwait(false);
                AssertFalse(placement.Wait, placement.Reason);
                AssertNull(placement.HarborId, "the Admiral host, where the branch is");
                AssertContains("Admiral host's repository", placement.Reason);

                s.Settings.RequireHarborForLaunch = true;
                DockPlacement required = await s.Handler.Placement.ResolveDockPlacementAsync(mission, captain, vessel).ConfigureAwait(false);
                AssertEqual("hbr_capable", required.HarborId, "policy wins; the commit-continuity check then guards the stage");
            }));

            cases.Add(CaseAsync("routing_waits_when_required_and_none_can_serve", "With requireHarborForLaunch on and no Harbor able to serve the vessel the mission waits, and the reason says what to set", TestTags.Negative, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                s.Settings.RequireHarborForLaunch = true;
                using InProcessHarbor harbor = await s.ConnectAsync("hbr_none", git.Settings.Clone()).ConfigureAwait(false);
                Vessel vessel = await s.CreateVesselAsync(null, LandingModeEnum.LocalMerge).ConfigureAwait(false);
                Captain captain = await s.CreateCaptainAsync().ConfigureAwait(false);
                Mission mission = await s.CreateMissionAsync(vessel).ConfigureAwait(false);

                DockPlacement placement = await s.Handler.Placement.ResolveDockPlacementAsync(mission, captain, vessel).ConfigureAwait(false);
                bool assigned = await s.Missions.TryAssignAsync(mission, vessel).ConfigureAwait(false);

                AssertTrue(placement.Wait, "the mission waits");
                AssertNull(placement.HarborId);
                AssertContains("hbr_none", placement.Reason, "the reason names the Harbor");
                AssertContains(vessel.Name, placement.Reason, "the reason names the vessel");
                AssertContains("Harbor > Settings > Repositories", placement.Reason, "the reason says what to set");
                AssertFalse(assigned, "nothing was assigned");
                Mission? stored = await s.Db.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.Pending, stored!.Status);
                AssertEqual(0, (await s.Db.Driver.Docks.EnumerateByVesselAsync(vessel.Id).ConfigureAwait(false)).Count, "no dock was created anywhere");
            }));

            cases.Add(CaseAsync("routing_uses_admiral_when_none_can_serve_without_policy", "With requireHarborForLaunch off and no Harbor able to serve the vessel the dock goes on the Admiral host", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectAsync("hbr_cannot", git.Settings.Clone()).ConfigureAwait(false);
                Vessel vessel = await s.CreateVesselAsync(null, LandingModeEnum.LocalMerge).ConfigureAwait(false);

                DockPlacement placement = await s.Handler.Placement.ResolveDockPlacementAsync(await s.CreateMissionAsync(vessel).ConfigureAwait(false), await s.CreateCaptainAsync().ConfigureAwait(false), vessel).ConfigureAwait(false);

                AssertFalse(placement.Wait, "no policy requires a Harbor");
                AssertNull(placement.HarborId, "the Admiral host");
            }));

            cases.Add(CaseAsync("older_harbor_keeps_docks_on_admiral", "A Harbor that does not create docks is never asked; the dock goes on the Admiral host as before", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor older = await s.ConnectAsync("hbr_older", null).ConfigureAwait(false);
                Vessel vessel = await s.CreateVesselAsync(git.Origin, LandingModeEnum.LocalMerge).ConfigureAwait(false);

                DockPlacement placement = await s.Handler.Placement.ResolveDockPlacementAsync(await s.CreateMissionAsync(vessel).ConfigureAwait(false), await s.CreateCaptainAsync().ConfigureAwait(false), vessel).ConfigureAwait(false);

                AssertFalse(placement.Wait, placement.Reason);
                AssertNull(placement.HarborId, "the Admiral host");
                AssertFalse(s.Manager.HostsDocks("hbr_older"), "it did not advertise Harbor-side docks");
            }));

            cases.Add(CaseAsync("local_merge_lands_into_harbor_checkout", "LocalMerge on a Harbor dock merges into the user's checkout on the Harbor and does not push", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_land_local").ConfigureAwait(false);
                LandingRun run = await s.RunLandingAsync("hbr_land_local", LandingModeEnum.LocalMerge).ConfigureAwait(false);

                AssertEqual(MissionStatusEnum.Complete, run.Mission.Status, run.Mission.FailureReason);
                AssertTrue(await HarborDockGitFixture.TreeHasFileAsync(git.Checkout, "refs/heads/main", "landed.txt").ConfigureAwait(false), "merged into the checkout's main");
                AssertFalse(await HarborDockGitFixture.TreeHasFileAsync(git.Origin, "refs/heads/main", "landed.txt").ConfigureAwait(false), "LocalMerge does not push");
                AssertNotNull(run.Mission.DiffSnapshot, "the diff was captured on the Harbor");
                AssertEqual(run.WorkCommit, run.Mission.CommitHash, "the commit was captured on the Harbor");
            }));

            cases.Add(CaseAsync("merge_and_push_pushes_from_harbor_checkout", "MergeAndPush on a Harbor dock merges into the checkout and pushes it to the origin", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_land_push").ConfigureAwait(false);
                LandingRun run = await s.RunLandingAsync("hbr_land_push", LandingModeEnum.MergeAndPush).ConfigureAwait(false);

                AssertEqual(MissionStatusEnum.Complete, run.Mission.Status, run.Mission.FailureReason);
                AssertTrue(await HarborDockGitFixture.TreeHasFileAsync(git.Origin, "refs/heads/main", "landed.txt").ConfigureAwait(false), "pushed to the origin");
                AssertNull(await HarborDockGitFixture.ResolveAsync(git.Checkout, "refs/heads/" + run.Dock.BranchName).ConfigureAwait(false), "the mission branch was cleaned up in the user's repository");
            }));

            cases.Add(CaseAsync("pull_request_pushes_and_runs_gh_on_harbor", "PullRequest on a Harbor dock pushes the branch and opens the pull request from the Harbor", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_land_pr").ConfigureAwait(false);
                LandingRun run = await s.RunLandingAsync("hbr_land_pr", LandingModeEnum.PullRequest).ConfigureAwait(false);

                AssertEqual(MissionStatusEnum.PullRequestOpen, run.Mission.Status, run.Mission.FailureReason);
                AssertEqual(FakeGhHostCommandExecutor.PullRequestUrl, run.Mission.PrUrl);
                AssertEqual(run.WorkCommit, await HarborDockGitFixture.ResolveAsync(git.Origin, "refs/heads/" + run.Dock.BranchName).ConfigureAwait(false), "the branch was pushed from the Harbor dock");
                List<HostCommandRequest> gh = s.Gh.GhCalls();
                AssertTrue(gh.Count > 0, "gh ran on the Harbor");
                AssertEqual(run.Dock.WorktreePath, gh[0].WorkingDirectory, "gh ran in the Harbor dock");
                AssertFalse(await HarborDockGitFixture.TreeHasFileAsync(git.Checkout, "refs/heads/main", "landed.txt").ConfigureAwait(false), "nothing was merged locally");
            }));

            cases.Add(CaseAsync("merge_queue_processes_on_harbor", "A merge queue entry for a Harbor dock is merged and pushed from the Harbor's repository, not from an Admiral clone", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_land_queue").ConfigureAwait(false);
                LandingRun run = await s.RunLandingAsync("hbr_land_queue", LandingModeEnum.MergeQueue).ConfigureAwait(false);

                MergeEntry entry = (await s.MergeQueue.ListAsync().ConfigureAwait(false)).Single(e => e.MissionId == run.Mission.Id);
                MergeEntry? processed = await s.MergeQueue.ProcessSingleAsync(entry.Id).ConfigureAwait(false);
                AssertNotNull(processed, "processed");
                AssertEqual(MergeStatusEnum.Landed, processed.Status, processed.TestOutput);
                AssertTrue(await HarborDockGitFixture.TreeHasFileAsync(git.Origin, "refs/heads/main", "landed.txt").ConfigureAwait(false), "pushed to the origin's main");
                AssertFalse(Directory.Exists(Path.Combine(git.AdmiralData, "repos")), "no Admiral-side clone was used");
            }));

            cases.Add(CaseAsync("merge_queue_waits_when_harbor_drops_after_its_check", "A Harbor that drops between the merge queue's Harbor check and host resolution leaves the entry queued, not failed", TestTags.Negative, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_queue_window").ConfigureAwait(false);
                try
                {
                    LandingRun run = await s.RunLandingAsync("hbr_queue_window", LandingModeEnum.MergeQueue).ConfigureAwait(false);
                    MergeEntry entry = (await s.MergeQueue.ListAsync().ConfigureAwait(false)).Single(e => e.MissionId == run.Mission.Id);
                    s.MergeQueue.Hosts.AfterHarborCheck = async (CancellationToken token) => await harbor.DisconnectAsync().ConfigureAwait(false);
                    MergeEntry? waiting = await s.MergeQueue.ProcessSingleAsync(entry.Id).ConfigureAwait(false);
                    s.MergeQueue.Hosts.AfterHarborCheck = null;
                    AssertNotNull(waiting, "processed");
                    AssertEqual(MergeStatusEnum.Queued, waiting!.Status, "left queued while the Harbor is away: " + waiting.TestOutput);
                    AssertContains("Waiting for Harbor", waiting.TestOutput ?? "");
                    Mission? stillProduced = await s.Db.Driver.Missions.ReadAsync(run.Mission.Id).ConfigureAwait(false);
                    AssertEqual(MissionStatusEnum.WorkProduced, stillProduced!.Status, "the mission is not failed while it waits");
                }
                finally
                {
                    harbor.Dispose();
                }
            }));

            cases.Add(CaseAsync("merge_queue_waits_for_disconnected_harbor", "A merge queue entry whose branch is on a Harbor that is not connected stays queued with a reason naming the Harbor, and lands once it reconnects", TestTags.Negative, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                LandingRun run;
                using (InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_queue_gone").ConfigureAwait(false))
                {
                    run = await s.RunLandingAsync("hbr_queue_gone", LandingModeEnum.MergeQueue).ConfigureAwait(false);
                }

                MergeEntry entry = (await s.MergeQueue.ListAsync().ConfigureAwait(false)).Single(e => e.MissionId == run.Mission.Id);
                MergeEntry? waiting = await s.MergeQueue.ProcessSingleAsync(entry.Id).ConfigureAwait(false);
                AssertNotNull(waiting, "processed");
                AssertEqual(MergeStatusEnum.Queued, waiting!.Status, "left queued while the Harbor is away");
                AssertContains("Waiting for Harbor", waiting.TestOutput ?? "");
                AssertContains("reconnect", waiting.TestOutput ?? "");
                AssertContains("not connected", waiting.TestOutput ?? "");
                Mission? stillProduced = await s.Db.Driver.Missions.ReadAsync(run.Mission.Id).ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.WorkProduced, stillProduced!.Status, "the mission is not failed while it waits");

                List<Mission> reconciled = new List<Mission>();
                s.MergeQueue.OnMissionReconciled = (m) => { lock (reconciled) reconciled.Add(m); return Task.CompletedTask; };
                using (InProcessHarbor back = await s.ConnectMappedAsync("hbr_queue_gone").ConfigureAwait(false))
                {
                    await s.MergeQueue.ProcessQueueAsync().ConfigureAwait(false);
                }

                MergeEntry? landed = await s.MergeQueue.GetAsync(entry.Id).ConfigureAwait(false);
                AssertEqual(MergeStatusEnum.Landed, landed!.Status, landed.TestOutput);
                AssertTrue(await HarborDockGitFixture.TreeHasFileAsync(git.Origin, "refs/heads/main", "landed.txt").ConfigureAwait(false), "pushed to the origin's main");
                Mission? complete = await s.Db.Driver.Missions.ReadAsync(run.Mission.Id).ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.Complete, complete!.Status);
                AssertEqual(1, reconciled.Count, "OnMissionReconciled raised once");
                AssertEqual(MissionStatusEnum.Complete, reconciled[0].Status);
                List<ArmadaEvent> events = await s.Db.Driver.Events.EnumerateRecentAsync(100).ConfigureAwait(false);
                AssertTrue(events.Any(e => e.EventType == "mission.completed" && e.MissionId == run.Mission.Id), "mission.completed recorded");
            }));

            cases.Add(CaseAsync("merge_queue_failure_reconciles_mission", "A merge queue entry the Admiral cannot process fails and moves its mission to LandingFailed with the reason", TestTags.Negative, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                Vessel vessel = await s.CreateVesselAsync(git.Origin, LandingModeEnum.MergeQueue).ConfigureAwait(false);
                vessel.LocalPath = Path.Combine(git.AdmiralData, "repos", "missing.git");
                await s.Db.Driver.Vessels.UpdateAsync(vessel).ConfigureAwait(false);
                Mission mission = await s.CreateMissionAsync(vessel).ConfigureAwait(false);
                mission.Status = MissionStatusEnum.WorkProduced;
                await s.Db.Driver.Missions.UpdateAsync(mission).ConfigureAwait(false);
                MergeEntry entry = new MergeEntry("armada/no-clone", "main") { VesselId = vessel.Id, MissionId = mission.Id };
                entry = await s.MergeQueue.EnqueueAsync(entry).ConfigureAwait(false);

                MergeEntry? processed = await s.MergeQueue.ProcessSingleAsync(entry.Id).ConfigureAwait(false);

                AssertEqual(MergeStatusEnum.Failed, processed!.Status);
                Mission? stored = await s.Db.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.LandingFailed, stored!.Status, "the mission does not stay WorkProduced");
                AssertContains("no clone", stored.FailureReason ?? "");
            }));

            cases.Add(CaseAsync("merge_queue_manual_entry_resolves_harbor_by_branch", "A manual merge queue entry with no mission resolves the Harbor from the most recent dock on its branch", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_queue_manual").ConfigureAwait(false);
                LandingRun run = await s.RunLandingAsync("hbr_queue_manual", LandingModeEnum.None).ConfigureAwait(false);
                Mission cleared = (await s.Db.Driver.Missions.ReadAsync(run.Mission.Id).ConfigureAwait(false))!;
                cleared.DockId = null;
                await s.Db.Driver.Missions.UpdateAsync(cleared).ConfigureAwait(false);

                MergeEntry entry = new MergeEntry(run.Dock.BranchName!, "main") { VesselId = run.Dock.VesselId };
                entry = await s.MergeQueue.EnqueueAsync(entry).ConfigureAwait(false);
                MergeEntry? processed = await s.MergeQueue.ProcessSingleAsync(entry.Id).ConfigureAwait(false);

                AssertEqual(MergeStatusEnum.Landed, processed!.Status, processed.TestOutput);
                AssertTrue(await HarborDockGitFixture.TreeHasFileAsync(git.Origin, "refs/heads/main", "landed.txt").ConfigureAwait(false), "pushed from the Harbor's repository");
                AssertFalse(Directory.Exists(Path.Combine(git.AdmiralData, "repos")), "no Admiral-side clone was used");
            }));

            cases.Add(CaseAsync("merge_queue_delete_failed_entry_keeps_branch", "Deleting a Failed merge queue entry keeps its branch in the user's repository and on the remote", TestTags.Negative, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_queue_delete").ConfigureAwait(false);
                LandingRun run = await s.RunLandingAsync("hbr_queue_delete", LandingModeEnum.MergeQueue).ConfigureAwait(false);
                await HarborDockGitFixture.GitAsync(git.Checkout, "push", "origin", run.Dock.BranchName!).ConfigureAwait(false);
                await s.Docks.ReclaimAsync(run.Dock.Id, forceReason: "test releases the dock").ConfigureAwait(false);
                MergeEntry entry = (await s.MergeQueue.ListAsync().ConfigureAwait(false)).Single(e => e.MissionId == run.Mission.Id);
                entry.Status = MergeStatusEnum.Failed;
                await s.Db.Driver.MergeEntries.UpdateAsync(entry).ConfigureAwait(false);

                bool deleted = await s.MergeQueue.DeleteAsync(entry.Id).ConfigureAwait(false);

                AssertTrue(deleted, "the entry was deleted");
                AssertEqual(run.WorkCommit, await HarborDockGitFixture.ResolveAsync(git.Checkout, "refs/heads/" + run.Dock.BranchName).ConfigureAwait(false), "the local branch is kept");
                AssertEqual(run.WorkCommit, await HarborDockGitFixture.ResolveAsync(git.Origin, "refs/heads/" + run.Dock.BranchName).ConfigureAwait(false), "the remote branch is kept");
            }));

            cases.Add(CaseAsync("merge_queue_delete_cancelled_unmerged_keeps_branch", "Deleting a Cancelled entry whose branch is not merged keeps the branch; a Landed entry's branch is deleted", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_queue_cancel").ConfigureAwait(false);
                LandingRun run = await s.RunLandingAsync("hbr_queue_cancel", LandingModeEnum.MergeQueue).ConfigureAwait(false);
                await s.Docks.ReclaimAsync(run.Dock.Id, forceReason: "test releases the dock").ConfigureAwait(false);
                MergeEntry entry = (await s.MergeQueue.ListAsync().ConfigureAwait(false)).Single(e => e.MissionId == run.Mission.Id);
                await s.MergeQueue.CancelAsync(entry.Id).ConfigureAwait(false);

                AssertTrue(await s.MergeQueue.DeleteAsync(entry.Id).ConfigureAwait(false), "the cancelled entry was deleted");
                AssertEqual(run.WorkCommit, await HarborDockGitFixture.ResolveAsync(git.Checkout, "refs/heads/" + run.Dock.BranchName).ConfigureAwait(false), "an unmerged cancelled branch is kept");

                MergeEntry again = await s.MergeQueue.EnqueueAsync(new MergeEntry(run.Dock.BranchName!, "main") { VesselId = run.Dock.VesselId, MissionId = run.Mission.Id }).ConfigureAwait(false);
                MergeEntry? landed = await s.MergeQueue.ProcessSingleAsync(again.Id).ConfigureAwait(false);
                AssertEqual(MergeStatusEnum.Landed, landed!.Status, landed.TestOutput);
                AssertTrue(await s.MergeQueue.DeleteAsync(again.Id).ConfigureAwait(false), "the landed entry was deleted");
                AssertNull(await HarborDockGitFixture.ResolveAsync(git.Checkout, "refs/heads/" + run.Dock.BranchName).ConfigureAwait(false), "a landed branch is cleaned up");
            }));

            cases.Add(CaseAsync("merge_queue_prunes_leftover_integration_worktrees", "Processing an entry on a Harbor first removes integration worktrees and branches an earlier, interrupted run left there", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_queue_prune").ConfigureAwait(false);
                LandingRun run = await s.RunLandingAsync("hbr_queue_prune", LandingModeEnum.MergeQueue).ConfigureAwait(false);
                string leftoverBranch = "armada/merge-queue/mq_mrg_interrupted_20200101000000";
                string leftoverPath = Path.Combine(git.HarborDocks, "mq_mrg_interrupted_20200101000000");
                await HarborDockGitFixture.GitAsync(git.Checkout, "worktree", "add", "-b", leftoverBranch, leftoverPath, "main").ConfigureAwait(false);
                string orphanBranch = "armada/merge-queue/mq_mrg_orphan_20200101000000";
                await HarborDockGitFixture.GitAsync(git.Checkout, "branch", orphanBranch, "main").ConfigureAwait(false);

                MergeEntry entry = (await s.MergeQueue.ListAsync().ConfigureAwait(false)).Single(e => e.MissionId == run.Mission.Id);
                MergeEntry? processed = await s.MergeQueue.ProcessSingleAsync(entry.Id).ConfigureAwait(false);

                AssertEqual(MergeStatusEnum.Landed, processed!.Status, processed.TestOutput);
                AssertFalse(Directory.Exists(leftoverPath), "the leftover integration worktree was removed");
                AssertNull(await HarborDockGitFixture.ResolveAsync(git.Checkout, "refs/heads/" + leftoverBranch).ConfigureAwait(false), "its branch was deleted");
                AssertNull(await HarborDockGitFixture.ResolveAsync(git.Checkout, "refs/heads/" + orphanBranch).ConfigureAwait(false), "an integration branch whose worktree is gone was deleted");
                string remaining = await HarborDockGitFixture.GitAsync(git.Checkout, "for-each-ref", "refs/heads/armada/merge-queue/").ConfigureAwait(false);
                AssertEqual(String.Empty, remaining, "no integration branches remain");
            }));

            cases.Add(CaseAsync("missing_diff_preserves_real_unlanded_branch", "Missing diff snapshot keeps real Harbor work recoverable without completing or deleting its branch", TestTags.Negative, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_missing_diff").ConfigureAwait(false);
                LandingRun run = await s.RunLandingAsync("hbr_missing_diff", LandingModeEnum.LocalMerge, captureDiff: false).ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.WorkProduced, run.Mission.Status, "missing evidence is not successful landing");
                AssertTrue(run.Mission.CommitHash == null || run.Mission.CommitHash == run.WorkCommit, "only the unlanded work commit may be recorded");
                AssertNull(run.Mission.CompletedUtc, "not completed");
                AssertContains("Work remains unlanded", run.Mission.FailureReason!);
                AssertEqual(run.WorkCommit, await HarborDockGitFixture.ResolveAsync(run.Dock.RepositoryPath!, "refs/heads/" + run.Dock.BranchName).ConfigureAwait(false), "the branch still holds the work");
                AssertFalse(await HarborDockGitFixture.TreeHasFileAsync(git.Origin, "refs/heads/main", "landed.txt").ConfigureAwait(false), "work is not on main");
                AssertFalse((await s.Db.Driver.Events.EnumerateByMissionAsync(run.Mission.Id).ConfigureAwait(false)).Any(e => e.EventType == "mission.completed"), "no false completion event");
            }));

            cases.Add(CaseAsync("merge_queue_refuses_already_landed", "Enqueueing a mission that already landed, or a branch already in the target, is refused with a reason", TestTags.Negative, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_queue_landed").ConfigureAwait(false);
                LandingRun run = await s.RunLandingAsync("hbr_queue_landed", LandingModeEnum.MergeQueue).ConfigureAwait(false);
                MergeEntry entry = (await s.MergeQueue.ListAsync().ConfigureAwait(false)).Single(e => e.MissionId == run.Mission.Id);

                AssertNull(await s.MergeQueue.GetAlreadyLandedReasonAsync(new MergeEntry(run.Dock.BranchName!, "main") { VesselId = run.Dock.VesselId, MissionId = run.Mission.Id }).ConfigureAwait(false), "not landed yet");
                string? producedCommit = run.Mission.CommitHash;
                run.Mission.Status = MissionStatusEnum.Complete;
                run.Mission.CommitHash = null;
                await s.Db.Driver.Missions.UpdateAsync(run.Mission).ConfigureAwait(false);
                string? mismatch = await s.MergeQueue.GetAlreadyLandedReasonAsync(new MergeEntry(run.Dock.BranchName!, "main") { VesselId = run.Dock.VesselId, MissionId = run.Mission.Id }).ConfigureAwait(false);
                AssertContains("status mismatch", mismatch!);
                AssertFalse(mismatch!.Contains("already landed", StringComparison.Ordinal), "status alone does not establish landing");
                run.Mission.Status = MissionStatusEnum.WorkProduced;
                run.Mission.CommitHash = producedCommit;
                // A plain update never leaves Complete, so restore the fixture through the explicit status guard.
                AssertTrue(await s.Db.Driver.Missions.TryUpdateIfStatusAsync(run.Mission, new[] { MissionStatusEnum.Complete }).ConfigureAwait(false), "fixture restored");
                await s.MergeQueue.ProcessSingleAsync(entry.Id).ConfigureAwait(false);

                string? missionReason = await s.MergeQueue.GetAlreadyLandedReasonAsync(new MergeEntry(run.Dock.BranchName!, "main") { VesselId = run.Dock.VesselId, MissionId = run.Mission.Id }).ConfigureAwait(false);
                AssertNotNull(missionReason, "a Complete mission is refused");
                AssertContains("already landed", missionReason!);

                // A legacy Complete row without a commit can still have real branch-containment evidence.
                Mission landed = (await s.Db.Driver.Missions.ReadAsync(run.Mission.Id).ConfigureAwait(false))!;
                landed.CommitHash = null;
                await s.Db.Driver.Missions.UpdateAsync(landed).ConfigureAwait(false);
                string? containedReason = await s.MergeQueue.GetAlreadyLandedReasonAsync(new MergeEntry(run.Dock.BranchName!, "main") { VesselId = run.Dock.VesselId, MissionId = run.Mission.Id }).ConfigureAwait(false);
                AssertNotNull(containedReason, "containment is evidence without a recorded commit");
                AssertContains("already contained", containedReason!);

                await HarborDockGitFixture.GitAsync(git.Checkout, "fetch", "origin").ConfigureAwait(false);
                string? branchReason = await s.MergeQueue.GetAlreadyLandedReasonAsync(new MergeEntry(run.Dock.BranchName!, "main") { VesselId = run.Dock.VesselId }).ConfigureAwait(false);
                AssertNotNull(branchReason, "a branch already in the target is refused");
                AssertContains("already contained in main", branchReason!);
            }));

            cases.Add(CaseAsync("merge_and_push_restores_users_branch", "MergeAndPush into a checkout that is on another branch lands on main, pushes main, and returns the checkout to the user's branch", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_land_restore").ConfigureAwait(false);
                await HarborDockGitFixture.GitAsync(git.Checkout, "checkout", "-b", "my-feature").ConfigureAwait(false);
                string featureTip = await HarborDockGitFixture.CommitFileAsync(git.Checkout, "feature.txt", "mine\n", "My work").ConfigureAwait(false);

                LandingRun run = await s.RunLandingAsync("hbr_land_restore", LandingModeEnum.MergeAndPush).ConfigureAwait(false);

                AssertEqual(MissionStatusEnum.Complete, run.Mission.Status, run.Mission.FailureReason);
                AssertEqual("my-feature", await HarborDockGitFixture.GitAsync(git.Checkout, "symbolic-ref", "--short", "HEAD").ConfigureAwait(false), "the checkout is back on the user's branch");
                AssertEqual(featureTip, await HarborDockGitFixture.ResolveAsync(git.Checkout, "refs/heads/my-feature").ConfigureAwait(false), "the user's branch was not changed");
                AssertTrue(await HarborDockGitFixture.TreeHasFileAsync(git.Origin, "refs/heads/main", "landed.txt").ConfigureAwait(false), "main was pushed");
                AssertFalse(await HarborDockGitFixture.TreeHasFileAsync(git.Origin, "refs/heads/main", "feature.txt").ConfigureAwait(false), "the user's branch was not pushed into main");
                AssertNull(await HarborDockGitFixture.ResolveAsync(git.Origin, "refs/heads/my-feature").ConfigureAwait(false), "the user's branch was not pushed");
            }));

            cases.Add(CaseAsync("merge_and_push_fast_forwards_behind_main", "MergeAndPush into a checkout whose main is behind origin fast-forwards it first, so the push succeeds", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_land_behind").ConfigureAwait(false);
                string other = Path.Combine(git.Root, "other");
                await HarborDockGitFixture.GitAsync(git.Root, "clone", git.Origin, other).ConfigureAwait(false);
                await HarborDockGitFixture.CommitFileAsync(other, "upstream.txt", "upstream\n", "Upstream work").ConfigureAwait(false);
                await HarborDockGitFixture.GitAsync(other, "push", "origin", "main").ConfigureAwait(false);

                LandingRun run = await s.RunLandingAsync("hbr_land_behind", LandingModeEnum.MergeAndPush).ConfigureAwait(false);

                AssertEqual(MissionStatusEnum.Complete, run.Mission.Status, run.Mission.FailureReason);
                AssertTrue(await HarborDockGitFixture.TreeHasFileAsync(git.Origin, "refs/heads/main", "landed.txt").ConfigureAwait(false), "the mission landed on the origin");
                AssertTrue(await HarborDockGitFixture.TreeHasFileAsync(git.Origin, "refs/heads/main", "upstream.txt").ConfigureAwait(false), "the upstream work is kept");
            }));

            cases.Add(CaseAsync("merge_and_push_preserves_unpushed_main", "MergeAndPush publishes isolated work without leaking or changing unpublished checkout commits", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_land_ahead").ConfigureAwait(false);
                string localTip = await HarborDockGitFixture.CommitFileAsync(git.Checkout, "local-only.txt", "local\n", "Unpushed work").ConfigureAwait(false);

                LandingRun run = await s.RunLandingAsync("hbr_land_ahead", LandingModeEnum.MergeAndPush).ConfigureAwait(false);

                AssertEqual(MissionStatusEnum.Complete, run.Mission.Status, run.Mission.FailureReason);
                AssertFalse(await HarborDockGitFixture.TreeHasFileAsync(git.Origin, "refs/heads/main", "local-only.txt").ConfigureAwait(false), "Unpublished user work is never published");
                AssertEqual(localTip, await HarborDockGitFixture.ResolveAsync(git.Checkout, "refs/heads/main").ConfigureAwait(false), "main was not merged into");
                AssertTrue(await HarborDockGitFixture.TreeHasFileAsync(git.Origin, "refs/heads/main", "landed.txt").ConfigureAwait(false), "Only isolated mission work is pushed");
            }));

            cases.Add(CaseAsync("local_merge_uses_merge_commit_template", "LocalMerge fast-forwards the verified commit without creating an untested merge commit", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                s.Settings.MessageTemplates.EnableCommitMetadata = true;
                s.Settings.MessageTemplates.MergeCommitTemplate = "Land {MissionId}";
                using InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_land_template").ConfigureAwait(false);

                LandingRun run = await s.RunLandingAsync("hbr_land_template", LandingModeEnum.LocalMerge).ConfigureAwait(false);

                AssertEqual(MissionStatusEnum.Complete, run.Mission.Status, run.Mission.FailureReason);
                string parents = await HarborDockGitFixture.GitAsync(git.Checkout, "rev-list", "--parents", "-n", "1", "refs/heads/main").ConfigureAwait(false);
                AssertEqual(2, parents.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length, "No extra merge commit after verification");
                AssertEqual(run.WorkCommit, await HarborDockGitFixture.ResolveAsync(git.Checkout, "refs/heads/main").ConfigureAwait(false), "The target is the verified SHA");
                string subject = await HarborDockGitFixture.GitAsync(git.Checkout, "log", "-1", "--format=%s", "refs/heads/main").ConfigureAwait(false);
                AssertEqual("Mission work", subject, "The verified commit is not rewritten to apply a template");
            }));

            cases.Add(CaseAsync("local_merge_refuses_dirty_checkout", "LocalMerge into a Harbor checkout with uncommitted changes is refused and the changes are kept", TestTags.Negative, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_land_dirty").ConfigureAwait(false);
                string mainBefore = (await HarborDockGitFixture.ResolveAsync(git.Checkout, "refs/heads/main").ConfigureAwait(false))!;
                await File.WriteAllTextAsync(Path.Combine(git.Checkout, "README.md"), "# app, uncommitted\n").ConfigureAwait(false);

                LandingRun run = await s.RunLandingAsync("hbr_land_dirty", LandingModeEnum.LocalMerge).ConfigureAwait(false);

                AssertEqual(MissionStatusEnum.LandingFailed, run.Mission.Status);
                AssertEqual(mainBefore, await HarborDockGitFixture.ResolveAsync(git.Checkout, "refs/heads/main").ConfigureAwait(false), "main was not moved");
                AssertEqual("# app, uncommitted\n", await File.ReadAllTextAsync(Path.Combine(git.Checkout, "README.md")).ConfigureAwait(false), "the user's change is kept");
                AssertNotNull(await HarborDockGitFixture.ResolveAsync(git.Checkout, "refs/heads/" + run.Dock.BranchName).ConfigureAwait(false), "the mission branch is kept for a retry");
            }));

            cases.Add(CaseAsync("late_reclaim_preserves_live_job_worktree", "A late reclaim cannot delete a running replacement job's worktree; reclaim works after exit", TestTags.Reliability, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_late_reclaim").ConfigureAwait(false);
                Vessel vessel = await s.CreateVesselAsync(git.Origin, LandingModeEnum.LocalMerge).ConfigureAwait(false);
                Captain captain = await s.CreateCaptainAsync().ConfigureAwait(false);
                Dock dock = await s.Docks.ProvisionOnHarborAsync(vessel, captain, "armada/live-dock", "msn_live", "hbr_late_reclaim").ConfigureAwait(false);
                HarborJobInfo job = HarborJobInfo.FromLaunch(new HarborLaunchRequest { JobId = "replacement", WorkingDirectory = Path.Combine(dock.WorktreePath!, "src") }, DateTime.UtcNow);
                harbor.Client.JobState.AddLiveJob(HarborJobInfo.FromLaunch(new HarborLaunchRequest { JobId = "bad-display-path", WorkingDirectory = "\0" }, DateTime.UtcNow));
                harbor.Client.JobState.AddLiveJob(job);
                HarborDockClient client = new HarborDockClient(s.Manager);
                HarborDockResult? refused = await client.ReclaimAsync(dock, vessel).ConfigureAwait(false);
                AssertNotNull(refused);
                AssertFalse(refused!.Success);
                AssertContains("replacement", refused.Message!);
                AssertTrue(Directory.Exists(dock.WorktreePath!), "The running job keeps its worktree even when stale Admiral cleanup requests it.");
                harbor.Client.JobState.RemoveLiveJob("replacement");
                HarborDockResult? removed = await client.ReclaimAsync(dock, vessel).ConfigureAwait(false);
                AssertTrue(removed!.Success, removed.Message);
                AssertFalse(Directory.Exists(dock.WorktreePath!));
            }));

            cases.Add(CaseAsync("stale_dock_record_cannot_remove_active_path", "Legacy duplicate dock records can be retired or purged without removing a newer active worktree", TestTags.Reliability, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_duplicate_path").ConfigureAwait(false);
                Vessel vessel = await s.CreateVesselAsync(git.Origin, LandingModeEnum.LocalMerge).ConfigureAwait(false);
                Captain captain = await s.CreateCaptainAsync().ConfigureAwait(false);
                Dock live = await s.Docks.ProvisionOnHarborAsync(vessel, captain, "armada/duplicate", "msn_duplicate", "hbr_duplicate_path").ConfigureAwait(false);
                Dock stale = await s.Db.Driver.Docks.CreateAsync(new Dock(vessel.Id) { HarborId = live.HarborId, WorktreePath = live.WorktreePath, RepositoryPath = live.RepositoryPath, Active = true }).ConfigureAwait(false);
                await s.Docks.ReclaimAsync(stale.Id).ConfigureAwait(false);
                AssertTrue(Directory.Exists(live.WorktreePath!), "Late reclaim must preserve the replacement dock.");
                AssertFalse((await s.Db.Driver.Docks.ReadAsync(stale.Id).ConfigureAwait(false))!.Active);
                await s.Docks.PurgeAsync(stale.Id).ConfigureAwait(false);
                AssertTrue(Directory.Exists(live.WorktreePath!), "Deleting a retired legacy record must preserve the replacement dock.");
                await s.Docks.ReclaimAsync(live.Id).ConfigureAwait(false);
                AssertFalse(Directory.Exists(live.WorktreePath!), "The actual owner remains reclaimable.");
            }));

            cases.Add(CaseAsync("redispatch_uses_distinct_dock_generation_paths", "Separate attempts of one mission have distinct paths so old cleanup cannot target a replacement", TestTags.Reliability, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_generations").ConfigureAwait(false);
                Vessel vessel = await s.CreateVesselAsync(git.Origin, LandingModeEnum.LocalMerge).ConfigureAwait(false);
                Captain captain = await s.CreateCaptainAsync().ConfigureAwait(false);
                Dock old = await s.Docks.ProvisionOnHarborAsync(vessel, captain, "armada/old-generation", "msn_same", "hbr_generations").ConfigureAwait(false);
                Dock current = await s.Docks.ProvisionOnHarborAsync(vessel, captain, "armada/current-generation", "msn_same", "hbr_generations").ConfigureAwait(false);
                AssertFalse(old.WorktreePath == current.WorktreePath, "Mission id alone must not identify a physical attempt.");
                await s.Docks.ReclaimAsync(old.Id).ConfigureAwait(false);
                AssertTrue(Directory.Exists(current.WorktreePath!));
                await s.Docks.ReclaimAsync(current.Id).ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("reclaim_removes_dock_on_harbor", "Reclaiming a Harbor dock removes its worktree on the Harbor and releases the dock", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_reclaim").ConfigureAwait(false);
                Vessel vessel = await s.CreateVesselAsync(git.Origin, LandingModeEnum.LocalMerge).ConfigureAwait(false);
                Captain captain = await s.CreateCaptainAsync().ConfigureAwait(false);
                Dock dock = await s.Docks.ProvisionOnHarborAsync(vessel, captain, "armada/reclaim", "msn_reclaim", "hbr_reclaim").ConfigureAwait(false);
                AssertTrue(Directory.Exists(dock.WorktreePath!), "created on the Harbor");

                await s.Docks.ReclaimAsync(dock.Id).ConfigureAwait(false);

                AssertFalse(Directory.Exists(dock.WorktreePath!), "removed on the Harbor");
                AssertFalse((await HarborDockGitFixture.WorktreesAsync(git.Checkout).ConfigureAwait(false)).Contains(PathCanonicalizer.Canonicalize(dock.WorktreePath!)), "pruned from the user's repository");
                Dock? stored = await s.Db.Driver.Docks.ReadAsync(dock.Id).ConfigureAwait(false);
                AssertFalse(stored!.Active, "the dock was released");
            }));

            cases.Add(CaseAsync("offline_reclaim_is_released_after_the_link_returns", "A pipeline handoff whose Harbor is offline leaves the dock pending with its force reason, and the link releases it once (A23, E01, G05)", TestTags.Reliability, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_offline").ConfigureAwait(false);
                Dock dock = await s.ProvisionForAsync("hbr_offline", MissionStatusEnum.WorkProduced).ConfigureAwait(false);
                await harbor.DisconnectAsync().ConfigureAwait(false);
                harbor.Dispose();
                AssertFalse(s.Manager.IsConnected("hbr_offline"), "the Harbor is offline");

                AssertTrue(await s.Docks.ReclaimAsync(dock.Id, forceReason: "pipeline handoff: the next stage takes over").ConfigureAwait(false), "the release is accepted");

                Dock pending = await s.ReadDockAsync(dock.Id).ConfigureAwait(false);
                AssertTrue(Directory.Exists(dock.WorktreePath!), "the worktree is still on the Harbor");
                AssertTrue(pending.Active, "a worktree that is still there is not recorded as released");
                AssertEqual(DockStateEnum.Reclaiming, pending.State);
                AssertNull(pending.CaptainId, "no captain");
                AssertEqual("pipeline handoff: the next stage takes over", pending.ReclaimReason);
                AssertNotNull(pending.ReclaimRequestedUtc);
                AssertEqual(1, pending.ReclaimAttempts);
                AssertContains("not connected", pending.ReclaimLastError ?? "");
                AssertEqual(0, await s.CountReclaimedAsync(dock.Id).ConfigureAwait(false), "nothing says it was reclaimed");

                // A late finalizer without a reason of its own neither loses the stored one nor is refused by the lease.
                AssertTrue(await s.Docks.ReclaimAsync(dock.Id).ConfigureAwait(false));
                s.Docks.UtcNow = () => DateTime.UtcNow.AddHours(1);
                AssertEqual(0, await s.Docks.RetryPendingReclaimsAsync().ConfigureAwait(false), "a Harbor that is away is not asked");
                s.Docks.UtcNow = () => DateTime.UtcNow;
                Dock waiting = await s.ReadDockAsync(dock.Id).ConfigureAwait(false);
                AssertEqual(2, waiting.ReclaimAttempts, "only real attempts count");
                AssertEqual(pending.ReclaimRequestedUtc, waiting.ReclaimRequestedUtc, "the first request time is kept");
                AssertEqual(pending.ReclaimReason, waiting.ReclaimReason);

                using InProcessHarbor back = await s.ConnectMappedAsync("hbr_offline").ConfigureAwait(false);
                AssertEqual(0, await s.Docks.RetryPendingReclaimsAsync("hbr_another").ConfigureAwait(false), "another Harbor's link releases nothing here");
                AssertEqual(1, await s.Docks.RetryPendingReclaimsAsync("hbr_offline").ConfigureAwait(false), "the link releases it at once, before the backoff ends");

                AssertFalse(Directory.Exists(dock.WorktreePath!), "the worktree is gone");
                AssertFalse((await HarborDockGitFixture.WorktreesAsync(git.Checkout).ConfigureAwait(false)).Contains(PathCanonicalizer.Canonicalize(dock.WorktreePath!)), "the branch is free");
                Dock released = await s.ReadDockAsync(dock.Id).ConfigureAwait(false);
                AssertFalse(released.Active);
                AssertEqual(DockStateEnum.Available, released.State);
                AssertNull(released.ReclaimLastError);
                AssertTrue(await s.Docks.ReclaimAsync(dock.Id).ConfigureAwait(false), "a later call has nothing to do");
                AssertEqual(0, await s.Docks.RetryPendingReclaimsAsync().ConfigureAwait(false));
                AssertEqual(1, await s.CountReclaimedAsync(dock.Id).ConfigureAwait(false), "exactly one dock.reclaimed");
            }));

            cases.Add(CaseAsync("health_pass_releases_pending_docks", "The health pass of a restarted Admiral releases a pending dock within 15 seconds of the link, and leaves the backoff to the sweep", TestTags.Reliability, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_health").ConfigureAwait(false);
                Dock dock = await s.ProvisionForAsync("hbr_health", MissionStatusEnum.Complete).ConfigureAwait(false);
                dock.CreatedUtc = DateTime.UtcNow.AddHours(-1);
                await harbor.DisconnectAsync().ConfigureAwait(false);
                harbor.Dispose();
                await s.Docks.ReclaimAsync(dock.Id).ConfigureAwait(false);
                await s.Admiral.Recovery.ReclaimOrphanedDocksAsync(CancellationToken.None).ConfigureAwait(false);
                AssertEqual(1, (await s.ReadDockAsync(dock.Id).ConfigureAwait(false)).ReclaimAttempts, "the orphan pass does not go around the backoff");

                using InProcessHarbor back = await s.ConnectMappedAsync("hbr_health").ConfigureAwait(false);
                System.Diagnostics.Stopwatch sinceLink = System.Diagnostics.Stopwatch.StartNew();
                await s.Admiral.Recovery.ReclaimOrphanedDocksAsync(CancellationToken.None).ConfigureAwait(false);

                AssertFalse(Directory.Exists(dock.WorktreePath!), "gone");
                AssertTrue(sinceLink.Elapsed + TimeSpan.FromSeconds(s.Settings.HeartbeatIntervalSeconds) < TimeSpan.FromSeconds(15), "one interval plus the release take less than 15 seconds: " + sinceLink.Elapsed);
                AssertEqual(1, await s.CountReclaimedAsync(dock.Id).ConfigureAwait(false));
            }));

            cases.Add(CaseAsync("refused_reclaim_backs_off_until_the_job_ends", "A Harbor that refuses keeps the dock pending and is asked after 10 s, 30 s, 1, 2 and then every 5 minutes", TestTags.Reliability, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_refuses").ConfigureAwait(false);
                Dock dock = await s.ProvisionForAsync("hbr_refuses", MissionStatusEnum.Complete).ConfigureAwait(false);
                harbor.Client.JobState.AddLiveJob(HarborJobInfo.FromLaunch(new HarborLaunchRequest { JobId = "still-here", WorkingDirectory = dock.WorktreePath! }, DateTime.UtcNow));

                await s.Docks.ReclaimAsync(dock.Id).ConfigureAwait(false);

                Dock pending = await s.ReadDockAsync(dock.Id).ConfigureAwait(false);
                AssertEqual(DockStateEnum.Reclaiming, pending.State);
                AssertTrue(pending.Active);
                AssertContains("still-here", pending.ReclaimLastError ?? "", "the Harbor's own reason is kept");
                int attempts = 1;
                foreach (int seconds in new[] { 10, 30, 60, 120, 300, 300 })
                {
                    s.Docks.UtcNow = () => DateTime.UtcNow.AddSeconds(seconds - 5);
                    await s.Docks.RetryPendingReclaimsAsync().ConfigureAwait(false);
                    AssertEqual(attempts, (await s.ReadDockAsync(dock.Id).ConfigureAwait(false)).ReclaimAttempts, "not due before " + seconds + " s");
                    s.Docks.UtcNow = () => DateTime.UtcNow.AddSeconds(seconds + 1);
                    await s.Docks.RetryPendingReclaimsAsync().ConfigureAwait(false);
                    attempts++;
                    AssertEqual(attempts, (await s.ReadDockAsync(dock.Id).ConfigureAwait(false)).ReclaimAttempts, "due after " + seconds + " s");
                }
                AssertEqual(0, await s.CountReclaimedAsync(dock.Id).ConfigureAwait(false));
                AssertTrue(Directory.Exists(dock.WorktreePath!));

                harbor.Client.JobState.RemoveLiveJob("still-here");
                AssertEqual(1, await s.Docks.RetryPendingReclaimsAsync().ConfigureAwait(false));
                AssertFalse(Directory.Exists(dock.WorktreePath!));
                AssertEqual(1, await s.CountReclaimedAsync(dock.Id).ConfigureAwait(false));
            }));

            cases.Add(CaseAsync("delete_and_purge_keep_the_record_until_removed", "Deleting or purging a dock whose Harbor is offline says so and keeps the record (F09)", TestTags.Reliability, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_delete").ConfigureAwait(false);
                Dock deleted = await s.ProvisionForAsync("hbr_delete", MissionStatusEnum.LandingFailed).ConfigureAwait(false);
                Dock purged = await s.ProvisionForAsync("hbr_delete", MissionStatusEnum.LandingFailed).ConfigureAwait(false);
                Dock ghost = await s.ProvisionForAsync("hbr_delete", MissionStatusEnum.Complete).ConfigureAwait(false);
                deleted.CaptainId = null;
                await s.Db.Driver.Docks.UpdateAsync(deleted).ConfigureAwait(false);
                ghost.Active = false;
                await s.Db.Driver.Docks.UpdateAsync(ghost).ConfigureAwait(false);
                await harbor.DisconnectAsync().ConfigureAwait(false);
                harbor.Dispose();

                await AssertThrowsAsync<DockReleasePendingException>(() => s.Docks.DeleteAsync(deleted.Id), "delete").ConfigureAwait(false);
                await AssertThrowsAsync<DockReleasePendingException>(() => s.Docks.PurgeAsync(purged.Id), "purge").ConfigureAwait(false);
                await AssertThrowsAsync<DockReleasePendingException>(() => s.Docks.PurgeAsync(ghost.Id), "purge of a dock an older version recorded as released").ConfigureAwait(false);
                foreach (Dock dock in new[] { deleted, purged, ghost })
                {
                    Dock pending = await s.ReadDockAsync(dock.Id).ConfigureAwait(false);
                    AssertTrue(pending.Active);
                    AssertEqual(DockStateEnum.Reclaiming, pending.State);
                }

                using InProcessHarbor back = await s.ConnectMappedAsync("hbr_delete").ConfigureAwait(false);
                AssertEqual(3, await s.Docks.RetryPendingReclaimsAsync().ConfigureAwait(false), "the stored reason passes the lease check");
                AssertFalse(Directory.Exists(deleted.WorktreePath!) || Directory.Exists(purged.WorktreePath!) || Directory.Exists(ghost.WorktreePath!), "all three worktrees are gone");
                AssertTrue(await s.Docks.DeleteAsync(deleted.Id).ConfigureAwait(false));
                await s.Docks.PurgeAsync(purged.Id).ConfigureAwait(false);
                AssertNull(await s.Db.Driver.Docks.ReadAsync(deleted.Id).ConfigureAwait(false));
                AssertNull(await s.Db.Driver.Docks.ReadAsync(purged.Id).ConfigureAwait(false));
            }));

            cases.Add(CaseAsync("purge_of_an_unregistered_harbor_removes_the_record", "A dock whose Harbor is no longer registered can be purged, because nobody can ever confirm it", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                Vessel vessel = await s.CreateVesselAsync(null, LandingModeEnum.LocalMerge).ConfigureAwait(false);
                Dock dock = await s.Db.Driver.Docks.CreateAsync(new Dock(vessel.Id) { HarborId = "hbr_removed", WorktreePath = "/harbor/docks/app/x", RepositoryPath = "/harbor/repos/app.git", BranchName = "armada/x" }).ConfigureAwait(false);
                await AssertThrowsAsync<DockReleasePendingException>(() => s.Docks.DeleteAsync(dock.Id)).ConfigureAwait(false);
                await s.Docks.PurgeAsync(dock.Id).ConfigureAwait(false);
                AssertNull(await s.Db.Driver.Docks.ReadAsync(dock.Id).ConfigureAwait(false));
                AssertEqual(0, await s.CountReclaimedAsync(dock.Id).ConfigureAwait(false), "and it is not called reclaimed");
            }));

            cases.Add(CaseAsync("silent_harbor_is_not_a_removal", "A Harbor that is asked and does not answer, or an Admiral that stops meanwhile, leaves the stored release", TestTags.Reliability, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                Vessel vessel = await s.CreateVesselAsync(null, LandingModeEnum.LocalMerge).ConfigureAwait(false);
                TaskCompletionSource<HarborMessage> asked = new TaskCompletionSource<HarborMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
                HarborHandshake handshake = new HarborHandshake
                {
                    HarborId = "hbr_silent", Name = "silent", ProtocolVersion = HarborProtocol.Version,
                    Capabilities = new List<HarborCapability> { new HarborCapability { Name = HarborProtocol.DockCapability, Available = true } }
                };
                await s.Manager.OnHandshakeAsync(handshake, null, UserId, (message, ct) => { if (message is HarborDockRequest) asked.TrySetResult(message); return Task.CompletedTask; }).ConfigureAwait(false);
                Dock dock = await s.Db.Driver.Docks.CreateAsync(new Dock(vessel.Id) { HarborId = "hbr_silent", WorktreePath = "/harbor/docks/app/x", RepositoryPath = "/harbor/repos/app.git", BranchName = "armada/x" }).ConfigureAwait(false);

                using CancellationTokenSource stop = new CancellationTokenSource();
                Task<bool> stopped = s.Docks.ReclaimAsync(dock.Id, token: stop.Token, forceReason: "handoff");
                await asked.Task.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false);
                stop.Cancel();
                await AssertThrowsAsync<OperationCanceledException>(() => stopped).ConfigureAwait(false);
                Dock pending = await s.ReadDockAsync(dock.Id).ConfigureAwait(false);
                AssertEqual(DockStateEnum.Reclaiming, pending.State, "the request was stored before the Harbor was asked");
                AssertEqual("handoff", pending.ReclaimReason);

                HarborDockClient client = new HarborDockClient(s.Manager) { ReclaimTimeoutMs = 50 };
                AssertEqual(DockRemovalOutcomeEnum.NoAnswer, (await client.RemoveAsync(dock, vessel).ConfigureAwait(false)).Outcome);
                Task<bool> cutOff = s.Docks.ReclaimAsync(dock.Id);
                await Task.Delay(200).ConfigureAwait(false);
                await s.Manager.OnDisconnectedAsync("hbr_silent").ConfigureAwait(false);
                AssertTrue(await cutOff.ConfigureAwait(false));
                pending = await s.ReadDockAsync(dock.Id).ConfigureAwait(false);
                AssertTrue(pending.Active, "a link that closes before the answer proves nothing");
                AssertEqual(DockStateEnum.Reclaiming, pending.State);
                AssertEqual(DockRemovalOutcomeEnum.NotConnected, (await client.RemoveAsync(dock, vessel).ConfigureAwait(false)).Outcome);
                AssertEqual(0, await s.CountReclaimedAsync(dock.Id).ConfigureAwait(false));
            }));

            foreach (bool useMcp in new[] { false, true })
            {
                string surface = useMcp ? "mcp" : "rest";
                cases.Add(CaseAsync("live_server_link_releases_pending_dock_" + surface, "On a running server, deleting a dock of an offline Harbor over " + surface.ToUpperInvariant() + " is a conflict that keeps the dock pending, and the link alone releases it within 15 seconds, once (A23, F09, G05)", TestTags.Reliability, () => LiveLinkReleasesAsync(useMcp)));
            }

            foreach (bool useMcp in new[] { false, true })
            {
                string surface = useMcp ? "mcp" : "rest";
                cases.Add(CaseAsync("live_server_unstick_reports_pending_release_" + surface, "On a running server, unsticking a dock of an offline Harbor over " + surface.ToUpperInvariant() + " says that the release is pending, and says unstuck once the worktree is gone (G05)", TestTags.Reliability, () => LiveUnstickAsync(useMcp)));
            }

            cases.Add(CaseAsync("late_removal_is_confirmed_by_the_next_attempt", "A Harbor that removes the worktree after the Admiral stopped waiting leaves the dock pending; the next attempt finds it gone and records one dock.reclaimed", TestTags.Reliability, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_late").ConfigureAwait(false);
                Dock dock = await s.ProvisionForAsync("hbr_late", MissionStatusEnum.WorkProduced).ConfigureAwait(false);
                dock.State = DockStateEnum.Reclaiming;
                dock.ReclaimRequestedUtc = DateTime.UtcNow;
                dock.ReclaimReason = "pipeline handoff";
                dock.ReclaimAttempts = 1;
                dock.ReclaimLastError = "did not answer";
                await s.Db.Driver.Docks.UpdateAsync(dock).ConfigureAwait(false);
                await HarborDockGitFixture.GitAsync(git.Checkout, "worktree", "remove", "--force", dock.WorktreePath!).ConfigureAwait(false);
                AssertFalse(Directory.Exists(dock.WorktreePath!), "the Harbor finished after the answer was given up on");
                AssertTrue((await s.ReadDockAsync(dock.Id).ConfigureAwait(false)).Active, "nobody confirmed it yet");

                s.Docks.UtcNow = () => DateTime.UtcNow.AddSeconds(11);
                AssertEqual(1, await s.Docks.RetryPendingReclaimsAsync().ConfigureAwait(false));
                Dock released = await s.ReadDockAsync(dock.Id).ConfigureAwait(false);
                AssertFalse(released.Active);
                AssertNull(released.ReclaimReason);
                AssertEqual(0, await s.Docks.RetryPendingReclaimsAsync().ConfigureAwait(false));
                AssertEqual(1, await s.CountReclaimedAsync(dock.Id).ConfigureAwait(false), "exactly one dock.reclaimed");
            }));

            cases.Add(CaseAsync("release_cut_off_by_a_crash_is_resumed", "A release stored before its first attempt ended is resumed by a new dock service, after 10 seconds and not before", TestTags.Reliability, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_crash").ConfigureAwait(false);
                Dock dock = await s.ProvisionForAsync("hbr_crash", MissionStatusEnum.WorkProduced).ConfigureAwait(false);
                dock.State = DockStateEnum.Reclaiming;
                dock.CaptainId = null;
                dock.ReclaimRequestedUtc = DateTime.UtcNow;
                dock.ReclaimReason = "pipeline handoff";
                await s.Db.Driver.Docks.UpdateAsync(dock).ConfigureAwait(false);

                GitService gitService = new GitService(s.Logging);
                DockService restarted = new DockService(s.Logging, s.Db.Driver, s.Settings, gitService) { Hosts = new DockHostResolver(gitService, s.Logging, s.Manager) };
                AssertEqual(0, await restarted.RetryPendingReclaimsAsync().ConfigureAwait(false), "not due yet");
                AssertTrue(Directory.Exists(dock.WorktreePath!));
                restarted.UtcNow = () => DateTime.UtcNow.AddSeconds(11);
                AssertEqual(1, await restarted.RetryPendingReclaimsAsync().ConfigureAwait(false), "the stored reason passes the lease of the WorkProduced mission");
                AssertFalse(Directory.Exists(dock.WorktreePath!));
                AssertEqual(1, await s.CountReclaimedAsync(dock.Id).ConfigureAwait(false));
            }));

            cases.Add(CaseAsync("landing_takes_back_a_dock_of_an_offline_harbor", "A landing that cannot tell whether the worktree exists still withdraws the release, so the returning link leaves the dock alone", TestTags.Reliability, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_take").ConfigureAwait(false);
                Dock dock = await s.ProvisionForAsync("hbr_take", MissionStatusEnum.WorkProduced).ConfigureAwait(false);
                await harbor.DisconnectAsync().ConfigureAwait(false);
                harbor.Dispose();
                await s.Docks.ReclaimAsync(dock.Id, forceReason: "pipeline handoff").ConfigureAwait(false);
                AssertEqual(DockStateEnum.Reclaiming, (await s.ReadDockAsync(dock.Id).ConfigureAwait(false)).State);

                AssertNull(await s.Docks.TakeForLandingAsync(dock).ConfigureAwait(false), "nobody can tell");
                Dock taken = await s.ReadDockAsync(dock.Id).ConfigureAwait(false);
                AssertTrue(taken.Active);
                AssertEqual(DockStateEnum.Available, taken.State);
                AssertNull(taken.ReclaimReason);

                using InProcessHarbor back = await s.ConnectMappedAsync("hbr_take").ConfigureAwait(false);
                s.Docks.UtcNow = () => DateTime.UtcNow.AddHours(1);
                AssertEqual(0, await s.Docks.RetryPendingReclaimsAsync("hbr_take").ConfigureAwait(false));
                AssertTrue(Directory.Exists(dock.WorktreePath!), "the landing keeps its worktree");
                AssertEqual<bool?>(true, await s.Docks.TakeForLandingAsync(dock).ConfigureAwait(false));
                AssertEqual(0, await s.CountReclaimedAsync(dock.Id).ConfigureAwait(false));
            }));

            cases.Add(CaseAsync("unstick_of_a_locked_harbor_worktree_stays_pending", "Unsticking a dock whose worktree git has locked on its Harbor fails with the Harbor's reason and stays pending until it is unlocked, and is then recorded once", TestTags.Reliability, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectMappedAsync("hbr_locked").ConfigureAwait(false);
                Dock dock = await s.ProvisionForAsync("hbr_locked", MissionStatusEnum.Complete).ConfigureAwait(false);
                await HarborDockGitFixture.GitAsync(git.Checkout, "worktree", "lock", dock.WorktreePath!).ConfigureAwait(false);

                DockRemovalResult held = await s.Docks.UnstickAsync(dock.Id).ConfigureAwait(false);
                AssertEqual(DockRemovalOutcomeEnum.Failed, held.Outcome);
                AssertContains("still has the worktree registered", held.Message ?? "");
                Dock pending = await s.ReadDockAsync(dock.Id).ConfigureAwait(false);
                AssertTrue(pending.Active, "its branch is still held");
                AssertEqual(DockStateEnum.Reclaiming, pending.State);
                AssertEqual(held.Message, pending.ReclaimLastError);
                AssertEqual(0, await s.CountReclaimedAsync(dock.Id).ConfigureAwait(false));

                await HarborDockGitFixture.GitAsync(git.Checkout, "worktree", "unlock", dock.WorktreePath!).ConfigureAwait(false);
                s.Docks.UtcNow = () => DateTime.UtcNow.AddSeconds(11);
                AssertEqual(1, await s.Docks.RetryPendingReclaimsAsync().ConfigureAwait(false));
                AssertFalse((await s.ReadDockAsync(dock.Id).ConfigureAwait(false)).Active);
                AssertEqual(DockRemovalOutcomeEnum.Removed, (await s.Docks.UnstickAsync(dock.Id).ConfigureAwait(false)).Outcome);
                AssertEqual(1, await s.CountReclaimedAsync(dock.Id).ConfigureAwait(false));
            }));

            cases.Add(CaseAsync("provision_failure_names_harbor_and_setting", "A Harbor that cannot create the dock fails provisioning with a reason naming the Harbor, the vessel, and the setting", TestTags.Negative, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectAsync("hbr_fail", git.Settings.Clone()).ConfigureAwait(false);
                Vessel vessel = await s.CreateVesselAsync(null, LandingModeEnum.LocalMerge).ConfigureAwait(false);
                Captain captain = await s.CreateCaptainAsync().ConfigureAwait(false);

                DockProvisioningException failure = await CatchAsync(() => s.Docks.ProvisionOnHarborAsync(vessel, captain, "armada/x", "msn_x", "hbr_fail")).ConfigureAwait(false);

                AssertEqual(vessel.Id, failure.VesselId);
                AssertContains("hbr_fail", failure.Message);
                AssertContains(vessel.Name, failure.Message);
                AssertContains("Harbor > Settings > Repositories", failure.Message);
            }));

            cases.Add(CaseAsync("mission_lifecycle_runs_on_harbor_e2e", "A whole mission runs on the Harbor: dock, instructions, launch, landing, and reclaim, with no Admiral-side path used", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                using Scenario s = await Scenario.CreateAsync(git).ConfigureAwait(false);
                HarborDockSettings discovered = git.Settings.Clone();
                discovered.RepositoryRoots.Add(git.CodeRoot);
                using InProcessHarbor harbor = await s.ConnectAsync("hbr_e2e_docks", discovered).ConfigureAwait(false);
                Vessel vessel = await s.CreateVesselAsync(git.Origin, LandingModeEnum.LocalMerge).ConfigureAwait(false);
                await s.CreateCaptainAsync().ConfigureAwait(false);
                Mission mission = await s.CreateMissionAsync(vessel).ConfigureAwait(false);

                bool assigned = await s.Missions.TryAssignAsync(mission, vessel).ConfigureAwait(false);
                AssertTrue(assigned, "the mission was assigned");

                Mission? done = null;
                bool finished = await WaitUntilAsync(async () =>
                {
                    done = await s.Db.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false);
                    return done != null && (done.Status == MissionStatusEnum.Complete || done.Status == MissionStatusEnum.Failed || done.Status == MissionStatusEnum.LandingFailed);
                }).ConfigureAwait(false);
                AssertTrue(finished, "the mission finished");
                AssertEqual(MissionStatusEnum.Complete, done!.Status, done.FailureReason);

                // The dock is reclaimed after landing marks the mission Complete.
                List<Dock> docks = new List<Dock>();
                bool released = await WaitUntilAsync(async () =>
                {
                    docks = await s.Db.Driver.Docks.EnumerateByVesselAsync(vessel.Id).ConfigureAwait(false);
                    return docks.Count == 1 && !docks[0].Active;
                }).ConfigureAwait(false);
                AssertEqual(1, docks.Count, "one dock");
                AssertTrue(released, "the dock was released");
                Dock dock = docks[0];
                AssertEqual("hbr_e2e_docks", dock.HarborId);
                AssertEqual(PathCanonicalizer.Canonicalize(git.Checkout), PathCanonicalizer.Canonicalize(dock.CheckoutPath!), "the discovered checkout");
                AssertTrue(HarborDockSettings.IsSameOrUnder(dock.WorktreePath!, git.HarborDocks), "the dock was in the Harbor's docks folder");
                AssertFalse(HarborDockSettings.IsSameOrUnder(dock.WorktreePath!, git.AdmiralData), "not in the Admiral's data folder");

                List<HarborLaunchRequest> launches = s.Runner.LaunchSnapshot();
                AssertEqual(1, launches.Count, "the captain ran on the Harbor");
                AssertEqual(dock.WorktreePath, launches[0].WorkingDirectory, "in the Harbor dock");
                AssertFalse(launches[0].ScratchWorkingDirectory, "never in a scratch directory");

                AssertTrue(await HarborDockGitFixture.TreeHasFileAsync(git.Checkout, "refs/heads/main", CommittingHarborJobRunner.WorkFile).ConfigureAwait(false), "landed into the user's checkout");
                AssertFalse(Directory.Exists(dock.WorktreePath!), "the dock was reclaimed on the Harbor");
                string exclude = await File.ReadAllTextAsync(Path.Combine(git.Checkout, ".git", "info", "exclude")).ConfigureAwait(false);
                AssertTrue(new List<string>(exclude.Split('\n')).Contains("CLAUDE.md"), "the instruction file was excluded in the repository the dock belonged to");

                AssertFalse(Directory.Exists(s.Settings.DocksDirectory), "no dock folder on the Admiral");
                AssertFalse(Directory.Exists(s.Settings.ReposDirectory), "no clone on the Admiral");
                Vessel? storedVessel = await s.Db.Driver.Vessels.ReadAsync(vessel.Id).ConfigureAwait(false);
                AssertNull(storedVessel!.LocalPath, "the vessel has no Admiral-side repository");
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Harbor Dock Lifecycle", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task<DockProvisioningException> CatchAsync(Func<Task> action)
        {
            try
            {
                await action().ConfigureAwait(false);
            }
            catch (DockProvisioningException ex)
            {
                return ex;
            }

            throw new AssertionException("Expected DockProvisioningException");
        }

        private static async Task<bool> WaitUntilAsync(Func<Task<bool>> condition)
        {
            MonotonicDeadline deadline = MonotonicDeadline.After(TimeSpan.FromSeconds(60));
            while (!deadline.Passed)
            {
                if (await condition().ConfigureAwait(false)) return true;
                await Task.Delay(50).ConfigureAwait(false);
            }

            return await condition().ConfigureAwait(false);
        }

        // The server's health pass runs every 300 seconds here, so only the link can release the dock in time.
        private async Task LiveLinkReleasesAsync(bool useMcp)
        {
            E2EServerFixture server = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            AssertTrue(server.Settings.HeartbeatIntervalSeconds >= 60, "the health pass is no help within 15 seconds");
            LoggingModule logging = LocalLogging.Create();
            using DatabaseDriver db = DatabaseDriverFactory.Create(new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(server.TempDir, "armada.db") }, logging);
            await db.InitializeAsync().ConfigureAwait(false);
            RealLandingFixture fx = await RealLandingFixture.CreateAsync(db, LandingModeEnum.MergeAndPush).ConfigureAwait(false);
            string harborId = "hbr_" + Guid.NewGuid().ToString("N");
            fx.Mission.Status = MissionStatusEnum.LandingFailed;
            await db.Missions.UpdateAsync(fx.Mission).ConfigureAwait(false);
            fx.Dock.HarborId = harborId;
            fx.Dock.RepositoryPath = fx.Repos.VesselRepo;
            await db.Docks.UpdateAsync(fx.Dock).ConfigureAwait(false);
            string url = "/api/v1/docks/" + fx.Dock.Id;

            // The Harbor is registered and then offline, as one that was shut down.
            using (InProcessHarbor before = await ConnectToServerAsync(server, fx, harborId, logging).ConfigureAwait(false))
            {
                AssertTrue(server.Server.HarborConnections.IsConnected(harborId), "the link is seen while it is up");
                await before.DisconnectAsync().ConfigureAwait(false);
            }
            AssertFalse(server.Server.HarborConnections.IsConnected(harborId));

            using McpToolClient mcp = new McpToolClient("http://127.0.0.1:" + server.McpPort + "/mcp", null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + server.AdminToken });
            await mcp.InitializeAsync().ConfigureAwait(false);
            if (useMcp)
            {
                foreach (string tool in new[] { "delete_dock", "purge_dock" })
                {
                    Armada.Runtimes.Mcp.McpToolCallResult refused = await mcp.CallToolResultAsync(tool, JsonHelper.Serialize(new { dockId = fx.Dock.Id })).ConfigureAwait(false);
                    AssertTrue(refused.IsError, tool + ": " + refused.Text);
                    AssertEqual(McpToolErrorCodeEnum.Conflict, JsonHelper.Deserialize<McpToolError>(refused.Text).ErrorCode, tool);
                    AssertContains("not confirmed removed", refused.Text, tool);
                }
            }
            else
            {
                foreach (string path in new[] { url, url + "/purge" })
                {
                    using HttpResponseMessage refused = await server.AuthClient.DeleteAsync(path).ConfigureAwait(false);
                    string body = await refused.Content.ReadAsStringAsync().ConfigureAwait(false);
                    AssertEqual(HttpStatusCode.Conflict, refused.StatusCode, path + ": " + body);
                    AssertContains("not confirmed removed", body, path);
                }
                using HttpResponseMessage batch = await server.AuthClient.PostAsync("/api/v1/docks/delete/multiple", JsonHelper.ToJsonContent(new { Ids = new[] { fx.Dock.Id } })).ConfigureAwait(false);
                DeleteMultipleResult result = await JsonHelper.DeserializeAsync<DeleteMultipleResult>(batch).ConfigureAwait(false);
                AssertEqual(0, result.Deleted);
                AssertEqual(fx.Dock.Id, result.Skipped.Single().Id);
            }

            using (HttpResponseMessage shown = await server.AuthClient.GetAsync(url).ConfigureAwait(false))
            {
                Dock pending = await JsonHelper.DeserializeAsync<Dock>(shown).ConfigureAwait(false);
                AssertTrue(pending.Active, "the dock view does not call it released");
                AssertEqual(DockStateEnum.Reclaiming, pending.State);
                AssertNotNull(pending.ReclaimRequestedUtc);
                AssertEqual(useMcp ? 2 : 3, pending.ReclaimAttempts);
                AssertContains("not connected", pending.ReclaimLastError ?? "");
                AssertEqual("purged by a person", pending.ReclaimReason);
            }
            AssertTrue(Directory.Exists(fx.Dock.WorktreePath!));
            AssertEqual(0, await CountReclaimedAsync(db, fx.Dock.Id).ConfigureAwait(false));

            System.Diagnostics.Stopwatch sinceLink = System.Diagnostics.Stopwatch.StartNew();
            using InProcessHarbor back = await ConnectToServerAsync(server, fx, harborId, logging).ConfigureAwait(false);
            while ((await db.Docks.ReadAsync(fx.Dock.Id).ConfigureAwait(false))!.Active && sinceLink.Elapsed < TimeSpan.FromSeconds(15)) await Task.Delay(100).ConfigureAwait(false);

            AssertFalse(Directory.Exists(fx.Dock.WorktreePath!), "the worktree is gone within 15 seconds of the link: " + sinceLink.Elapsed);
            AssertFalse((await db.Docks.ReadAsync(fx.Dock.Id).ConfigureAwait(false))!.Active);
            AssertFalse(await fx.Git.IsWorktreeRegisteredAsync(fx.Repos.VesselRepo, fx.Dock.WorktreePath!).ConfigureAwait(false), "the branch is free");
            // The row is written before the event, so give the event its moment, then make sure that no second one follows.
            System.Diagnostics.Stopwatch recorded = System.Diagnostics.Stopwatch.StartNew();
            while (await CountReclaimedAsync(db, fx.Dock.Id).ConfigureAwait(false) == 0 && recorded.Elapsed < TimeSpan.FromSeconds(5)) await Task.Delay(50).ConfigureAwait(false);
            await Task.Delay(1000).ConfigureAwait(false);
            AssertEqual(1, await CountReclaimedAsync(db, fx.Dock.Id).ConfigureAwait(false), "exactly one dock.reclaimed");

            if (useMcp)
            {
                Armada.Runtimes.Mcp.McpToolCallResult deleted = await mcp.CallToolResultAsync("delete_dock", JsonHelper.Serialize(new { dockId = fx.Dock.Id })).ConfigureAwait(false);
                AssertFalse(deleted.IsError, deleted.Text);
            }
            else
            {
                using HttpResponseMessage deleted = await server.AuthClient.DeleteAsync(url).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.NoContent, deleted.StatusCode);
            }
            AssertNull(await db.Docks.ReadAsync(fx.Dock.Id).ConfigureAwait(false));
        }

        private async Task LiveUnstickAsync(bool useMcp)
        {
            E2EServerFixture server = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            LoggingModule logging = LocalLogging.Create();
            using DatabaseDriver db = DatabaseDriverFactory.Create(new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(server.TempDir, "armada.db") }, logging);
            await db.InitializeAsync().ConfigureAwait(false);
            RealLandingFixture fx = await RealLandingFixture.CreateAsync(db, LandingModeEnum.MergeAndPush).ConfigureAwait(false);
            string harborId = "hbr_" + Guid.NewGuid().ToString("N");
            fx.Mission.Status = MissionStatusEnum.LandingFailed;
            await db.Missions.UpdateAsync(fx.Mission).ConfigureAwait(false);
            fx.Dock.HarborId = harborId;
            fx.Dock.RepositoryPath = fx.Repos.VesselRepo;
            await db.Docks.UpdateAsync(fx.Dock).ConfigureAwait(false);
            using McpToolClient mcp = new McpToolClient("http://127.0.0.1:" + server.McpPort + "/mcp", null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + server.AdminToken });
            await mcp.InitializeAsync().ConfigureAwait(false);

            async Task<string> UnstickAsync()
            {
                if (useMcp)
                {
                    Armada.Runtimes.Mcp.McpToolCallResult called = await mcp.CallToolResultAsync("unstick_dock", JsonHelper.Serialize(new { dockId = fx.Dock.Id })).ConfigureAwait(false);
                    AssertFalse(called.IsError, called.Text);
                    return JsonHelper.Deserialize<Armada.Server.Responses.DockOperationResult>(called.Text).Status;
                }

                using HttpResponseMessage answer = await server.AuthClient.PostAsync("/api/v1/docks/" + fx.Dock.Id + "/unstick", null).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.OK, answer.StatusCode);
                return (await JsonHelper.DeserializeAsync<Armada.Server.Responses.DockOperationResult>(answer).ConfigureAwait(false)).Status;
            }

            async Task<List<string>> UnstuckEventsAsync()
            {
                return (await db.Events.EnumerateByEntityAsync("dock", fx.Dock.Id).ConfigureAwait(false)).Where(e => e.EventType == "dock.unstuck").OrderBy(e => e.CreatedUtc).Select(e => e.Message).ToList();
            }

            AssertEqual("reclaiming", await UnstickAsync().ConfigureAwait(false), "the worktree is still on the Harbor");
            Dock pending = (await db.Docks.ReadAsync(fx.Dock.Id).ConfigureAwait(false))!;
            AssertTrue(pending.Active);
            AssertEqual(DockStateEnum.Reclaiming, pending.State);
            AssertEqual("operator unstick", pending.ReclaimReason);
            AssertTrue(Directory.Exists(fx.Dock.WorktreePath!));
            if (!useMcp)
            {
                string message = (await UnstuckEventsAsync().ConfigureAwait(false)).Single();
                AssertFalse(message.Contains("worktree reclaimed", StringComparison.Ordinal), message);
                AssertContains("release is pending", message);
                AssertContains("not connected", message);
            }

            using InProcessHarbor harbor = await ConnectToServerAsync(server, fx, harborId, logging).ConfigureAwait(false);
            AssertEqual("unstuck", await UnstickAsync().ConfigureAwait(false));
            AssertFalse(Directory.Exists(fx.Dock.WorktreePath!), "the worktree is gone");
            AssertFalse((await db.Docks.ReadAsync(fx.Dock.Id).ConfigureAwait(false))!.Active);
            if (!useMcp) AssertContains("worktree reclaimed", (await UnstuckEventsAsync().ConfigureAwait(false)).Last());
        }

        private static Task<InProcessHarbor> ConnectToServerAsync(E2EServerFixture server, RealLandingFixture fx, string harborId, LoggingModule logging)
        {
            // A dock is two levels down (docks/vessel/dock), as on a real Harbor.
            HarborDockSettings settings = new HarborDockSettings { DocksDirectory = Path.GetDirectoryName(Path.GetDirectoryName(fx.Dock.WorktreePath))!, ReposDirectory = Path.GetDirectoryName(fx.Repos.VesselRepo)! };
            return InProcessHarbor.ConnectAsync(server.Server.HarborConnections, harborId, Constants.DefaultTenantId, Constants.DefaultUserId, new AgentRuntimeFactory(logging), new[] { "git" }, logging,
                docks: new HarborDockManager(() => settings, logging));
        }

        private static async Task<int> CountReclaimedAsync(DatabaseDriver db, string dockId)
        {
            return (await db.Events.EnumerateRecentAsync(200).ConfigureAwait(false)).Count(e => e.EventType == "dock.reclaimed" && e.EntityId == dockId);
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { tag });
        }

        #endregion

        #region Private-Types

        private sealed class LandingRun
        {
            public Mission Mission { get; }

            public Dock Dock { get; }

            public string WorkCommit { get; }

            public LandingRun(Mission mission, Dock dock, string workCommit)
            {
                Mission = mission;
                Dock = dock;
                WorkCommit = workCommit;
            }
        }

        private sealed class Scenario : IDisposable
        {
            public TestDatabase Db { get; }

            public LoggingModule Logging { get; }

            public ArmadaSettings Settings { get; }

            public HarborConnectionManager Manager { get; }

            public DockService Docks { get; }

            public AdmiralService Admiral { get; }

            public MissionService Missions { get; }

            public AgentLifecycleHandler Handler { get; }

            public MissionLandingHandler Landing { get; }

            public MergeQueueService MergeQueue { get; }

            public CommittingHarborJobRunner Runner { get; } = new CommittingHarborJobRunner();

            public FakeGhHostCommandExecutor Gh { get; } = new FakeGhHostCommandExecutor();

            private readonly HarborDockGitFixture _Git;

            private Scenario(TestDatabase db, HarborDockGitFixture git)
            {
                Db = db;
                _Git = git;
                Logging = LocalLogging.Create();
                Settings = new ArmadaSettings();
                Settings.LogDirectory = Path.Combine(git.AdmiralData, "logs");
                Settings.DocksDirectory = Path.Combine(git.AdmiralData, "docks");
                Settings.ReposDirectory = Path.Combine(git.AdmiralData, "repos");

                Manager = new HarborConnectionManager(new HarborService(db.Driver, Logging), Logging, null);
                GitService gitService = new GitService(Logging);
                DockHostResolver hosts = new DockHostResolver(gitService, Logging, Manager);
                Docks = new DockService(Logging, db.Driver, Settings, gitService) { Hosts = hosts };
                CaptainService captains = new CaptainService(Logging, db.Driver, Settings, gitService, Docks) { DockHosts = hosts };
                Missions = new MissionService(Logging, db.Driver, Settings, Docks, captains, git: gitService) { DockHosts = hosts };
                AdmiralService admiral = new AdmiralService(Logging, db.Driver, Settings, captains, Missions, new VoyageService(Logging, db.Driver), Docks);
                Admiral = admiral;

                Handler = new AgentLifecycleHandler(
                    Logging, db.Driver, Settings, new AgentRuntimeFactory(Logging), admiral, new MessageTemplateService(Logging), null, null,
                    (eventType, message, entityType, entityId, captainId, missionId, vesselId, voyageId) => Task.CompletedTask);
                Handler.SetHarborConnections(Manager);

                MergeQueue = new MergeQueueService(Logging, db.Driver, Settings, gitService) { DockHosts = hosts };
                Landing = new MissionLandingHandler(Logging, db.Driver, Settings, gitService, MergeQueue,
                    new MessageTemplateService(Logging), null, Docks, null) { DockHosts = hosts };

                Missions.ResolveDockPlacementAsync = Handler.Placement.ResolveDockPlacementAsync;
                admiral.Captains.OnLaunchAgent = Handler.HandleLaunchAgentAsync;
                admiral.Missions.OnCaptureDiff = Landing.HandleCaptureDiffAsync;
                admiral.Missions.OnMissionComplete = Landing.HandleMissionCompleteAsync;
            }

            public static async Task<Scenario> CreateAsync(HarborDockGitFixture git)
            {
                TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                return new Scenario(db, git);
            }

            /// <summary>
            /// Link an in-process Harbor owned by the mission user. With dock settings it creates docks on its host (they
            /// are its live settings); without them it is a Harbor that predates Harbor-side docks.
            /// </summary>
            public Task<InProcessHarbor> ConnectAsync(string harborId, HarborDockSettings? settings)
            {
                HarborDockManager? docks = settings != null ? new HarborDockManager(() => settings, Logging) : null;
                return InProcessHarbor.ConnectAsync(Manager, harborId, null, UserId, new AgentRuntimeFactory(Logging),
                    new List<string> { "ClaudeCode", "git" }, Logging, Gh, Runner, docks);
            }

            public Task<InProcessHarbor> ConnectMappedAsync(string harborId)
            {
                HarborDockSettings settings = _Git.Settings.Clone();
                settings.Repositories.Add(new HarborRepositoryMapping("app", _Git.Checkout));
                return ConnectAsync(harborId, settings);
            }

            public async Task<Vessel> CreateVesselAsync(string? repoUrl, LandingModeEnum landingMode)
            {
                Vessel vessel = new Vessel("app", repoUrl ?? String.Empty);
                vessel.DefaultBranch = "main";
                vessel.LandingMode = landingMode;
                return await Db.Driver.Vessels.CreateAsync(vessel).ConfigureAwait(false);
            }

            public async Task<Captain> CreateCaptainAsync()
            {
                Captain captain = new Captain("dock-captain-" + Guid.NewGuid().ToString("N").Substring(0, 8), AgentRuntimeEnum.ClaudeCode);
                captain.State = CaptainStateEnum.Idle;
                return await Db.Driver.Captains.CreateAsync(captain).ConfigureAwait(false);
            }

            public async Task<Mission> CreateMissionAsync(Vessel vessel)
            {
                Mission mission = new Mission("Add a file", "Add a file to the repository");
                mission.VesselId = vessel.Id;
                mission.UserId = UserId;
                mission.Status = MissionStatusEnum.Pending;
                return await Db.Driver.Missions.CreateAsync(mission).ConfigureAwait(false);
            }

            /// <summary>
            /// Create a dock on the Harbor for a new mission that has the status.
            /// </summary>
            public async Task<Dock> ProvisionForAsync(string harborId, MissionStatusEnum status)
            {
                Vessel vessel = (await Db.Driver.Vessels.EnumerateAsync().ConfigureAwait(false)).FirstOrDefault() ?? await CreateVesselAsync(_Git.Origin, LandingModeEnum.LocalMerge).ConfigureAwait(false);
                Captain captain = await CreateCaptainAsync().ConfigureAwait(false);
                Mission mission = await CreateMissionAsync(vessel).ConfigureAwait(false);
                mission.BranchName = "armada/" + mission.Id;
                Dock dock = await Docks.ProvisionOnHarborAsync(vessel, captain, mission.BranchName, mission.Id, harborId).ConfigureAwait(false);
                mission.DockId = dock.Id;
                mission.Status = status;
                await Db.Driver.Missions.UpdateAsync(mission).ConfigureAwait(false);
                return dock;
            }

            public async Task<Dock> ReadDockAsync(string dockId)
            {
                return (await Db.Driver.Docks.ReadAsync(dockId).ConfigureAwait(false))!;
            }

            public async Task<int> CountReclaimedAsync(string dockId)
            {
                return (await Db.Driver.Events.EnumerateRecentAsync(200).ConfigureAwait(false)).Count(e => e.EventType == "dock.reclaimed" && e.EntityId == dockId);
            }

            /// <summary>
            /// Create a dock on the Harbor, commit one file in it (as a captain would), capture the diff, and land it.
            /// </summary>
            public async Task<LandingRun> RunLandingAsync(string harborId, LandingModeEnum landingMode, bool captureDiff = true)
            {
                Vessel vessel = await CreateVesselAsync(_Git.Origin, landingMode).ConfigureAwait(false);
                Captain captain = await CreateCaptainAsync().ConfigureAwait(false);
                Mission mission = await CreateMissionAsync(vessel).ConfigureAwait(false);
                mission.BranchName = "armada/land-" + landingMode.ToString().ToLowerInvariant();
                Dock dock = await Docks.ProvisionOnHarborAsync(vessel, captain, mission.BranchName, mission.Id, harborId).ConfigureAwait(false);
                mission.DockId = dock.Id;
                mission.CaptainId = captain.Id;
                mission.Status = MissionStatusEnum.WorkProduced;
                mission = await Db.Driver.Missions.UpdateAsync(mission).ConfigureAwait(false);

                string workCommit = await HarborDockGitFixture.CommitFileAsync(dock.WorktreePath!, "landed.txt", "landed\n", "Mission work").ConfigureAwait(false);
                if (captureDiff) await Landing.HandleCaptureDiffAsync(mission, dock).ConfigureAwait(false);
                await Landing.HandleMissionCompleteAsync(mission, dock).ConfigureAwait(false);

                Mission stored = (await Db.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
                return new LandingRun(stored, dock, workCommit);
            }

            public void Dispose()
            {
                Db.Dispose();
            }
        }

        #endregion
    }
}
