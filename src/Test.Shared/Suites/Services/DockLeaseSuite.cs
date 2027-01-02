namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Server;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Dock leases and dock integrity: DockService refuses to reclaim a dock that still holds unlanded work unless the
    /// caller forces it, and records every reclaim; a landing racing a reclaim keeps its dock; a missing worktree is
    /// recreated from its branch by the landing-integrity sweep; and a LocalMerge landing deferred on a dirty checkout is
    /// retried once the checkout is clean, until its deadline.
    /// </summary>
    public sealed class DockLeaseSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.DockLease";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            foreach (MissionStatusEnum leased in DockLeaseState.LeaseStatuses)
            {
                MissionStatusEnum status = leased;
                cases.Add(CaseAsync("reclaim_refused_while_" + status.ToString().ToLowerInvariant(), "A dock whose mission is " + status + " is kept and the refusal is recorded", TestTags.Negative, async () =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    StubGitService git = new StubGitService();
                    DockService docks = new DockService(CreateLogging(), testDb.Driver, CreateSettings(), git);
                    LeaseEntities entities = await CreateLeaseEntitiesAsync(testDb.Driver, status).ConfigureAwait(false);

                    bool reclaimed = await docks.ReclaimAsync(entities.Dock.Id, caller: "TestCaller").ConfigureAwait(false);

                    AssertFalse(reclaimed, "the lease refuses the reclaim");
                    AssertTrue(Directory.Exists(entities.Dock.WorktreePath), "the worktree survives");
                    AssertTrue((await testDb.Driver.Docks.ReadAsync(entities.Dock.Id).ConfigureAwait(false))!.Active, "the dock stays active");
                    DockReclaimRecord record = await ReadRecordAsync(testDb.Driver, "dock.reclaim_refused").ConfigureAwait(false);
                    AssertEqual("TestCaller", record.Caller);
                    AssertEqual(entities.Mission.Id, record.MissionId);
                    AssertEqual(status.ToString(), record.MissionStatus);
                    AssertTrue(record.Refused, "recorded as refused");
                }));
            }

            cases.Add(CaseAsync("forced_reclaim_records_caller_and_status", "A forced reclaim removes a leased dock and records the caller, the mission status and the reason", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DockService docks = new DockService(CreateLogging(), testDb.Driver, CreateSettings(), new StubGitService());
                LeaseEntities entities = await CreateLeaseEntitiesAsync(testDb.Driver, MissionStatusEnum.WorkProduced).ConfigureAwait(false);

                AssertTrue(await docks.ReclaimAsync(entities.Dock.Id, forceReason: "pipeline handoff").ConfigureAwait(false));

                AssertFalse(Directory.Exists(entities.Dock.WorktreePath), "the worktree is removed");
                AssertFalse((await testDb.Driver.Docks.ReadAsync(entities.Dock.Id).ConfigureAwait(false))!.Active);
                DockReclaimRecord record = await ReadRecordAsync(testDb.Driver, "dock.reclaimed").ConfigureAwait(false);
                AssertEqual("pipeline handoff", record.ForceReason);
                AssertEqual("WorkProduced", record.MissionStatus);
                AssertFalse(String.IsNullOrEmpty(record.Caller), "the caller is recorded (CallerMemberName)");
            }));

            cases.Add(CaseAsync("unleased_reclaim_records_event", "A dock whose mission landed is reclaimed and the reclaim names the caller", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DockService docks = new DockService(CreateLogging(), testDb.Driver, CreateSettings(), new StubGitService());
                LeaseEntities entities = await CreateLeaseEntitiesAsync(testDb.Driver, MissionStatusEnum.Complete).ConfigureAwait(false);

                AssertTrue(await docks.ReclaimAsync(entities.Dock.Id, caller: "AfterLanding").ConfigureAwait(false));

                AssertFalse(Directory.Exists(entities.Dock.WorktreePath));
                DockReclaimRecord record = await ReadRecordAsync(testDb.Driver, "dock.reclaimed").ConfigureAwait(false);
                AssertEqual("AfterLanding", record.Caller);
                AssertEqual("Complete", record.MissionStatus);
                AssertNull(record.LeaseHolder, "nothing held it");
            }));

            foreach (MergeStatusEnum entryStatus in new[] { MergeStatusEnum.Queued, MergeStatusEnum.Testing })
            {
                MergeStatusEnum queued = entryStatus;
                cases.Add(CaseAsync("merge_entry_" + queued.ToString().ToLowerInvariant() + "_holds_lease", "A " + queued + " merge queue entry for the dock's mission keeps the dock", TestTags.Negative, async () =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    DockService docks = new DockService(CreateLogging(), testDb.Driver, CreateSettings(), new StubGitService());
                    LeaseEntities entities = await CreateLeaseEntitiesAsync(testDb.Driver, MissionStatusEnum.Cancelled).ConfigureAwait(false);
                    MergeEntry entry = new MergeEntry(entities.Dock.BranchName!, "main") { MissionId = entities.Mission.Id, VesselId = entities.Mission.VesselId, Status = queued };
                    await testDb.Driver.MergeEntries.CreateAsync(entry).ConfigureAwait(false);

                    AssertFalse(await docks.ReclaimAsync(entities.Dock.Id).ConfigureAwait(false), "the queued entry holds the lease");
                    AssertTrue(Directory.Exists(entities.Dock.WorktreePath));
                    DockReclaimRecord record = await ReadRecordAsync(testDb.Driver, "dock.reclaim_refused").ConfigureAwait(false);
                    AssertContains("merge queue entry", record.LeaseHolder ?? "");
                }));
            }

            cases.Add(CaseAsync("landing_racing_reclaim_keeps_dock", "A reclaim that runs while landing is integrating the target is refused, and the landing completes from the dock", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                StubGitService git = new StubGitService();
                git.ResolveBranchTipResult = git.HeadCommitResult;
                LoggingModule logging = CreateLogging();
                ArmadaSettings settings = CreateSettings();
                DockService docks = new DockService(logging, testDb.Driver, settings, git);
                MissionLandingHandler handler = new MissionLandingHandler(logging, testDb.Driver, settings, git, new RecordingMergeQueueService(),
                    new MessageTemplateService(logging), null, docks, null);
                LeaseEntities entities = await CreateLeaseEntitiesAsync(testDb.Driver, MissionStatusEnum.WorkProduced, LandingModeEnum.MergeAndPush).ConfigureAwait(false);
                git.ExistingBranches.Add(entities.Dock.BranchName!);

                bool? reclaimedDuringLanding = null;
                bool dockPresentDuringLanding = false;
                git.OnFetchRemotes = async () =>
                {
                    if (reclaimedDuringLanding.HasValue) return;
                    // Another path (orphan sweep, captain recovery, max-runtime watchdog) reclaims concurrently.
                    reclaimedDuringLanding = await Task.Run(() => docks.ReclaimAsync(entities.Dock.Id, caller: "RacingReclaim")).ConfigureAwait(false);
                    dockPresentDuringLanding = Directory.Exists(entities.Dock.WorktreePath);
                };

                await handler.HandleMissionCompleteAsync(entities.Mission, entities.Dock).ConfigureAwait(false);

                AssertEqual(false, reclaimedDuringLanding, "the concurrent reclaim is refused");
                AssertTrue(dockPresentDuringLanding, "the worktree is there for the rest of the landing");
                Mission landed = (await testDb.Driver.Missions.ReadAsync(entities.Mission.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Complete, landed.Status, landed.FailureReason);
                AssertEqual(entities.Dock.WorktreePath, git.PushCalls.Single(), "published from the dock");
                AssertTrue(await docks.ReclaimAsync(entities.Dock.Id, caller: "AfterLanding").ConfigureAwait(false), "after landing the dock is released");
            }));

            cases.Add(CaseAsync("local_removal_that_fails_stays_pending", "A local worktree that git still has registered keeps the dock pending, and the sweep releases it once git lets go (E11)", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RealLandingFixture f = await RealLandingFixture.CreateAsync(testDb.Driver, LandingModeEnum.MergeAndPush).ConfigureAwait(false);
                // A locked worktree is neither removed nor pruned, so its branch stays held even when its folder is gone.
                await HarborDockGitFixture.GitAsync(f.Repos.VesselRepo, "worktree", "lock", f.Dock.WorktreePath!).ConfigureAwait(false);

                AssertTrue(await f.Docks.ReclaimAsync(f.Dock.Id, forceReason: "pipeline handoff").ConfigureAwait(false));

                Dock pending = (await testDb.Driver.Docks.ReadAsync(f.Dock.Id).ConfigureAwait(false))!;
                AssertTrue(pending.Active, "the branch is still held");
                AssertEqual(DockStateEnum.Reclaiming, pending.State);
                AssertEqual("pipeline handoff", pending.ReclaimReason);
                AssertFalse(String.IsNullOrEmpty(pending.ReclaimLastError), "the error is kept");
                AssertEqual(0, await CountAsync(testDb.Driver, "dock.reclaimed").ConfigureAwait(false));

                await HarborDockGitFixture.GitAsync(f.Repos.VesselRepo, "worktree", "unlock", f.Dock.WorktreePath!).ConfigureAwait(false);
                f.Docks.UtcNow = () => DateTime.UtcNow.AddSeconds(11);
                AssertEqual(1, await f.Docks.RetryPendingReclaimsAsync().ConfigureAwait(false));
                AssertFalse(await f.Git.IsWorktreeRegisteredAsync(f.Repos.VesselRepo, f.Dock.WorktreePath!).ConfigureAwait(false), "the branch is free");
                AssertFalse((await testDb.Driver.Docks.ReadAsync(f.Dock.Id).ConfigureAwait(false))!.Active);
                AssertEqual(1, await CountAsync(testDb.Driver, "dock.reclaimed").ConfigureAwait(false));
            }));

            cases.Add(CaseAsync("delete_docks_skips_a_dock_that_is_not_removed", "The batch delete names the dock whose worktree is not confirmed removed and goes on with the others", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RealLandingFixture f = await RealLandingFixture.CreateAsync(testDb.Driver, LandingModeEnum.MergeAndPush).ConfigureAwait(false);
                f.Dock.TenantId = Constants.DefaultTenantId;
                await testDb.Driver.Docks.UpdateAsync(f.Dock).ConfigureAwait(false);
                Dock empty = await testDb.Driver.Docks.CreateAsync(new Dock(f.Vessel.Id) { TenantId = Constants.DefaultTenantId }).ConfigureAwait(false);
                await HarborDockGitFixture.GitAsync(f.Repos.VesselRepo, "worktree", "lock", f.Dock.WorktreePath!).ConfigureAwait(false);
                Dictionary<string, Func<JsonElement?, Task<object>>> tools = new Dictionary<string, Func<JsonElement?, Task<object>>>();
                Armada.Server.Mcp.Tools.McpDockTools.Register((name, description, schema, handler) => tools[name] = handler, testDb.Driver, f.Docks);

                JsonElement args = JsonSerializer.SerializeToElement(new { ids = new[] { f.Dock.Id, empty.Id } });
                DeleteMultipleResult result = (DeleteMultipleResult)await tools["delete_docks"](args).ConfigureAwait(false);

                AssertEqual(1, result.Deleted);
                AssertEqual(f.Dock.Id, result.Skipped.Single().Id);
                AssertContains("not confirmed removed", result.Skipped.Single().Reason);
                AssertNotNull(await testDb.Driver.Docks.ReadAsync(f.Dock.Id).ConfigureAwait(false));
                AssertNull(await testDb.Driver.Docks.ReadAsync(empty.Id).ConfigureAwait(false));
            }));

            cases.Add(CaseAsync("concurrent_reclaims_record_one_event", "Callers that release one dock at the same time record one dock.reclaimed", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DockService docks = new DockService(CreateLogging(), testDb.Driver, CreateSettings(), new StubGitService());
                LeaseEntities entities = await CreateLeaseEntitiesAsync(testDb.Driver, MissionStatusEnum.Complete).ConfigureAwait(false);
                bool[] released = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => docks.ReclaimAsync(entities.Dock.Id)))).ConfigureAwait(false);
                AssertTrue(released.All(r => r));
                AssertEqual(1, await CountAsync(testDb.Driver, "dock.reclaimed").ConfigureAwait(false));
            }));

            cases.Add(CaseAsync("integrity_sweep_leaves_a_dock_that_is_being_released", "A dock in state Reclaiming is not rebuilt by the integrity sweep; only a landing that asks for it takes it back", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RealLandingFixture f = await RealLandingFixture.CreateAsync(testDb.Driver, LandingModeEnum.MergeAndPush).ConfigureAwait(false);
                f.Mission.Status = MissionStatusEnum.LandingFailed;
                await testDb.Driver.Missions.UpdateAsync(f.Mission).ConfigureAwait(false);
                f.Dock.State = DockStateEnum.Reclaiming;
                f.Dock.ReclaimRequestedUtc = DateTime.UtcNow;
                f.Dock.ReclaimReason = "pipeline handoff";
                f.Dock.ReclaimAttempts = 2;
                f.Dock.ReclaimLastError = "no answer";
                await testDb.Driver.Docks.UpdateAsync(f.Dock).ConfigureAwait(false);
                Directory.Delete(f.Dock.WorktreePath!, true);
                LandingIntegrityService sweep = new LandingIntegrityService(f.Logging, testDb.Driver, f.Settings, f.Docks, new RecordingLandingService(), f.Git);

                AssertEqual(0, await sweep.RepairMissingDocksAsync().ConfigureAwait(false));
                AssertFalse((await f.Docks.RestoreWorktreeAsync(f.Dock.Id, "test").ConfigureAwait(false)).Restored, "nor by a direct restore");
                AssertFalse(Directory.Exists(f.Dock.WorktreePath), "not rebuilt");
                AssertEqual(0, await CountAsync(testDb.Driver, "dock.repair_failed").ConfigureAwait(false), "and not reported as broken");

                AssertTrue((await f.Docks.RestoreWorktreeAsync(f.Dock.Id, "retry landing", true).ConfigureAwait(false)).Restored);
                Dock back = (await testDb.Driver.Docks.ReadAsync(f.Dock.Id).ConfigureAwait(false))!;
                AssertEqual(DockStateEnum.Available, back.State, "the release is withdrawn");
                AssertNull(back.ReclaimReason);
                AssertNull(back.ReclaimRequestedUtc);
                AssertEqual(0, back.ReclaimAttempts);
                f.Docks.UtcNow = () => DateTime.UtcNow.AddHours(1);
                AssertEqual(0, await f.Docks.RetryPendingReclaimsAsync().ConfigureAwait(false), "so the sweep does not take it away again");
                AssertTrue(Directory.Exists(f.Dock.WorktreePath));
            }));

            foreach (bool retry in new[] { true, false })
            {
                cases.Add(CaseAsync("landing_takes_back_a_pending_release_" + (retry ? "retry" : "handler"), "A " + (retry ? "landing retry" : "landing") + " withdraws the pending forced release of a dock whose worktree still exists, so a sweep that is due meanwhile leaves it alone", TestTags.Reliability, async () =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    RealLandingFixture f = await RealLandingFixture.CreateAsync(testDb.Driver, LandingModeEnum.MergeAndPush).ConfigureAwait(false);
                    f.Dock.State = DockStateEnum.Reclaiming;
                    f.Dock.ReclaimRequestedUtc = DateTime.UtcNow;
                    f.Dock.ReclaimReason = "pull request opened: the branch is published";
                    f.Dock.ReclaimAttempts = 1;
                    f.Dock.ReclaimLastError = "refused";
                    await testDb.Driver.Docks.UpdateAsync(f.Dock).ConfigureAwait(false);
                    f.Docks.UtcNow = () => DateTime.UtcNow.AddHours(1);
                    int sweeps = 0;
                    async Task SweepAsync()
                    {
                        sweeps++;
                        AssertEqual(0, await f.Docks.RetryPendingReclaimsAsync().ConfigureAwait(false), "the sweep releases nothing during the landing");
                        AssertTrue(Directory.Exists(f.Dock.WorktreePath), "the landing keeps its worktree");
                    }

                    if (retry)
                    {
                        f.Mission.Status = MissionStatusEnum.LandingFailed;
                        await testDb.Driver.Missions.UpdateAsync(f.Mission).ConfigureAwait(false);
                        LandingService landing = new LandingService(f.Logging, testDb.Driver, f.Settings, f.Git) { Docks = f.Docks };
                        landing.OnPerformLanding = async (mission, dock) =>
                        {
                            await SweepAsync().ConfigureAwait(false);
                            await f.Handler.HandleMissionCompleteAsync(mission, dock).ConfigureAwait(false);
                        };
                        AssertTrue(await landing.RetryLandingAsync(f.Mission.Id).ConfigureAwait(false), "the retry landed");
                    }
                    else
                    {
                        // The sweep runs while the landing's own check runs in the dock.
                        await testDb.Driver.WorkflowProfiles.CreateAsync(new WorkflowProfile { TenantId = f.Vessel.TenantId ?? Constants.DefaultTenantId, Name = "check", BuildCommand = "check", IsDefault = true }).ConfigureAwait(false);
                        f.Handler.LocalVerificationCommands = new HookedHostCommands(async (request, ct) =>
                        {
                            await SweepAsync().ConfigureAwait(false);
                            return new HostCommandResult { ExitCode = 0 };
                        });
                        await f.Handler.HandleMissionCompleteAsync(f.Mission, f.Dock).ConfigureAwait(false);
                    }

                    AssertEqual(1, sweeps, "the sweep ran during the landing");
                    Mission landed = (await testDb.Driver.Missions.ReadAsync(f.Mission.Id).ConfigureAwait(false))!;
                    AssertEqual(MissionStatusEnum.Complete, landed.Status, landed.FailureReason);
                    Dock kept = (await testDb.Driver.Docks.ReadAsync(f.Dock.Id).ConfigureAwait(false))!;
                    AssertEqual(DockStateEnum.Available, kept.State, "the release is withdrawn");
                    AssertNull(kept.ReclaimReason);
                    AssertNull(kept.ReclaimRequestedUtc);
                    AssertEqual(0, kept.ReclaimAttempts);
                    AssertEqual(0, await CountAsync(testDb.Driver, "dock.reclaimed").ConfigureAwait(false));
                }));
            }

            cases.Add(CaseAsync("landing_waits_for_a_removal_in_progress", "A landing that asks for its dock while a sweep removes it waits for the removal, is told that the worktree is gone, and gets it back from the branch", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RealLandingFixture f = await RealLandingFixture.CreateAsync(testDb.Driver, LandingModeEnum.MergeAndPush).ConfigureAwait(false);
                f.Dock.State = DockStateEnum.Reclaiming;
                f.Dock.ReclaimRequestedUtc = DateTime.UtcNow;
                f.Dock.ReclaimReason = "pipeline handoff";
                await testDb.Driver.Docks.UpdateAsync(f.Dock).ConfigureAwait(false);

                // The sweep asks for the time twice: before it holds the dock's release lock, and while it holds it.
                int asked = 0;
                Task<bool?>? taken = null;
                bool waited = false;
                f.Docks.UtcNow = () =>
                {
                    if (++asked == 2)
                    {
                        taken = Task.Run(() => f.Docks.TakeForLandingAsync(f.Dock));
                        waited = !taken.Wait(300);
                    }
                    return DateTime.UtcNow.AddHours(1);
                };

                AssertEqual(1, await f.Docks.RetryPendingReclaimsAsync().ConfigureAwait(false));
                AssertNotNull(taken, "the landing asked during the sweep");
                AssertTrue(waited, "the landing waited for the sweep");
                AssertEqual<bool?>(false, await taken!.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false), "the landing is not told that a removed worktree is there");

                DockRestoreResult restored = await f.Docks.RestoreWorktreeAsync(f.Dock.Id, "landing", true).ConfigureAwait(false);
                AssertTrue(restored.Restored, restored.Reason);
                AssertEqual(f.WorkCommit, restored.HeadCommit, "the work is intact");
                Dock back = (await testDb.Driver.Docks.ReadAsync(f.Dock.Id).ConfigureAwait(false))!;
                AssertTrue(back.Active);
                AssertEqual(DockStateEnum.Available, back.State);
                AssertEqual(0, await f.Docks.RetryPendingReclaimsAsync().ConfigureAwait(false));
                AssertTrue(Directory.Exists(f.Dock.WorktreePath));
            }));

            cases.Add(CaseAsync("failed_landing_restore_keeps_the_pending_release", "A landing that finds neither the worktree nor its branch leaves the pending release for the sweep to finish", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RealLandingFixture f = await RealLandingFixture.CreateAsync(testDb.Driver, LandingModeEnum.MergeAndPush).ConfigureAwait(false);
                f.Dock.State = DockStateEnum.Reclaiming;
                f.Dock.ReclaimRequestedUtc = DateTime.UtcNow;
                f.Dock.ReclaimReason = "pipeline handoff";
                await testDb.Driver.Docks.UpdateAsync(f.Dock).ConfigureAwait(false);
                await HarborDockGitFixture.GitAsync(f.Repos.VesselRepo, "worktree", "remove", "--force", f.Dock.WorktreePath!).ConfigureAwait(false);
                await HarborDockGitFixture.GitAsync(f.Repos.VesselRepo, "branch", "-D", f.Dock.BranchName!).ConfigureAwait(false);

                await f.Handler.HandleMissionCompleteAsync(f.Mission, f.Dock).ConfigureAwait(false);

                AssertEqual(MissionStatusEnum.LandingFailed, (await testDb.Driver.Missions.ReadAsync(f.Mission.Id).ConfigureAwait(false))!.Status);
                AssertEqual("pipeline handoff", (await testDb.Driver.Docks.ReadAsync(f.Dock.Id).ConfigureAwait(false))!.ReclaimReason);
                f.Docks.UtcNow = () => DateTime.UtcNow.AddHours(1);
                AssertEqual(1, await f.Docks.RetryPendingReclaimsAsync().ConfigureAwait(false));
                AssertEqual(1, await CountAsync(testDb.Driver, "dock.reclaimed").ConfigureAwait(false));
            }));

            cases.Add(CaseAsync("pending_release_yields_to_new_unlanded_work", "A pending release without a force reason is withdrawn when its mission has unlanded work, and waits while the mission runs", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DockService docks = new DockService(CreateLogging(), testDb.Driver, CreateSettings(), new StubGitService()) { UtcNow = () => DateTime.UtcNow.AddHours(1) };
                LeaseEntities entities = await CreateLeaseEntitiesAsync(testDb.Driver, MissionStatusEnum.InProgress).ConfigureAwait(false);
                entities.Dock.State = DockStateEnum.Reclaiming;
                entities.Dock.ReclaimRequestedUtc = DateTime.UtcNow;
                entities.Dock.ReclaimAttempts = 1;
                await testDb.Driver.Docks.UpdateAsync(entities.Dock).ConfigureAwait(false);

                AssertEqual(0, await docks.RetryPendingReclaimsAsync().ConfigureAwait(false), "a running mission keeps its worktree");
                AssertTrue(Directory.Exists(entities.Dock.WorktreePath));
                AssertEqual(DockStateEnum.Reclaiming, (await testDb.Driver.Docks.ReadAsync(entities.Dock.Id).ConfigureAwait(false))!.State);

                entities.Mission.Status = MissionStatusEnum.LandingFailed;
                await testDb.Driver.Missions.UpdateAsync(entities.Mission).ConfigureAwait(false);
                AssertEqual(0, await docks.RetryPendingReclaimsAsync().ConfigureAwait(false), "unlanded work keeps its worktree");
                AssertEqual(0, await docks.RetryPendingReclaimsAsync().ConfigureAwait(false));
                AssertTrue(Directory.Exists(entities.Dock.WorktreePath));
                AssertEqual(DockStateEnum.Available, (await testDb.Driver.Docks.ReadAsync(entities.Dock.Id).ConfigureAwait(false))!.State);
                AssertEqual(1, await CountAsync(testDb.Driver, "dock.reclaim_refused").ConfigureAwait(false), "recorded once");
            }));

            cases.Add(new TestCaseDescriptor(SuiteId, "pending_release_holds_no_capacity", "A dock that is being released occupies no captain slot on its host", (CancellationToken ct) =>
            {
                Dock releasing = new Dock("vsl_x") { HarborId = "hbr_a", CaptainId = "cpt_x", State = DockStateEnum.Reclaiming };
                AssertEqual(0, ConcurrencyCapacityPolicy.HostsByCaptain(new[] { releasing }).Count);
                return Task.CompletedTask;
            }, tags: new List<string> { TestTags.Positive }));

            cases.Add(CaseAsync("restore_recreates_missing_worktree", "A vanished dock worktree is recreated from its branch at its recorded path and recorded as dock.repaired", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RealLandingFixture f = await RealLandingFixture.CreateAsync(testDb.Driver, LandingModeEnum.MergeAndPush).ConfigureAwait(false);
                Directory.Delete(f.Dock.WorktreePath!, true);

                DockRestoreResult result = await f.Docks.RestoreWorktreeAsync(f.Dock.Id, "test").ConfigureAwait(false);

                AssertTrue(result.Restored, result.Reason);
                AssertTrue(Directory.Exists(f.Dock.WorktreePath), "the worktree is back");
                AssertEqual(f.WorkCommit, result.HeadCommit, "on the mission's commit");
                List<ArmadaEvent> events = await testDb.Driver.Events.EnumerateRecentAsync(50).ConfigureAwait(false);
                AssertTrue(events.Any(e => e.EventType == "dock.repaired" && e.EntityId == f.Dock.Id), "dock.repaired recorded");
            }));

            cases.Add(CaseAsync("restore_never_invents_branch", "A vanished dock whose branch is also gone is not recreated from the base branch", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RealLandingFixture f = await RealLandingFixture.CreateAsync(testDb.Driver, LandingModeEnum.MergeAndPush).ConfigureAwait(false);
                Directory.Delete(f.Dock.WorktreePath!, true);
                await HarborDockGitFixture.GitAsync(f.Repos.VesselRepo, "worktree", "prune").ConfigureAwait(false);
                await HarborDockGitFixture.GitAsync(f.Repos.VesselRepo, "branch", "-D", f.Dock.BranchName!).ConfigureAwait(false);

                DockRestoreResult result = await f.Docks.RestoreWorktreeAsync(f.Dock.Id, "test").ConfigureAwait(false);

                AssertFalse(result.Restored);
                AssertContains(f.Dock.BranchName!, result.Reason ?? "");
                AssertFalse(Directory.Exists(f.Dock.WorktreePath), "nothing was created");
                AssertNull(await HarborDockGitFixture.ResolveAsync(f.Repos.VesselRepo, "refs/heads/" + f.Dock.BranchName), "no branch was invented");
            }));

            cases.Add(CaseAsync("integrity_sweep_repairs_unlanded_dock", "The landing-integrity sweep recreates the missing dock of a LandingFailed mission, and leaves a reclaimed dock alone", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RealLandingFixture f = await RealLandingFixture.CreateAsync(testDb.Driver, LandingModeEnum.MergeAndPush).ConfigureAwait(false);
                f.Mission.Status = MissionStatusEnum.LandingFailed;
                f.Mission.FailureKind = MissionFailureKindEnum.Infra;
                await testDb.Driver.Missions.UpdateAsync(f.Mission).ConfigureAwait(false);
                Directory.Delete(f.Dock.WorktreePath!, true);
                LandingIntegrityService sweep = new LandingIntegrityService(f.Logging, testDb.Driver, f.Settings, f.Docks, new RecordingLandingService(), f.Git);

                AssertEqual(1, await sweep.RepairMissingDocksAsync().ConfigureAwait(false), "one dock repaired");
                AssertTrue(Directory.Exists(f.Dock.WorktreePath));
                AssertEqual(0, await sweep.RepairMissingDocksAsync().ConfigureAwait(false), "a present dock is not repaired again");

                Dock reclaimed = (await testDb.Driver.Docks.ReadAsync(f.Dock.Id).ConfigureAwait(false))!;
                Directory.Delete(f.Dock.WorktreePath!, true);
                reclaimed.Active = false;
                await testDb.Driver.Docks.UpdateAsync(reclaimed).ConfigureAwait(false);
                LandingIntegrityService fresh = new LandingIntegrityService(f.Logging, testDb.Driver, f.Settings, f.Docks, new RecordingLandingService(), f.Git);
                AssertEqual(0, await fresh.RepairMissingDocksAsync().ConfigureAwait(false), "a reclaimed dock was released on purpose");
                AssertFalse(Directory.Exists(f.Dock.WorktreePath));
            }));

            cases.Add(CaseAsync("dirty_local_merge_deferred_then_retried", "LocalMerge into a dirty checkout fails as Infra, is recorded as deferred, and lands automatically once the checkout is clean", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RealLandingFixture f = await RealLandingFixture.CreateAsync(testDb.Driver, LandingModeEnum.LocalMerge).ConfigureAwait(false);
                string readme = Path.Combine(f.Repos.Work, "README.md");
                string original = File.ReadAllText(readme);
                File.WriteAllText(readme, original + "operator edit\n");

                await f.Handler.HandleMissionCompleteAsync(f.Mission, f.Dock).ConfigureAwait(false);

                Mission failed = (await testDb.Driver.Missions.ReadAsync(f.Mission.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.LandingFailed, failed.Status);
                AssertEqual(MissionFailureKindEnum.Infra, failed.FailureKind, "a dirty checkout is not a landing conflict");
                LandingIntegrityService sweep = CreateSweep(f, testDb.Driver, out LandingService landing);
                AssertEqual(0, await sweep.RetryDeferredLandingsAsync().ConfigureAwait(false), "not retried while the checkout is dirty");

                File.WriteAllText(readme, original);
                AssertEqual(1, await sweep.RetryDeferredLandingsAsync().ConfigureAwait(false), "retried once clean");

                Mission landed = (await testDb.Driver.Missions.ReadAsync(f.Mission.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Complete, landed.Status, landed.FailureReason);
                AssertEqual(landed.CommitHash, await HarborDockGitFixture.ResolveAsync(f.Repos.Work, "refs/heads/main"), "the checkout's main is the landed commit");
            }));

            cases.Add(CaseAsync("deferred_landing_stops_at_deadline", "A deferred landing past its deadline is not retried, and the expiry is recorded once", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                string checkout = TestTemp.NewDirectory("deferred_clean");
                Mission mission = await testDb.Driver.Missions.CreateAsync(new Mission("Deferred")
                {
                    Status = MissionStatusEnum.LandingFailed,
                    FailureKind = MissionFailureKindEnum.Infra,
                    FailureReason = "Error merging locally: dirty"
                }).ConfigureAwait(false);
                LandingDeferral deferral = new LandingDeferral
                {
                    CheckoutPath = checkout,
                    FirstDeferredUtc = DateTime.UtcNow.AddHours(-30),
                    DeadlineUtc = DateTime.UtcNow.AddHours(-6)
                };
                await testDb.Driver.Events.CreateAsync(new ArmadaEvent(LandingIntegrityService.DeferredEventType, "deferred")
                {
                    MissionId = mission.Id, EntityType = "mission", EntityId = mission.Id, Payload = JsonSerializer.Serialize(deferral)
                }).ConfigureAwait(false);
                RecordingLandingService landing = new RecordingLandingService();
                LandingIntegrityService sweep = new LandingIntegrityService(CreateLogging(), testDb.Driver, new ArmadaSettings(), new DockService(CreateLogging(), testDb.Driver, CreateSettings(), new StubGitService()),
                    landing, new StubGitService());

                AssertEqual(0, await sweep.RetryDeferredLandingsAsync().ConfigureAwait(false));
                AssertEqual(0, await sweep.RetryDeferredLandingsAsync().ConfigureAwait(false));

                AssertEqual(0, landing.Retried.Count, "no retry after the deadline");
                List<ArmadaEvent> events = await testDb.Driver.Events.EnumerateByMissionAsync(mission.Id).ConfigureAwait(false);
                AssertEqual(1, events.Count(e => e.EventType == LandingIntegrityService.DeferralExpiredEventType), "expiry recorded once");
            }));

            cases.Add(CaseAsync("other_infra_failure_not_retried", "A LandingFailed Infra mission without a deferral (for example a missing dock) is never retried automatically", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                await testDb.Driver.Missions.CreateAsync(new Mission("Infra")
                {
                    Status = MissionStatusEnum.LandingFailed,
                    FailureKind = MissionFailureKindEnum.Infra,
                    FailureReason = "Dock missing"
                }).ConfigureAwait(false);
                RecordingLandingService landing = new RecordingLandingService();
                LandingIntegrityService sweep = new LandingIntegrityService(CreateLogging(), testDb.Driver, new ArmadaSettings(), new DockService(CreateLogging(), testDb.Driver, CreateSettings(), new StubGitService()),
                    landing, new StubGitService());

                AssertEqual(0, await sweep.RetryDeferredLandingsAsync().ConfigureAwait(false));
                AssertEqual(0, landing.Retried.Count);
            }));

            foreach (int maxRetries in new[] { 2, 0 })
            {
                cases.Add(CaseAsync("deferred_landing_retries_capped_by_max_landing_retries_" + maxRetries, "Automatic retries of one deferred landing stop at maxLandingRetries (" + maxRetries + "), and the exhaustion is recorded once", maxRetries == 0 ? TestTags.Negative : TestTags.Positive, async () =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    string checkout = TestTemp.NewDirectory("deferred_capped");
                    Mission mission = await testDb.Driver.Missions.CreateAsync(new Mission("Deferred and capped")
                    {
                        Status = MissionStatusEnum.LandingFailed,
                        FailureKind = MissionFailureKindEnum.Infra,
                        FailureReason = "Error merging locally: dirty"
                    }).ConfigureAwait(false);
                    LandingDeferral deferral = new LandingDeferral
                    {
                        CheckoutPath = checkout,
                        FirstDeferredUtc = DateTime.UtcNow.AddMinutes(-5),
                        DeadlineUtc = DateTime.UtcNow.AddHours(12)
                    };
                    await testDb.Driver.Events.CreateAsync(new ArmadaEvent(LandingIntegrityService.DeferredEventType, "deferred")
                    {
                        MissionId = mission.Id, EntityType = "mission", EntityId = mission.Id, Payload = JsonSerializer.Serialize(deferral)
                    }).ConfigureAwait(false);
                    ArmadaSettings settings = new ArmadaSettings();
                    settings.MaxLandingRetries = maxRetries;
                    RecordingLandingService landing = new RecordingLandingService();
                    // The recording landing service leaves the mission LandingFailed, as a landing that is refused again would.
                    LandingIntegrityService sweep = new LandingIntegrityService(CreateLogging(), testDb.Driver, settings, new DockService(CreateLogging(), testDb.Driver, CreateSettings(), new StubGitService()),
                        landing, new StubGitService());
                    sweep.LandingRetryInterval = TimeSpan.Zero;

                    int total = 0;
                    for (int i = 0; i < maxRetries + 3; i++) total += await sweep.RetryDeferredLandingsAsync().ConfigureAwait(false);

                    AssertEqual(maxRetries, total, "retries stop at the configured maximum");
                    AssertEqual(maxRetries, landing.Retried.Count);
                    List<ArmadaEvent> events = await testDb.Driver.Events.EnumerateByMissionAsync(mission.Id).ConfigureAwait(false);
                    AssertEqual(maxRetries, events.Count(e => e.EventType == LandingIntegrityService.AutoRetryEventType), "each automatic retry is recorded");
                    AssertEqual(1, events.Count(e => e.EventType == LandingIntegrityService.RetriesExhaustedEventType), "exhaustion recorded once");
                }));
            }

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Dock Leases and Integrity", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static LandingIntegrityService CreateSweep(RealLandingFixture f, DatabaseDriver db, out LandingService landing)
        {
            landing = new LandingService(f.Logging, db, f.Settings, f.Git);
            landing.Docks = f.Docks;
            landing.OnPerformLanding = f.Handler.HandleMissionCompleteAsync;
            LandingIntegrityService sweep = new LandingIntegrityService(f.Logging, db, f.Settings, f.Docks, landing, f.Git);
            sweep.LandingRetryInterval = TimeSpan.Zero;
            return sweep;
        }

        private static async Task<LeaseEntities> CreateLeaseEntitiesAsync(DatabaseDriver db, MissionStatusEnum status, LandingModeEnum? mode = null)
        {
            string suffix = Guid.NewGuid().ToString("N").Substring(0, 12);
            Vessel vessel = new Vessel("lease-vessel-" + suffix, "https://github.com/test/repo.git");
            vessel.LocalPath = Path.Combine(Path.GetTempPath(), "armada_lease_bare_" + suffix);
            vessel.WorkingDirectory = Path.Combine(Path.GetTempPath(), "armada_lease_work_" + suffix);
            vessel.DefaultBranch = "main";
            vessel.LandingMode = mode;
            vessel = await db.Vessels.CreateAsync(vessel).ConfigureAwait(false);

            Dock dock = new Dock(vessel.Id);
            dock.WorktreePath = TestTemp.NewDirectory("lease_dock");
            dock.BranchName = "armada/lease/" + suffix;
            dock.Active = true;
            dock = await db.Docks.CreateAsync(dock).ConfigureAwait(false);

            Mission mission = new Mission("Lease mission " + suffix);
            mission.Status = status;
            mission.VesselId = vessel.Id;
            mission.DockId = dock.Id;
            mission.BranchName = dock.BranchName;
            mission.DiffSnapshot = "diff --git a/file.txt b/file.txt";
            mission = await db.Missions.CreateAsync(mission).ConfigureAwait(false);
            return new LeaseEntities(dock, mission);
        }

        private static async Task<int> CountAsync(DatabaseDriver db, string eventType)
        {
            return (await db.Events.EnumerateRecentAsync(200).ConfigureAwait(false)).Count(e => e.EventType == eventType);
        }

        private static async Task<DockReclaimRecord> ReadRecordAsync(DatabaseDriver db, string eventType)
        {
            List<ArmadaEvent> events = await db.Events.EnumerateRecentAsync(50).ConfigureAwait(false);
            ArmadaEvent? evt = events.FirstOrDefault(e => e.EventType == eventType);
            AssertNotNull(evt, eventType + " is recorded");
            DockReclaimRecord? record = JsonSerializer.Deserialize<DockReclaimRecord>(evt!.Payload ?? "");
            AssertNotNull(record, eventType + " carries a reclaim record");
            return record!;
        }

        private static ArmadaSettings CreateSettings()
        {
            ArmadaSettings settings = new ArmadaSettings();
            settings.DocksDirectory = TestTemp.NewDirectory("lease_docks");
            settings.ReposDirectory = TestTemp.NewDirectory("lease_repos");
            settings.LogDirectory = TestTemp.NewDirectory("lease_logs");
            return settings;
        }

        private static LoggingModule CreateLogging()
        {
            LoggingModule logging = LocalLogging.Create();
            return logging;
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

        #region Private-Classes

        private sealed class LeaseEntities
        {
            public Dock Dock { get; }
            public Mission Mission { get; }

            public LeaseEntities(Dock dock, Mission mission)
            {
                Dock = dock;
                Mission = mission;
            }
        }

        private sealed class RecordingLandingService : ILandingService
        {
            public List<string> Retried { get; } = new List<string>();

            public Task<bool> RetryLandingAsync(string missionId, string? tenantId = null, CancellationToken token = default)
            {
                Retried.Add(missionId);
                return Task.FromResult(false);
            }

            public bool IsLanding(string missionId) => false;
        }

        #endregion
    }
}
