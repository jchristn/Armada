namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Diagnostics;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Database.Sqlite;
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
    /// Descriptors for merge-conflict capture in the landing path: the real-git
    /// <see cref="GitService.GetConflictedFilesAsync"/> utility and its use by
    /// <see cref="LandingService.RetryLandingAsync"/> to record the conflicting file list on the
    /// mission when a retry fails. Positive cases assert conflict detection and capture; negative cases
    /// assert clean-tree emptiness and missing-mission handling. Retry-event cases assert that
    /// <c>mission.landing_retry</c> is stored in the mission owner's scope, and that a cancelled write
    /// of that event stops the retry.
    /// </summary>
    public sealed class LandingConflictSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.LandingConflict";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the Landing Conflict suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            foreach (bool throwingResolver in new[] { false, true })
            {
                cases.Add(CaseAsync("remote_conflict_routes_and_aborts_" + throwingResolver, "Remote conflict routes resolver and abort through dock host", TestTags.Negative, async () =>
                {
                    RecordingConflictExecutor executor = new RecordingConflictExecutor(throwingResolver);
                    GitService git = new GitService(CreateLogging(), executor);
                    GitCommitMergeResult result = await git.MergeCommitAsync("/nonlocal/dock", "abc123", null, "landing");
                    AssertEqual(GitCommitMergeOutcomeEnum.Conflicted, result.Outcome);
                    AssertContains("conflict.txt", String.Join(",", result.ConflictedFiles));
                    AssertTrue(executor.ConflictReads >= 2, "Both listing and resolver must use the host executor");
                    AssertTrue(executor.Aborted, "Conflict must attempt merge --abort even when resolver throws");
                    if (throwingResolver) AssertContains("resolver transport failure", result.Message ?? "");
                }));
            }

            foreach (string dockPath in new[] { "/nonlocal/dock", "C:\\docks\\dock" })
            {
                bool windowsDock = dockPath.StartsWith("C:");
                cases.Add(CaseAsync("remote_changelog_conflict_uses_dock_shell_" + (windowsDock ? "windows" : "posix"), "Remote CHANGELOG conflict resolves with the dock host shell", TestTags.Positive, async () =>
                {
                    RecordingChangelogExecutor executor = new RecordingChangelogExecutor(dockPath);
                    GitService git = new GitService(CreateLogging(), executor);
                    GitCommitMergeResult result = await git.MergeCommitAsync(dockPath, "abc123", null, "landing");
                    AssertEqual(GitCommitMergeOutcomeEnum.Merged, result.Outcome);
                    AssertTrue(executor.Shells.Count > 0, "Resolver shell must run through the dock host executor");
                    foreach (string shell in executor.Shells) AssertEqual(windowsDock ? "cmd.exe" : "/bin/sh", shell);
                    AssertFalse(executor.Aborted, "A resolved CHANGELOG conflict must not be aborted");
                }));
            }

            cases.Add(CaseAsync("retry_landing_missing_dock_reports_reason", "RetryLanding on a missing dock folder reports dock missing", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    DatabaseDriver db = testDb.Driver;
                    StubGitService git = new StubGitService();
                    git.ExistingBranches.Add("feature/gone");
                    Vessel vessel = new Vessel("Missing Dock Vessel", "https://github.com/test/missingdock");
                    vessel.LocalPath = Path.Combine(Path.GetTempPath(), "armada_landing_" + Guid.NewGuid().ToString("N"));
                    await db.Vessels.CreateAsync(vessel);
                    Dock dock = new Dock(vessel.Id)
                    {
                        BranchName = "feature/gone",
                        WorktreePath = Path.Combine(Path.GetTempPath(), "armada_missing_dock_" + Guid.NewGuid().ToString("N"))
                    };
                    await db.Docks.CreateAsync(dock);
                    Mission mission = new Mission("Dock vanished")
                    {
                        Status = MissionStatusEnum.LandingFailed,
                        VesselId = vessel.Id,
                        DockId = dock.Id,
                        BranchName = "feature/gone"
                    };
                    await db.Missions.CreateAsync(mission);

                    LandingService landing = new LandingService(CreateLogging(), db, CreateSettings(), git);
                    bool landingRan = false;
                    landing.OnPerformLanding = (m, d) => { landingRan = true; return Task.CompletedTask; };

                    AssertFalse(await landing.RetryLandingAsync(mission.Id), "Retry must fail when the dock folder is gone");
                    AssertFalse(landingRan, "Landing must not run against a missing worktree");
                    Mission reread = (await db.Missions.ReadAsync(mission.Id))!;
                    AssertEqual(MissionStatusEnum.LandingFailed, reread.Status);
                    AssertContains("Dock missing", reread.FailureReason ?? "");
                    AssertContains(dock.WorktreePath!, reread.FailureReason ?? "");
                    AssertContains("feature/gone", reread.FailureReason ?? "");
                }
            }));

            cases.Add(CaseAsync("retry_landing_harbor_dock_not_checked_locally", "RetryLanding never falls back to the Admiral for a disconnected Harbor dock", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    DatabaseDriver db = testDb.Driver;
                    StubGitService git = new StubGitService();
                    git.ExistingBranches.Add("feature/harbor");
                    Vessel vessel = new Vessel("Harbor Dock Vessel", "https://github.com/test/harbordock");
                    vessel.LocalPath = Path.Combine(Path.GetTempPath(), "armada_landing_" + Guid.NewGuid().ToString("N"));
                    await db.Vessels.CreateAsync(vessel);
                    Dock dock = new Dock(vessel.Id)
                    {
                        BranchName = "feature/harbor",
                        HarborId = "hbr_remote",
                        RepositoryPath = "C:\\harbor\\repo.git",
                        WorktreePath = "C:\\harbor\\docks\\dock"
                    };
                    await db.Docks.CreateAsync(dock);
                    Mission mission = new Mission("Harbor landing")
                    {
                        Status = MissionStatusEnum.LandingFailed,
                        VesselId = vessel.Id,
                        DockId = dock.Id,
                        BranchName = "feature/harbor"
                    };
                    await db.Missions.CreateAsync(mission);

                    LandingService landing = new LandingService(CreateLogging(), db, CreateSettings(), git);
                    Dock? landedDock = null;
                    landing.OnPerformLanding = async (m, d) =>
                    {
                        landedDock = d;
                        m.Status = MissionStatusEnum.Complete;
                        await db.Missions.UpdateAsync(m);
                    };

                    AssertFalse(await landing.RetryLandingAsync(mission.Id), "No local-host fallback is permitted");
                    AssertNull(landedDock);
                    AssertContains("Harbor host is unavailable", (await db.Missions.ReadAsync(mission.Id))!.FailureReason!);
                }
            }));

            cases.Add(CaseAsync("git_detects_conflicted_files", "Git DetectsConflictedFiles", TestTags.Positive, async () =>
            {
                string dir = CreateTempDir();
                try
                {
                    Git(dir, "init", "-b", "main");
                    Git(dir, "config", "user.email", "test@armada.local");
                    Git(dir, "config", "user.name", "Armada Test");
                    string file = Path.Combine(dir, "conflict.txt");
                    await File.WriteAllTextAsync(file, "base\n");
                    Git(dir, "add", "conflict.txt");
                    Git(dir, "commit", "-m", "base");

                    Git(dir, "checkout", "-b", "feature");
                    await File.WriteAllTextAsync(file, "feature change\n");
                    Git(dir, "commit", "-am", "feature");

                    Git(dir, "checkout", "main");
                    await File.WriteAllTextAsync(file, "main change\n");
                    Git(dir, "commit", "-am", "main");

                    Git(dir, "merge", "feature"); // conflicts, leaves unmerged path

                    GitService git = new GitService(CreateLogging());
                    IReadOnlyList<string> conflicts = await git.GetConflictedFilesAsync(dir);
                    AssertTrue(conflicts.Count >= 1, "Expected at least one conflicted file");
                    AssertContains("conflict.txt", string.Join(",", conflicts));
                }
                finally
                {
                    TryDelete(dir);
                }
            }));

            cases.Add(CaseAsync("git_clean_tree_has_no_conflicts", "Git CleanTree NoConflicts", TestTags.Negative, async () =>
            {
                string dir = TestGitRepoHelper.CreateWorkingRepoCopy();
                try
                {
                    GitService git = new GitService(CreateLogging());
                    IReadOnlyList<string> conflicts = await git.GetConflictedFilesAsync(dir);
                    AssertEqual(0, conflicts.Count);
                }
                finally
                {
                    TryDelete(dir);
                }
            }));

            cases.Add(CaseAsync("retry_landing_captures_conflicts", "RetryLanding CapturesConflicts", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    DatabaseDriver db = testDb.Driver;
                    StubGitService git = new StubGitService();
                    git.ExistingBranches.Add("feature/x");
                    git.ConflictedFilesResult = new List<string> { "src/Foo.cs", "src/Bar.cs" };

                    Vessel vessel = new Vessel("Conflict Vessel", "https://github.com/test/conflict");
                    vessel.LocalPath = Path.Combine(Path.GetTempPath(), "armada_landing_" + Guid.NewGuid().ToString("N"));
                    await db.Vessels.CreateAsync(vessel);

                    Mission mission = new Mission("Retry me")
                    {
                        Status = MissionStatusEnum.LandingFailed,
                        VesselId = vessel.Id,
                        BranchName = "feature/x"
                    };
                    await db.Missions.CreateAsync(mission);

                    LandingService landing = new LandingService(CreateLogging(), db, CreateSettings(), git);
                    landing.OnPerformLanding = (m, d) => throw new InvalidOperationException("merge failed");

                    bool ok = await landing.RetryLandingAsync(mission.Id);
                    AssertFalse(ok, "Retry should report failure");

                    Mission? reread = await db.Missions.ReadAsync(mission.Id);
                    AssertNotNull(reread);
                    AssertEqual(MissionStatusEnum.LandingFailed, reread!.Status);
                    AssertContains("src/Foo.cs", reread.FailureReason ?? "");
                    AssertContains("src/Bar.cs", reread.FailureReason ?? "");
                    AssertEqual(MissionFailureKindEnum.LandingConflict, reread.FailureKind, "failure kind is recorded where the failure happens");
                }
            }));

            cases.Add(CaseAsync("retry_landing_missing_mission_returns_false", "RetryLanding MissingMission ReturnsFalse", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    LandingService landing = new LandingService(CreateLogging(), testDb.Driver, CreateSettings(), new StubGitService());
                    AssertFalse(await landing.RetryLandingAsync("msn_missing"));
                }
            }));

            cases.Add(CaseAsync("retry_landing_lands_review_without_gate", "RetryLanding lands a Review mission that has no review gate", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    DatabaseDriver db = testDb.Driver;
                    StubGitService git = new StubGitService();
                    git.ExistingBranches.Add("feature/land");

                    Vessel vessel = new Vessel("Review Vessel", "https://github.com/test/review");
                    vessel.LocalPath = Path.Combine(Path.GetTempPath(), "armada_landing_" + Guid.NewGuid().ToString("N"));
                    await db.Vessels.CreateAsync(vessel);

                    Mission mission = new Mission("Land me from review")
                    {
                        Status = MissionStatusEnum.Review,
                        RequiresReview = false,
                        VesselId = vessel.Id,
                        BranchName = "feature/land"
                    };
                    await db.Missions.CreateAsync(mission);

                    LandingService landing = new LandingService(CreateLogging(), db, CreateSettings(), git);
                    landing.OnPerformLanding = async (m, d) =>
                    {
                        m.Status = MissionStatusEnum.Complete;
                        m.CompletedUtc = DateTime.UtcNow;
                        await db.Missions.UpdateAsync(m);
                    };

                    bool ok = await landing.RetryLandingAsync(mission.Id);
                    AssertTrue(ok, "A Review mission with requiresReview=false should be landable");

                    Mission? reread = await db.Missions.ReadAsync(mission.Id);
                    AssertNotNull(reread);
                    AssertEqual(MissionStatusEnum.Complete, reread!.Status);
                }
            }));

            cases.Add(CaseAsync("retry_landing_refuses_review_gate", "RetryLanding refuses a review-gated mission (must go through Approve/Deny)", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    DatabaseDriver db = testDb.Driver;
                    Vessel vessel = new Vessel("Gated Vessel", "https://github.com/test/gated");
                    await db.Vessels.CreateAsync(vessel);

                    Mission mission = new Mission("Needs explicit review")
                    {
                        Status = MissionStatusEnum.Review,
                        RequiresReview = true,
                        VesselId = vessel.Id,
                        BranchName = "feature/y"
                    };
                    await db.Missions.CreateAsync(mission);

                    LandingService landing = new LandingService(CreateLogging(), db, CreateSettings(), new StubGitService());
                    landing.OnPerformLanding = (m, d) => throw new InvalidOperationException("landing must not run for a review-gated mission");

                    bool ok = await landing.RetryLandingAsync(mission.Id);
                    AssertFalse(ok, "A review-gated mission must not be landable via retry");

                    Mission? reread = await db.Missions.ReadAsync(mission.Id);
                    AssertEqual(MissionStatusEnum.Review, reread!.Status);
                }
            }));

            cases.Add(CaseAsync("retry_landing_event_visible_to_owner_only", "RetryLanding event is visible only to the mission owner", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    string repoPath = TestTemp.NewDirectory("landing");
                    try
                    {
                        DatabaseDriver db = testDb.Driver;
                        await EnsureUserAsync(db, Constants.DefaultTenantId, Constants.DefaultUserId);
                        await EnsureUserAsync(db, Constants.DefaultTenantId, "usr_retry_peer");
                        await EnsureUserAsync(db, "ten_retry_other", "usr_retry_other");

                        Mission mission = await CreateRetryMissionAsync(db, repoPath, Constants.DefaultTenantId, Constants.DefaultUserId);
                        LandingService landing = CreateLanding(db, new StubGitService());
                        await landing.RetryLandingAsync(mission.Id);

                        List<ArmadaEvent> owned = await db.Events.EnumerateAsync(Constants.DefaultTenantId, Constants.DefaultUserId);
                        ArmadaEvent? retryEvent = FindRetryEvent(owned, mission.Id);
                        AssertNotNull(retryEvent, "the owner's scoped list does not contain the landing retry event");
                        string eventId = retryEvent!.Id;

                        List<ArmadaEvent> peer = await db.Events.EnumerateAsync(Constants.DefaultTenantId, "usr_retry_peer");
                        AssertFalse(ContainsEventId(peer, eventId), "another user in the same tenant sees the landing retry event");

                        List<ArmadaEvent> otherTenant = await db.Events.EnumerateAsync("ten_retry_other", "usr_retry_other");
                        AssertFalse(ContainsEventId(otherTenant, eventId), "another tenant sees the landing retry event");
                    }
                    finally
                    {
                        TestTemp.TryDelete(repoPath);
                    }
                }
            }));

            cases.Add(CaseAsync("retry_landing_event_without_tenant_stays_unscoped", "A retry event for a mission with no tenant stays out of scoped lists", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    string repoPath = TestTemp.NewDirectory("landing");
                    try
                    {
                        DatabaseDriver db = testDb.Driver;
                        Mission mission = await CreateRetryMissionAsync(db, repoPath, null, null);
                        LandingService landing = CreateLanding(db, new StubGitService());
                        await landing.RetryLandingAsync(mission.Id);

                        List<ArmadaEvent> stored = await db.Events.EnumerateByTypeAsync("mission.landing_retry");
                        ArmadaEvent? written = FindRetryEvent(stored, mission.Id);
                        AssertNotNull(written, "the retry event is still written when the mission has no tenant");

                        List<ArmadaEvent> scoped = await db.Events.EnumerateAsync(Constants.DefaultTenantId, Constants.DefaultUserId);
                        AssertFalse(ContainsEventId(scoped, written!.Id), "a retry event with no tenant stays out of the scoped list");
                    }
                    finally
                    {
                        TestTemp.TryDelete(repoPath);
                    }
                }
            }));

            cases.Add(CaseAsync("retry_landing_event_write_cancel_stops_retry", "A cancelled landing-retry event write stops the retry", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    string repoPath = TestTemp.NewDirectory("landing");
                    try
                    {
                        using (CancellationTokenSource cts = new CancellationTokenSource())
                        {
                            ThrowingEventMethods events = new ThrowingEventMethods(() =>
                            {
                                cts.Cancel();
                                return new OperationCanceledException(cts.Token);
                            });
                            EventStandInDriver driver = new EventStandInDriver(testDb.Driver, events);
                            LandingService landing = CreateLanding(driver, new StubGitService());
                            bool continued = false;
                            landing.OnPerformLanding = (m, d) =>
                            {
                                continued = true;
                                return Task.CompletedTask;
                            };

                            Mission mission = await CreateRetryMissionAsync(testDb.Driver, repoPath, null, null);
                            await AssertThrowsAsync<OperationCanceledException>(
                                () => landing.RetryLandingAsync(mission.Id, null, cts.Token),
                                "a cancelled landing-retry event write must stop the retry");
                            AssertFalse(continued, "a cancelled landing-retry event write must not continue the retry");
                        }
                    }
                    finally
                    {
                        TestTemp.TryDelete(repoPath);
                    }
                }
            }));

            cases.Add(CaseAsync("retry_landing_event_write_error_continues_retry", "An event write error does not stop the landing retry", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    string repoPath = TestTemp.NewDirectory("landing");
                    try
                    {
                        ThrowingEventMethods events = new ThrowingEventMethods(() => new InvalidOperationException("event write failed"));
                        EventStandInDriver driver = new EventStandInDriver(testDb.Driver, events);
                        LandingService landing = CreateLanding(driver, new StubGitService());
                        bool continued = false;
                        landing.OnPerformLanding = (m, d) =>
                        {
                            continued = true;
                            return Task.CompletedTask;
                        };

                        Mission mission = await CreateRetryMissionAsync(testDb.Driver, repoPath, null, null);
                        bool ok = await landing.RetryLandingAsync(mission.Id);
                        AssertTrue(continued, "an event write error must not stop the retry");
                        AssertFalse(ok, "the retry still reports that landing did not complete");
                    }
                    finally
                    {
                        TestTemp.TryDelete(repoPath);
                    }
                }
            }));

            cases.Add(CaseAsync("classifier_only_conflicts_are_landing_conflicts", "Only a merge conflict git reports classifies as LandingConflict; process-start and other failures are Infra", TestTags.Positive, async () =>
            {
                AssertEqual(MissionFailureKindEnum.LandingConflict, FailureKindMapper.FromLandingException(new GitMergeConflictException("conflict", new[] { "a.txt" })));
                AssertEqual(MissionFailureKindEnum.LandingConflict, FailureKindMapper.FromLandingException(new InvalidOperationException("wrapped", new GitMergeConflictException("conflict"))));
                AssertEqual(MissionFailureKindEnum.Infra, FailureKindMapper.FromLandingException(new Win32Exception(2, "An error occurred trying to start process '/usr/bin/git'. No such file or directory")));
                AssertEqual(MissionFailureKindEnum.Infra, FailureKindMapper.FromLandingException(new DirectoryNotFoundException("gone")));
                AssertEqual(MissionFailureKindEnum.Infra, FailureKindMapper.FromLandingException(new IOException("io")));
                AssertEqual(MissionFailureKindEnum.Infra, FailureKindMapper.FromLandingException(new InvalidOperationException("An error occurred trying to start process 'git' with working directory '/x'.")));
                AssertEqual(MissionFailureKindEnum.Infra, FailureKindMapper.FromLandingException(new GitDirtyCheckoutException("/w", " M a.txt")));
                AssertEqual(MissionFailureKindEnum.Infra, FailureKindMapper.FromLandingException(new InvalidOperationException("push rejected")));
                await Task.CompletedTask;
            }));

            cases.Add(CaseAsync("landing_dock_missing_unrepairable_is_infra", "Landing with a vanished dock whose branch is gone fails as Infra naming the path and branch, and is not rescued", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                DatabaseDriver db = testDb.Driver;
                StubGitService git = new StubGitService();
                MissionLandingHandler handler = CreateHandler(db, git);
                Vessel vessel = await db.Vessels.CreateAsync(new Vessel("Gone Dock", "https://github.com/test/gone")
                {
                    LocalPath = Path.Combine(Path.GetTempPath(), "armada_gone_bare_" + Guid.NewGuid().ToString("N")),
                    WorkingDirectory = Path.Combine(Path.GetTempPath(), "armada_gone_work_" + Guid.NewGuid().ToString("N")),
                    LandingMode = LandingModeEnum.MergeAndPush
                });
                Dock dock = await db.Docks.CreateAsync(new Dock(vessel.Id)
                {
                    Active = true,
                    BranchName = "armada/gone/branch",
                    WorktreePath = Path.Combine(Path.GetTempPath(), "armada_gone_dock_" + Guid.NewGuid().ToString("N"))
                });
                Mission mission = await db.Missions.CreateAsync(new Mission("Gone dock")
                {
                    Status = MissionStatusEnum.WorkProduced, VesselId = vessel.Id, DockId = dock.Id, BranchName = dock.BranchName, DiffSnapshot = "diff"
                });

                await handler.HandleMissionCompleteAsync(mission, dock);

                Mission failed = (await db.Missions.ReadAsync(mission.Id))!;
                AssertEqual(MissionStatusEnum.LandingFailed, failed.Status);
                AssertEqual(MissionFailureKindEnum.Infra, failed.FailureKind, "a missing dock is not a landing conflict");
                AssertContains("Dock missing", failed.FailureReason ?? "");
                AssertContains(dock.WorktreePath!, failed.FailureReason ?? "");
                AssertContains(dock.BranchName!, failed.FailureReason ?? "");
                AssertFalse(FailureKindMapper.IsRecoverable(FailureKindMapper.FromMission(failed)), "no autonomous rescue re-implements it");
                AssertEqual(0, git.PushCalls.Count, "nothing published");
            }));

            cases.Add(CaseAsync("landing_dock_missing_recreated_and_lands", "Landing with a vanished dock recreates the worktree from the mission branch and lands the same commit", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                RealLandingFixture f = await RealLandingFixture.CreateAsync(testDb.Driver, LandingModeEnum.MergeAndPush);
                Directory.Delete(f.Dock.WorktreePath!, true);

                await f.Handler.HandleMissionCompleteAsync(f.Mission, f.Dock);

                Mission landed = (await testDb.Driver.Missions.ReadAsync(f.Mission.Id))!;
                AssertEqual(MissionStatusEnum.Complete, landed.Status, landed.FailureReason);
                AssertEqual(f.WorkCommit, f.Repos.OriginHead("main"), "the mission's own commit is on origin");
                List<ArmadaEvent> events = await testDb.Driver.Events.EnumerateRecentAsync(50);
                AssertTrue(events.Exists(e => e.EventType == "dock.repaired" && e.EntityId == f.Dock.Id), "the repair is recorded");
            }));

            cases.Add(CaseAsync("landing_git_cannot_start_is_infra", "Git failing to start during landing is Infra, not a landing conflict", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                DatabaseDriver db = testDb.Driver;
                GitService git = new GitService(CreateLogging(), new ProcessStartFailureExecutor());
                LoggingModule logging = CreateLogging();
                ArmadaSettings settings = CreateSettings();
                MissionLandingHandler handler = new MissionLandingHandler(logging, db, settings, git, new RecordingMergeQueueService(),
                    new MessageTemplateService(logging), null, new DockService(logging, db, settings, git), null);
                Vessel vessel = await db.Vessels.CreateAsync(new Vessel("No Git", "https://github.com/test/nogit")
                {
                    LocalPath = TestTemp.NewDirectory("nogit_bare"),
                    WorkingDirectory = TestTemp.NewDirectory("nogit_work"),
                    LandingMode = LandingModeEnum.MergeAndPush
                });
                Dock dock = await db.Docks.CreateAsync(new Dock(vessel.Id) { Active = true, BranchName = "armada/nogit", WorktreePath = TestTemp.NewDirectory("nogit_dock") });
                Mission mission = await db.Missions.CreateAsync(new Mission("No git")
                {
                    Status = MissionStatusEnum.WorkProduced, VesselId = vessel.Id, DockId = dock.Id, BranchName = dock.BranchName, DiffSnapshot = "diff"
                });

                await handler.HandleMissionCompleteAsync(mission, dock);

                Mission failed = (await db.Missions.ReadAsync(mission.Id))!;
                AssertEqual(MissionStatusEnum.LandingFailed, failed.Status, failed.FailureReason);
                AssertEqual(MissionFailureKindEnum.Infra, failed.FailureKind, "a process that cannot start is an environment failure");
                AssertContains("trying to start process", failed.FailureReason ?? "");
            }));

            cases.Add(CaseAsync("merge_queue_owns_a_conflict_found_early", "In MergeQueue mode a conflict with a target that moved meanwhile is queued with the branch untouched, and the queue hands it to rework or records LandingFailed", TestTags.Positive, async () =>
            {
                foreach (bool reworked in new[] { true, false })
                {
                    using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeQueue).ConfigureAwait(false);
                    // Another vessel of the same clone lands the same file first.
                    await File.WriteAllTextAsync(Path.Combine(s.Git.DockPaths[1], "vessel-0.txt"), "other\n").ConfigureAwait(false);
                    await SharedCloneGitFixture.RunGitAsync(s.Git.DockPaths[1], default, "add", "-A").ConfigureAwait(false);
                    await SharedCloneGitFixture.RunGitAsync(s.Git.DockPaths[1], default, "commit", "--quiet", "-m", "first").ConfigureAwait(false);
                    await SharedCloneGitFixture.RunGitAsync(s.Git.DockPaths[1], default, "push", "--quiet", "origin", "HEAD:refs/heads/main").ConfigureAwait(false);
                    List<string> conflicted = new List<string>();
                    if (reworked) s.MergeQueue.OnLandingConflict = (m, conflict, ct) => { conflicted.AddRange(conflict.ConflictedFiles); return Task.FromResult(true); };

                    string work = (await SharedCloneGitFixture.RunGitAsync(s.Git.DockPaths[0], default, "rev-parse", "HEAD").ConfigureAwait(false)).Trim();
                    Mission mission = (await s.Database.Missions.ReadAsync(s.Missions[0].Id).ConfigureAwait(false))!;
                    await s.Landing.HandleMissionCompleteAsync(mission, s.Docks[0]).ConfigureAwait(false);
                    Mission queued = (await s.Database.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
                    AssertEqual(MissionStatusEnum.WorkProduced, queued.Status, "not failed before the queue saw it: " + queued.FailureReason);
                    AssertEqual(1, (await s.MergeQueue.ListAsync().ConfigureAwait(false)).Count, "one entry recorded");
                    AssertEqual(work, (await SharedCloneGitFixture.RunGitAsync(s.Git.DockPaths[0], default, "rev-parse", "HEAD").ConfigureAwait(false)).Trim(), "the aborted merge left the work commit");
                    AssertEqual("", (await SharedCloneGitFixture.RunGitAsync(s.Git.DockPaths[0], default, "status", "--porcelain").ConfigureAwait(false)).Trim(), "the dock is clean");

                    await s.MergeQueue.ProcessQueueAsync().ConfigureAwait(false);
                    Mission after = (await s.Database.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
                    AssertEqual(reworked ? MissionStatusEnum.WorkProduced : MissionStatusEnum.LandingFailed, after.Status, after.FailureReason ?? "status");
                    if (reworked) AssertEqual("vessel-0.txt", String.Join(",", conflicted), "the rework gets the conflicted file");
                    else AssertEqual(MissionFailureKindEnum.LandingConflict, after.FailureKind, "without a rework it is a landing conflict");
                }
            }));

            cases.Add(CaseAsync("landing_real_conflict_is_landing_conflict", "A real merge conflict with the current target is recorded as LandingConflict and the dock is left clean", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                RealLandingFixture f = await RealLandingFixture.CreateAsync(testDb.Driver, LandingModeEnum.MergeAndPush, "shared.txt", "mission version\n");
                f.Repos.AdvanceMain("shared.txt", "target version\n");
                string target = f.Repos.OriginHead("main");

                await f.Handler.HandleMissionCompleteAsync(f.Mission, f.Dock);

                Mission failed = (await testDb.Driver.Missions.ReadAsync(f.Mission.Id))!;
                AssertEqual(MissionStatusEnum.LandingFailed, failed.Status);
                AssertEqual(MissionFailureKindEnum.LandingConflict, failed.FailureKind, failed.FailureReason);
                AssertContains("shared.txt", failed.FailureReason ?? "");
                AssertEqual(target, f.Repos.OriginHead("main"), "nothing was published");
                AssertTrue((await f.Git.GetWorkingTreeStatusAsync(f.Dock.WorktreePath!)).IsClean, "the conflicted merge was aborted");
            }));

            cases.Add(CaseAsync("retry_landing_reads_conflicts_from_merge_worktree", "RetryLanding lists conflicted files from the dock worktree where the merge ran, not from the owning repository", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                RealLandingFixture f = await RealLandingFixture.CreateAsync(testDb.Driver, LandingModeEnum.MergeAndPush, "shared.txt", "mission version\n");
                f.Repos.AdvanceMain("shared.txt", "target version\n");
                await MarkLandingFailedAsync(testDb.Driver, f.Mission);

                LandingService landing = new LandingService(f.Logging, testDb.Driver, f.Settings, f.Git);
                landing.OnPerformLanding = async (m, d) =>
                {
                    // A landing that dies mid-merge leaves the conflict in the dock worktree.
                    await HarborDockGitFixture.TryGitAsync(d.WorktreePath!, "fetch", "-q", "origin");
                    await HarborDockGitFixture.TryGitAsync(d.WorktreePath!, "-c", "user.name=Armada Test", "-c", "user.email=test@armada.local", "merge", "--no-edit", "origin/main");
                    throw new InvalidOperationException("landing handler stopped mid-merge");
                };

                AssertFalse(await landing.RetryLandingAsync(f.Mission.Id), "the retry fails");
                Mission failed = (await testDb.Driver.Missions.ReadAsync(f.Mission.Id))!;
                AssertEqual(MissionStatusEnum.LandingFailed, failed.Status);
                AssertEqual(MissionFailureKindEnum.LandingConflict, failed.FailureKind, failed.FailureReason);
                AssertContains("merge conflicts in: shared.txt", failed.FailureReason ?? "");
                AssertEqual(0, (await f.Git.GetConflictedFilesAsync(f.Vessel.LocalPath!)).Count, "the owning repository holds no conflict, so reading it found nothing");
            }));

            cases.Add(CaseAsync("retry_landing_uses_conflicts_carried_by_aborted_merge", "RetryLanding records the conflicted files a merge read before it aborted, even though the worktree is clean again", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                RealLandingFixture f = await RealLandingFixture.CreateAsync(testDb.Driver, LandingModeEnum.MergeAndPush);
                await MarkLandingFailedAsync(testDb.Driver, f.Mission);

                LandingService landing = new LandingService(f.Logging, testDb.Driver, f.Settings, f.Git);
                landing.OnPerformLanding = (m, d) => throw new InvalidOperationException("wrapped", new GitMergeConflictException("conflict", new[] { "src/A.cs", "src/B.cs" }));

                AssertFalse(await landing.RetryLandingAsync(f.Mission.Id));
                Mission failed = (await testDb.Driver.Missions.ReadAsync(f.Mission.Id))!;
                AssertEqual(MissionFailureKindEnum.LandingConflict, failed.FailureKind);
                AssertContains("merge conflicts in: src/A.cs, src/B.cs", failed.FailureReason ?? "");
            }));

            cases.Add(CaseAsync("retry_landing_non_conflict_failure_lists_no_files", "RetryLanding of a failure that is not a merge conflict records Infra and no conflicted files", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                RealLandingFixture f = await RealLandingFixture.CreateAsync(testDb.Driver, LandingModeEnum.MergeAndPush);
                await MarkLandingFailedAsync(testDb.Driver, f.Mission);

                LandingService landing = new LandingService(f.Logging, testDb.Driver, f.Settings, f.Git);
                landing.OnPerformLanding = (m, d) => throw new InvalidOperationException("push rejected");

                AssertFalse(await landing.RetryLandingAsync(f.Mission.Id));
                Mission failed = (await testDb.Driver.Missions.ReadAsync(f.Mission.Id))!;
                AssertEqual(MissionFailureKindEnum.Infra, failed.FailureKind);
                AssertEqual("Landing retry failed: push rejected", failed.FailureReason);
            }));

            cases.Add(CaseAsync("landing_target_advanced_event_records_before_and_after", "Integrating a moved target records mission.landing_target_advanced with the dock head before and after and the target tip", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                RealLandingFixture f = await RealLandingFixture.CreateAsync(testDb.Driver, LandingModeEnum.MergeAndPush);
                f.Repos.AdvanceMain("other.txt", "target moved\n");
                string targetTip = f.Repos.OriginHead("main");

                await f.Handler.HandleMissionCompleteAsync(f.Mission, f.Dock);

                Mission landed = (await testDb.Driver.Missions.ReadAsync(f.Mission.Id))!;
                AssertEqual(MissionStatusEnum.Complete, landed.Status, landed.FailureReason);
                List<ArmadaEvent> events = await testDb.Driver.Events.EnumerateRecentAsync(100);
                ArmadaEvent? advanced = events.Find(e => e.EventType == "mission.landing_target_advanced" && e.EntityId == f.Mission.Id);
                AssertNotNull(advanced, "the advance is recorded");
                AssertNotNull(advanced!.Payload, "the event carries a payload");
                LandingTargetAdvancedPayload payload = System.Text.Json.JsonSerializer.Deserialize<LandingTargetAdvancedPayload>(advanced.Payload!)!;
                AssertEqual("main", payload.TargetBranch);
                AssertEqual(f.WorkCommit, payload.Before, "Before is the mission's own commit");
                AssertEqual(landed.CommitHash, payload.After, "After is the integrated commit landing verified and published");
                AssertEqual(targetTip, payload.RemoteTargetTip, "the target tip integrated against");
                AssertTrue(payload.Before != payload.After, "the head moved");
            }));

            cases.Add(CaseAsync("landing_target_unchanged_records_no_advance", "Landing onto a target that has not moved records no mission.landing_target_advanced event", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                RealLandingFixture f = await RealLandingFixture.CreateAsync(testDb.Driver, LandingModeEnum.MergeAndPush);

                await f.Handler.HandleMissionCompleteAsync(f.Mission, f.Dock);

                AssertEqual(MissionStatusEnum.Complete, (await testDb.Driver.Missions.ReadAsync(f.Mission.Id))!.Status);
                List<ArmadaEvent> events = await testDb.Driver.Events.EnumerateRecentAsync(100);
                AssertFalse(events.Exists(e => e.EventType == "mission.landing_target_advanced" && e.EntityId == f.Mission.Id), "nothing was integrated");
            }));

            cases.Add(CaseAsync("parallel_voyage_push_landings_without_checkout_integrate", "UT-06: missions of one voyage that finish together land one after another with MergeAndPush and no working directory, none rejected as non-fast-forward", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                RealLandingFixture f = await RealLandingFixture.CreateAsync(testDb.Driver, LandingModeEnum.MergeAndPush, "three.txt", "three\n");
                Vessel vessel = f.Vessel;
                vessel.WorkingDirectory = null;
                await testDb.Driver.Vessels.UpdateAsync(vessel);
                Voyage voyage = await testDb.Driver.Voyages.CreateAsync(new Voyage("parallel landings") { Status = VoyageStatusEnum.InProgress });
                f.Mission.VoyageId = voyage.Id;
                await testDb.Driver.Missions.UpdateAsync(f.Mission);

                List<Mission> missions = new List<Mission> { f.Mission };
                List<Dock> docks = new List<Dock> { f.Dock };
                foreach (string file in new[] { "four.txt", "five.txt" })
                {
                    string branch = "armada/real/" + Guid.NewGuid().ToString("N").Substring(0, 10);
                    f.Repos.PushBranch(branch, file, file + "\n");
                    string dockPath = TestTemp.NewDirectory("parallel_landing") + "_dock";
                    await f.Git.CreateWorktreeAsync(f.Repos.VesselRepo, dockPath, branch);
                    Dock dock = await testDb.Driver.Docks.CreateAsync(new Dock(vessel.Id) { WorktreePath = dockPath, BranchName = branch, Active = true });
                    Mission mission = await testDb.Driver.Missions.CreateAsync(new Mission("Add " + file)
                    {
                        Status = MissionStatusEnum.WorkProduced, VesselId = vessel.Id, VoyageId = voyage.Id, DockId = dock.Id, BranchName = branch,
                        CommitHash = await f.Git.GetHeadCommitHashAsync(dockPath), DiffSnapshot = "diff --git a/" + file + " b/" + file
                    });
                    missions.Add(mission);
                    docks.Add(dock);
                }

                List<Task> landings = new List<Task>();
                for (int i = 0; i < missions.Count; i++) landings.Add(f.Handler.HandleMissionCompleteAsync(missions[i], docks[i]));
                await Task.WhenAll(landings);

                foreach (Mission mission in missions)
                {
                    Mission landed = (await testDb.Driver.Missions.ReadAsync(mission.Id))!;
                    AssertEqual(MissionStatusEnum.Complete, landed.Status, landed.Title + ": " + landed.FailureReason);
                }
                foreach (string file in new[] { "three.txt", "four.txt", "five.txt" })
                    AssertTrue(f.Repos.OriginHasFile("main", file), file + " is on origin main");
            }));

            cases.Add(CaseAsync("unreadable_conflict_list_is_logged", "When the conflicted files of a failed landing retry cannot be listed, a warning names the mission and the error, and the landing failure is still recorded", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                LoggingModule logging = VaultFixtures.Logging(out string log);
                UnreadableGitService git = new UnreadableGitService { ConflictsUnreadable = true };
                git.ExistingBranches.Add("feature/retry");
                Mission mission = await CreateRetryMissionAsync(testDb.Driver, TestTemp.NewDirectory("landing"), null, null);
                Vessel vessel = (await testDb.Driver.Vessels.ReadAsync(mission.VesselId!))!;
                vessel.WorkingDirectory = TestTemp.NewDirectory("landing_work");
                await testDb.Driver.Vessels.UpdateAsync(vessel);
                LandingService landing = new LandingService(logging, testDb.Driver, CreateSettings(), git);
                landing.OnPerformLanding = (m, d) => throw new InvalidOperationException("merge failed");

                AssertFalse(await landing.RetryLandingAsync(mission.Id), "the retry fails");

                string text = await File.ReadAllTextAsync(log);
                string warning = "unable to list conflicted files of mission " + mission.Id + " in " + vessel.WorkingDirectory + ": ";
                AssertContains(warning, text);
                string line = Array.Find(text.Split('\n'), l => l.Contains(warning))!;
                AssertContains("synthetic conflict listing failure", line, "the warning carries the error");
                AssertContains("warn", line.ToLowerInvariant(), "it is a warning");
                Mission stored = (await testDb.Driver.Missions.ReadAsync(mission.Id))!;
                AssertEqual(MissionStatusEnum.LandingFailed, stored.Status);
                AssertEqual("Landing retry failed: merge failed", stored.FailureReason, "the reason stays the landing's own error");
            }));

            cases.Add(CaseAsync("failed_branch_check_is_logged", "When a landing cannot check its branch, a warning names the mission, the branch and the error, and the landing goes on as if the branch were absent", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                DatabaseDriver db = testDb.Driver;
                LoggingModule logging = VaultFixtures.Logging(out string log);
                ArmadaSettings settings = CreateSettings();
                UnreadableGitService git = new UnreadableGitService { HeadCommitResult = "abc123" };
                MissionLandingHandler handler = new MissionLandingHandler(logging, db, settings, git, new RecordingMergeQueueService(),
                    new MessageTemplateService(logging), null, new DockService(logging, db, settings, git), null);
                Vessel vessel = await db.Vessels.CreateAsync(new Vessel("Unreadable Branch", "https://github.com/test/unreadable")
                {
                    LocalPath = TestTemp.NewDirectory("unreadable_bare"),
                    WorkingDirectory = TestTemp.NewDirectory("unreadable_work"),
                    LandingMode = LandingModeEnum.LocalMerge
                });
                git.UnreadableRepository = vessel.LocalPath;
                Dock dock = await db.Docks.CreateAsync(new Dock(vessel.Id) { Active = true, BranchName = "armada/unreadable", WorktreePath = TestTemp.NewDirectory("unreadable_dock") });
                Mission mission = await db.Missions.CreateAsync(new Mission("Unreadable")
                {
                    Status = MissionStatusEnum.WorkProduced, VesselId = vessel.Id, DockId = dock.Id, BranchName = dock.BranchName
                });

                await handler.HandleMissionCompleteAsync(mission, dock);

                string text = await File.ReadAllTextAsync(log);
                AssertContains("could not check whether branch " + dock.BranchName + " of mission " + mission.Id + " exists: ", text);
                AssertContains("synthetic branch check failure", text, "the warning carries the error");
                Mission stored = (await db.Missions.ReadAsync(mission.Id))!;
                AssertEqual(MissionStatusEnum.WorkProduced, stored.Status, stored.FailureReason);
                AssertContains("Landing was not attempted", stored.FailureReason ?? "", "the outcome is the one of an absent branch");
            }));

            cases.Add(CaseAsync("unreadable_dock_still_reads_the_checkout", "When the conflicted files of the dock cannot be listed, one warning names the dock folder and the files are still read from the target checkout", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                LoggingModule logging = VaultFixtures.Logging(out string log);
                string worktree = TestTemp.NewDirectory("landing_dock");
                UnreadableGitService git = new UnreadableGitService { UnreadableWorktree = worktree, ConflictedFilesResult = new List<string> { "src/conflict.cs" } };
                git.ExistingBranches.Add("feature/retry");
                Mission mission = await CreateRetryMissionAsync(testDb.Driver, TestTemp.NewDirectory("landing"), null, null);
                Vessel vessel = (await testDb.Driver.Vessels.ReadAsync(mission.VesselId!))!;
                vessel.WorkingDirectory = TestTemp.NewDirectory("landing_work");
                await testDb.Driver.Vessels.UpdateAsync(vessel);
                Dock dock = await testDb.Driver.Docks.CreateAsync(new Dock(vessel.Id) { Active = true, BranchName = "feature/retry", WorktreePath = worktree });
                mission.DockId = dock.Id;
                await testDb.Driver.Missions.UpdateAsync(mission);
                LandingService landing = new LandingService(logging, testDb.Driver, CreateSettings(), git);
                landing.OnPerformLanding = (m, d) => throw new InvalidOperationException("merge failed");

                AssertFalse(await landing.RetryLandingAsync(mission.Id), "the retry fails");

                string text = await File.ReadAllTextAsync(log);
                string[] warnings = Array.FindAll(text.Split('\n'), l => l.Contains("unable to list conflicted files", StringComparison.Ordinal));
                AssertEqual(1, warnings.Length, "one warning, for the folder that could not be read");
                AssertContains("of mission " + mission.Id + " in " + worktree + ": ", warnings[0]);
                Mission stored = (await testDb.Driver.Missions.ReadAsync(mission.Id))!;
                AssertEqual("Landing retry failed with merge conflicts in: src/conflict.cs", stored.FailureReason, "the files come from the checkout");
                AssertEqual(MissionFailureKindEnum.LandingConflict, stored.FailureKind);
            }));

            cases.Add(CaseAsync("unreadable_checkout_with_real_git_is_logged", "When real git cannot list the conflicted files of a failed landing retry, a warning names the mission and the git error, and the landing failure is still recorded", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                RealLandingFixture f = await RealLandingFixture.CreateAsync(testDb.Driver, LandingModeEnum.MergeAndPush);
                string checkout = await CreateBrokenCheckoutAsync();
                f.Vessel.WorkingDirectory = checkout;
                await testDb.Driver.Vessels.UpdateAsync(f.Vessel);
                f.Mission.DockId = null;
                await MarkLandingFailedAsync(testDb.Driver, f.Mission);
                LoggingModule logging = VaultFixtures.Logging(out string log);
                LandingService landing = new LandingService(logging, testDb.Driver, f.Settings, new GitService(logging));
                int attempts = 0;
                landing.OnPerformLanding = (m, d) => { attempts++; throw new InvalidOperationException("synthetic landing failure"); };

                AssertFalse(await landing.RetryLandingAsync(f.Mission.Id), "the retry fails");

                AssertEqual(1, attempts, "the retry reached the landing");
                string[] lines = (await File.ReadAllTextAsync(log)).Split('\n');
                string[] warnings = Array.FindAll(lines, l => l.Contains("unable to list conflicted files of mission " + f.Mission.Id + " in " + checkout + ": ", StringComparison.Ordinal));
                AssertEqual(1, warnings.Length, "one warning names the mission and the folder");
                AssertContains("git failed (exit 128): ", warnings[0], "the warning carries the git error");
                AssertContains("not a git repository", warnings[0], "the warning carries what git said");
                AssertContains("warn", warnings[0].ToLowerInvariant(), "it is a warning");
                Mission stored = (await testDb.Driver.Missions.ReadAsync(f.Mission.Id))!;
                AssertEqual(MissionStatusEnum.LandingFailed, stored.Status);
                AssertEqual("Landing retry failed: synthetic landing failure", stored.FailureReason, "the reason stays the landing's own error");
            }));

            cases.Add(CaseAsync("readable_checkout_with_real_git_logs_no_failure", "When real git reads a dock and a checkout without conflicts, no warning claims that the listing failed", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                RealLandingFixture f = await RealLandingFixture.CreateAsync(testDb.Driver, LandingModeEnum.MergeAndPush);
                await MarkLandingFailedAsync(testDb.Driver, f.Mission);
                LoggingModule logging = VaultFixtures.Logging(out string log);
                LandingService landing = new LandingService(logging, testDb.Driver, f.Settings, new GitService(logging));
                landing.OnPerformLanding = (m, d) => throw new InvalidOperationException("synthetic landing failure");

                AssertFalse(await landing.RetryLandingAsync(f.Mission.Id), "the retry fails");

                string text = await File.ReadAllTextAsync(log);
                AssertContains("landing retry failed for mission " + f.Mission.Id, text, "the log file records warnings");
                AssertFalse(text.Contains("unable to list conflicted files", StringComparison.Ordinal), "no warning about a listing that worked");
                Mission stored = (await testDb.Driver.Missions.ReadAsync(f.Mission.Id))!;
                AssertEqual(MissionStatusEnum.LandingFailed, stored.Status);
                AssertEqual("Landing retry failed: synthetic landing failure", stored.FailureReason);
            }));

            cases.Add(CaseAsync("git_failure_lists_no_conflicts", "GetConflictedFilesAsync answers with an empty list when git fails, as its merge and black box callers expect", TestTags.Negative, async () =>
            {
                GitService git = new GitService(CreateLogging());
                string checkout = await CreateBrokenCheckoutAsync();
                AssertEqual(0, (await git.GetConflictedFilesAsync(checkout)).Count);
                await AssertThrowsAsync<GitCommandException>(async () => await git.ListConflictedFilesAsync(checkout), "git does fail in that folder");
            }));

            cases.Add(CaseAsync("broken_dock_with_real_git_still_reads_the_checkout", "When real git cannot read the dock of a failed landing retry, one warning names the dock folder and the conflict in the target checkout is still recorded", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                RealLandingFixture f = await RealLandingFixture.CreateAsync(testDb.Driver, LandingModeEnum.LocalMerge, "shared.txt", "mission version\n");
                f.Repos.AdvanceMain("shared.txt", "target version\n");
                await MarkLandingFailedAsync(testDb.Driver, f.Mission);
                LoggingModule logging = VaultFixtures.Logging(out string log);
                LandingService landing = new LandingService(logging, testDb.Driver, f.Settings, new GitService(logging));
                string broken = "";
                landing.OnPerformLanding = async (m, d) =>
                {
                    // The local merge stops with a conflict in the checkout, and the dock loses its git directory.
                    await HarborDockGitFixture.GitAsync(f.Vessel.WorkingDirectory!, "fetch", "-q", "origin");
                    await HarborDockGitFixture.GitAsync(f.Vessel.WorkingDirectory!, "reset", "-q", "--hard", "origin/main");
                    await HarborDockGitFixture.TryGitAsync(f.Vessel.WorkingDirectory!, "-c", "user.name=Armada Test", "-c", "user.email=test@armada.local", "merge", "--no-edit", f.WorkCommit);
                    broken = d.WorktreePath!;
                    await File.WriteAllTextAsync(Path.Combine(broken, ".git"), "gitdir: ./missing-git-directory\n");
                    throw new InvalidOperationException("synthetic landing failure");
                };

                AssertFalse(await landing.RetryLandingAsync(f.Mission.Id), "the retry fails");

                string[] warnings = Array.FindAll((await File.ReadAllTextAsync(log)).Split('\n'), l => l.Contains("unable to list conflicted files", StringComparison.Ordinal));
                AssertEqual(1, warnings.Length, "one warning, for the dock that could not be read");
                AssertContains("of mission " + f.Mission.Id + " in " + broken + ": git failed (exit 128): ", warnings[0]);
                Mission stored = (await testDb.Driver.Missions.ReadAsync(f.Mission.Id))!;
                AssertEqual(MissionStatusEnum.LandingFailed, stored.Status);
                AssertEqual("Landing retry failed with merge conflicts in: shared.txt", stored.FailureReason, "the files come from the checkout");
                AssertEqual(MissionFailureKindEnum.LandingConflict, stored.FailureKind);
            }));

            cases.Add(CaseAsync("cancelled_retry_logs_the_git_error_without_secrets", "When a cancelled landing retry meets a checkout real git cannot read, the warning carries the git error, not the cancellation, and no remote credential", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                RealLandingFixture f = await RealLandingFixture.CreateAsync(testDb.Driver, LandingModeEnum.MergeAndPush);
                string checkout = TestTemp.NewDirectory("landing_corrupt");
                await HarborDockGitFixture.GitAsync(checkout, "init", "-q");
                await HarborDockGitFixture.GitAsync(checkout, "remote", "add", "origin", "https://user:synthetic-remote-secret@example.invalid/repo.git");
                await File.WriteAllTextAsync(Path.Combine(checkout, ".git", "index"), "this is not an index");
                f.Vessel.WorkingDirectory = checkout;
                await testDb.Driver.Vessels.UpdateAsync(f.Vessel);
                f.Mission.DockId = null;
                await MarkLandingFailedAsync(testDb.Driver, f.Mission);
                LoggingModule logging = VaultFixtures.Logging(out string log);
                using CancellationTokenSource stopping = new CancellationTokenSource();
                LandingService landing = new LandingService(logging, testDb.Driver, f.Settings, new GitService(logging));
                landing.OnPerformLanding = (m, d) => { stopping.Cancel(); throw new InvalidOperationException("synthetic landing failure"); };

                AssertFalse(await landing.RetryLandingAsync(f.Mission.Id, token: stopping.Token), "the retry fails");

                AssertTrue(stopping.IsCancellationRequested, "the retry reached the landing");
                string text = await File.ReadAllTextAsync(log);
                string[] warnings = Array.FindAll(text.Split('\n'), l => l.Contains("unable to list conflicted files of mission " + f.Mission.Id + " in " + checkout + ": ", StringComparison.Ordinal));
                AssertEqual(1, warnings.Length, "one warning names the mission and the folder");
                AssertContains("git failed (exit 128): ", warnings[0], "the listing ran although the retry was cancelled");
                AssertContains("index", warnings[0], "the warning carries what git said");
                AssertFalse(text.Contains("synthetic-remote-secret", StringComparison.Ordinal), "no credential of the remote in the log");
            }));

            cases.Add(CaseAsync("conflict_listing_validates_and_cancels", "Both conflict listings refuse an empty path; a cancelled listing throws from ListConflictedFilesAsync and is an empty list from GetConflictedFilesAsync", TestTags.Negative, async () =>
            {
                GitService git = new GitService(CreateLogging());
                foreach (string? path in new string?[] { null, "" })
                {
                    await AssertThrowsAsync<ArgumentNullException>(async () => await git.ListConflictedFilesAsync(path!));
                    await AssertThrowsAsync<ArgumentNullException>(async () => await git.GetConflictedFilesAsync(path!));
                }

                string checkout = TestTemp.NewDirectory("landing_cancelled");
                await HarborDockGitFixture.GitAsync(checkout, "init", "-q");
                AssertEqual(0, (await git.ListConflictedFilesAsync(checkout)).Count, "the folder is readable");
                using CancellationTokenSource stopping = new CancellationTokenSource();
                stopping.Cancel();
                bool cancelled = false;
                try { await git.ListConflictedFilesAsync(checkout, stopping.Token); }
                catch (OperationCanceledException) { cancelled = true; }
                AssertTrue(cancelled, "the cancellation reaches the caller");
                AssertEqual(0, (await git.GetConflictedFilesAsync(checkout, stopping.Token)).Count);
            }));

            cases.Add(CaseAsync("unlisted_changelog_conflict_is_still_resolved", "When git cannot list the conflicted files of a landing merge, the CHANGELOG resolver still runs and the merge lands", TestTags.Negative, async () =>
            {
                RecordingChangelogExecutor executor = new RecordingChangelogExecutor("/nonlocal/dock") { FailListing = true };
                GitService git = new GitService(CreateLogging(), executor);
                GitCommitMergeResult result = await git.MergeCommitAsync("/nonlocal/dock", "abc123", null, "landing");
                AssertEqual(1, executor.FailedListings, "the listing failed once");
                AssertEqual(GitCommitMergeOutcomeEnum.Merged, result.Outcome, result.Message);
                AssertTrue(executor.Shells.Count > 0, "the resolver ran");
                AssertFalse(executor.Aborted, "a resolved conflict is not aborted");
            }));

            cases.Add(CaseAsync("absent_branch_logs_no_failed_check", "When the branch check of a landing answers that the branch is absent, no warning claims that the check failed", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                DatabaseDriver db = testDb.Driver;
                LoggingModule logging = VaultFixtures.Logging(out string log);
                ArmadaSettings settings = CreateSettings();
                UnreadableGitService git = new UnreadableGitService { HeadCommitResult = "abc123" };
                MissionLandingHandler handler = new MissionLandingHandler(logging, db, settings, git, new RecordingMergeQueueService(),
                    new MessageTemplateService(logging), null, new DockService(logging, db, settings, git), null);
                Vessel vessel = await db.Vessels.CreateAsync(new Vessel("Absent Branch", "https://github.com/test/absent")
                {
                    LocalPath = TestTemp.NewDirectory("absent_bare"),
                    WorkingDirectory = TestTemp.NewDirectory("absent_work"),
                    LandingMode = LandingModeEnum.LocalMerge
                });
                Dock dock = await db.Docks.CreateAsync(new Dock(vessel.Id) { Active = true, BranchName = "armada/absent", WorktreePath = TestTemp.NewDirectory("absent_dock") });
                Mission mission = await db.Missions.CreateAsync(new Mission("Absent")
                {
                    Status = MissionStatusEnum.WorkProduced, VesselId = vessel.Id, DockId = dock.Id, BranchName = dock.BranchName
                });

                await handler.HandleMissionCompleteAsync(mission, dock);

                string text = await File.ReadAllTextAsync(log);
                AssertContains("mission " + mission.Id + " remains WorkProduced", text, "the landing reached the branch check, and the log file records warnings");
                AssertFalse(text.Contains("could not check whether branch", StringComparison.Ordinal), "no warning about a check that answered");
                Mission stored = (await db.Missions.ReadAsync(mission.Id))!;
                AssertEqual(MissionStatusEnum.WorkProduced, stored.Status, stored.FailureReason);
                AssertContains("the source branch could not be confirmed", stored.FailureReason ?? "", "the same outcome as a check that failed");
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Landing Conflict",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task MarkLandingFailedAsync(DatabaseDriver db, Mission mission)
        {
            mission.Status = MissionStatusEnum.LandingFailed;
            mission.FailureKind = MissionFailureKindEnum.Infra;
            mission.FailureReason = "previous landing failed";
            await db.Missions.UpdateAsync(mission);
        }

        // A checkout whose git directory is gone: every git command in it fails.
        private static async Task<string> CreateBrokenCheckoutAsync()
        {
            string checkout = TestTemp.NewDirectory("landing_broken");
            await File.WriteAllTextAsync(Path.Combine(checkout, ".git"), "gitdir: ./missing-git-directory\n");
            return checkout;
        }

        private static MissionLandingHandler CreateHandler(DatabaseDriver db, StubGitService git)
        {
            LoggingModule logging = CreateLogging();
            ArmadaSettings settings = CreateSettings();
            return new MissionLandingHandler(logging, db, settings, git, new RecordingMergeQueueService(),
                new MessageTemplateService(logging), null, new DockService(logging, db, settings, git), null);
        }

        /// <summary>
        /// Git stub whose chosen reads fail.
        /// </summary>
        private sealed class UnreadableGitService : StubGitService, IGitService
        {
            public bool ConflictsUnreadable { get; set; } = false;

            public string? UnreadableRepository { get; set; } = null;

            public string? UnreadableWorktree { get; set; } = null;

            public new Task<IReadOnlyList<string>> ListConflictedFilesAsync(string worktreePath, CancellationToken token = default)
            {
                if (ConflictsUnreadable || worktreePath == UnreadableWorktree) throw new InvalidOperationException("synthetic conflict listing failure");
                return base.ListConflictedFilesAsync(worktreePath, token);
            }

            public new Task<bool> BranchExistsAsync(string repoPath, string branchName, CancellationToken token = default)
            {
                if (repoPath == UnreadableRepository) throw new InvalidOperationException("synthetic branch check failure");
                return base.BranchExistsAsync(repoPath, branchName, token);
            }
        }

        private sealed class ProcessStartFailureExecutor : IHostCommandExecutor
        {
            public Task<HostCommandResult> RunAsync(HostCommandRequest request, CancellationToken token = default)
            {
                throw new Win32Exception(2, "An error occurred trying to start process '" + request.Executable + "' with working directory '"
                    + request.WorkingDirectory + "'. No such file or directory");
            }
        }

        private sealed class RecordingChangelogExecutor : IHostCommandExecutor
        {
            private readonly string _Dock;
            public List<string> Shells { get; } = new List<string>();
            public bool Aborted { get; private set; }
            public bool FailListing { get; set; } = false;
            public int FailedListings { get; private set; }

            public RecordingChangelogExecutor(string dock) { _Dock = dock; }

            public Task<HostCommandResult> RunAsync(HostCommandRequest request, CancellationToken token = default)
            {
                AssertEqual(_Dock, request.WorkingDirectory);
                HostCommandResult result = new HostCommandResult();
                if (request.Executable != "git")
                {
                    Shells.Add(request.Executable);
                    return Task.FromResult(result);
                }
                string args = String.Join(" ", request.Arguments);
                if (args.StartsWith("merge-base")) result.ExitCode = 1;
                else if (args.StartsWith("merge --no-ff"))
                {
                    result.ExitCode = 1;
                    result.StandardError = "Merge conflict in CHANGELOG.md";
                }
                else if (FailListing && args.StartsWith("diff --name-only -z"))
                {
                    // Only the listing of GitService asks for -z; the resolver reads the files itself.
                    FailedListings++;
                    result.ExitCode = 128;
                    result.StandardError = "fatal: synthetic listing failure";
                }
                else if (args.StartsWith("diff --name-only")) result.StandardOutput = args.Contains("-z") ? "CHANGELOG.md\0" : "CHANGELOG.md\n";
                else if (args == "merge --abort") Aborted = true;
                return Task.FromResult(result);
            }
        }

        private sealed class RecordingConflictExecutor : IHostCommandExecutor
        {
            private readonly bool _Throw;
            public int ConflictReads { get; private set; }
            public bool Aborted { get; private set; }

            public RecordingConflictExecutor(bool throwingResolver) { _Throw = throwingResolver; }

            public Task<HostCommandResult> RunAsync(HostCommandRequest request, CancellationToken token = default)
            {
                AssertEqual("/nonlocal/dock", request.WorkingDirectory);
                string args = String.Join(" ", request.Arguments);
                HostCommandResult result = new HostCommandResult();
                if (args.StartsWith("merge-base")) result.ExitCode = 1;
                else if (args.StartsWith("merge --no-ff"))
                {
                    result.ExitCode = 1;
                    result.StandardError = "Merge conflict in conflict.txt";
                }
                else if (args.StartsWith("diff --name-only"))
                {
                    ConflictReads++;
                    if (_Throw && ConflictReads == 2) throw new InvalidOperationException("resolver transport failure");
                    result.StandardOutput = args.Contains("-z") ? "conflict.txt\0" : "conflict.txt\n";
                }
                else if (args == "merge --abort") Aborted = true;
                return Task.FromResult(result);
            }
        }

        private static void Git(string dir, params string[] args)
        {
            ProcessStartInfo psi = new ProcessStartInfo("git")
            {
                WorkingDirectory = dir,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            psi.Environment["GIT_TERMINAL_PROMPT"] = "0";
            foreach (string arg in args) psi.ArgumentList.Add(arg);
            using Process process = Process.Start(psi)!;
            Task<string> stdout = process.StandardOutput.ReadToEndAsync();
            Task<string> stderr = process.StandardError.ReadToEndAsync();
            process.WaitForExit(30000);
            Task.WaitAll(new Task[] { stdout, stderr }, 5000);
        }

        private static string CreateTempDir()
        {
            string dir = Path.Combine(Path.GetTempPath(), "armada_conflict_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static void TryDelete(string dir)
        {
            try { if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true); } catch { }
        }

        private static LoggingModule CreateLogging()
        {
            LoggingModule logging = LocalLogging.Create();
            return logging;
        }

        private static ArmadaSettings CreateSettings()
        {
            ArmadaSettings settings = new ArmadaSettings();
            settings.DocksDirectory = Path.Combine(Path.GetTempPath(), "armada_test_docks_" + Guid.NewGuid().ToString("N"));
            settings.ReposDirectory = Path.Combine(Path.GetTempPath(), "armada_test_repos_" + Guid.NewGuid().ToString("N"));
            return settings;
        }

        private static LandingService CreateLanding(DatabaseDriver db, StubGitService git)
        {
            git.ExistingBranches.Add("feature/retry");
            return new LandingService(CreateLogging(), db, CreateSettings(), git);
        }

        private static async Task<Mission> CreateRetryMissionAsync(DatabaseDriver db, string repoPath, string? tenantId, string? userId)
        {
            Vessel vessel = new Vessel("Retry Vessel", "https://github.com/test/retry");
            vessel.LocalPath = repoPath;
            vessel.TenantId = tenantId;
            vessel.UserId = userId;
            await db.Vessels.CreateAsync(vessel);

            Mission mission = new Mission("Retry landing")
            {
                Status = MissionStatusEnum.LandingFailed,
                VesselId = vessel.Id,
                BranchName = "feature/retry",
                TenantId = tenantId,
                UserId = userId
            };
            await db.Missions.CreateAsync(mission);
            return mission;
        }

        private static async Task EnsureUserAsync(DatabaseDriver db, string tenantId, string userId)
        {
            TenantMetadata? tenant = await db.Tenants.ReadAsync(tenantId);
            if (tenant == null)
            {
                TenantMetadata createdTenant = new TenantMetadata();
                createdTenant.Id = tenantId;
                createdTenant.Name = tenantId;
                await db.Tenants.CreateAsync(createdTenant);
            }

            UserMaster? user = await db.Users.ReadByIdAsync(userId);
            if (user == null)
            {
                UserMaster createdUser = new UserMaster();
                createdUser.Id = userId;
                createdUser.TenantId = tenantId;
                createdUser.Email = userId + "@armada.test";
                createdUser.PasswordSha256 = UserMaster.ComputePasswordHash("password");
                await db.Users.CreateAsync(createdUser);
            }
        }

        private static ArmadaEvent? FindRetryEvent(List<ArmadaEvent> events, string missionId)
        {
            foreach (ArmadaEvent evt in events)
            {
                if (evt.EventType == "mission.landing_retry" && evt.MissionId == missionId) return evt;
            }

            return null;
        }

        private static bool ContainsEventId(List<ArmadaEvent> events, string eventId)
        {
            foreach (ArmadaEvent evt in events)
            {
                if (evt.Id == eventId) return true;
            }

            return false;
        }

        private sealed class ThrowingEventMethods : IEventMethods
        {
            private readonly Func<Exception> _CreateFault;

            public ThrowingEventMethods(Func<Exception> createFault)
            {
                _CreateFault = createFault ?? throw new ArgumentNullException(nameof(createFault));
            }

            public Task<ArmadaEvent> CreateAsync(ArmadaEvent armadaEvent, CancellationToken token = default)
            {
                throw _CreateFault();
            }

            public Task<ArmadaEvent?> ReadAsync(string id, CancellationToken token = default) => throw new NotImplementedException();
            public Task DeleteAsync(string id, CancellationToken token = default) => throw new NotImplementedException();
            public Task<List<ArmadaEvent>> EnumerateRecentAsync(int limit = 50, CancellationToken token = default) => throw new NotImplementedException();
            public Task<List<ArmadaEvent>> EnumerateByTypeAsync(string eventType, int limit = 50, CancellationToken token = default) => throw new NotImplementedException();
            public Task<List<ArmadaEvent>> EnumerateByEntityAsync(string entityType, string entityId, int limit = 50, CancellationToken token = default) => throw new NotImplementedException();
            public Task<List<ArmadaEvent>> EnumerateByCaptainAsync(string captainId, int limit = 50, CancellationToken token = default) => throw new NotImplementedException();
            public Task<List<ArmadaEvent>> EnumerateByMissionAsync(string missionId, int limit = 50, CancellationToken token = default) => throw new NotImplementedException();
            public Task<List<ArmadaEvent>> EnumerateByVesselAsync(string vesselId, int limit = 50, CancellationToken token = default) => throw new NotImplementedException();
            public Task<List<ArmadaEvent>> EnumerateByVoyageAsync(string voyageId, int limit = 50, CancellationToken token = default) => throw new NotImplementedException();
            public Task<EnumerationResult<ArmadaEvent>> EnumerateAsync(EnumerationQuery query, CancellationToken token = default) => throw new NotImplementedException();
            public Task<ArmadaEvent?> ReadAsync(string tenantId, string id, CancellationToken token = default) => throw new NotImplementedException();
            public Task DeleteAsync(string tenantId, string id, CancellationToken token = default) => throw new NotImplementedException();
            public Task<List<ArmadaEvent>> EnumerateAsync(string tenantId, CancellationToken token = default) => throw new NotImplementedException();
            public Task<EnumerationResult<ArmadaEvent>> EnumerateAsync(string tenantId, EnumerationQuery query, CancellationToken token = default) => throw new NotImplementedException();
            public Task<List<ArmadaEvent>> EnumerateRecentAsync(string tenantId, int limit = 50, CancellationToken token = default) => throw new NotImplementedException();
            public Task<List<ArmadaEvent>> EnumerateByTypeAsync(string tenantId, string eventType, int limit = 50, CancellationToken token = default) => throw new NotImplementedException();
            public Task<List<ArmadaEvent>> EnumerateByEntityAsync(string tenantId, string entityType, string entityId, int limit = 50, CancellationToken token = default) => throw new NotImplementedException();
            public Task<List<ArmadaEvent>> EnumerateByCaptainAsync(string tenantId, string captainId, int limit = 50, CancellationToken token = default) => throw new NotImplementedException();
            public Task<List<ArmadaEvent>> EnumerateByMissionAsync(string tenantId, string missionId, int limit = 50, CancellationToken token = default) => throw new NotImplementedException();
            public Task<List<ArmadaEvent>> EnumerateByVesselAsync(string tenantId, string vesselId, int limit = 50, CancellationToken token = default) => throw new NotImplementedException();
            public Task<List<ArmadaEvent>> EnumerateByVoyageAsync(string tenantId, string voyageId, int limit = 50, CancellationToken token = default) => throw new NotImplementedException();
            public Task<ArmadaEvent?> ReadAsync(string tenantId, string userId, string id, CancellationToken token = default) => throw new NotImplementedException();
            public Task DeleteAsync(string tenantId, string userId, string id, CancellationToken token = default) => throw new NotImplementedException();
            public Task<List<ArmadaEvent>> EnumerateAsync(string tenantId, string userId, CancellationToken token = default) => throw new NotImplementedException();
            public Task<EnumerationResult<ArmadaEvent>> EnumerateAsync(string tenantId, string userId, EnumerationQuery query, CancellationToken token = default) => throw new NotImplementedException();
        }

        private sealed class EventStandInDriver : DatabaseDriver
        {
            public EventStandInDriver(DatabaseDriver inner, IEventMethods events)
            {
                if (inner == null) throw new ArgumentNullException(nameof(inner));
                Missions = inner.Missions;
                Vessels = inner.Vessels;
                Docks = inner.Docks;
                Events = events ?? throw new ArgumentNullException(nameof(events));
            }

            public override Task InitializeAsync(CancellationToken token = default) => Task.CompletedTask;
            public override Task<int> GetSchemaVersionAsync(CancellationToken token = default) => Task.FromResult(0);
            public override int GetLatestSchemaVersion() => 0;
            public override void Dispose() { }
            internal override IReadOnlyList<SchemaMigration> GetMigrationsForVerification() => Array.Empty<SchemaMigration>();
            internal override Task ReplayMigrationsAsync(CancellationToken token = default) => Task.CompletedTask;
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
    }
}
