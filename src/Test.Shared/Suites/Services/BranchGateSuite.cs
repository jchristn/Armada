namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Runtime.CompilerServices;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The branch gate, against real git repositories and an in-process Harbor: a mission
    /// does not get a dock while another worktree of the same repository has its branch. It waits with a reason that names the
    /// holder, never fails for it, and starts once the branch is free.
    /// </summary>
    public sealed class BranchGateSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.BranchGate";
        private const string HarborId = "hbr_branch_gate";
        private const string Held = "BranchHeld";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("pass_between_handoff_and_reclaim_waits_once", "A dispatch pass forced between the handoff and the reclaim gives one wait and no provisioning failure, and the next stage starts on its first attempt", PassBetweenHandoffAndReclaimAsync),
                Case("release_pending_dock_is_named", "A dock that waits for its release holds the branch: the wait names dock, mission, Harbor and age, and nothing is asked of the Harbor", PendingReleaseIsNamedAsync),
                Case("release_table", "A child mission and a pipeline stage follow one release rule for the finished work on their branch", ReleaseTableAsync),
                Case("person_checkout_waits_and_names_path", "A branch checked out in the main copy gives a wait that names the holder, never a failed mission, and the copy is not touched", PersonCheckoutAsync),
                Case("local_worktree_waits_and_names_path", "The same wait on the Admiral's own host, for a worktree Armada did not make", LocalWorktreeAsync),
                Case("abandoned_dock_is_released_once", "A worktree whose dock row is inactive, clean and without a process is released, and the same attempt starts the mission", AbandonedDockAsync),
                Case("abandoned_dock_with_changes_is_kept", "Uncommitted work in an abandoned worktree is never deleted: the mission waits and says why", AbandonedDockWithChangesAsync),
                Case("abandoned_dock_with_process_is_kept", "An abandoned worktree in which a Harbor job still runs is not released", AbandonedDockWithProcessAsync),
                Case("unfinished_rebase_waits", "A worktree in the middle of a rebase holds its branch for git without having it checked out, and still gives a wait", UnfinishedRebaseAsync),
                Case("undeletable_folder_does_not_hold_the_branch", "A dock folder that cannot be deleted gives the branch back, and the next stage starts", UndeletableFolderAsync),
                Case("restart_waits_for_its_own_dock", "A restarted mission waits for the dock of its failed run instead of failing on it", RestartOwnDockAsync),
                Case("interrupted_mission_gets_its_branch_back", "A mission that went back to Pending with its dock kept gets its branch back when the dock is clean, and waits when it is not", InterruptedOwnDockAsync),
                Case("confirmed_release_requests_dispatch", "A confirmed release asks for a dispatch pass, and one that is still pending does not", ConfirmedReleaseRequestsDispatchAsync),
                Case("holder_text_is_parsed", "Git's refusal is read in its old and new words, other failures name no holder, and a path is shown relative to the docks folder", HolderTextAsync),
                Case("older_harbor_refusal_waits", "An older Harbor that passes on git's own words gives the same wait, without the absolute path in them", OlderHarborAsync),
                Case("branch_taken_again_is_repeated_once", "When another worktree takes the branch between the release and the repeated request, the mission waits for that one", TakenAgainAsync),
                Case("other_failure_still_fails", "A provisioning failure with another cause is no wait for the branch and still ends at the limit, and an earlier wait does not count toward it", OtherFailureStillFailsAsync),
                Case("shared_repository_and_tenants", "A dock of another vessel holds the branch in the same repository only, another organization's holder is not described or released, and a cancelled pass changes nothing", SharedRepositoryAsync),
                Case("handed_on_work_releases", "Work still to land gives its dock to a child only when a later stage that did not fail took the branch over", HandedOnAsync),
                Case("failed_record_is_counted", "A provision that fails after the worktree was made leaves no holder: the mission starts on the next attempt, and a lasting failure ends at the limit with its real cause", FailedRecordAsync),
                Case("registration_without_folder_holds_nothing", "A worktree whose folder somebody deleted does not keep its branch, whoever made it; a locked one does until it is unlocked", DeletedFolderAsync),
                Case("finished_work_with_changes_is_kept", "A child and a pipeline stage wait for finished work whose worktree has uncommitted changes, and delete nothing", FinishedWithChangesAsync),
                Case("removed_changes_free_the_branch", "Finished work that was kept for staged changes is released once they are discarded, and a host that is away is not asked to release anything", RemovedChangesAsync),
                Case("prune_keeps_other_worktrees", "Clearing a registration without a folder leaves a person's other worktree, its branch and its changes alone", PruneKeepsOthersAsync),
                Case("harbor_away_keeps_waiting", "While its Harbor is away, a mission keeps waiting for the branch and is not failed", HarborAwayAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Branch gate", cases);
        }

        private static async Task PassBetweenHandoffAndReclaimAsync(CancellationToken token)
        {
            using Rig rig = await Rig.CreateAsync(harbor: true).ConfigureAwait(false);
            Voyage voyage = await rig.Db.Voyages.CreateAsync(new Voyage("gate") { Status = VoyageStatusEnum.InProgress }).ConfigureAwait(false);
            Mission build = await rig.MissionAsync("build", voyage: voyage).ConfigureAwait(false);
            Mission review = await rig.MissionAsync("review", voyage: voyage, dependsOn: build).ConfigureAwait(false);
            AssertTrue(await rig.AssignAsync(build).ConfigureAwait(false), "the first stage starts");
            build = await rig.ReadAsync(build).ConfigureAwait(false);
            Dock dock = (await rig.Db.Docks.ReadAsync(build.DockId!).ConfigureAwait(false))!;
            await HarborDockGitFixture.CommitFileAsync(dock.WorktreePath!, "work.txt", "work\n", "Stage work").ConfigureAwait(false);
            build.Status = MissionStatusEnum.InProgress;
            build.AgentOutput = "Added work.txt as asked and committed it on the mission branch.\n[ARMADA:RESULT] COMPLETE\nDone.";
            await rig.Db.Missions.UpdateAsync(build).ConfigureAwait(false);

            int passes = 0;
            string? reason = null;
            string? gate = null;
            int provisionsBefore = rig.Docks.Provisions;
            rig.Docks.BeforeReclaim = async dockId =>
            {
                if (dockId != dock.Id || passes++ > 0) return;
                Mission prepared = await rig.ReadAsync(review).ConfigureAwait(false);
                AssertEqual(build.BranchName, prepared.BranchName, "the handoff gave the next stage the branch");
                AssertFalse(await rig.AssignAsync(prepared).ConfigureAwait(false), "the next stage does not start while the dock has its branch");
                reason = await rig.ReasonAsync(review).ConfigureAwait(false);
                gate = (await rig.Db.MissionWaitIntervals.EnumerateByMissionAsync(review.Id).ConfigureAwait(false)).SingleOrDefault(w => w.EndedUtc == null && w.Gate != MissionWaitGateEnum.Dependency)?.Gate.ToString();
            };
            Captain captain = (await rig.Db.Captains.ReadAsync(build.CaptainId!).ConfigureAwait(false))!;
            await rig.Missions.HandleCompletionAsync(captain, build.Id, token).ConfigureAwait(false);

            AssertTrue(passes > 0, "the pass was forced before the reclaim");
            AssertEqual(Held, reason, "the forced pass gave a visible wait");
            AssertEqual("BranchLock", gate, "recorded as a wait on the branch");
            AssertEqual(provisionsBefore, rig.Docks.Provisions, "no dock was asked for while the branch was held");
            AssertFalse((await rig.Db.Docks.ReadAsync(dock.Id).ConfigureAwait(false))!.Active, "the finished stage's dock is released");

            AssertTrue(await rig.AssignAsync(review).ConfigureAwait(false), "the next stage starts");
            AssertEqual(provisionsBefore + 1, rig.Docks.Provisions, "with one provisioning attempt");
            Dock next = (await rig.Db.Docks.ReadAsync((await rig.ReadAsync(review).ConfigureAwait(false)).DockId!).ConfigureAwait(false))!;
            AssertTrue(File.Exists(Path.Combine(next.WorktreePath!, "work.txt")), "on the branch with the earlier work");
        }

        private static async Task PendingReleaseIsNamedAsync(CancellationToken token)
        {
            using Rig rig = await Rig.CreateAsync(harbor: true).ConfigureAwait(false);
            Mission holder = await rig.MissionAsync("held work").ConfigureAwait(false);
            Dock dock = await rig.DockForAsync(holder, MissionStatusEnum.Complete).ConfigureAwait(false);
            dock.State = DockStateEnum.Reclaiming;
            dock.CaptainId = null;
            dock.ReclaimRequestedUtc = DateTime.UtcNow.AddMinutes(-12);
            dock.CreatedUtc = DateTime.UtcNow.AddMinutes(-12);
            await rig.Db.Docks.UpdateAsync(dock).ConfigureAwait(false);
            Mission waiting = await rig.MissionAsync("next", branch: dock.BranchName).ConfigureAwait(false);

            int provisions = rig.Docks.Provisions;
            MissionAssignmentBlocker before = (await rig.Missions.GetAssignmentBlockerAsync(waiting).ConfigureAwait(false))!;
            AssertEqual(Held, before.Reason.ToString(), "the diagnosis needs no dispatch pass");
            AssertFalse(await rig.AssignAsync(waiting).ConfigureAwait(false));
            AssertEqual(provisions, rig.Docks.Provisions, "the Harbor, of any version, is not asked for a dock");
            string summary = before.Summary ?? "";
            AssertContains(dock.Id, summary, "names the dock");
            AssertContains(holder.Id, summary, "names the mission");
            AssertContains(HarborId, summary, "names the Harbor");
            AssertContains("minutes", summary, "names the age");
            AssertContains(dock.BranchName!, summary, "names the branch");
            AssertTrue(before.BlockingMissionIds.Contains(holder.Id), "the holder is listed");

            Dock elsewhere = (await rig.Db.Docks.ReadAsync(dock.Id).ConfigureAwait(false))!;
            elsewhere.Active = false;
            await rig.Db.Docks.UpdateAsync(elsewhere).ConfigureAwait(false);
            AssertTrue(await rig.ReasonAsync(waiting).ConfigureAwait(false) != Held, "a released dock holds nothing");
        }

        // One table for both ways a mission continues finished work (E05).
        private static async Task ReleaseTableAsync(CancellationToken token)
        {
            foreach (bool pipeline in new[] { false, true })
            {
                await ReleaseRowAsync(pipeline, MissionStatusEnum.Complete, LandingModeEnum.MergeQueue, false, true, token).ConfigureAwait(false);
                await ReleaseRowAsync(pipeline, MissionStatusEnum.WorkProduced, LandingModeEnum.None, false, true, token).ConfigureAwait(false);
                await ReleaseRowAsync(pipeline, MissionStatusEnum.WorkProduced, LandingModeEnum.None, true, false, token).ConfigureAwait(false);
                await ReleaseRowAsync(pipeline, MissionStatusEnum.InProgress, LandingModeEnum.None, false, false, token).ConfigureAwait(false);
                // The last stage of a pipeline lands the work of all of them; a parent's own last stage still has to land it.
                await ReleaseRowAsync(pipeline, MissionStatusEnum.WorkProduced, LandingModeEnum.MergeQueue, false, pipeline, token).ConfigureAwait(false);
            }
        }

        private static async Task ReleaseRowAsync(bool pipeline, MissionStatusEnum status, LandingModeEnum landing, bool checksOpen, bool released, CancellationToken token)
        {
            string row = (pipeline ? "pipeline stage" : "child") + ", " + status + ", " + landing + (checksOpen ? ", checks open" : "");
            using Rig rig = await Rig.CreateAsync(harbor: false).ConfigureAwait(false);
            Voyage voyage = await rig.Db.Voyages.CreateAsync(new Voyage("table") { Status = VoyageStatusEnum.InProgress, LandingMode = landing }).ConfigureAwait(false);
            Mission holder = await rig.MissionAsync("holder", voyage: voyage).ConfigureAwait(false);
            Dock dock = await rig.DockForAsync(holder, status).ConfigureAwait(false);
            if (checksOpen) await new InterruptedCompletions(rig.Missions, rig.Missions.Context).BeginAsync(holder.Id, 0, token).ConfigureAwait(false);
            Mission next = await rig.MissionAsync("next", branch: dock.BranchName, voyage: voyage,
                dependsOn: pipeline ? holder : null, parent: pipeline ? null : holder).ConfigureAwait(false);

            int count = await rig.Missions.Context.MissionHierarchyService.ReleaseContinuedBranchAsync(next, token).ConfigureAwait(false);
            AssertEqual(released ? 1 : 0, count, row);
            AssertEqual(!released, (await rig.Db.Docks.ReadAsync(dock.Id).ConfigureAwait(false))!.Active, row + ": dock kept");
        }

        private static async Task PersonCheckoutAsync(CancellationToken token)
        {
            using Rig rig = await Rig.CreateAsync(harbor: true, failureLimit: 2).ConfigureAwait(false);
            string branch = "armada/person/work";
            await HarborDockGitFixture.GitAsync(rig.Git.Checkout, "checkout", "-b", branch).ConfigureAwait(false);
            await File.WriteAllTextAsync(Path.Combine(rig.Git.Checkout, "README.md"), "# not saved yet\n").ConfigureAwait(false);
            Mission mission = await rig.MissionAsync("continue", branch: branch).ConfigureAwait(false);

            for (int i = 0; i < 4; i++)
            {
                AssertFalse(await rig.AssignAsync(mission).ConfigureAwait(false));
                AssertEqual(MissionStatusEnum.Pending, (await rig.ReadAsync(mission).ConfigureAwait(false)).Status, "attempt " + (i + 1) + " is a wait, not a failure");
            }

            MissionAssignmentBlocker blocker = (await rig.Missions.GetAssignmentBlockerAsync(await rig.ReadAsync(mission).ConfigureAwait(false)).ConfigureAwait(false))!;
            AssertEqual(Held, blocker.Reason.ToString());
            AssertContains("../../code/app", blocker.Summary ?? "", "names the copy relative to the docks folder");
            AssertFalse((blocker.Summary ?? "").Contains(rig.Git.Root, StringComparison.Ordinal), "without the absolute path of the host");
            AssertContains("Switch it to another branch", String.Join(" ", blocker.Advice.Select(a => a.Text)), "says what to do");
            AssertEqual(1, rig.Docks.Provisions, "the waiting mission does not ask for a dock again and again");
            AssertEqual(0, (await rig.Db.Captains.EnumerateAsync().ConfigureAwait(false)).Sum(c => c.ActiveMissionCount), "no captain is held");
            AssertEqual(branch, await HarborDockGitFixture.GitAsync(rig.Git.Checkout, "branch", "--show-current").ConfigureAwait(false), "the person's branch is not switched");
            AssertEqual("# not saved yet\n", await File.ReadAllTextAsync(Path.Combine(rig.Git.Checkout, "README.md")).ConfigureAwait(false), "nor their files");

            await HarborDockGitFixture.GitAsync(rig.Git.Checkout, "checkout", "main").ConfigureAwait(false);
            AssertTrue(await rig.AssignAsync(mission).ConfigureAwait(false), "it starts once the branch is free");
        }

        private static async Task LocalWorktreeAsync(CancellationToken token)
        {
            using Rig rig = await Rig.CreateAsync(harbor: false, failureLimit: 2).ConfigureAwait(false);
            string branch = "armada/person/local";
            string manual = Path.Combine(rig.Git.Root, "manual");
            await HarborDockGitFixture.GitAsync(rig.Vessel.LocalPath!, "worktree", "add", "-b", branch, manual, "main").ConfigureAwait(false);
            Mission mission = await rig.MissionAsync("continue", branch: branch).ConfigureAwait(false);
            for (int i = 0; i < 4; i++) AssertFalse(await rig.AssignAsync(mission).ConfigureAwait(false));
            MissionAssignmentBlocker blocker = (await rig.Missions.GetAssignmentBlockerAsync(await rig.ReadAsync(mission).ConfigureAwait(false)).ConfigureAwait(false))!;
            AssertEqual(Held, blocker.Reason.ToString());
            AssertContains("../../manual", blocker.Summary ?? "");
            AssertTrue(Directory.Exists(manual), "a worktree Armada did not make is kept");
            await HarborDockGitFixture.GitAsync(rig.Vessel.LocalPath!, "worktree", "remove", manual).ConfigureAwait(false);
            AssertTrue(await rig.AssignAsync(mission).ConfigureAwait(false), "it starts once the branch is free");
        }

        private static async Task AbandonedDockAsync(CancellationToken token)
        {
            using Rig rig = await Rig.CreateAsync(harbor: true, failureLimit: 1).ConfigureAwait(false);
            Dock dock = await rig.AbandonedDockAsync().ConfigureAwait(false);
            Mission mission = await rig.MissionAsync("continue", branch: dock.BranchName).ConfigureAwait(false);

            AssertTrue(await rig.AssignAsync(mission).ConfigureAwait(false), "one attempt releases the old worktree and starts the mission");
            AssertEqual(2, rig.Docks.Provisions, "the request is repeated once");
            AssertFalse(Directory.Exists(dock.WorktreePath), "the old worktree is gone");
            AssertFalse((await rig.Db.Docks.ReadAsync(dock.Id).ConfigureAwait(false))!.Active);
            AssertEqual(1, (await rig.Db.Events.EnumerateRecentAsync(100).ConfigureAwait(false)).Count(e => e.EventType == "dock.reclaimed" && e.EntityId == dock.Id), "and its release is recorded");
            Dock next = (await rig.Db.Docks.ReadAsync((await rig.ReadAsync(mission).ConfigureAwait(false)).DockId!).ConfigureAwait(false))!;
            AssertTrue(File.Exists(Path.Combine(next.WorktreePath!, "kept.txt")), "its commits are on the branch");
        }

        private static async Task AbandonedDockWithChangesAsync(CancellationToken token)
        {
            await KeepChangesAsync(true).ConfigureAwait(false);
            await KeepChangesAsync(false).ConfigureAwait(false);
        }

        private static async Task KeepChangesAsync(bool harbor)
        {
            using Rig rig = await Rig.CreateAsync(harbor: harbor, failureLimit: 1).ConfigureAwait(false);
            Dock dock = await rig.AbandonedDockAsync().ConfigureAwait(false);
            string only = Path.Combine(dock.WorktreePath!, "only-copy.txt");
            await File.WriteAllTextAsync(only, "not committed\n").ConfigureAwait(false);
            Mission mission = await rig.MissionAsync("continue", branch: dock.BranchName).ConfigureAwait(false);
            for (int i = 0; i < 3; i++) AssertFalse(await rig.AssignAsync(mission).ConfigureAwait(false));
            AssertEqual("not committed\n", await File.ReadAllTextAsync(only).ConfigureAwait(false), "the only copy is kept");
            MissionAssignmentBlocker blocker = (await rig.Missions.GetAssignmentBlockerAsync(await rig.ReadAsync(mission).ConfigureAwait(false)).ConfigureAwait(false))!;
            AssertEqual(Held, blocker.Reason.ToString());
            AssertContains(dock.Id, blocker.Summary ?? "");
            AssertContains("uncommitted", blocker.Summary ?? "", "says why it is kept");

            await HarborDockGitFixture.CommitFileAsync(dock.WorktreePath!, "only-copy.txt", "committed\n", "Keep it").ConfigureAwait(false);
            AssertTrue(await rig.AssignAsync(mission).ConfigureAwait(false), "once it is committed, the worktree is released");
        }

        private static async Task AbandonedDockWithProcessAsync(CancellationToken token)
        {
            using Rig rig = await Rig.CreateAsync(harbor: true, failureLimit: 1).ConfigureAwait(false);
            Dock dock = await rig.AbandonedDockAsync().ConfigureAwait(false);
            rig.Harbor!.Client.JobState.AddLiveJob(HarborJobInfo.FromLaunch(new HarborLaunchRequest { JobId = "still-here", WorkingDirectory = dock.WorktreePath! }, DateTime.UtcNow));
            Mission mission = await rig.MissionAsync("continue", branch: dock.BranchName).ConfigureAwait(false);
            for (int i = 0; i < 3; i++) AssertFalse(await rig.AssignAsync(mission).ConfigureAwait(false));
            AssertTrue(Directory.Exists(dock.WorktreePath), "a worktree with a process is kept");
            AssertEqual(dock.BranchName, await HarborDockGitFixture.GitAsync(dock.WorktreePath!, "branch", "--show-current").ConfigureAwait(false), "and stays on its branch");
            AssertEqual(Held, await rig.ReasonAsync(mission).ConfigureAwait(false));
            AssertEqual(MissionStatusEnum.Pending, (await rig.ReadAsync(mission).ConfigureAwait(false)).Status);
        }

        private static async Task UnfinishedRebaseAsync(CancellationToken token)
        {
            using Rig rig = await Rig.CreateAsync(harbor: false, failureLimit: 1).ConfigureAwait(false);
            string branch = "armada/rebasing";
            string manual = Path.Combine(rig.Git.Root, "rebasing");
            await HarborDockGitFixture.GitAsync(rig.Vessel.LocalPath!, "worktree", "add", "-b", branch, manual, "main").ConfigureAwait(false);
            await HarborDockGitFixture.GitAsync(manual, "config", "user.name", "Test").ConfigureAwait(false);
            await HarborDockGitFixture.GitAsync(manual, "config", "user.email", "test@example.com").ConfigureAwait(false);
            await HarborDockGitFixture.CommitFileAsync(manual, "a.txt", "a\n", "A").ConfigureAwait(false);
            await HarborDockGitFixture.TryGitAsync(manual, "rebase", "--exec", "false", "HEAD~1").ConfigureAwait(false);
            AssertEqual("", await HarborDockGitFixture.GitAsync(manual, "branch", "--show-current").ConfigureAwait(false), "the rebase stopped half way");
            Mission mission = await rig.MissionAsync("continue", branch: branch).ConfigureAwait(false);
            for (int i = 0; i < 3; i++) AssertFalse(await rig.AssignAsync(mission).ConfigureAwait(false));
            AssertEqual(MissionStatusEnum.Pending, (await rig.ReadAsync(mission).ConfigureAwait(false)).Status, "a held branch never fails the mission");
            AssertEqual(Held, await rig.ReasonAsync(mission).ConfigureAwait(false));
            await HarborDockGitFixture.GitAsync(manual, "rebase", "--abort").ConfigureAwait(false);
            await HarborDockGitFixture.GitAsync(manual, "checkout", "--detach").ConfigureAwait(false);
            AssertEqual(1, rig.Docks.Provisions, "git's list does not show this holder, so it is asked again only after a pause");
            rig.Missions.Context.BranchHolds.RefusalRecheck = TimeSpan.Zero;
            AssertTrue(await rig.AssignAsync(mission).ConfigureAwait(false), "it starts once the branch is free");
        }

        private static async Task UndeletableFolderAsync(CancellationToken token)
        {
            if (OperatingSystem.IsWindows()) return;
            using Rig rig = await Rig.CreateAsync(harbor: true).ConfigureAwait(false);
            Voyage voyage = await rig.Db.Voyages.CreateAsync(new Voyage("open file") { Status = VoyageStatusEnum.InProgress }).ConfigureAwait(false);
            Mission first = await rig.MissionAsync("first", voyage: voyage).ConfigureAwait(false);
            Dock dock = await rig.DockForAsync(first, MissionStatusEnum.Complete).ConfigureAwait(false);
            // The folder that holds the dock refuses the removal of its entries, as an open file does on Windows.
            string parent = Path.GetDirectoryName(dock.WorktreePath!)!;
            UnixFileMode mode = File.GetUnixFileMode(parent);
            File.SetUnixFileMode(parent, UnixFileMode.UserRead | UnixFileMode.UserExecute);
            try
            {
                await rig.Docks.ReclaimAsync(dock.Id, forceReason: "test", token: token).ConfigureAwait(false);
            }
            finally
            {
                File.SetUnixFileMode(parent, mode);
            }

            Dock pending = (await rig.Db.Docks.ReadAsync(dock.Id).ConfigureAwait(false))!;
            AssertEqual(DockStateEnum.Reclaiming, pending.State, "the folder is still there, so the dock is not released");
            AssertTrue(pending.Active);
            Mission next = await rig.MissionAsync("next", branch: dock.BranchName, voyage: voyage, dependsOn: first).ConfigureAwait(false);
            AssertTrue(await rig.AssignAsync(next).ConfigureAwait(false), "git no longer has the branch there, so the next stage starts");
            pending = (await rig.Db.Docks.ReadAsync(dock.Id).ConfigureAwait(false))!;
            await rig.Docks.ReclaimAsync(pending.Id, forceReason: "test", token: token).ConfigureAwait(false);
            AssertFalse(Directory.Exists(dock.WorktreePath), "the folder goes once it can");
        }

        private static async Task RestartOwnDockAsync(CancellationToken token)
        {
            using Rig rig = await Rig.CreateAsync(harbor: true, failureLimit: 1).ConfigureAwait(false);
            Mission mission = await rig.MissionAsync("again").ConfigureAwait(false);
            Dock old = await rig.DockForAsync(mission, MissionStatusEnum.Failed).ConfigureAwait(false);
            await File.WriteAllTextAsync(Path.Combine(old.WorktreePath!, "half.txt"), "half\n").ConfigureAwait(false);
            mission = await rig.ReadAsync(mission).ConfigureAwait(false);
            mission.Status = MissionStatusEnum.Pending;
            mission.DockId = null;
            await rig.Db.Missions.UpdateAsync(mission).ConfigureAwait(false);

            int provisions = rig.Docks.Provisions;
            AssertFalse(await rig.AssignAsync(mission).ConfigureAwait(false), "the old dock still has the branch");
            AssertEqual(Held, await rig.ReasonAsync(mission).ConfigureAwait(false));
            AssertEqual(provisions, rig.Docks.Provisions, "nothing was tried that must fail");
            AssertTrue(File.Exists(Path.Combine(old.WorktreePath!, "half.txt")), "the gate itself deletes nothing");
            AssertTrue(await rig.Docks.ReclaimAsync(old.Id, token: token).ConfigureAwait(false), "the orphan sweep releases it");
            AssertTrue(await rig.AssignAsync(mission).ConfigureAwait(false), "the first provisioning attempt succeeds");
            AssertEqual(provisions + 1, rig.Docks.Provisions);
        }

        private static async Task InterruptedOwnDockAsync(CancellationToken token)
        {
            foreach (bool dirty in new[] { false, true })
            {
                using Rig rig = await Rig.CreateAsync(harbor: true, failureLimit: 1).ConfigureAwait(false);
                Mission mission = await rig.MissionAsync("interrupted").ConfigureAwait(false);
                Dock own = await rig.DockForAsync(mission, MissionStatusEnum.Pending).ConfigureAwait(false);
                string half = Path.Combine(own.WorktreePath!, "half.txt");
                if (dirty) await File.WriteAllTextAsync(half, "half\n").ConfigureAwait(false);
                bool assigned = await rig.AssignAsync(mission).ConfigureAwait(false);
                AssertEqual(!dirty, assigned, dirty ? "uncommitted work keeps the dock" : "a clean dock gives the branch back");
                if (!dirty) continue;
                AssertTrue(File.Exists(half), "the uncommitted work is kept");
                AssertEqual(Held, await rig.ReasonAsync(mission).ConfigureAwait(false));
                AssertEqual(MissionStatusEnum.Pending, (await rig.ReadAsync(mission).ConfigureAwait(false)).Status);
            }

            // A worktree somebody deleted holds nothing, whatever its row says.
            using Rig gone = await Rig.CreateAsync(harbor: true, failureLimit: 1).ConfigureAwait(false);
            Mission again = await gone.MissionAsync("deleted").ConfigureAwait(false);
            Dock deleted = await gone.DockForAsync(again, MissionStatusEnum.Pending).ConfigureAwait(false);
            await HarborDockGitFixture.GitAsync(gone.Git.Checkout, "worktree", "remove", deleted.WorktreePath!).ConfigureAwait(false);
            AssertTrue(await gone.AssignAsync(again).ConfigureAwait(false), "a mission never waits for a worktree that does not exist");
        }

        private static async Task ConfirmedReleaseRequestsDispatchAsync(CancellationToken token)
        {
            using Rig rig = await Rig.CreateAsync(harbor: true).ConfigureAwait(false);
            Dock freed = await rig.DockForAsync(await rig.MissionAsync("one").ConfigureAwait(false), MissionStatusEnum.Complete).ConfigureAwait(false);
            Dock kept = await rig.DockForAsync(await rig.MissionAsync("two").ConfigureAwait(false), MissionStatusEnum.Complete).ConfigureAwait(false);
            long before = rig.Admiral.DispatchWakeRequests;
            await rig.Docks.ReclaimAsync(freed.Id, token: token).ConfigureAwait(false);
            AssertEqual(before + 1, rig.Admiral.DispatchWakeRequests, "a confirmed release wakes the dispatcher once");
            rig.Harbor!.Dispose();
            await rig.Docks.ReclaimAsync(kept.Id, token: token).ConfigureAwait(false);
            AssertTrue((await rig.Db.Docks.ReadAsync(kept.Id).ConfigureAwait(false))!.Active, "without its Harbor the release stays pending");
            AssertEqual(before + 1, rig.Admiral.DispatchWakeRequests, "and wakes nobody");
        }

        private static Task HolderTextAsync(CancellationToken token)
        {
            AssertEqual("/docks/app/one", GitWorktreeProvisioner.ParseBranchHolder("fatal: 'armada/x' is already used by worktree at '/docks/app/one'\n"), "git 2.42 and later");
            AssertEqual("/docks/app/one", GitWorktreeProvisioner.ParseBranchHolder("fatal: 'armada/x' is already checked out at '/docks/app/one'\r\n"), "earlier git");
            AssertEqual("/home/o'neil/app", GitWorktreeProvisioner.ParseBranchHolder("Preparing worktree\nfatal: 'x' is already used by worktree at '/home/o'neil/app'\nhint: it's elsewhere"), "a quote in the path, and one on the next line");
            AssertEqual("C:/docks/app one", GitWorktreeProvisioner.ParseBranchHolder("Harbor h could not create a dock: fatal: 'x' is already used by worktree at 'C:/docks/app one'."), "inside a longer message");
            foreach (string? other in new[] { null, "", "fatal: not a valid object name: 'armada/x'", "fatal: '/docks/app' already exists", "fatal: 'x' is already used by worktree at ''", "fatal: 'x' is already used by worktree at '/docks" })
                AssertTrue(GitWorktreeProvisioner.ParseBranchHolder(other) == null, "no holder in: " + other);

            AssertEqual("app/one", MissionBranchHolds.RelativePath("/h/docks", "/h/docks/app/one"));
            AssertEqual("../code/app", MissionBranchHolds.RelativePath("/h/docks", "/h/code/app"));
            AssertEqual("../code/app", MissionBranchHolds.RelativePath("C:\\h\\docks\\", "C:/h/code/app"), "either separator");
            AssertEqual("app", MissionBranchHolds.RelativePath(null, "/Users/person/app"), "an unknown docks folder gives the last folder only");
            AssertEqual("app", MissionBranchHolds.RelativePath("/srv/docks", "/Users/person/app"), "and so does one with nothing in common");
            return Task.CompletedTask;
        }

        private static async Task OlderHarborAsync(CancellationToken token)
        {
            using Rig rig = await Rig.CreateAsync(harbor: true, failureLimit: 1).ConfigureAwait(false);
            string refusal = new GitCommandException("git", new List<string> { "worktree", "add" }, 128, "", "fatal: 'armada/old' is already used by worktree at '/Users/person/private/app'").Message;
            rig.Docks.BeforeProvision = _ => throw new DockProvisioningException(rig.Vessel.Id, "armada/old", "Harbor old could not create a dock for vessel app: " + refusal + ".");
            Mission mission = await rig.MissionAsync("continue", branch: "armada/old").ConfigureAwait(false);
            for (int i = 0; i < 3; i++) AssertFalse(await rig.AssignAsync(mission).ConfigureAwait(false));
            AssertEqual(1, rig.Docks.Provisions, "the refusal is remembered");
            mission = await rig.ReadAsync(mission).ConfigureAwait(false);
            AssertEqual(MissionStatusEnum.Pending, mission.Status, "a refusal in git's own words is a wait");
            MissionAssignmentBlocker blocker = (await rig.Missions.GetAssignmentBlockerAsync(mission).ConfigureAwait(false))!;
            AssertEqual(Held, blocker.Reason.ToString());
            AssertContains("worktree app ", blocker.Summary ?? "", "names the folder");
            AssertFalse((blocker.Summary + String.Join(" ", blocker.Advice.Select(a => a.Text)) + mission.FailureReason).Contains("person", StringComparison.Ordinal), "the host's absolute path is not shown");
        }

        private static async Task TakenAgainAsync(CancellationToken token)
        {
            using Rig rig = await Rig.CreateAsync(harbor: true, failureLimit: 1).ConfigureAwait(false);
            Dock dock = await rig.AbandonedDockAsync().ConfigureAwait(false);
            string manual = Path.Combine(rig.Git.CodeRoot, "taken");
            rig.Docks.BeforeProvision = async n =>
            {
                if (n == 2) await HarborDockGitFixture.GitAsync(rig.Git.Checkout, "worktree", "add", manual, dock.BranchName!).ConfigureAwait(false);
            };
            Mission mission = await rig.MissionAsync("continue", branch: dock.BranchName).ConfigureAwait(false);
            AssertFalse(await rig.AssignAsync(mission).ConfigureAwait(false));
            AssertEqual(2, rig.Docks.Provisions, "the request is repeated once and not again");
            mission = await rig.ReadAsync(mission).ConfigureAwait(false);
            AssertEqual(MissionStatusEnum.Pending, mission.Status);
            MissionAssignmentBlocker blocker = (await rig.Missions.GetAssignmentBlockerAsync(mission).ConfigureAwait(false))!;
            AssertEqual(Held, blocker.Reason.ToString());
            AssertContains("../../code/taken", blocker.Summary ?? "", "the wait names the new holder");
            AssertTrue(Directory.Exists(manual), "which is kept");

            // A worktree that comes back after every release does not keep one attempt asking without end.
            using Rig again = await Rig.CreateAsync(harbor: true, failureLimit: 1).ConfigureAwait(false);
            Dock ghost = await again.AbandonedDockAsync().ConfigureAwait(false);
            again.Docks.BeforeProvision = async n =>
            {
                if (n == 1 || n > 4) return;
                await HarborDockGitFixture.GitAsync(again.Git.Checkout, "worktree", "add", ghost.WorktreePath!, ghost.BranchName!).ConfigureAwait(false);
            };
            Mission waiting = await again.MissionAsync("continue", branch: ghost.BranchName).ConfigureAwait(false);
            AssertFalse(await again.AssignAsync(waiting).ConfigureAwait(false));
            AssertEqual(2, again.Docks.Provisions, "one attempt asks twice at most, also when the second holder could be released");
            AssertEqual(MissionStatusEnum.Pending, (await again.ReadAsync(waiting).ConfigureAwait(false)).Status, "and the mission does not fail for it");
        }

        private static async Task OtherFailureStillFailsAsync(CancellationToken token)
        {
            using Rig rig = await Rig.CreateAsync(harbor: true, failureLimit: 2).ConfigureAwait(false);
            string branch = "armada/person/full";
            await HarborDockGitFixture.GitAsync(rig.Git.Checkout, "checkout", "-b", branch).ConfigureAwait(false);
            Mission mission = await rig.MissionAsync("continue", branch: branch).ConfigureAwait(false);
            AssertFalse(await rig.AssignAsync(mission).ConfigureAwait(false));
            AssertEqual(Held, await rig.ReasonAsync(mission).ConfigureAwait(false));
            await HarborDockGitFixture.GitAsync(rig.Git.Checkout, "checkout", "main").ConfigureAwait(false);

            rig.Docks.BeforeProvision = _ => throw new DockProvisioningException(rig.Vessel.Id, branch, "no space left on device");
            AssertFalse(await rig.AssignAsync(mission).ConfigureAwait(false));
            AssertEqual(MissionStatusEnum.Pending, (await rig.ReadAsync(mission).ConfigureAwait(false)).Status, "the wait before it did not count as a failure");
            AssertTrue(await rig.ReasonAsync(mission).ConfigureAwait(false) != Held, "a full disk is not a held branch");
            AssertFalse(await rig.AssignAsync(mission).ConfigureAwait(false));
            mission = await rig.ReadAsync(mission).ConfigureAwait(false);
            AssertEqual(MissionStatusEnum.Failed, mission.Status, "the limit still ends a mission that fails for another cause");
            AssertContains("no space left", mission.FailureReason ?? "", "with that cause");
        }

        private static async Task SharedRepositoryAsync(CancellationToken token)
        {
            using Rig rig = await Rig.CreateAsync(harbor: false).ConfigureAwait(false);
            Mission holder = await rig.MissionAsync("confidential title").ConfigureAwait(false);
            Dock dock = await rig.DockForAsync(holder, MissionStatusEnum.Review).ConfigureAwait(false);
            string branch = dock.BranchName!;
            Vessel twin = await rig.Db.Vessels.CreateAsync(new Vessel("twin", rig.Git.Origin) { DefaultBranch = "main", LocalPath = rig.Vessel.LocalPath }).ConfigureAwait(false);
            Vessel stranger = await rig.Db.Vessels.CreateAsync(new Vessel("stranger", rig.Git.Origin) { DefaultBranch = "main", LocalPath = Path.Combine(rig.Git.AdmiralData, "repos", "stranger.git") }).ConfigureAwait(false);
            Mission next = await rig.Db.Missions.CreateAsync(new Mission("next", "next") { VesselId = twin.Id, BranchName = branch }).ConfigureAwait(false);

            int provisions = rig.Docks.Provisions;
            AssertFalse(await rig.Missions.TryAssignAsync(await rig.ReadAsync(next).ConfigureAwait(false), twin).ConfigureAwait(false), "another vessel on the same repository waits too");
            AssertEqual(provisions, rig.Docks.Provisions, "without asking for a dock");
            MissionAssignmentBlocker blocker = (await rig.Missions.GetAssignmentBlockerAsync(await rig.ReadAsync(next).ConfigureAwait(false)).ConfigureAwait(false))!;
            AssertEqual(Held, blocker.Reason.ToString());
            AssertContains(dock.Id, blocker.Summary ?? "");
            MissionBranchHolds holds = rig.Missions.Context.BranchHolds;
            AssertTrue(await holds.FindOnHostAsync(next, stranger, branch, null, token).ConfigureAwait(false) == null, "the same branch name in another repository holds nothing");
            AssertTrue(await holds.FindOnHostAsync(next, twin, branch, "hbr_elsewhere", token).ConfigureAwait(false) == null, "nor does a dock on another host");

            // The holder belongs to another organization: it still holds the branch, and the reader learns nothing about it.
            TenantMetadata other = await rig.Db.Tenants.CreateAsync(new TenantMetadata { Name = "other" }).ConfigureAwait(false);
            next.TenantId = other.Id;
            dock = (await rig.Db.Docks.ReadAsync(dock.Id).ConfigureAwait(false))!;
            dock.TenantId = Constants.DefaultTenantId;
            await rig.Db.Docks.UpdateAsync(dock).ConfigureAwait(false);
            MissionAssignmentBlocker foreign = MissionAdmissionEvaluator.BranchHeld((await holds.FindOnHostAsync(next, twin, branch, null, token).ConfigureAwait(false))!);
            // The branch name is the reader's own, and a generated one has the id of its mission in it.
            string shown = (foreign.Summary ?? "").Replace(branch, "", StringComparison.Ordinal) + " " + String.Join(" ", foreign.Advice.Select(a => a.Text + a.TargetId)) + String.Join(" ", foreign.BlockingMissionIds);
            foreach (string secret in new[] { dock.Id, holder.Id, "confidential", rig.Git.Root }) AssertFalse(shown.Contains(secret, StringComparison.Ordinal), "shows " + secret + ": " + shown);

            dock = (await rig.Db.Docks.ReadAsync(dock.Id).ConfigureAwait(false))!;
            dock.Active = false;
            await rig.Db.Docks.UpdateAsync(dock).ConfigureAwait(false);
            BranchHolder kept = (await holds.FindAfterRefusalAsync(next, twin, branch, null, null, token).ConfigureAwait(false))!;
            AssertFalse(kept.Released, "a worktree of another organization is never released for this one");
            AssertTrue(Directory.Exists(dock.WorktreePath));

            // A cancelled pass ends without touching the worktree, also for the organization that owns it.
            Mission own = await rig.MissionAsync("own", branch: branch).ConfigureAwait(false);
            using CancellationTokenSource cancelled = new CancellationTokenSource();
            cancelled.Cancel();
            bool threw = false;
            try
            {
                await holds.FindAfterRefusalAsync(own, rig.Vessel, branch, null, null, cancelled.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                threw = true;
            }

            AssertTrue(threw, "cancellation is not read as a free branch");
            AssertTrue(Directory.Exists(dock.WorktreePath));
            AssertFalse((await rig.Db.Docks.ReadAsync(dock.Id).ConfigureAwait(false))!.Active, "and the row is as it was");
            AssertTrue((await holds.FindAfterRefusalAsync(own, rig.Vessel, branch, null, null, token).ConfigureAwait(false))!.Released, "the same request without the cancellation releases it");
        }

        private static async Task HandedOnAsync(CancellationToken token)
        {
            foreach (MissionStatusEnum status in new[] { MissionStatusEnum.Pending, MissionStatusEnum.Cancelled, MissionStatusEnum.Failed })
            {
                using Rig rig = await Rig.CreateAsync(harbor: false).ConfigureAwait(false);
                Voyage voyage = await rig.Db.Voyages.CreateAsync(new Voyage("handed on") { Status = VoyageStatusEnum.InProgress, LandingMode = LandingModeEnum.MergeQueue }).ConfigureAwait(false);
                Mission holder = await rig.MissionAsync("holder", voyage: voyage).ConfigureAwait(false);
                Dock dock = await rig.DockForAsync(holder, MissionStatusEnum.WorkProduced).ConfigureAwait(false);
                Mission later = await rig.MissionAsync("later stage", branch: dock.BranchName, voyage: voyage, dependsOn: holder).ConfigureAwait(false);
                later.Status = status;
                await rig.Db.Missions.UpdateAsync(later).ConfigureAwait(false);
                Mission child = await rig.MissionAsync("child", branch: dock.BranchName, voyage: voyage, parent: holder).ConfigureAwait(false);
                bool released = status == MissionStatusEnum.Pending;
                AssertEqual(released ? 1 : 0, await rig.Missions.Context.MissionHierarchyService.ReleaseContinuedBranchAsync(child, token).ConfigureAwait(false), "later stage " + status);
                AssertEqual(!released, (await rig.Db.Docks.ReadAsync(dock.Id).ConfigureAwait(false))!.Active, "work that only this dock can land keeps it: " + status);
            }
        }

        private static async Task HarborAwayAsync(CancellationToken token)
        {
            using Rig rig = await Rig.CreateAsync(harbor: true, failureLimit: 1).ConfigureAwait(false);
            string branch = "armada/person/away";
            await HarborDockGitFixture.GitAsync(rig.Git.Checkout, "checkout", "-b", branch).ConfigureAwait(false);
            Mission mission = await rig.MissionAsync("continue", branch: branch).ConfigureAwait(false);
            AssertFalse(await rig.AssignAsync(mission).ConfigureAwait(false));
            AssertEqual(1, rig.Docks.Provisions);
            rig.Harbor!.Dispose();
            for (int i = 0; i < 2; i++) AssertFalse(await rig.AssignAsync(mission).ConfigureAwait(false));
            AssertEqual(1, rig.Docks.Provisions, "a Harbor that is away is not asked");
            AssertEqual(MissionStatusEnum.Pending, (await rig.ReadAsync(mission).ConfigureAwait(false)).Status);
            AssertEqual(Held, await rig.ReasonAsync(mission).ConfigureAwait(false), "and its silence does not free the branch");
        }

        private static async Task FailedRecordAsync(CancellationToken token)
        {
            await FailedRecordOnAsync(false, token).ConfigureAwait(false);
            await FailedRecordOnAsync(true, token).ConfigureAwait(false);
        }

        private static async Task FailedRecordOnAsync(bool harbor, CancellationToken token)
        {
            string host = harbor ? "Harbor: " : "Admiral: ";
            using Rig rig = await Rig.CreateAsync(harbor: harbor, failureLimit: 3).ConfigureAwait(false);
            string branch = "armada/gate/free";
            await HarborDockGitFixture.GitAsync(rig.Repository, "branch", branch, "main").ConfigureAwait(false);
            Mission once = await rig.MissionAsync("once", branch: branch).ConfigureAwait(false);
            rig.Docks.FailRecord = n => n == 1;
            AssertFalse(await rig.AssignAsync(once).ConfigureAwait(false), host + "the docks insert fails");
            AssertTrue(await rig.ReasonAsync(once).ConfigureAwait(false) != Held, host + "nothing else has the branch");
            AssertFalse((await HarborDockGitFixture.GitAsync(rig.Repository, "worktree", "list", "--porcelain").ConfigureAwait(false)).Contains(branch, StringComparison.Ordinal), host + "the failed attempt leaves no registration");
            AssertTrue(await rig.AssignAsync(once).ConfigureAwait(false), host + "it starts on the next attempt");
            AssertEqual(2, rig.Docks.Provisions, host + "two attempts");

            using Rig broken = await Rig.CreateAsync(harbor: harbor, failureLimit: 3).ConfigureAwait(false);
            await HarborDockGitFixture.GitAsync(broken.Repository, "branch", branch, "main").ConfigureAwait(false);
            Mission lasting = await broken.MissionAsync("lasting", branch: branch).ConfigureAwait(false);
            broken.Docks.FailRecord = _ => true;
            for (int i = 0; i < 3; i++) AssertFalse(await broken.AssignAsync(lasting).ConfigureAwait(false));
            lasting = await broken.ReadAsync(lasting).ConfigureAwait(false);
            AssertEqual(MissionStatusEnum.Failed, lasting.Status, host + "a lasting failure ends at the limit");
            AssertContains("foreign key", (lasting.FailureReason ?? "").ToLowerInvariant(), host + "with its real cause");
            AssertEqual(3, broken.Docks.Provisions, host + "one request for each attempt");
        }

        private static async Task DeletedFolderAsync(CancellationToken token)
        {
            await DeletedFolderOnAsync(false, token).ConfigureAwait(false);
            await DeletedFolderOnAsync(true, token).ConfigureAwait(false);
        }

        private static async Task DeletedFolderOnAsync(bool harbor, CancellationToken token)
        {
            string host = harbor ? "Harbor: " : "Admiral: ";
            string? harborId = harbor ? HarborId : null;
            using Rig rig = await Rig.CreateAsync(harbor: harbor, failureLimit: 1).ConfigureAwait(false);
            MissionBranchHolds holds = rig.Missions.Context.BranchHolds;

            // A worktree of a person, found as the holder first and deleted afterwards.
            string branch = "armada/person/deleted";
            string manual = Path.Combine(rig.Git.Root, "deleted");
            await HarborDockGitFixture.GitAsync(rig.Repository, "worktree", "add", "-b", branch, manual, "main").ConfigureAwait(false);
            Mission waiting = await rig.MissionAsync("waiting", branch: branch).ConfigureAwait(false);
            AssertFalse(await rig.AssignAsync(waiting).ConfigureAwait(false));
            AssertEqual(Held, await rig.ReasonAsync(waiting).ConfigureAwait(false));
            await HarborDockGitFixture.GitAsync(rig.Repository, "worktree", "lock", manual).ConfigureAwait(false);
            Directory.Delete(manual, true);
            AssertFalse(await rig.AssignAsync(waiting).ConfigureAwait(false), host + "git keeps the branch for a locked worktree, for example one on a disk that is not connected");
            AssertEqual(Held, await rig.ReasonAsync(waiting).ConfigureAwait(false));
            await HarborDockGitFixture.GitAsync(rig.Repository, "worktree", "unlock", manual).ConfigureAwait(false);
            AssertTrue(await rig.AssignAsync(waiting).ConfigureAwait(false), host + "a deleted folder holds nothing");

            // The refusal itself: a stale registration is cleared and is no holder.
            Dock gone = await rig.AbandonedDockAsync().ConfigureAwait(false);
            Directory.Delete(gone.WorktreePath!, true);
            Mission next = await rig.MissionAsync("next", branch: gone.BranchName).ConfigureAwait(false);
            AssertTrue(await holds.FindAfterRefusalAsync(next, rig.Vessel, gone.BranchName!, harborId, new IOException("disk full"), token).ConfigureAwait(false) == null, host + "a failure with another cause keeps that cause");

            gone = await rig.AbandonedDockAsync().ConfigureAwait(false);
            Directory.Delete(gone.WorktreePath!, true);
            GitCommandException refusal = new GitCommandException("git", new List<string> { "worktree", "add" }, 128, "", "fatal: '" + gone.BranchName + "' is already used by worktree at '" + gone.WorktreePath + "'");
            next = await rig.MissionAsync("after", branch: gone.BranchName).ConfigureAwait(false);
            AssertTrue((await holds.FindAfterRefusalAsync(next, rig.Vessel, gone.BranchName!, harborId, refusal, token).ConfigureAwait(false))!.Released, host + "a refusal for the registration is repeated");
            AssertTrue(await rig.AssignAsync(next).ConfigureAwait(false), host + "and the branch is free");

            // Its own earlier dock, which is still recorded as active.
            Mission own = await rig.MissionAsync("own").ConfigureAwait(false);
            Dock kept = await rig.DockForAsync(own, MissionStatusEnum.Pending).ConfigureAwait(false);
            Directory.Delete(kept.WorktreePath!, true);
            AssertTrue(await rig.AssignAsync(own).ConfigureAwait(false), host + "a mission does not wait for its own deleted worktree");
        }

        private static async Task FinishedWithChangesAsync(CancellationToken token)
        {
            foreach (bool harbor in new[] { false, true })
            {
                await FinishedWithChangesOnAsync(harbor, false).ConfigureAwait(false);
                await FinishedWithChangesOnAsync(harbor, true).ConfigureAwait(false);
            }

            // Finished work whose folder is gone has nothing left to keep.
            using Rig gone = await Rig.CreateAsync(harbor: true, failureLimit: 1).ConfigureAwait(false);
            Mission parent = await gone.MissionAsync("parent").ConfigureAwait(false);
            Dock deleted = await gone.DockForAsync(parent, MissionStatusEnum.Complete).ConfigureAwait(false);
            Directory.Delete(deleted.WorktreePath!, true);
            Mission child = await gone.MissionAsync("child", branch: deleted.BranchName, parent: parent).ConfigureAwait(false);
            AssertTrue(await gone.AssignAsync(child).ConfigureAwait(false), "a deleted worktree keeps nobody waiting");
        }

        private static async Task FinishedWithChangesOnAsync(bool harbor, bool pipeline)
        {
            string row = (harbor ? "Harbor, " : "Admiral, ") + (pipeline ? "pipeline stage: " : "child: ");
            using Rig rig = await Rig.CreateAsync(harbor: harbor, failureLimit: 1).ConfigureAwait(false);
            Voyage voyage = await rig.Db.Voyages.CreateAsync(new Voyage("changes") { Status = VoyageStatusEnum.InProgress }).ConfigureAwait(false);
            Mission finished = await rig.MissionAsync("finished", voyage: voyage).ConfigureAwait(false);
            Dock dock = await rig.DockForAsync(finished, MissionStatusEnum.Complete).ConfigureAwait(false);
            string only = Path.Combine(dock.WorktreePath!, "only-copy.txt");
            await File.WriteAllTextAsync(only, "not committed\n").ConfigureAwait(false);
            Mission next = await rig.MissionAsync("next", branch: dock.BranchName, voyage: voyage, dependsOn: pipeline ? finished : null, parent: pipeline ? null : finished).ConfigureAwait(false);

            int provisions = rig.Docks.Provisions;
            for (int i = 0; i < 2; i++) AssertFalse(await rig.AssignAsync(next).ConfigureAwait(false), row + "it waits");
            AssertEqual("not committed\n", await File.ReadAllTextAsync(only).ConfigureAwait(false), row + "the only copy is kept");
            AssertEqual(provisions, rig.Docks.Provisions, row + "no dock is asked for");
            MissionAssignmentBlocker blocker = (await rig.Missions.GetAssignmentBlockerAsync(await rig.ReadAsync(next).ConfigureAwait(false)).ConfigureAwait(false))!;
            AssertEqual(Held, blocker.Reason.ToString(), row);
            AssertContains(dock.Id, blocker.Summary ?? "", row);
            AssertContains("uncommitted", blocker.Summary ?? "", row + "the wait says why the dock is kept");

            await HarborDockGitFixture.CommitFileAsync(dock.WorktreePath!, "only-copy.txt", "committed\n", "Keep it").ConfigureAwait(false);
            AssertTrue(await rig.AssignAsync(next).ConfigureAwait(false), row + "it starts once the changes are committed");
            Dock continued = (await rig.Db.Docks.ReadAsync((await rig.ReadAsync(next).ConfigureAwait(false)).DockId!).ConfigureAwait(false))!;
            AssertEqual("committed\n", await File.ReadAllTextAsync(Path.Combine(continued.WorktreePath!, "only-copy.txt")).ConfigureAwait(false), row + "with them");
        }

        private static async Task RemovedChangesAsync(CancellationToken token)
        {
            foreach (bool harbor in new[] { false, true })
            {
                string host = harbor ? "Harbor: " : "Admiral: ";
                using Rig rig = await Rig.CreateAsync(harbor: harbor, failureLimit: 1).ConfigureAwait(false);
                Mission finished = await rig.MissionAsync("finished").ConfigureAwait(false);
                Dock dock = await rig.DockForAsync(finished, MissionStatusEnum.Complete).ConfigureAwait(false);
                await File.WriteAllTextAsync(Path.Combine(dock.WorktreePath!, "kept.txt"), "staged\n").ConfigureAwait(false);
                await HarborDockGitFixture.GitAsync(dock.WorktreePath!, "add", "kept.txt").ConfigureAwait(false);
                Mission next = await rig.MissionAsync("next", branch: dock.BranchName, dependsOn: finished).ConfigureAwait(false);
                for (int i = 0; i < 3; i++) AssertFalse(await rig.AssignAsync(next).ConfigureAwait(false), host + "staged changes are uncommitted work");
                next = await rig.ReadAsync(next).ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.Pending, next.Status, host + "three passes at a limit of one do not fail it");
                AssertTrue(next.CaptainId == null && next.DockId == null, host + "it holds no captain and no dock");
                AssertTrue((await rig.Db.Docks.ReadAsync(dock.Id).ConfigureAwait(false))!.State != DockStateEnum.Reclaiming, host + "no release was requested");

                await HarborDockGitFixture.GitAsync(dock.WorktreePath!, "reset", "--hard").ConfigureAwait(false);
                AssertTrue(await rig.AssignAsync(next).ConfigureAwait(false), host + "it starts once they are discarded");
                AssertFalse((await rig.Db.Docks.ReadAsync(dock.Id).ConfigureAwait(false))!.Active, host + "and the finished dock is released");
            }

            using Rig away = await Rig.CreateAsync(harbor: true, failureLimit: 1).ConfigureAwait(false);
            Mission earlier = await away.MissionAsync("earlier").ConfigureAwait(false);
            Dock clean = await away.DockForAsync(earlier, MissionStatusEnum.Complete).ConfigureAwait(false);
            Mission waiting = await away.MissionAsync("waiting", branch: clean.BranchName, dependsOn: earlier).ConfigureAwait(false);
            away.Harbor!.Dispose();
            for (int i = 0; i < 2; i++) AssertFalse(await away.AssignAsync(waiting).ConfigureAwait(false), "nobody can tell what its worktree holds");
            AssertEqual(MissionStatusEnum.Pending, (await away.ReadAsync(waiting).ConfigureAwait(false)).Status, "which is no failure");
            AssertEqual(0, away.Docks.Provisions, "and no dock is asked for");
            AssertTrue((await away.Db.Docks.ReadAsync(clean.Id).ConfigureAwait(false))!.State != DockStateEnum.Reclaiming, "the dock is not given up unseen");
            AssertTrue(Directory.Exists(clean.WorktreePath), "and stays");
        }

        private static async Task PruneKeepsOthersAsync(CancellationToken token)
        {
            foreach (bool harbor in new[] { false, true })
            {
                string host = harbor ? "Harbor: " : "Admiral: ";
                using Rig rig = await Rig.CreateAsync(harbor: harbor, failureLimit: 1).ConfigureAwait(false);
                string person = Path.Combine(rig.Git.Root, "person");
                await HarborDockGitFixture.GitAsync(rig.Repository, "worktree", "add", "-b", "person/work", person, "main").ConfigureAwait(false);
                await File.WriteAllTextAsync(Path.Combine(person, "draft.txt"), "draft\n").ConfigureAwait(false);
                Dock gone = await rig.AbandonedDockAsync().ConfigureAwait(false);
                Directory.Delete(gone.WorktreePath!, true);
                string before = await HarborDockGitFixture.GitAsync(rig.Repository, "worktree", "list", "--porcelain").ConfigureAwait(false);
                AssertContains("refs/heads/" + gone.BranchName, before, host + "the registration is there to clear");

                Mission next = await rig.MissionAsync("next", branch: gone.BranchName).ConfigureAwait(false);
                AssertTrue(await rig.Missions.Context.BranchHolds.FindAfterRefusalAsync(next, rig.Vessel, gone.BranchName!, harbor ? HarborId : null, new IOException("disk full"), token).ConfigureAwait(false) == null, host + "no holder");
                string after = await HarborDockGitFixture.GitAsync(rig.Repository, "worktree", "list", "--porcelain").ConfigureAwait(false);
                AssertFalse(after.Contains("refs/heads/" + gone.BranchName, StringComparison.Ordinal), host + "it is cleared");
                AssertEqual("person/work", await HarborDockGitFixture.GitAsync(person, "branch", "--show-current").ConfigureAwait(false), host + "the person's worktree stays on its branch");
                AssertContains("refs/heads/person/work", after, host + "and stays registered");
                AssertEqual("draft\n", await File.ReadAllTextAsync(Path.Combine(person, "draft.txt")).ConfigureAwait(false), host + "with its changes");
            }
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: body, tags: new List<string> { TestTags.Reliability });
        }

        private sealed class Rig : IDisposable
        {
            internal HarborDockGitFixture Git = null!;
            internal Armada.Core.Database.DatabaseDriver Db => _Fixture.Driver;
            internal MissionService Missions = null!;
            internal AdmiralService Admiral = null!;
            internal HookedDocks Docks = null!;
            internal InProcessHarbor? Harbor;
            internal Vessel Vessel = null!;
            internal string Repository => Harbor != null ? Git.Checkout : Vessel.LocalPath!;
            private TestDatabase _Fixture = null!;

            internal static async Task<Rig> CreateAsync(bool harbor, int failureLimit = 8)
            {
                Rig rig = new Rig();
                rig.Git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                rig._Fixture = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                LoggingModule logging = LocalLogging.Create();
                ArmadaSettings settings = new ArmadaSettings
                {
                    LogDirectory = Path.Combine(rig.Git.AdmiralData, "logs"),
                    DocksDirectory = Path.Combine(rig.Git.AdmiralData, "docks"),
                    ReposDirectory = Path.Combine(rig.Git.AdmiralData, "repos"),
                    MaxIdenticalProvisionFailures = failureLimit
                };
                HarborConnectionManager manager = new HarborConnectionManager(new HarborService(rig.Db, logging), logging, null);
                GitService git = new GitService(logging);
                DockHostResolver hosts = new DockHostResolver(git, logging, manager);
                DockService docks = new DockService(logging, rig.Db, settings, git) { Hosts = hosts };
                rig.Docks = new HookedDocks(docks);
                CaptainService captains = new CaptainService(logging, rig.Db, settings, git, docks) { DockHosts = hosts };
                int processId = 700000;
                captains.OnLaunchAgent = (_, _, _) => Task.FromResult(Interlocked.Increment(ref processId));
                rig.Missions = new MissionService(logging, rig.Db, settings, rig.Docks, captains, git: git) { DockHosts = hosts };
                rig.Admiral = new AdmiralService(logging, rig.Db, settings, captains, rig.Missions, new VoyageService(logging, rig.Db), docks);
                string? localPath = harbor ? null : Path.Combine(settings.ReposDirectory, "app.git");
                if (localPath != null) await git.CloneBareAsync(rig.Git.Origin, localPath).ConfigureAwait(false);
                rig.Vessel = await rig.Db.Vessels.CreateAsync(new Vessel("app", rig.Git.Origin) { DefaultBranch = "main", LocalPath = localPath, MaxParallelVoyages = 0, MaxParallelMissionsPerVoyage = 0 }).ConfigureAwait(false);
                if (harbor)
                {
                    HarborDockSettings harborSettings = rig.Git.Settings.Clone();
                    harborSettings.Repositories.Add(new HarborRepositoryMapping("app", rig.Git.Checkout));
                    rig.Harbor = await InProcessHarbor.ConnectAsync(manager, HarborId, null, null, new AgentRuntimeFactory(logging), new List<string> { "ClaudeCode", "git" }, logging,
                        docks: new HarborDockManager(() => harborSettings, logging)).ConfigureAwait(false);
                    rig.Missions.ResolveDockPlacementAsync = (_, _, _) => Task.FromResult(DockPlacement.OnHarbor(HarborId, "test"));
                }

                for (int i = 0; i < 3; i++) await CaptainAssignmentFixture.CreateAsync(rig.Db, new Captain("gate-" + i) { State = CaptainStateEnum.Idle }).ConfigureAwait(false);
                return rig;
            }

            internal async Task<Mission> MissionAsync(string title, string? branch = null, Voyage? voyage = null, Mission? dependsOn = null, Mission? parent = null)
            {
                Mission mission = new Mission(title, title)
                {
                    VesselId = Vessel.Id, VoyageId = voyage?.Id, BranchName = branch, DependsOnMissionId = dependsOn?.Id, ParentMissionId = parent?.Id,
                    BranchStrategy = parent == null ? MissionBranchStrategyEnum.New : MissionBranchStrategyEnum.ContinueParent
                };
                return await ReadAsync(await Db.Missions.CreateAsync(mission).ConfigureAwait(false)).ConfigureAwait(false);
            }

            internal async Task<Mission> ReadAsync(Mission mission) => (await Db.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;

            internal async Task<bool> AssignAsync(Mission mission) => await Missions.TryAssignAsync(await ReadAsync(mission).ConfigureAwait(false), Vessel).ConfigureAwait(false);

            internal async Task<string?> ReasonAsync(Mission mission)
                => (await Missions.GetAssignmentBlockerAsync(await ReadAsync(mission).ConfigureAwait(false)).ConfigureAwait(false))?.Reason.ToString();

            // A dock of the mission with one commit on its branch, as a run that got so far leaves it. No captain holds it.
            internal async Task<Dock> DockForAsync(Mission mission, MissionStatusEnum status)
            {
                Captain captain = (await Db.Captains.EnumerateAsync().ConfigureAwait(false))[0];
                string branch = "armada/gate/" + mission.Id;
                Dock dock = Harbor != null
                    ? await Docks.Inner.ProvisionOnHarborAsync(Vessel, captain, branch, mission.Id, HarborId).ConfigureAwait(false)
                    : (await Docks.Inner.ProvisionAsync(Vessel, captain, branch, mission.Id).ConfigureAwait(false))!;
                await HarborDockGitFixture.CommitFileAsync(dock.WorktreePath!, "kept.txt", "kept\n", "Kept work").ConfigureAwait(false);
                dock.CaptainId = null;
                await Db.Docks.UpdateAsync(dock).ConfigureAwait(false);
                Mission row = await ReadAsync(mission).ConfigureAwait(false);
                row.BranchName = branch;
                row.DockId = dock.Id;
                row.Status = status;
                await Db.Missions.UpdateAsync(row).ConfigureAwait(false);
                return dock;
            }

            // The state a lost reclaim left before FX-01: the row says released, and the worktree is still there.
            internal async Task<Dock> AbandonedDockAsync()
            {
                Dock dock = await DockForAsync(await MissionAsync("earlier").ConfigureAwait(false), MissionStatusEnum.Complete).ConfigureAwait(false);
                dock.Active = false;
                await Db.Docks.UpdateAsync(dock).ConfigureAwait(false);
                return dock;
            }

            public void Dispose()
            {
                Harbor?.Dispose();
                _Fixture.Dispose();
                Git.Dispose();
            }
        }

        /// <summary>The real dock service, with a hook before each reclaim and a count of the docks that missions asked for.</summary>
        private sealed class HookedDocks : IDockService
        {
            internal DockService Inner { get; }
            internal Func<string, Task>? BeforeReclaim { get; set; }
            internal Func<int, Task>? BeforeProvision { get; set; }
            /// <summary>Attempts whose dock record the database refuses, after the worktree was made.</summary>
            internal Func<int, bool>? FailRecord { get; set; }
            internal int Provisions => _Provisions;
            private int _Provisions;

            internal HookedDocks(DockService inner) { Inner = inner; }

            public Task<Dock?> ProvisionAsync(Vessel vessel, Captain captain, string branchName, string? missionId = null, CancellationToken token = default)
                => ProvisionAsync(vessel, captain, branchName, missionId, null, token);

            public async Task<Dock?> ProvisionAsync(Vessel vessel, Captain captain, string branchName, string? missionId, string? baseBranch, CancellationToken token = default)
            {
                int number = Interlocked.Increment(ref _Provisions);
                if (BeforeProvision != null) await BeforeProvision(number).ConfigureAwait(false);
                return await Inner.ProvisionAsync(vessel, Recorded(captain, number), branchName, missionId, baseBranch, token).ConfigureAwait(false);
            }

            public Task<Dock> ProvisionOnHarborAsync(Vessel vessel, Captain captain, string branchName, string missionId, string harborId, CancellationToken token = default)
                => ProvisionOnHarborAsync(vessel, captain, branchName, missionId, harborId, null, token);

            public async Task<Dock> ProvisionOnHarborAsync(Vessel vessel, Captain captain, string branchName, string missionId, string harborId, string? baseBranch, CancellationToken token = default)
            {
                int number = Interlocked.Increment(ref _Provisions);
                if (BeforeProvision != null) await BeforeProvision(number).ConfigureAwait(false);
                return await Inner.ProvisionOnHarborAsync(vessel, Recorded(captain, number), branchName, missionId, harborId, baseBranch, token).ConfigureAwait(false);
            }

            public async Task<bool> ReclaimAsync(string dockId, string? tenantId = null, CancellationToken token = default, string? forceReason = null, [CallerMemberName] string caller = "")
            {
                if (BeforeReclaim != null) await BeforeReclaim(dockId).ConfigureAwait(false);
                return await Inner.ReclaimAsync(dockId, tenantId, token, forceReason, caller).ConfigureAwait(false);
            }

            // The docks table refers to the captain, so one that was never stored fails the insert on every provider.
            private Captain Recorded(Captain captain, int number) => FailRecord?.Invoke(number) == true ? new Captain(captain.Name) : captain;

            public Task<int> RetryPendingReclaimsAsync(string? harborId = null, CancellationToken token = default) => Inner.RetryPendingReclaimsAsync(harborId, token);
            public Task<bool?> WorktreeExistsAsync(Dock dock, CancellationToken token = default) => Inner.WorktreeExistsAsync(dock, token);
            public Task<bool?> TakeForLandingAsync(Dock dock, CancellationToken token = default) => Inner.TakeForLandingAsync(dock, token);
            public DockProvisionFailure? TakeProvisionFailure(string missionId) => Inner.TakeProvisionFailure(missionId);
            public Task<DockRestoreResult> RestoreWorktreeAsync(string dockId, string trigger, bool reactivate = false, CancellationToken token = default) => Inner.RestoreWorktreeAsync(dockId, trigger, reactivate, token);
            public Task RepairAsync(string dockId, string? tenantId = null, CancellationToken token = default) => Inner.RepairAsync(dockId, tenantId, token);
            public Task<DockRemovalResult> UnstickAsync(string dockId, string? tenantId = null, CancellationToken token = default) => Inner.UnstickAsync(dockId, tenantId, token);
            public Task<bool> DeleteAsync(string dockId, string? tenantId = null, CancellationToken token = default) => Inner.DeleteAsync(dockId, tenantId, token);
            public Task PurgeAsync(string dockId, string? tenantId = null, CancellationToken token = default) => Inner.PurgeAsync(dockId, tenantId, token);
        }
    }
}
