namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Harbor;
    using Armada.Core.Services;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The Harbor side of Harbor-hosted docks, against real git repositories in temporary folders: a vessel resolves to
    /// the checkout named in the Harbor's settings, to a checkout discovered under a root folder by its remote URL, or to
    /// the Harbor's own clone; docks are worktrees under the Harbor's docks folder; creating one never changes the
    /// user's working tree, index, or current branch; reclaiming one removes and prunes it; file requests stay inside the
    /// docks folder.
    /// </summary>
    public sealed class HarborDockManagerSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.HarborDockManager";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("resolve_prefers_mapped_checkout", "A vessel named in the Harbor's settings resolves to that checkout", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                git.Settings.Repositories.Add(new HarborRepositoryMapping("APP", git.Checkout));
                HarborDockManager manager = NewManager(git);

                HarborDockResult result = await manager.HandleAsync(Request(HarborDockOperationEnum.Resolve, "https://example.com/other/repo.git")).ConfigureAwait(false);

                AssertTrue(result.Success, result.Message);
                AssertEqual(HarborRepositorySourceEnum.Mapped, result.Source);
                AssertEqual(git.Checkout, result.CheckoutPath);
                AssertEqual(git.Checkout, result.RepositoryPath);
            }));

            cases.Add(CaseAsync("discovery_matches_ssh_remote_for_https_url", "A checkout under a root folder whose ssh remote names the vessel's https URL is discovered", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                await HarborDockGitFixture.GitAsync(git.Checkout, "remote", "add", "upstream", "git@github.com:Example/App.git").ConfigureAwait(false);
                string unrelated = Path.Combine(git.CodeRoot, "nested", "other");
                Directory.CreateDirectory(unrelated);
                await HarborDockGitFixture.GitAsync(unrelated, "init").ConfigureAwait(false);
                await HarborDockGitFixture.GitAsync(unrelated, "remote", "add", "origin", "https://github.com/example/other.git").ConfigureAwait(false);
                git.Settings.RepositoryRoots.Add(git.CodeRoot);
                HarborDockManager manager = NewManager(git);

                HarborDockResult result = await manager.HandleAsync(Request(HarborDockOperationEnum.Resolve, "https://github.com/example/app")).ConfigureAwait(false);

                AssertTrue(result.Success, result.Message);
                AssertEqual(HarborRepositorySourceEnum.Discovered, result.Source);
                AssertEqual(PathCanonicalizer.Canonicalize(git.Checkout), PathCanonicalizer.Canonicalize(result.CheckoutPath!));
            }));

            cases.Add(CaseAsync("resolve_without_checkout_or_url_fails_with_reason", "With no checkout and no repository URL the Harbor cannot serve the vessel and says what to set", TestTags.Negative, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                git.Settings.RepositoryRoots.Add(git.CodeRoot);
                HarborDockManager manager = NewManager(git);

                HarborDockResult result = await manager.HandleAsync(Request(HarborDockOperationEnum.Resolve, null)).ConfigureAwait(false);

                AssertFalse(result.Success, "no checkout and nothing to clone");
                AssertEqual(HarborRepositorySourceEnum.None, result.Source);
                AssertContains("app", result.Message ?? String.Empty, "the message names the vessel");
                AssertContains("Harbor > Settings > Repositories", result.Message ?? String.Empty, "the message names the setting");
            }));

            cases.Add(CaseAsync("resolve_without_checkout_uses_clone", "Without a checkout the vessel resolves to the Harbor's own clone of its URL", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                HarborDockManager manager = NewManager(git);

                HarborDockResult result = await manager.HandleAsync(Request(HarborDockOperationEnum.Resolve, "https://github.com/example/app.git")).ConfigureAwait(false);

                AssertTrue(result.Success, result.Message);
                AssertEqual(HarborRepositorySourceEnum.Clone, result.Source);
                AssertNull(result.CheckoutPath, "no checkout");
                AssertEqual(Path.Combine(git.HarborRepos, "app.git"), result.RepositoryPath);
            }));

            cases.Add(CaseAsync("provision_from_checkout_leaves_user_tree_untouched", "A dock from the user's checkout is a worktree in the docks folder; the checkout's files, index, and branch are unchanged", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                git.Settings.Repositories.Add(new HarborRepositoryMapping("app", git.Checkout));

                // The user is mid-work on a feature branch: a staged change and an unstaged change.
                await HarborDockGitFixture.GitAsync(git.Checkout, "checkout", "-b", "feature/mine").ConfigureAwait(false);
                await File.WriteAllTextAsync(Path.Combine(git.Checkout, "staged.txt"), "staged\n").ConfigureAwait(false);
                await HarborDockGitFixture.GitAsync(git.Checkout, "add", "staged.txt").ConfigureAwait(false);
                await File.WriteAllTextAsync(Path.Combine(git.Checkout, "README.md"), "# app, edited by the user\n").ConfigureAwait(false);
                string statusBefore = await HarborDockGitFixture.GitAsync(git.Checkout, "status", "--porcelain=v1", "-z").ConfigureAwait(false);
                string indexBefore = await HarborDockGitFixture.GitAsync(git.Checkout, "diff", "--cached", "--name-only", "-z").ConfigureAwait(false);
                string headBefore = await HarborDockGitFixture.GitAsync(git.Checkout, "symbolic-ref", "HEAD").ConfigureAwait(false);
                string mainCommit = (await HarborDockGitFixture.ResolveAsync(git.Origin, "refs/heads/main").ConfigureAwait(false))!;

                HarborDockManager manager = NewManager(git);
                HarborDockResult result = await manager.HandleAsync(Provision("https://github.com/example/app.git", "armada/mission-1", "msn_one")).ConfigureAwait(false);

                AssertTrue(result.Success, result.Message);
                AssertEqual(HarborRepositorySourceEnum.Mapped, result.Source);
                AssertEqual(Path.Combine(git.HarborDocks, "app", "msn_one"), result.WorktreePath);
                AssertTrue(Directory.Exists(result.WorktreePath!), "the dock exists on the Harbor");
                AssertEqual(mainCommit, result.HeadCommit, "the mission branch starts at origin's main");
                AssertEqual("refs/heads/armada/mission-1", await HarborDockGitFixture.GitAsync(result.WorktreePath!, "symbolic-ref", "HEAD").ConfigureAwait(false));
                AssertEqual(mainCommit, await HarborDockGitFixture.ResolveAsync(git.Checkout, "refs/heads/armada/mission-1").ConfigureAwait(false), "the mission branch is in the user's repository");
                AssertFalse((await HarborDockGitFixture.TryGitAsync(git.Checkout, "config", "--get", "branch.armada/mission-1.remote").ConfigureAwait(false)).Success, "no upstream is configured for the mission branch");

                AssertEqual(statusBefore, await HarborDockGitFixture.GitAsync(git.Checkout, "status", "--porcelain=v1", "-z").ConfigureAwait(false), "the working tree is unchanged");
                AssertEqual(indexBefore, await HarborDockGitFixture.GitAsync(git.Checkout, "diff", "--cached", "--name-only", "-z").ConfigureAwait(false), "the index is unchanged");
                AssertEqual(headBefore, await HarborDockGitFixture.GitAsync(git.Checkout, "symbolic-ref", "HEAD").ConfigureAwait(false), "the current branch is unchanged");
                AssertEqual("# app, edited by the user\n", await File.ReadAllTextAsync(Path.Combine(git.Checkout, "README.md")).ConfigureAwait(false), "the user's edit is still there");
            }));

            cases.Add(CaseAsync("provision_reuses_existing_mission_branch", "A later stage on the same branch gets a dock on that branch, with its earlier commits", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                git.Settings.Repositories.Add(new HarborRepositoryMapping("app", git.Checkout));
                HarborDockManager manager = NewManager(git);

                HarborDockResult first = await manager.HandleAsync(Provision(null, "armada/stage", "msn_a")).ConfigureAwait(false);
                AssertTrue(first.Success, first.Message);
                string stageCommit = await HarborDockGitFixture.CommitFileAsync(first.WorktreePath!, "stage.txt", "one\n", "stage one").ConfigureAwait(false);
                AssertTrue((await manager.HandleAsync(Reclaim(first)).ConfigureAwait(false)).Success, "first dock reclaimed");

                HarborDockResult second = await manager.HandleAsync(Provision(null, "armada/stage", "msn_b")).ConfigureAwait(false);
                AssertTrue(second.Success, second.Message);
                AssertEqual(stageCommit, second.HeadCommit, "the second dock continues the branch");
            }));

            cases.Add(CaseAsync("provision_from_fallback_clone", "Without a checkout the Harbor clones the vessel's URL into its clones folder and docks from that clone", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                HarborDockManager manager = NewManager(git);
                string mainCommit = (await HarborDockGitFixture.ResolveAsync(git.Origin, "refs/heads/main").ConfigureAwait(false))!;

                HarborDockResult result = await manager.HandleAsync(Provision(git.Origin, "armada/cloned", "msn_clone")).ConfigureAwait(false);

                AssertTrue(result.Success, result.Message);
                AssertEqual(HarborRepositorySourceEnum.Clone, result.Source);
                AssertEqual(Path.Combine(git.HarborRepos, "app.git"), result.RepositoryPath);
                AssertEqual("true", await HarborDockGitFixture.GitAsync(result.RepositoryPath!, "rev-parse", "--is-bare-repository").ConfigureAwait(false), "a bare clone");
                AssertEqual(mainCommit, result.HeadCommit);
                AssertTrue(HarborDockSettings.IsSameOrUnder(result.WorktreePath!, git.HarborDocks), "the dock is in the Harbor's docks folder");

                // A second mission fetches the existing clone instead of cloning again.
                string newer = await HarborDockGitFixture.CommitFileAsync(git.Checkout, "newer.txt", "x\n", "newer").ConfigureAwait(false);
                await HarborDockGitFixture.GitAsync(git.Checkout, "push", "origin", "main").ConfigureAwait(false);
                HarborDockResult again = await manager.HandleAsync(Provision(git.Origin, "armada/cloned-2", "msn_clone_2")).ConfigureAwait(false);
                AssertTrue(again.Success, again.Message);
                AssertEqual(newer, again.HeadCommit, "the clone was fetched");
            }));

            cases.Add(CaseAsync("provision_with_unreachable_url_fails_with_reason", "A clone that cannot be made fails the provision with the reason and the setting to change", TestTags.Negative, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                HarborDockManager manager = NewManager(git);

                HarborDockResult result = await manager.HandleAsync(Provision(Path.Combine(git.Root, "missing.git"), "armada/x", "msn_x")).ConfigureAwait(false);

                AssertFalse(result.Success, "nothing to clone");
                AssertContains("Harbor > Settings > Repositories", result.Message ?? String.Empty);
                AssertFalse(Directory.Exists(Path.Combine(git.HarborRepos, "app.git")), "no partial clone is left");
            }));

            cases.Add(CaseAsync("reclaim_removes_and_prunes_worktree", "Reclaiming a dock removes its folder and its registration in the user's repository", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                git.Settings.Repositories.Add(new HarborRepositoryMapping("app", git.Checkout));
                HarborDockManager manager = NewManager(git);
                HarborDockResult dock = await manager.HandleAsync(Provision(null, "armada/reclaim", "msn_r")).ConfigureAwait(false);
                AssertTrue(dock.Success, dock.Message);
                AssertTrue((await HarborDockGitFixture.WorktreesAsync(git.Checkout).ConfigureAwait(false)).Contains(PathCanonicalizer.Canonicalize(dock.WorktreePath!)), "registered");

                HarborDockResult reclaimed = await manager.HandleAsync(Reclaim(dock)).ConfigureAwait(false);

                AssertTrue(reclaimed.Success, reclaimed.Message);
                AssertFalse(Directory.Exists(dock.WorktreePath!), "the dock folder is gone");
                AssertFalse((await HarborDockGitFixture.WorktreesAsync(git.Checkout).ConfigureAwait(false)).Contains(PathCanonicalizer.Canonicalize(dock.WorktreePath!)), "no longer registered");
                AssertTrue(File.Exists(Path.Combine(git.Checkout, "README.md")), "the checkout is untouched");
            }));

            cases.Add(CaseAsync("reclaim_reports_a_worktree_git_still_holds", "A worktree that git has locked stays registered and holds its branch, so its reclaim fails until it is unlocked", TestTags.Negative, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                git.Settings.Repositories.Add(new HarborRepositoryMapping("app", git.Checkout));
                HarborDockManager manager = NewManager(git);
                HarborDockResult dock = await manager.HandleAsync(Provision(null, "armada/held", "msn_held")).ConfigureAwait(false);
                AssertTrue(dock.Success, dock.Message);
                await HarborDockGitFixture.GitAsync(git.Checkout, "worktree", "lock", dock.WorktreePath!).ConfigureAwait(false);

                for (int attempt = 0; attempt < 2; attempt++)
                {
                    HarborDockResult held = await manager.HandleAsync(Reclaim(dock)).ConfigureAwait(false);
                    AssertFalse(held.Success, "git still has it registered");
                    AssertContains(dock.WorktreePath!, held.Message ?? "");
                    AssertContains("registered", held.Message ?? "");
                }

                await HarborDockGitFixture.GitAsync(git.Checkout, "worktree", "unlock", dock.WorktreePath!).ConfigureAwait(false);
                HarborDockResult released = await manager.HandleAsync(Reclaim(dock)).ConfigureAwait(false);
                AssertTrue(released.Success, released.Message);
                AssertFalse((await HarborDockGitFixture.WorktreesAsync(git.Checkout).ConfigureAwait(false)).Contains(PathCanonicalizer.Canonicalize(dock.WorktreePath!)), "no longer registered");
            }));

            cases.Add(CaseAsync("reclaim_refuses_path_outside_docks_folder", "The Harbor never removes a path outside its docks folder", TestTags.Negative, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                HarborDockManager manager = NewManager(git);
                HarborDockRequest request = new HarborDockRequest { RequestId = "r", Operation = HarborDockOperationEnum.Reclaim, VesselName = "app", WorktreePath = git.Checkout, RepositoryPath = git.Checkout };

                HarborDockResult result = await manager.HandleAsync(request).ConfigureAwait(false);

                AssertFalse(result.Success, "refused");
                AssertTrue(Directory.Exists(git.Checkout), "the checkout is still there");
            }));

            cases.Add(CaseAsync("reclaim_refuses_the_docks_folder_itself", "A reclaim never removes the docks folder or a vessel's folder of docks, only one dock", TestTags.Negative, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                git.Settings.Repositories.Add(new HarborRepositoryMapping("app", git.Checkout));
                HarborDockManager manager = NewManager(git);
                HarborDockResult dock = await manager.HandleAsync(Provision(null, "armada/keep", "msn_keep")).ConfigureAwait(false);
                AssertTrue(dock.Success, dock.Message);
                string vesselFolder = Path.GetDirectoryName(dock.WorktreePath!)!;
                foreach (string path in new[] { git.Settings.DocksDirectory, vesselFolder, Path.Combine(git.Settings.DocksDirectory, HarborScratchDirectories.FolderName) })
                {
                    Directory.CreateDirectory(path);
                    HarborDockResult result = await manager.HandleAsync(new HarborDockRequest { RequestId = Guid.NewGuid().ToString("N"), Operation = HarborDockOperationEnum.Reclaim, VesselName = "app", WorktreePath = path, RepositoryPath = git.Checkout }).ConfigureAwait(false);
                    AssertFalse(result.Success, "refused: " + path);
                    AssertTrue(Directory.Exists(dock.WorktreePath!), "the dock survives a reclaim of " + path);
                }
            }));

            cases.Add(CaseAsync("ref_writing_git_runs_under_the_clone_lock", "Every git command of the dock manager that writes shared refs (fetch, worktree add, remove, prune) holds the clone's SharedCloneLock", TestTags.Reliability, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                git.Settings.Repositories.Add(new HarborRepositoryMapping("app", git.Checkout));
                SharedCloneLock cloneLock = new SharedCloneLock();
                CloneLockRecordingExecutor recorder = new CloneLockRecordingExecutor(cloneLock);
                LoggingModule logging = LocalLogging.Create();
                HarborDockManager manager = new HarborDockManager(() => git.Settings, logging, recorder) { CloneLock = cloneLock };

                HarborDockResult dock = await manager.HandleAsync(Provision("https://github.com/example/app.git", "armada/locked", "msn_locked")).ConfigureAwait(false);
                AssertTrue(dock.Success, dock.Message);
                HarborDockResult reclaim = await manager.HandleAsync(new HarborDockRequest { RequestId = "rl", Operation = HarborDockOperationEnum.Reclaim, VesselName = "app", WorktreePath = dock.WorktreePath, RepositoryPath = git.Checkout }).ConfigureAwait(false);
                AssertTrue(reclaim.Success, reclaim.Message);

                AssertTrue(recorder.Writes.Count >= 3, "fetch, worktree add and worktree remove ran: " + String.Join(" | ", recorder.Writes));
                AssertEqual(0, recorder.Unlocked.Count, "ran without the clone lock: " + String.Join(" | ", recorder.Unlocked));
                AssertFalse(cloneLock.IsHeld(Path.Combine(git.Checkout, ".git")), "released afterwards");
            }));

            cases.Add(CaseAsync("file_requests_stay_inside_docks_folder", "Dock files can be written, read, and excluded from git; paths outside the docks folder are refused", TestTags.Positive, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                git.Settings.Repositories.Add(new HarborRepositoryMapping("app", git.Checkout));
                HarborDockManager manager = NewManager(git);
                HarborDockResult dock = await manager.HandleAsync(Provision(null, "armada/files", "msn_f")).ConfigureAwait(false);
                string file = Path.Combine(dock.WorktreePath!, ".armada", "playbooks", "p.md");

                HarborFileResult write = await manager.HandleFileAsync(new HarborFileRequest { RequestId = "w", Operation = HarborFileOperationEnum.Write, Path = file, Content = "play\n" }).ConfigureAwait(false);
                HarborFileResult read = await manager.HandleFileAsync(new HarborFileRequest { RequestId = "r", Operation = HarborFileOperationEnum.Read, Path = file }).ConfigureAwait(false);
                HarborFileResult stat = await manager.HandleFileAsync(new HarborFileRequest { RequestId = "s", Operation = HarborFileOperationEnum.Stat, Path = dock.WorktreePath! }).ConfigureAwait(false);
                HarborFileResult missing = await manager.HandleFileAsync(new HarborFileRequest { RequestId = "m", Operation = HarborFileOperationEnum.Read, Path = Path.Combine(dock.WorktreePath!, "nope.md") }).ConfigureAwait(false);
                HarborFileResult exclude = await manager.HandleFileAsync(new HarborFileRequest { RequestId = "e", Operation = HarborFileOperationEnum.AddGitExclude, Path = dock.WorktreePath!, Content = "CLAUDE.md" }).ConfigureAwait(false);
                HarborFileResult outside = await manager.HandleFileAsync(new HarborFileRequest { RequestId = "o", Operation = HarborFileOperationEnum.Write, Path = Path.Combine(git.Checkout, "evil.txt"), Content = "x" }).ConfigureAwait(false);

                AssertTrue(write.Success, write.Message);
                AssertTrue(read.Success && read.Exists, read.Message);
                AssertEqual("play\n", read.Content);
                AssertTrue(stat.Exists && stat.IsDirectory, "the dock is a directory");
                AssertTrue(missing.Success && !missing.Exists, "a missing file reads as not there");
                AssertTrue(exclude.Success, exclude.Message);
                string excludeFile = await File.ReadAllTextAsync(Path.Combine(git.Checkout, ".git", "info", "exclude")).ConfigureAwait(false);
                AssertTrue(new List<string>(excludeFile.Split('\n')).Contains("CLAUDE.md"), "the exclude entry is in the repository's shared exclude file");
                AssertFalse(outside.Success, "a path outside the docks folder is refused");
                AssertFalse(File.Exists(Path.Combine(git.Checkout, "evil.txt")), "nothing was written into the checkout");
            }));

            cases.Add(CaseAsync("settings_validation_reports_each_problem", "Repository settings are validated: relative paths, missing or non-git checkouts, duplicates, and a docks folder inside a checkout", TestTags.Negative, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                AssertEqual(0, git.Settings.Validate().Count, "the defaults are valid");

                HarborDockSettings bad = git.Settings.Clone();
                bad.DocksDirectory = Path.Combine(git.Checkout, "docks");
                bad.Repositories.Add(new HarborRepositoryMapping("app", git.Checkout));
                bad.Repositories.Add(new HarborRepositoryMapping("APP", git.Checkout));
                bad.Repositories.Add(new HarborRepositoryMapping("plain", git.CodeRoot));
                bad.Repositories.Add(new HarborRepositoryMapping("", git.Checkout));
                bad.Repositories.Add(new HarborRepositoryMapping("rel", "relative/path"));
                bad.RepositoryRoots.Add(Path.Combine(git.Root, "no-such-root"));

                List<string> errors = bad.Validate();
                AssertEqual(7, errors.Count, "one message per problem: " + String.Join(" | ", errors));
            }));

            cases.Add(CaseAsync("parallel_provision_and_reclaim_pairs", "50 docks of one repository are made while 50 others are removed, and none of it fails", TestTags.Reliability, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                git.Settings.Repositories.Add(new HarborRepositoryMapping("app", git.Checkout));
                HarborDockManager manager = NewManager(git);
                List<HarborDockResult> old = new List<HarborDockResult>();
                for (int i = 0; i < 50; i++)
                {
                    HarborDockResult made = new HarborDockResult { RepositoryPath = git.Checkout, WorktreePath = Path.Combine(git.Settings.DocksDirectory, "app", "old_" + i) };
                    await HarborDockGitFixture.GitAsync(git.Checkout, "worktree", "add", "-b", "armada/pair/" + i, made.WorktreePath, "main").ConfigureAwait(false);
                    old.Add(made);
                }

                // Each pair hands one branch on: the old dock goes, and the new one takes the branch as soon as it is gone.
                List<Task<HarborDockResult>> removals = new List<Task<HarborDockResult>>();
                List<Task<HarborDockResult>> created = new List<Task<HarborDockResult>>();
                for (int i = 0; i < 50; i++)
                {
                    int pair = i;
                    Task<HarborDockResult> removal = Task.Run(() => manager.HandleAsync(Reclaim(old[pair])));
                    removals.Add(removal);
                    created.Add(Task.Run(async () =>
                    {
                        await removal.ConfigureAwait(false);
                        return await manager.HandleAsync(Provision(git.Origin, "armada/pair/" + pair, "next_" + pair)).ConfigureAwait(false);
                    }));
                }

                foreach (HarborDockResult result in await Task.WhenAll(removals).ConfigureAwait(false)) AssertTrue(result.Success, "reclaim: " + result.Message);
                foreach (HarborDockResult result in await Task.WhenAll(created).ConfigureAwait(false)) AssertTrue(result.Success, "provision: " + result.Message);
            }));

            foreach (bool namesRepository in new[] { true, false })
            {
                cases.Add(CaseAsync("reclaim_waits_for_the_repository_lock" + (namesRepository ? "" : "_found_from_worktree"), "A reclaim does not touch the repository while a dock is being made in it" + (namesRepository ? "" : ", also when the request does not name the repository"), TestTags.Reliability, async () =>
                {
                    using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                    git.Settings.Repositories.Add(new HarborRepositoryMapping("app", git.Checkout));
                    BlockingCommands commands = new BlockingCommands();
                    HarborDockManager manager = new HarborDockManager(() => git.Settings, LocalLogging.Create(), commands);
                    HarborDockResult old = await manager.HandleAsync(Provision(git.Origin, "armada/old", "old")).ConfigureAwait(false);
                    AssertTrue(old.Success, old.Message);

                    // The fetch of the next dock stands still. It holds the repository's lock, and not the one of its git process.
                    commands.BlockOn = "remote";
                    Task<HarborDockResult> making = manager.HandleAsync(Provision(git.Origin, "armada/new", "new"));
                    await commands.Blocked.Task.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false);
                    HarborDockRequest request = Reclaim(old);
                    if (!namesRepository) request.RepositoryPath = null;
                    Task<HarborDockResult> removing = manager.HandleAsync(request);
                    await Task.WhenAny(removing, Task.Delay(1500)).ConfigureAwait(false);
                    AssertFalse(removing.IsCompleted, "the reclaim waits");
                    AssertEqual("armada/old", await HarborDockGitFixture.GitAsync(old.WorktreePath!, "branch", "--show-current").ConfigureAwait(false), "and has neither detached nor removed the worktree");
                    commands.Release.SetResult();
                    AssertTrue((await making.ConfigureAwait(false)).Success, "the dock is made");
                    HarborDockResult removed = await removing.ConfigureAwait(false);
                    AssertTrue(removed.Success, removed.Message);
                }));
            }

            cases.Add(CaseAsync("reclaim_frees_the_branch_before_the_folder", "A worktree that cannot be removed gives its branch back, and keeps its files as they are", TestTags.Reliability, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                git.Settings.Repositories.Add(new HarborRepositoryMapping("app", git.Checkout));
                HarborDockManager manager = NewManager(git);
                HarborDockResult dock = await manager.HandleAsync(Provision(git.Origin, "armada/locked", "msn_locked")).ConfigureAwait(false);
                string commit = await HarborDockGitFixture.CommitFileAsync(dock.WorktreePath!, "a.txt", "a\n", "A").ConfigureAwait(false);
                await HarborDockGitFixture.GitAsync(git.Checkout, "worktree", "lock", dock.WorktreePath!).ConfigureAwait(false);
                AssertFalse((await manager.HandleAsync(Reclaim(dock)).ConfigureAwait(false)).Success, "git keeps a locked worktree");

                HarborDockResult next = await manager.HandleAsync(Provision(git.Origin, "armada/locked", "msn_next")).ConfigureAwait(false);
                AssertTrue(next.Success, "the branch is free: " + next.Message);
                AssertEqual(commit, next.HeadCommit, "with its commits");
                AssertEqual("main", await HarborDockGitFixture.GitAsync(git.Checkout, "branch", "--show-current").ConfigureAwait(false), "the person's checkout stays on its branch");
            }));

            cases.Add(CaseAsync("reclaim_never_detaches_a_surrounding_repository", "A dock folder that is no worktree any more, inside another repository, leaves that repository on its branch", TestTags.Negative, async () =>
            {
                using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                Directory.CreateDirectory(git.HarborDocks);
                await HarborDockGitFixture.GitAsync(git.HarborDocks, "init", "--initial-branch=main").ConfigureAwait(false);
                string folder = Path.Combine(git.HarborDocks, "app", "msn_plain");
                Directory.CreateDirectory(folder);
                await File.WriteAllTextAsync(Path.Combine(folder, "left.txt"), "left\n").ConfigureAwait(false);
                HarborDockResult result = await NewManager(git).HandleAsync(Reclaim(new HarborDockResult { WorktreePath = folder })).ConfigureAwait(false);
                AssertTrue(result.Success, result.Message);
                AssertEqual("main", await HarborDockGitFixture.GitAsync(git.HarborDocks, "branch", "--show-current").ConfigureAwait(false));
            }));

            foreach (bool mapped in new[] { true, false })
            {
                cases.Add(CaseAsync("held_branch_names_holder_" + (mapped ? "checkout" : "clone"), "A branch held elsewhere is refused with the holder's path relative to the docks folder, from a " + (mapped ? "checkout" : "clone"), TestTags.Negative, async () =>
                {
                    using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                    if (mapped) git.Settings.Repositories.Add(new HarborRepositoryMapping("app", git.Checkout));
                    HarborDockManager manager = NewManager(git);
                    HarborDockResult holder = await manager.HandleAsync(Provision(git.Origin, "armada/held", "msn_holder")).ConfigureAwait(false);
                    AssertTrue(holder.Success, holder.Message);
                    HarborDockResult refused = await manager.HandleAsync(Provision(git.Origin, "armada/held", "msn_second")).ConfigureAwait(false);
                    AssertFalse(refused.Success);
                    AssertContains("is already used by worktree at 'app/msn_holder'", refused.Message ?? "");
                    AssertFalse((refused.Message ?? "").Contains(git.Root, StringComparison.Ordinal), "no absolute path: " + refused.Message);
                    AssertEqual("armada/held", await HarborDockGitFixture.GitAsync(holder.WorktreePath!, "branch", "--show-current").ConfigureAwait(false), "the holder is not touched");
                }));
            }

            foreach (bool mapped in new[] { true, false })
            {
                cases.Add(CaseAsync("failed_checkout_holds_no_branch_" + (mapped ? "checkout" : "clone"), "A dock whose checkout hook fails after git made the worktree leaves no holder of an existing branch, from a " + (mapped ? "checkout" : "clone"), TestTags.Negative, async () =>
                {
                    using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
                    if (mapped) git.Settings.Repositories.Add(new HarborRepositoryMapping("app", git.Checkout));
                    HarborDockManager manager = NewManager(git);
                    HarborDockResult first = await manager.HandleAsync(Provision(git.Origin, "armada/hook", "msn_first")).ConfigureAwait(false);
                    AssertTrue(first.Success, first.Message);
                    string commit = await HarborDockGitFixture.CommitFileAsync(first.WorktreePath!, "a.txt", "a\n", "A").ConfigureAwait(false);
                    AssertTrue((await manager.HandleAsync(Reclaim(first)).ConfigureAwait(false)).Success);

                    string hooks = Path.Combine(git.Root, "hooks");
                    Directory.CreateDirectory(hooks);
                    string hook = Path.Combine(hooks, "post-checkout");
                    string ran = Path.Combine(git.Root, "hook-ran");
                    await File.WriteAllTextAsync(hook, "#!/bin/sh\n: > '" + ran.Replace('\\', '/') + "'\nexit 1\n").ConfigureAwait(false);
                    if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(hook, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                    await HarborDockGitFixture.GitAsync(first.RepositoryPath!, "config", "core.hooksPath", hooks).ConfigureAwait(false);
                    HarborDockResult failed = await manager.HandleAsync(Provision(git.Origin, "armada/hook", "msn_second")).ConfigureAwait(false);
                    AssertFalse(failed.Success, "the hook fails the request");
                    AssertTrue(File.Exists(ran), "after git made the worktree");
                    AssertFalse((failed.Message ?? "").Contains("already used", StringComparison.Ordinal), "and it is no held branch: " + failed.Message);
                    AssertFalse((await HarborDockGitFixture.GitAsync(first.RepositoryPath!, "worktree", "list", "--porcelain").ConfigureAwait(false)).Contains("armada/hook", StringComparison.Ordinal), "no registration is left");

                    await HarborDockGitFixture.GitAsync(first.RepositoryPath!, "config", "--unset", "core.hooksPath").ConfigureAwait(false);
                    HarborDockResult next = await manager.HandleAsync(Provision(git.Origin, "armada/hook", "msn_third")).ConfigureAwait(false);
                    AssertTrue(next.Success, "the next request gets the branch: " + next.Message);
                    AssertEqual(commit, next.HeadCommit, "with its commits");
                }));
            }

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Harbor Dock Manager", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static HarborDockManager NewManager(HarborDockGitFixture git)
        {
            LoggingModule logging = LocalLogging.Create();
            return new HarborDockManager(() => git.Settings, logging);
        }

        private static HarborDockRequest Request(HarborDockOperationEnum operation, string? repoUrl)
        {
            return new HarborDockRequest
            {
                RequestId = Guid.NewGuid().ToString("N"),
                Operation = operation,
                VesselId = "vsl_app",
                VesselName = "app",
                RepoUrl = repoUrl,
                DefaultBranch = "main"
            };
        }

        private static HarborDockRequest Provision(string? repoUrl, string branch, string dockName)
        {
            HarborDockRequest request = Request(HarborDockOperationEnum.Provision, repoUrl);
            request.BranchName = branch;
            request.DockName = dockName;
            return request;
        }

        private static HarborDockRequest Reclaim(HarborDockResult dock)
        {
            return new HarborDockRequest
            {
                RequestId = Guid.NewGuid().ToString("N"),
                Operation = HarborDockOperationEnum.Reclaim,
                VesselName = "app",
                WorktreePath = dock.WorktreePath,
                RepositoryPath = dock.RepositoryPath
            };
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

        /// <summary>Runs commands on this machine, and makes the first one with the given git subcommand stand still.</summary>
        private sealed class BlockingCommands : IHostCommandExecutor
        {
            internal string? BlockOn { get; set; } = null;
            internal TaskCompletionSource Blocked { get; } = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            internal TaskCompletionSource Release { get; } = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            private readonly LocalHostCommandExecutor _Inner = new LocalHostCommandExecutor();
            private int _Used = 0;

            public async Task<HostCommandResult> RunAsync(HostCommandRequest request, CancellationToken token = default)
            {
                if (BlockOn != null && request.Arguments.Count > 0 && request.Arguments[0] == BlockOn && Interlocked.Exchange(ref _Used, 1) == 0)
                {
                    Blocked.SetResult();
                    await Release.Task.ConfigureAwait(false);
                }

                return await _Inner.RunAsync(request, token).ConfigureAwait(false);
            }
        }

        #endregion
    }
}
