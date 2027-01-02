namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Descriptors for <see cref="DockService"/> provisioning behavior. Cases verify that concurrent
    /// worktree creation against the same vessel repo is serialized, that a missing configured default
    /// branch reuses existing repo history instead of seeding an orphan repo, and that dock start-commit
    /// metadata is written on provisioning and removed on reclaim. Each case builds a fresh SQLite store;
    /// git-backed cases create isolated temp repositories and clean up after themselves.
    /// </summary>
    public sealed class DockServiceSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.DockService";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the Dock Service suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("failed_prune_and_removal_are_logged", "A prune or a stale worktree removal that fails before provisioning leaves a warning with the vessel, the path and the error, and the dock is still made", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                // The folder is in every line, so its name must not hold the severity that is looked for below.
                string root = TestTemp.NewDirectory("dock_prune_log");
                try
                {
                    string log = Path.Combine(root, "test.log");
                    LoggingModule logging = LocalLogging.Create();
                    logging.Settings.FileLogging = FileLoggingMode.SingleLogFile;
                    logging.Settings.LogFilename = log;

                    ArmadaSettings settings = new ArmadaSettings { DocksDirectory = Path.Combine(root, "docks"), ReposDirectory = Path.Combine(root, "repos") };
                    DockService service = new DockService(logging, testDb.Driver, settings, new FailingCleanupGit());
                    Vessel vessel = await testDb.Driver.Vessels.CreateAsync(new Vessel("prune-vessel", "https://github.com/test/repo.git") { LocalPath = Path.Combine(settings.ReposDirectory, "prune.git") }).ConfigureAwait(false);
                    Captain captain = await testDb.Driver.Captains.CreateAsync(new Captain("prune-captain")).ConfigureAwait(false);
                    string stale = Path.Combine(settings.DocksDirectory, vessel.Name, "stale");
                    Directory.CreateDirectory(Path.Combine(stale, ".git"));

                    Dock? dock = await service.ProvisionAsync(vessel, captain, "armada/prune", "msn_prune").ConfigureAwait(false);
                    AssertNotNull(dock, "a failed cleanup does not stop the dock");
                    AssertFalse(Directory.Exists(stale), "the stale folder is still deleted");

                    List<string> lines = new List<string>(await File.ReadAllLinesAsync(log).ConfigureAwait(false));
                    List<string> prunes = lines.FindAll(l => l.Contains("prune refused", StringComparison.Ordinal));
                    AssertEqual(2, prunes.Count, "the prune before the cleanup and the one after the removal each leave a line: " + String.Join("\n", lines));
                    AssertContains(stale, prunes[1], "the second names the worktree it followed");
                    List<string> removals = lines.FindAll(l => l.Contains("removal refused", StringComparison.Ordinal));
                    AssertEqual(1, removals.Count, "the failed removal leaves a line");
                    AssertContains(stale, removals[0], "it names the worktree");
                    foreach (string line in new[] { prunes[0], prunes[1], removals[0] })
                    {
                        AssertContains(vessel.Id, line, "it names the vessel");
                        AssertContains("warn", line.ToLowerInvariant(), "it is a warning");
                    }
                }
                finally
                {
                    TestTemp.TryDelete(root);
                }
            }));

            cases.Add(CaseAsync("provision_async_serializes_repo_worktree_creation_per_vessel_repo", "ProvisionAsync serializes repo worktree creation per vessel repo", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    LoggingModule logging = LocalLogging.Create();

                    ArmadaSettings settings = new ArmadaSettings();
                    settings.DocksDirectory = Path.Combine(Path.GetTempPath(), "armada_test_docks_" + Guid.NewGuid().ToString("N"));
                    settings.ReposDirectory = Path.Combine(Path.GetTempPath(), "armada_test_repos_" + Guid.NewGuid().ToString("N"));

                    LockingGitService git = new LockingGitService();
                    DockService service = new DockService(logging, testDb.Driver, settings, git);

                    Vessel vessel = new Vessel("test-vessel", "https://github.com/test/repo.git");
                    vessel.LocalPath = Path.Combine(settings.ReposDirectory, vessel.Name + ".git");
                    vessel.WorkingDirectory = Path.Combine(Path.GetTempPath(), "armada_test_workdir_" + Guid.NewGuid().ToString("N"));
                    vessel = await testDb.Driver.Vessels.CreateAsync(vessel).ConfigureAwait(false);

                    Captain captain1 = new Captain("captain-1");
                    Captain captain2 = new Captain("captain-2");
                    captain1 = await testDb.Driver.Captains.CreateAsync(captain1).ConfigureAwait(false);
                    captain2 = await testDb.Driver.Captains.CreateAsync(captain2).ConfigureAwait(false);

                    Task<Dock?> first = service.ProvisionAsync(vessel, captain1, "armada/captain-1/msn_one", "msn_one");
                    Task<Dock?> second = service.ProvisionAsync(vessel, captain2, "armada/captain-2/msn_two", "msn_two");

                    Dock?[] docks = await Task.WhenAll(first, second).ConfigureAwait(false);

                    AssertNotNull(docks[0], "First dock should be provisioned");
                    AssertNotNull(docks[1], "Second dock should be provisioned");
                    AssertEqual(1, git.MaxConcurrentCreateCalls, "Concurrent worktree creation against the same repo should be serialized");
                }
            }));

            cases.Add(CaseAsync("provision_async_missing_default_branch_reuses_repo_history", "ProvisionAsync missing configured default branch reuses repo history instead of seeding orphan repo", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    LoggingModule logging = LocalLogging.Create();

                    ArmadaSettings settings = new ArmadaSettings();
                    settings.DocksDirectory = Path.Combine(Path.GetTempPath(), "armada_test_docks_" + Guid.NewGuid().ToString("N"));
                    settings.ReposDirectory = Path.Combine(Path.GetTempPath(), "armada_test_repos_" + Guid.NewGuid().ToString("N"));

                    GitService git = new GitService(logging);
                    DockService service = new DockService(logging, testDb.Driver, settings, git);

                    string rootDir = TestTemp.NewDirectory("dockservice");
                    string sourceDir = TestGitRepoHelper.CreateWorkingRepoCopy();
                    string workDir = Path.Combine(rootDir, "target");

                    try
                    {
                        string sourceHead = (await RunGitAsync(sourceDir, "rev-parse", "HEAD").ConfigureAwait(false)).Trim();

                        Vessel vessel = new Vessel("test-vessel", sourceDir);
                        vessel.DefaultBranch = "release/e2e";
                        vessel.WorkingDirectory = workDir;
                        vessel = await testDb.Driver.Vessels.CreateAsync(vessel).ConfigureAwait(false);

                        Captain captain = new Captain("captain-1");
                        captain = await testDb.Driver.Captains.CreateAsync(captain).ConfigureAwait(false);

                        Dock? dock = await service.ProvisionAsync(vessel, captain, "armada/captain-1/msn_one", "msn_one").ConfigureAwait(false);
                        AssertNotNull(dock, "Dock should be provisioned");

                        Vessel? reloadedVessel = await testDb.Driver.Vessels.ReadAsync(vessel.Id).ConfigureAwait(false);
                        AssertNotNull(reloadedVessel, "Vessel should remain readable");
                        AssertFalse(String.IsNullOrEmpty(reloadedVessel!.LocalPath), "Provisioning should populate the bare repo path");

                        string repoPath = reloadedVessel.LocalPath!;
                        string defaultBranchCommit = (await RunGitAsync(repoPath, "rev-parse", "refs/heads/release/e2e").ConfigureAwait(false)).Trim();
                        string worktreeHead = (await RunGitAsync(dock!.WorktreePath!, "rev-parse", "HEAD").ConfigureAwait(false)).Trim();

                        AssertEqual(sourceHead, defaultBranchCommit, "Configured default branch should be created from the existing repo history");
                        AssertEqual(sourceHead, worktreeHead, "Provisioned worktree should start from the source repo history");
                    }
                    finally
                    {
                        if (Directory.Exists(rootDir))
                        {
                            try { Directory.Delete(rootDir, true); }
                            catch { }
                        }

                        if (Directory.Exists(settings.DocksDirectory))
                        {
                            try { Directory.Delete(settings.DocksDirectory, true); }
                            catch { }
                        }

                        if (Directory.Exists(settings.ReposDirectory))
                        {
                            try { Directory.Delete(settings.ReposDirectory, true); }
                            catch { }
                        }
                    }
                }
            }));

            cases.Add(CaseAsync("provision_async_writes_start_commit_metadata_and_reclaim_removes_it", "ProvisionAsync writes dock start commit metadata and ReclaimAsync removes it", TestTags.Positive, async () =>
            {
                using MeasurementLog measured = new MeasurementLog("armada.docks.");
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    LoggingModule logging = LocalLogging.Create();

                    ArmadaSettings settings = new ArmadaSettings();
                    settings.DocksDirectory = Path.Combine(Path.GetTempPath(), "armada_test_docks_" + Guid.NewGuid().ToString("N"));
                    settings.ReposDirectory = Path.Combine(Path.GetTempPath(), "armada_test_repos_" + Guid.NewGuid().ToString("N"));
                    settings.LogDirectory = Path.Combine(Path.GetTempPath(), "armada_test_logs_" + Guid.NewGuid().ToString("N"));

                    LockingGitService git = new LockingGitService();
                    DockService service = new DockService(logging, testDb.Driver, settings, git);

                    Vessel vessel = new Vessel("metadata-vessel", "https://github.com/test/repo.git");
                    vessel.LocalPath = Path.Combine(settings.ReposDirectory, vessel.Name + ".git");
                    vessel.WorkingDirectory = Path.Combine(Path.GetTempPath(), "armada_test_workdir_" + Guid.NewGuid().ToString("N"));
                    vessel = await testDb.Driver.Vessels.CreateAsync(vessel).ConfigureAwait(false);

                    Captain captain = new Captain("metadata-captain");
                    captain = await testDb.Driver.Captains.CreateAsync(captain).ConfigureAwait(false);

                    Dock? dock = await service.ProvisionAsync(vessel, captain, "armada/metadata/msn_one", "msn_one").ConfigureAwait(false);
                    AssertNotNull(dock, "Dock should be provisioned");

                    string metadataPath = Path.Combine(settings.LogDirectory, "docks", dock!.Id + ".start");
                    AssertTrue(File.Exists(metadataPath), "Dock provisioning should persist the start commit metadata");
                    AssertEqual("abc123", (await File.ReadAllTextAsync(metadataPath).ConfigureAwait(false)).Trim(), "Metadata should store the provisioned HEAD commit");

                    Dock? replacement = await service.ProvisionAsync(vessel, captain, "armada/metadata/replacement", "msn_one").ConfigureAwait(false);
                    AssertNotNull(replacement);
                    AssertFalse(dock.WorktreePath == replacement!.WorktreePath, "A redispatch of the same mission must have its own physical worktree.");
                    await service.ReclaimAsync(dock.Id).ConfigureAwait(false);
                    AssertFalse(File.Exists(metadataPath), "Dock reclaim should remove the start commit metadata");
                    AssertTrue(Directory.Exists(replacement.WorktreePath!), "Late local-dock reclaim must not remove the replacement's worktree.");
                    await service.ReclaimAsync(replacement.Id).ConfigureAwait(false);
                }
                AssertTrue(measured.Sum("armada.docks.provisioned") >= 1 && measured.Sum("armada.docks.reclaimed") >= 1, "both are counted");
            }));

            cases.Add(CaseAsync("a_reused_vessel_name_gets_its_own_clone_and_docks", "A vessel that takes the former name of another gets its own clone and leaves the other's docks alone", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                LoggingModule logging = LocalLogging.Create();
                ArmadaSettings settings = new ArmadaSettings { DocksDirectory = TestTemp.NewDirectory("dock_names"), ReposDirectory = TestTemp.NewDirectory("repo_names") };
                DockService service = new DockService(logging, testDb.Driver, settings, new LockingGitService());
                Captain captain = await testDb.Driver.Captains.CreateAsync(new Captain("captain-1")).ConfigureAwait(false);

                Vessel first = await testDb.Driver.Vessels.CreateAsync(new Vessel("app", "https://github.com/test/one.git")).ConfigureAwait(false);
                Dock running = (await service.ProvisionAsync(first, captain, "armada/one", "msn_one").ConfigureAwait(false))!;
                File.WriteAllText(Path.Combine(running.WorktreePath!, ".git"), "gitdir: elsewhere");
                File.WriteAllText(Path.Combine(running.WorktreePath!, "unsaved.txt"), "work");
                first = (await testDb.Driver.Vessels.ReadAsync(first.Id).ConfigureAwait(false))!;
                first.Name = "app-old";
                await testDb.Driver.Vessels.UpdateAsync(first).ConfigureAwait(false);

                Vessel second = await testDb.Driver.Vessels.CreateAsync(new Vessel("app", "https://github.com/test/two.git")).ConfigureAwait(false);
                AssertNotNull(await service.ProvisionAsync(second, captain, "armada/two", "msn_two").ConfigureAwait(false));
                second = (await testDb.Driver.Vessels.ReadAsync(second.Id).ConfigureAwait(false))!;
                AssertFalse(String.Equals(first.LocalPath, second.LocalPath, StringComparison.OrdinalIgnoreCase), "two repositories never share one clone");
                AssertTrue(File.Exists(Path.Combine(running.WorktreePath!, "unsaved.txt")), "the running dock of the other vessel stays");
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Dock Service",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task<string> RunGitAsync(string workingDirectory, params string[] args)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = "git",
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            foreach (string arg in args)
            {
                startInfo.ArgumentList.Add(arg);
            }

            using Process process = new Process { StartInfo = startInfo };
            process.Start();

            string stdout = await process.StandardOutput.ReadToEndAsync().ConfigureAwait(false);
            string stderr = await process.StandardError.ReadToEndAsync().ConfigureAwait(false);
            await process.WaitForExitAsync().ConfigureAwait(false);

            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException("git " + String.Join(" ", args) + " failed (exit " + process.ExitCode + "): " + stderr.Trim());
            }

            return stdout;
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

        /// <summary>
        /// Git service stub that tracks the maximum number of concurrent worktree-creation calls to
        /// prove serialization, backing repository and worktree state with real temp directories.
        /// </summary>
        private sealed class LockingGitService : IGitService
        {
            // R17-3.3: no longer default interface methods; the behavior a double without its own answer had.
            public Task<bool> CommitAllAsync(string worktreePath, string message, CancellationToken token = default) => Task.FromResult(false);
            public Task<Armada.Core.Models.GitWorkingTreeStatus?> SetAsideChangesAsync(string worktreePath, string refName, string message, CancellationToken token = default) => Task.FromResult<Armada.Core.Models.GitWorkingTreeStatus?>(null);
            public Task CreateWorktreeFromFetchedRefsAsync(string repoPath, string worktreePath, string branchName, string baseBranch, CancellationToken token = default) => CreateWorktreeAsync(repoPath, worktreePath, branchName, baseBranch, token);
            public Task FastForwardVerifiedCommitAsync(string targetWorkDir, string sourceRepoPath, string commitHash, string targetBranch, CancellationToken token = default) => throw new NotSupportedException("This git service cannot fast-forward a verified commit.");
            public Task FetchBranchAsync(string repoPath, string branch, CancellationToken token = default) => FetchRemotesAsync(repoPath, token);
            public Task<IReadOnlyList<string>> FindCommitsByTrailerAsync(string repoPath, string revision, string trailerKey, string trailerValue, DateTime? sinceUtc, int maxCount, CancellationToken token = default) => Task.FromResult<IReadOnlyList<string>>(new List<string>());
            public Task<GitCommitRange?> GetCommitRangeAsync(string repoPath, string fromRef, string toRef, int limit, CancellationToken token = default) => Task.FromResult<GitCommitRange?>(null);
            public Task<string?> GetMergeBaseAsync(string repoPath, string a, string b, CancellationToken token = default) => Task.FromResult<string?>(null);
            public Task<IReadOnlyList<GitWorktreeEntry>?> ListWorktreeEntriesAsync(string repoPath, CancellationToken token = default) => Task.FromResult<IReadOnlyList<GitWorktreeEntry>?>(null);
            public Task<GitCommitMergeResult> MergeCommitAsync(string worktreePath, string commitHash, string? fetchBranch, string message, CancellationToken token = default) => Task.FromResult(new GitCommitMergeResult(Armada.Core.Enums.GitCommitMergeOutcomeEnum.Failed, "This git service cannot merge commits."));
            public Task PushVerifiedCommitAsync(string worktreePath, string commitHash, string targetBranch, CancellationToken token = default) => throw new NotSupportedException("This git service cannot publish a verified commit.");
            public Task<List<string>> RemoveUntrackedFilesAsync(string worktreePath, CancellationToken token = default) => Task.FromResult(new List<string>());
            public Task ValidatePublishedAncestryAsync(string worktreePath, string checkoutPath, string targetBranch, string commitHash, CancellationToken token = default) => Task.CompletedTask;

            private int _CurrentCreateCalls;
            public int MaxConcurrentCreateCalls { get; private set; }

            public Task CloneBareAsync(string repoUrl, string localPath, CancellationToken token = default)
            {
                Directory.CreateDirectory(localPath);
                return Task.CompletedTask;
            }

            public async Task CreateWorktreeAsync(string repoPath, string worktreePath, string branchName, string baseBranch = "main", CancellationToken token = default)
            {
                int current = Interlocked.Increment(ref _CurrentCreateCalls);
                if (current > MaxConcurrentCreateCalls)
                    MaxConcurrentCreateCalls = current;

                try
                {
                    Directory.CreateDirectory(worktreePath);
                    await Task.Delay(100, token).ConfigureAwait(false);
                }
                finally
                {
                    Interlocked.Decrement(ref _CurrentCreateCalls);
                }
            }

            public Task RemoveWorktreeAsync(string worktreePath, CancellationToken token = default) => Task.CompletedTask;
            public Task FetchAsync(string repoPath, CancellationToken token = default) => Task.CompletedTask;
            public Task PushBranchAsync(string worktreePath, string remoteName = "origin", CancellationToken token = default) => Task.CompletedTask;
            public Task<string> CreatePullRequestAsync(string worktreePath, string title, string body, string? baseBranch = null, CancellationToken token = default) => Task.FromResult(String.Empty);
            public Task RepairWorktreeAsync(string worktreePath, CancellationToken token = default) => Task.CompletedTask;
            public Task<bool> IsRepositoryAsync(string path, CancellationToken token = default) => Task.FromResult(Directory.Exists(path));
            public Task DeleteLocalBranchAsync(string repoPath, string branchName, CancellationToken token = default) => Task.CompletedTask;
            public Task DeleteRemoteBranchAsync(string repoPath, string branchName, CancellationToken token = default) => Task.CompletedTask;
            public Task PruneWorktreesAsync(string repoPath, CancellationToken token = default) => Task.CompletedTask;
            public Task EnableAutoMergeAsync(string worktreePath, string prUrl, CancellationToken token = default) => Task.CompletedTask;
            public Task MergeBranchLocalAsync(string targetWorkDir, string sourceRepoPath, string branchName, string? targetBranch = null, string? commitMessage = null, CancellationToken token = default) => Task.CompletedTask;
            public Task PullAsync(string workingDirectory, CancellationToken token = default) => Task.CompletedTask;
            public Task<string> DiffAsync(string worktreePath, string baseBranch = "main", CancellationToken token = default) => Task.FromResult(String.Empty);
            public Task<IReadOnlyList<Armada.Core.Models.GitChangedFile>> GetBranchChangesAsync(string worktreePath, string baseBranch = "main", CancellationToken token = default) => Task.FromResult<IReadOnlyList<Armada.Core.Models.GitChangedFile>>(Array.Empty<Armada.Core.Models.GitChangedFile>());
            public Task<string?> GetHeadCommitHashAsync(string worktreePath, CancellationToken token = default) => Task.FromResult<string?>("abc123");
            public Task<IReadOnlyList<string>> GetChangedFilesSinceAsync(string worktreePath, string startCommit, CancellationToken token = default) => Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
            public Task<IReadOnlyList<string>> GetConflictedFilesAsync(string worktreePath, CancellationToken token = default) => Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
            public Task<IReadOnlyList<string>> ListConflictedFilesAsync(string worktreePath, CancellationToken token = default) => Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
            public Task<PullRequestStateEnum> ReadPullRequestStateAsync(string workingDirectory, string prUrl, CancellationToken token = default) => Task.FromResult(PullRequestStateEnum.Open);
            public Task<bool> BranchExistsAsync(string repoPath, string branchName, CancellationToken token = default) => Task.FromResult(true);
            public Task<bool> EnsureLocalBranchAsync(string repoPath, string branchName, CancellationToken token = default) => Task.FromResult(true);
            public Task<bool> IsWorktreeRegisteredAsync(string repoPath, string worktreePath, CancellationToken token = default) => Task.FromResult(false);
            public Task<bool> ForceAdvanceBranchAsync(string worktreePath, string branchName, string commitHash, CancellationToken token = default) => Task.FromResult(true);
            public Task<IReadOnlyList<string>> GetRecentCommitsForPathsAsync(string worktreePath, IReadOnlyList<string> paths, int maxPerPath, CancellationToken token = default) => Task.FromResult<IReadOnlyList<string>>(new List<string>());
            public Task<IReadOnlyList<string>> FindExistingSubjectTermsAsync(string worktreePath, IReadOnlyList<string> terms, CancellationToken token = default) => Task.FromResult<IReadOnlyList<string>>(new List<string>());
            public Task<IReadOnlyList<Armada.Core.Models.BranchInfo>> ListBranchesAsync(string repoPath, string defaultBranch = "main", CancellationToken token = default) => Task.FromResult<IReadOnlyList<Armada.Core.Models.BranchInfo>>(new List<Armada.Core.Models.BranchInfo>());
            public Task<IReadOnlyList<Armada.Core.Models.BranchInfo>> ListBranchTipsAsync(string repoPath, string defaultBranch = "main", CancellationToken token = default) => Task.FromResult<IReadOnlyList<Armada.Core.Models.BranchInfo>>(new List<Armada.Core.Models.BranchInfo>());
            public Task MeasureBranchDivergenceAsync(string repoPath, string defaultBranch, IReadOnlyList<Armada.Core.Models.BranchInfo> branches, CancellationToken token = default) => Task.CompletedTask;
            public Task FetchRemotesAsync(string repoPath, CancellationToken token = default) => Task.CompletedTask;
            public Task<Armada.Core.Models.GitDivergenceCounts?> GetDivergenceAsync(string repoPath, string baseRef, string headRef, CancellationToken token = default) => Task.FromResult<Armada.Core.Models.GitDivergenceCounts?>(null);
            public Task<bool?> IsAncestorAsync(string repoPath, string ancestorRef, string descendantRef, CancellationToken token = default) => Task.FromResult<bool?>(null);
            public Task<Armada.Core.Models.GitWorkingTreeStatus> GetWorkingTreeStatusAsync(string repoPath, CancellationToken token = default) => Task.FromResult(new Armada.Core.Models.GitWorkingTreeStatus());
            public Task<string?> GetCurrentBranchAsync(string repoPath, CancellationToken token = default) => Task.FromResult<string?>(null);
            public Task<DateTime?> GetLastCommitUtcAsync(string repoPath, CancellationToken token = default) => Task.FromResult<DateTime?>(null);
            public Task<IReadOnlyList<string>> ListTrackedFilesAsync(string repoPath, CancellationToken token = default) => Task.FromResult<IReadOnlyList<string>>(new List<string>());
            public Task<bool> IsBareRepositoryAsync(string path, CancellationToken token = default) => Task.FromResult(false);
            public Task<string?> ResolveBranchTipAsync(string repoPath, string branch, CancellationToken token = default) => Task.FromResult<string?>(null);
            public Task<VesselCommitActivity> GetCommitActivityAsync(string repoPath, string branch, DateTime fromDate, DateTime toDate, int utcOffsetMinutes, CancellationToken token = default) => Task.FromResult(new VesselCommitActivity { Branch = branch });
            public Task<GitCommitLogPage> GetCommitLogAsync(string repoPath, string tipSha, long? untilUnixSeconds, int skip, int limit, CancellationToken token = default) => Task.FromResult(new GitCommitLogPage());
            public Task PushLocalBranchAsync(string repoPath, string branchName, string remoteName = "origin", CancellationToken token = default) => Task.CompletedTask;
            public Task MergeBranchesAsync(string repoPath, string sourceBranch, string targetBranch, bool push, CancellationToken token = default) => Task.CompletedTask;
        }

        /// <summary>Git whose prune and worktree removal fail, in a repository where every folder is a registered, clean worktree.</summary>
        private sealed class FailingCleanupGit : StubGitService, IGitService
        {
            public new Task PruneWorktreesAsync(string repoPath, CancellationToken token = default) => throw new InvalidOperationException("prune refused");
            public new Task RemoveWorktreeAsync(string worktreePath, CancellationToken token = default) => throw new InvalidOperationException("removal refused");
            public new Task<bool> IsWorktreeRegisteredAsync(string repoPath, string worktreePath, CancellationToken token = default) => Task.FromResult(true);
        }

        #endregion
    }
}
