namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// R17-1.1 to R17-1.3: vessels with one repository URL share one clone, so every git command that writes its refs
    /// (fetch, push, prune, update-ref, branch and worktree changes) runs under one per-clone lock. The regression case
    /// lands on one vessel while another vessel's health check fetches every branch of the same clone, 50 times, and
    /// expects no "cannot lock ref".
    /// </summary>
    public sealed class SharedCloneLockSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.SharedCloneLock";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("classifier_table", "Ref-writing git commands take the clone lock; reads and the dock's own commits do not", TestTags.Positive, () =>
            {
                string[][] writes = new string[][]
                {
                    new[] { "fetch", "--all", "--prune" },
                    new[] { "fetch", "--no-tags", "--quiet", "origin", "+refs/heads/main:refs/remotes/origin/main" },
                    new[] { "push", "origin", "abc:refs/heads/main" },
                    new[] { "pull" },
                    new[] { "update-ref", "refs/heads/x", "abc" },
                    new[] { "worktree", "prune" },
                    new[] { "worktree", "add", "/tmp/d", "b" },
                    new[] { "worktree", "remove", "--force", "/tmp/d" },
                    new[] { "branch", "-D", "x" },
                    new[] { "branch", "x", "abc" },
                    new[] { "remote", "prune", "origin" },
                    new[] { "-c", "user.name=t", "fetch", "origin" },
                    new[] { "checkout", "-b", "x" },
                    new[] { "tag", "-d", "v1" },
                    new[] { "gc" },
                };
                string[][] reads = new string[][]
                {
                    new[] { "rev-parse", "HEAD" },
                    new[] { "status", "--porcelain" },
                    new[] { "worktree", "list", "--porcelain" },
                    new[] { "branch", "--list" },
                    new[] { "branch", "--show-current" },
                    new[] { "branch" },
                    new[] { "branch", "-r", "--format=%(refname)" },
                    new[] { "commit", "-m", "x" },
                    new[] { "merge", "--ff-only", "abc" },
                    new[] { "remote", "get-url", "origin" },
                    new[] { "checkout", "main" },
                    new[] { "tag", "-l" },
                    new string[0],
                };
                foreach (string[] args in writes)
                    AssertTrue(GitRefWriteClassifier.WritesSharedRefs(args), "writes shared refs: git " + String.Join(" ", args));
                foreach (string[] args in reads)
                    AssertFalse(GitRefWriteClassifier.WritesSharedRefs(args), "does not take the lock: git " + String.Join(" ", args));
                AssertFalse(GitRefWriteClassifier.WritesSharedRefs(null), "null arguments");
            }));

            cases.Add(CaseAsync("lock_times_out_with_clear_error", "A command that cannot take a busy clone's lock in time fails with the clone, the command and the wait", TestTags.Negative, async () =>
            {
                SharedCloneLock registry = new SharedCloneLock();
                registry.WaitTimeout = TimeSpan.FromSeconds(1);
                string clone = Path.Combine(TestTemp.NewDirectory("clone-lock"), "repo.git");
                using (SharedCloneLockHandle held = await registry.AcquireAsync(clone, "git fetch").ConfigureAwait(false))
                {
                    AssertTrue(registry.IsHeld(clone + Path.DirectorySeparatorChar), "a trailing separator names the same clone");
                    SharedCloneLockTimeoutException? thrown = null;
                    try
                    {
                        using SharedCloneLockHandle second = await registry.AcquireAsync(clone, "git push origin").ConfigureAwait(false);
                    }
                    catch (SharedCloneLockTimeoutException ex)
                    {
                        thrown = ex;
                    }

                    AssertNotNull(thrown, "the second command times out");
                    AssertContains("git push origin", thrown!.Message, "names the waiting command");
                    AssertContains("repo.git", thrown.Message, "names the clone");
                    AssertEqual(TimeSpan.FromSeconds(1), thrown.Waited);
                }

                AssertFalse(registry.IsHeld(clone), "disposing the handle releases the lock");
                SharedCloneLockHandle again = await registry.AcquireAsync(clone, "git fetch").ConfigureAwait(false);
                again.Dispose();
                again.Dispose();
                AssertFalse(registry.IsHeld(clone), "a second dispose does not release twice");
            }));

            cases.Add(Case("wait_timeout_is_validated", "WaitTimeout accepts 1 second to 1 hour and defaults to 10 minutes", TestTags.Negative, () =>
            {
                SharedCloneLock registry = new SharedCloneLock();
                AssertEqual(TimeSpan.FromMinutes(10), registry.WaitTimeout);
                AssertThrows<ArgumentOutOfRangeException>(() => registry.WaitTimeout = TimeSpan.FromMilliseconds(999));
                AssertThrows<ArgumentOutOfRangeException>(() => registry.WaitTimeout = TimeSpan.FromHours(1).Add(TimeSpan.FromSeconds(1)));
                registry.WaitTimeout = TimeSpan.FromHours(1);
                AssertEqual(TimeSpan.FromHours(1), registry.WaitTimeout);
            }));

            cases.Add(CaseAsync("landing_during_health_fetch_never_collides", "Two vessels on one clone: one lands while the other's health check fetches every branch, 50 times, with no 'cannot lock ref'", TestTags.Positive, async () =>
            {
                SharedCloneGitFixture fixture = await SharedCloneGitFixture.CreateAsync(2).ConfigureAwait(false);
                GitService landing = fixture.CreateGitService();
                GitService health = fixture.CreateGitService();
                ConcurrentBag<string> failures = new ConcurrentBag<string>();

                fixture.SlowRemoteRefTransactions(TimeSpan.FromMilliseconds(150));

                for (int i = 0; i < 50; i++)
                {
                    string label = i.ToString(CultureInfo.InvariantCulture);
                    await fixture.CommitInDockAsync(0, "landed-" + label + ".txt", label + "\n").ConfigureAwait(false);
                    if (i % 10 == 0) await fixture.AdvanceOriginBranchesAsync(label, 0).ConfigureAwait(false);

                    // Vessel 0 lands (push its branch, then fetch the target); vessel 1's health check fetches every
                    // branch of the shared clone. Both write refs/remotes/origin/main of the one clone.
                    Task land = CaptureAsync(failures, "landing " + label, async () =>
                    {
                        await landing.FetchBranchAsync(fixture.DockPaths[0], "main").ConfigureAwait(false);
                        await landing.PushBranchAsync(fixture.DockPaths[0]).ConfigureAwait(false);
                    });
                    Task check = CaptureAsync(failures, "health " + label, () => health.FetchAsync(fixture.ClonePath));
                    await Task.WhenAll(land, check).ConfigureAwait(false);
                }

                AssertEqual(0, failures.Count, "no git command failed ('cannot lock ref' before R17-1.1): " + String.Join(" | ", failures.Take(3)));
                AssertFalse(fixture.CloneLock.IsHeld(fixture.CanonicalClonePath), "the lock is free afterwards");
                string originMain = (await SharedCloneGitFixture.RunGitAsync(fixture.OriginPath, CancellationToken.None, "rev-parse", "refs/heads/main").ConfigureAwait(false)).Trim();
                string cloneMain = (await SharedCloneGitFixture.RunGitAsync(fixture.ClonePath, CancellationToken.None, "rev-parse", "refs/remotes/origin/main").ConfigureAwait(false)).Trim();
                AssertEqual(originMain, cloneMain, "the clone's origin/main caught up with origin");
            }));

            cases.Add(CaseAsync("worktree_and_bare_paths_share_one_lock", "A command run in a dock waits for a command holding the lock of the dock's shared clone", TestTags.Positive, async () =>
            {
                SharedCloneGitFixture fixture = await SharedCloneGitFixture.CreateAsync(1).ConfigureAwait(false);
                fixture.CloneLock.WaitTimeout = TimeSpan.FromSeconds(1);
                GitService git = fixture.CreateGitService();
                using (SharedCloneLockHandle held = await fixture.CloneLock.AcquireAsync(fixture.CanonicalClonePath, "test holder").ConfigureAwait(false))
                {
                    bool timedOut = false;
                    try
                    {
                        await git.FetchBranchAsync(fixture.DockPaths[0], "main").ConfigureAwait(false);
                    }
                    catch (SharedCloneLockTimeoutException)
                    {
                        timedOut = true;
                    }

                    AssertTrue(timedOut, "a fetch from the dock waits on the clone's lock");
                }

                await git.FetchBranchAsync(fixture.DockPaths[0], "main").ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("merge_queue_git_takes_the_clone_lock", "The merge queue's own git on the Admiral's host (push, fetch, prune, branch deletion) waits for the clone's lock; its reads do not", TestTags.Negative, async () =>
            {
                SharedCloneGitFixture fixture = await SharedCloneGitFixture.CreateAsync(1).ConfigureAwait(false);
                fixture.CloneLock.WaitTimeout = TimeSpan.FromSeconds(1);
                GitService git = fixture.CreateGitService();
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                SyslogLogging.LoggingModule logging = new SyslogLogging.LoggingModule();
                logging.Settings.EnableConsole = false;
                MergeQueueService queue = new MergeQueueService(logging, testDb.Driver, new Armada.Core.Settings.ArmadaSettings(), git);
                MergeQueueHost host = new MergeQueueHost(fixture.ClonePath, TestTemp.NewDirectory("mq-integration"), null, null, OperatingSystem.IsWindows());
                using (SharedCloneLockHandle held = await fixture.CloneLock.AcquireAsync(fixture.CanonicalClonePath, "test holder").ConfigureAwait(false))
                {
                    bool captureWaited = false;
                    try { await queue.GitRunner.RunGitCaptureAsync(host, fixture.DockPaths[0], CancellationToken.None, "branch", "-D", "armada/merge-queue/none").ConfigureAwait(false); }
                    catch (SharedCloneLockTimeoutException) { captureWaited = true; }
                    AssertTrue(captureWaited, "a captured branch deletion waits on the clone's lock");

                    bool runWaited = false;
                    try { await queue.GitRunner.RunGitAsync(fixture.ClonePath, CancellationToken.None, "worktree", "prune").ConfigureAwait(false); }
                    catch (SharedCloneLockTimeoutException) { runWaited = true; }
                    AssertTrue(runWaited, "a worktree prune waits on the clone's lock");

                    HostCommandResult read = await queue.GitRunner.RunGitCaptureAsync(host, fixture.ClonePath, CancellationToken.None, "rev-parse", "HEAD").ConfigureAwait(false);
                    AssertEqual(0, read.ExitCode, "a read runs while the lock is held");
                }

                await queue.GitRunner.RunGitAsync(fixture.ClonePath, CancellationToken.None, "worktree", "prune").ConfigureAwait(false);
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Shared clone lock",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task CaptureAsync(ConcurrentBag<string> failures, string label, Func<Task> body)
        {
            try
            {
                await body().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                failures.Add(label + ": " + ex.Message);
            }
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Action body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => { body(); return Task.CompletedTask; },
                tags: new List<string> { tag });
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
