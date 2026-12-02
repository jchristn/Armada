namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Globalization;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services;
    using SyslogLogging;

    /// <summary>
    /// Real-git fixture: a bare origin with a main branch, one shared Armada clone of it (as DockService keeps for every
    /// vessel with that repository URL), and several docks (worktrees) on that clone, each on its own branch, all created
    /// with the real <see cref="GitService"/>. Every GitService the fixture hands out shares one
    /// <see cref="SharedCloneLock"/>, so suites running in parallel do not wait on each other's clones.
    /// </summary>
    public sealed class SharedCloneGitFixture
    {
        #region Public-Members

        /// <summary>
        /// Root temp directory.
        /// </summary>
        public string RootDir { get; }

        /// <summary>
        /// The bare origin repository (stands in for GitHub).
        /// </summary>
        public string OriginPath { get; }

        /// <summary>
        /// The shared bare clone every dock is a worktree of.
        /// </summary>
        public string ClonePath { get; }

        /// <summary>
        /// The shared clone's path as git reports it (absolute, symlinks resolved): the key GitService locks it under.
        /// </summary>
        public string CanonicalClonePath { get; private set; } = String.Empty;

        /// <summary>
        /// Dock (worktree) paths, one per vessel.
        /// </summary>
        public IReadOnlyList<string> DockPaths
        {
            get { return _DockPaths; }
        }

        /// <summary>
        /// Branch checked out in each dock, in the order of <see cref="DockPaths"/>.
        /// </summary>
        public IReadOnlyList<string> DockBranches
        {
            get { return _DockBranches; }
        }

        /// <summary>
        /// The lock every GitService from <see cref="CreateGitService"/> shares.
        /// </summary>
        public SharedCloneLock CloneLock { get; } = new SharedCloneLock();

        #endregion

        #region Private-Members

        private readonly List<string> _DockPaths = new List<string>();
        private readonly List<string> _DockBranches = new List<string>();

        #endregion

        #region Constructors-and-Factories

        private SharedCloneGitFixture(string rootDir)
        {
            RootDir = rootDir;
            OriginPath = Path.Combine(rootDir, "origin.git");
            ClonePath = Path.Combine(rootDir, "armada-clone.git");
        }

        /// <summary>
        /// Create the origin, the shared clone and the docks.
        /// </summary>
        /// <param name="docks">Number of docks (vessels) on the clone, 1 to 16.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The fixture.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when docks is outside 1 to 16.</exception>
        public static async Task<SharedCloneGitFixture> CreateAsync(int docks, CancellationToken token = default)
        {
            if (docks < 1 || docks > 16) throw new ArgumentOutOfRangeException(nameof(docks), docks, "docks must be between 1 and 16.");

            SharedCloneGitFixture fixture = new SharedCloneGitFixture(TestTemp.NewDirectory("shared-clone"));
            string seed = Path.Combine(fixture.RootDir, "seed");
            Directory.CreateDirectory(seed);
            await RunGitAsync(seed, token, "init", "-q", "-b", "main").ConfigureAwait(false);
            await File.WriteAllTextAsync(Path.Combine(seed, "README.md"), "seed\n", token).ConfigureAwait(false);
            await RunGitAsync(seed, token, "add", "-A").ConfigureAwait(false);
            await CommitAsync(seed, "seed", token).ConfigureAwait(false);
            await RunGitAsync(fixture.RootDir, token, "clone", "-q", "--bare", seed, fixture.OriginPath).ConfigureAwait(false);

            GitService git = fixture.CreateGitService();
            await git.CloneBareAsync(fixture.OriginPath, fixture.ClonePath, token).ConfigureAwait(false);
            fixture.CanonicalClonePath = (await RunGitAsync(fixture.ClonePath, token, "rev-parse", "--path-format=absolute", "--git-common-dir").ConfigureAwait(false)).Trim();
            for (int i = 0; i < docks; i++)
            {
                string branch = "armada/vessel-" + i.ToString(CultureInfo.InvariantCulture);
                string dock = Path.Combine(fixture.RootDir, "dock-" + i.ToString(CultureInfo.InvariantCulture));
                await git.CreateWorktreeAsync(fixture.ClonePath, dock, branch, "main", token).ConfigureAwait(false);
                fixture._DockPaths.Add(dock);
                fixture._DockBranches.Add(branch);
            }

            return fixture;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// A real GitService on this machine that uses the fixture's lock.
        /// </summary>
        /// <returns>The service.</returns>
        public GitService CreateGitService()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            GitService git = new GitService(logging);
            git.CloneLock = CloneLock;
            return git;
        }

        /// <summary>
        /// Write a file in a dock and commit it.
        /// </summary>
        /// <param name="dockIndex">Dock index.</param>
        /// <param name="file">Repository-relative file name.</param>
        /// <param name="content">File content.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The new commit hash.</returns>
        public async Task<string> CommitInDockAsync(int dockIndex, string file, string content, CancellationToken token = default)
        {
            string dock = _DockPaths[dockIndex];
            await File.WriteAllTextAsync(Path.Combine(dock, file), content, token).ConfigureAwait(false);
            await RunGitAsync(dock, token, "add", "-A").ConfigureAwait(false);
            await CommitAsync(dock, file, token).ConfigureAwait(false);
            return (await RunGitAsync(dock, token, "rev-parse", "HEAD").ConfigureAwait(false)).Trim();
        }

        /// <summary>
        /// Commit directly on origin's branch from an author clone (one per branch, kept between calls), as a person or
        /// another tool pushing to the remote.
        /// </summary>
        /// <param name="branch">Origin branch.</param>
        /// <param name="file">File name.</param>
        /// <param name="content">File content.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The new commit hash.</returns>
        public async Task<string> PushToOriginAsync(string branch, string file, string content, CancellationToken token = default)
        {
            string scratch = Path.Combine(RootDir, "author-" + branch.Replace('/', '-'));
            if (!Directory.Exists(scratch))
                await RunGitAsync(RootDir, token, "clone", "-q", "--branch", branch, OriginPath, scratch).ConfigureAwait(false);
            else
                await RunGitAsync(scratch, token, "pull", "-q", "--ff-only", "origin", branch).ConfigureAwait(false);
            await File.WriteAllTextAsync(Path.Combine(scratch, file), content, token).ConfigureAwait(false);
            await RunGitAsync(scratch, token, "add", "-A").ConfigureAwait(false);
            await CommitAsync(scratch, file, token).ConfigureAwait(false);
            await RunGitAsync(scratch, token, "push", "-q", "origin", branch).ConfigureAwait(false);
            return (await RunGitAsync(scratch, token, "rev-parse", "HEAD").ConfigureAwait(false)).Trim();
        }

        /// <summary>
        /// Make every ref transaction in the shared clone that updates a remote-tracking ref hold its ref locks for
        /// <paramref name="hold"/> before committing (a reference-transaction hook), as a slow disk or a remote's
        /// latency does in production. git retries a busy ref lock for only 100 ms, so two unsynchronized writers of
        /// one ref then fail with "cannot lock ref" every time; with the clone lock they wait for each other.
        /// </summary>
        /// <param name="hold">How long to hold, 1 ms to 5 seconds.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when hold is outside 1 ms to 5 seconds.</exception>
        public void SlowRemoteRefTransactions(TimeSpan hold)
        {
            if (hold < TimeSpan.FromMilliseconds(1) || hold > TimeSpan.FromSeconds(5)) throw new ArgumentOutOfRangeException(nameof(hold), hold, "hold must be between 1 ms and 5 seconds.");
            string hooks = Path.Combine(ClonePath, "hooks");
            Directory.CreateDirectory(hooks);
            string hook = Path.Combine(hooks, "reference-transaction");
            string seconds = hold.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture);
            string script = "#!/bin/sh\nif [ \"$1\" = prepared ]; then\n  if grep -q \" refs/remotes/\"; then sleep " + seconds + "; fi\nelse\n  cat >/dev/null\nfi\nexit 0\n";
            File.WriteAllText(hook, script);
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(hook, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute);
        }

        /// <summary>
        /// Commit once on origin's main from the main author clone and push that commit to main and to
        /// <paramref name="extraBranches"/> other branches (spare-0, spare-1, ...) in one push, so the next fetch of the
        /// shared clone has many remote-tracking refs to update at once.
        /// </summary>
        /// <param name="label">Distinguishes the commit.</param>
        /// <param name="extraBranches">Number of extra branches to move, 0 to 64.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The new commit hash.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when extraBranches is outside 0 to 64.</exception>
        public async Task<string> AdvanceOriginBranchesAsync(string label, int extraBranches, CancellationToken token = default)
        {
            if (extraBranches < 0 || extraBranches > 64) throw new ArgumentOutOfRangeException(nameof(extraBranches), extraBranches, "extraBranches must be between 0 and 64.");
            string commit = await PushToOriginAsync("main", "origin-" + label + ".txt", label + "\n", token).ConfigureAwait(false);
            if (extraBranches == 0) return commit;
            List<string> args = new List<string> { "push", "-q", "-f", "origin" };
            for (int i = 0; i < extraBranches; i++) args.Add(commit + ":refs/heads/spare-" + i.ToString(CultureInfo.InvariantCulture));
            await RunGitAsync(Path.Combine(RootDir, "author-main"), token, args.ToArray()).ConfigureAwait(false);
            return commit;
        }

        /// <summary>
        /// Run git in a directory with a fixed identity and no signing; throws on a non-zero exit.
        /// </summary>
        /// <param name="workingDirectory">Working directory.</param>
        /// <param name="token">Cancellation token.</param>
        /// <param name="args">Git arguments.</param>
        /// <returns>Standard output.</returns>
        /// <exception cref="InvalidOperationException">Thrown when git exits non-zero.</exception>
        public static async Task<string> RunGitAsync(string workingDirectory, CancellationToken token, params string[] args)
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
            startInfo.Environment["LC_ALL"] = "C";
            foreach (string arg in args) startInfo.ArgumentList.Add(arg);

            using Process process = new Process { StartInfo = startInfo };
            process.Start();
            Task<string> stdout = process.StandardOutput.ReadToEndAsync(token);
            Task<string> stderr = process.StandardError.ReadToEndAsync(token);
            await process.WaitForExitAsync(token).ConfigureAwait(false);
            string output = await stdout.ConfigureAwait(false);
            string error = await stderr.ConfigureAwait(false);
            if (process.ExitCode != 0)
                throw new InvalidOperationException("git " + String.Join(" ", args) + " failed (exit " + process.ExitCode + ") in " + workingDirectory + ": " + error.Trim());
            return output;
        }

        #endregion

        #region Private-Methods

        private static Task<string> CommitAsync(string repo, string message, CancellationToken token)
        {
            return RunGitAsync(repo, token, "-c", "user.email=armada-test@example.invalid", "-c", "user.name=Armada Test",
                "-c", "commit.gpgsign=false", "commit", "-q", "-m", message);
        }

        #endregion
    }
}
