namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;

    /// <summary>
    /// What a release does with git (AG-8.10): reads what changed since the last tag, builds on a branch of its own, and pushes a
    /// tag once. Commands that write refs of the shared clone run under its lock.
    /// </summary>
    public sealed class ReleaseGit
    {
        /// <summary>
        /// What a hosted Admiral says to a release.
        /// </summary>
        public const string HostedRefusal = "This Admiral is hosted and builds nothing itself. A release that a Harbor builds and publishes is not available yet. Release this repository outside Armada until it is.";

        #region Public-Members

        /// <summary>
        /// Most changes that are read for one release.
        /// </summary>
        public const int MaxChanges = 2000;

        #endregion

        #region Private-Members

        private const int _TimeoutMs = 300000;
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly IGitService _Git;
        private readonly IHostCommandExecutor _Commands;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="git">Git.</param>
        /// <param name="commands">Runs commands on the Admiral's host.</param>
        public ReleaseGit(DatabaseDriver database, ArmadaSettings settings, IGitService git, IHostCommandExecutor commands)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Git = git ?? throw new ArgumentNullException(nameof(git));
            _Commands = commands ?? throw new ArgumentNullException(nameof(commands));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The Admiral's clone of a vessel, made when it is missing, with the newest refs.
        /// </summary>
        /// <param name="vessel">Vessel.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Path of the clone.</returns>
        /// <exception cref="ReleaseBlockedException">Thrown when this Admiral may not hold one.</exception>
        public async Task<string> RefreshAsync(Vessel vessel, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(vessel);
            if (_Settings.HostedMode) throw new ReleaseBlockedException(ReleaseConditionEnum.PublishingHost, HostedRefusal);
            string clone = vessel.LocalPath ?? Path.Combine(_Settings.ReposDirectory, vessel.Name + ".git");
            if (!await _Git.IsRepositoryAsync(clone, token).ConfigureAwait(false))
            {
                if (String.IsNullOrEmpty(vessel.RepoUrl)) throw new ReleaseBlockedException(ReleaseConditionEnum.PublishingHost, "Vessel " + vessel.Name + " has no remote and no clone to release from.");
                await _Git.CloneBareAsync(vessel.RepoUrl, clone, token).ConfigureAwait(false);
                vessel.LocalPath = clone;
                await _Database.Vessels.UpdateAsync(vessel, token).ConfigureAwait(false);
            }

            await _Git.FetchAsync(clone, token).ConfigureAwait(false);
            using (await SharedCloneLock.Default.AcquireAsync(clone, "fetch tags", token).ConfigureAwait(false))
                await RunAsync(clone, token, false, "fetch", "--quiet", "--tags", "--force", "origin").ConfigureAwait(false);
            return clone;
        }

        /// <summary>
        /// The commit a release of the vessel would be made from: the newest of its default branch.
        /// </summary>
        /// <param name="clone">Clone.</param>
        /// <param name="vessel">Vessel.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The commit.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the branch does not exist.</exception>
        public async Task<string> TipAsync(string clone, Vessel vessel, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(vessel);
            HostCommandResult remote = await ExecuteAsync(clone, token, "rev-parse", "--verify", "--quiet", "refs/remotes/origin/" + vessel.DefaultBranch + "^{commit}").ConfigureAwait(false);
            if (remote.Success) return remote.StandardOutput.Trim();
            return await _Git.ResolveBranchTipAsync(clone, vessel.DefaultBranch, token).ConfigureAwait(false)
                ?? throw new InvalidOperationException("Vessel " + vessel.Name + " has no branch " + vessel.DefaultBranch + ".");
        }

        /// <summary>
        /// The newest released version that a commit contains.
        /// </summary>
        /// <param name="clone">Clone.</param>
        /// <param name="commit">Commit.</param>
        /// <param name="tagPattern">Pattern of the tags, such as <c>v{version}</c>.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The tag, or null when nothing was released yet.</returns>
        public async Task<string?> LastTagAsync(string clone, string commit, string tagPattern, CancellationToken token = default)
        {
            string output = await RunAsync(clone, token, true, "tag", "--merged", commit).ConfigureAwait(false);
            string? best = null;
            ReleaseVersion? newest = null;
            foreach (string tag in output.Split('\n').Select(t => t.Trim()).Where(t => t.Length > 0))
            {
                if (VersionOfTag(tag, tagPattern) is not ReleaseVersion version || newest != null && version.CompareTo(newest) <= 0) continue;
                newest = version;
                best = tag;
            }

            return best;
        }

        /// <summary>
        /// The version a tag names.
        /// </summary>
        /// <param name="tag">Tag.</param>
        /// <param name="tagPattern">Pattern.</param>
        /// <returns>The version, or null when the tag is not of the pattern.</returns>
        public static ReleaseVersion? VersionOfTag(string tag, string tagPattern)
        {
            int at = tagPattern.IndexOf("{version}", StringComparison.Ordinal);
            if (at < 0) return null;
            string before = tagPattern.Substring(0, at);
            string after = tagPattern.Substring(at + "{version}".Length);
            if (tag.Length <= before.Length + after.Length || !tag.StartsWith(before, StringComparison.Ordinal) || !tag.EndsWith(after, StringComparison.Ordinal)) return null;
            return ReleaseVersion.TryParse(tag.Substring(before.Length, tag.Length - before.Length - after.Length), out ReleaseVersion? version) ? version : null;
        }

        /// <summary>
        /// The changes between a tag and a commit, newest first.
        /// </summary>
        /// <param name="clone">Clone.</param>
        /// <param name="tag">Tag of the last release, or null for everything.</param>
        /// <param name="commit">Commit.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The changes.</returns>
        public async Task<List<ReleaseChange>> ChangesAsync(string clone, string? tag, string commit, CancellationToken token = default)
        {
            string output = await RunAsync(clone, token, true, "log", "--no-merges", "--max-count=" + MaxChanges, "--format=%H%x1f%s%x1f%b%x1e", tag == null ? commit : "refs/tags/" + tag + ".." + commit).ConfigureAwait(false);
            List<ReleaseChange> changes = new List<ReleaseChange>();
            foreach (string record in output.Split('\x1e'))
            {
                string[] fields = record.Trim('\n', '\r').Split('\x1f');
                if (fields.Length < 3 || fields[0].Length == 0) continue;
                changes.Add(new ReleaseChange { CommitHash = fields[0], Subject = fields[1], Kind = ReleaseVersionAdvisor.KindOf(fields[1], fields[2]) });
            }

            return changes;
        }

        /// <summary>
        /// The commits between a tag and a commit, merges included, newest first. At most <see cref="MaxChanges"/>.
        /// </summary>
        /// <param name="clone">Clone.</param>
        /// <param name="tag">Tag of the last release, or null for everything.</param>
        /// <param name="commit">Commit.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Their hashes.</returns>
        public async Task<List<string>> CommitsAsync(string clone, string? tag, string commit, CancellationToken token = default)
        {
            string output = await RunAsync(clone, token, true, "rev-list", "--max-count=" + MaxChanges, tag == null ? commit : "refs/tags/" + tag + ".." + commit).ConfigureAwait(false);
            return output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        }

        /// <summary>
        /// Read a file at a commit.
        /// </summary>
        /// <param name="clone">Clone.</param>
        /// <param name="commit">Commit.</param>
        /// <param name="path">Path.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The text, or null when the commit has no such file.</returns>
        public async Task<string?> ReadFileAsync(string clone, string commit, string path, CancellationToken token = default)
        {
            HostCommandResult result = await ExecuteAsync(clone, token, "show", commit + ":" + path).ConfigureAwait(false);
            return result.Success ? result.StandardOutput : null;
        }

        /// <summary>
        /// The files of a commit.
        /// </summary>
        /// <param name="clone">Clone.</param>
        /// <param name="commit">Commit.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Their paths.</returns>
        public async Task<List<string>> ListFilesAsync(string clone, string commit, CancellationToken token = default)
        {
            string output = await RunAsync(clone, token, true, "ls-tree", "-r", "--name-only", "-z", commit).ConfigureAwait(false);
            return output.Split('\0', StringSplitOptions.RemoveEmptyEntries).ToList();
        }

        /// <summary>
        /// Check a commit out on the branch of a release, in an empty directory of its own. Whatever an earlier attempt left is removed.
        /// </summary>
        /// <param name="clone">Clone.</param>
        /// <param name="directory">Directory.</param>
        /// <param name="branch">Branch.</param>
        /// <param name="commit">Commit.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        public async Task CheckoutAsync(string clone, string directory, string branch, string commit, CancellationToken token = default)
        {
            await RemoveAsync(clone, directory, token).ConfigureAwait(false);
            Directory.CreateDirectory(Path.GetDirectoryName(directory)!);
            using (await SharedCloneLock.Default.AcquireAsync(clone, "release worktree", token).ConfigureAwait(false))
                await RunAsync(clone, token, true, "worktree", "add", "--force", "-B", branch, directory, commit).ConfigureAwait(false);
        }

        /// <summary>
        /// Remove the directory of a release. Its branch stays.
        /// </summary>
        /// <param name="clone">Clone.</param>
        /// <param name="directory">Directory.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        public async Task RemoveAsync(string clone, string directory, CancellationToken token = default)
        {
            if (Directory.Exists(directory))
            {
                try { Directory.Delete(directory, true); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    foreach (string file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal);
                    Directory.Delete(directory, true);
                }
            }

            using (await SharedCloneLock.Default.AcquireAsync(clone, "release worktree", token).ConfigureAwait(false))
                await RunAsync(clone, token, false, "worktree", "prune").ConfigureAwait(false);
        }

        /// <summary>
        /// The files a directory changed against its commit, new files included.
        /// </summary>
        /// <param name="directory">Directory.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Their paths.</returns>
        public async Task<List<string>> ChangedFilesAsync(string directory, CancellationToken token = default)
        {
            string output = await RunAsync(directory, token, true, "status", "--porcelain=v1", "-z", "--untracked-files=all", "--no-renames").ConfigureAwait(false);
            return output.Split('\0', StringSplitOptions.RemoveEmptyEntries).Where(l => l.Length > 3).Select(l => l.Substring(3)).ToList();
        }

        /// <summary>
        /// Commit the files of a release. Nothing to commit leaves the commit as it is.
        /// </summary>
        /// <param name="directory">Directory.</param>
        /// <param name="message">Message.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The commit the branch is at.</returns>
        public async Task<string> CommitAsync(string directory, string message, CancellationToken token = default)
        {
            if ((await ChangedFilesAsync(directory, token).ConfigureAwait(false)).Count > 0)
            {
                await RunAsync(directory, token, true, "add", "-A").ConfigureAwait(false);
                await RunAsync(directory, token, true, "-c", "user.name=Armada", "-c", "user.email=armada@localhost", "-c", "commit.gpgsign=false", "commit", "--quiet", "--no-verify", "-m", message).ConfigureAwait(false);
            }

            return (await RunAsync(directory, token, true, "rev-parse", "HEAD").ConfigureAwait(false)).Trim();
        }

        /// <summary>
        /// The commit a tag names on the remote.
        /// </summary>
        /// <param name="clone">Clone.</param>
        /// <param name="tag">Tag.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The commit, or null when the remote has no such tag.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the remote did not answer, which says nothing about the tag.</exception>
        public async Task<string?> RemoteTagAsync(string clone, string tag, CancellationToken token = default)
        {
            string output = await RunAsync(clone, token, true, "ls-remote", "--tags", "origin", "refs/tags/" + tag, "refs/tags/" + tag + "^{}").ConfigureAwait(false);
            string? plain = null;
            foreach (string line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] fields = line.Split('\t');
                if (fields.Length != 2) continue;
                // The peeled line names the commit of an annotated tag.
                if (fields[1].EndsWith("^{}", StringComparison.Ordinal)) return fields[0];
                plain = fields[0];
            }

            return plain;
        }

        /// <summary>
        /// Push a tag that the remote does not have. The remote refuses it when somebody pushed it meanwhile.
        /// </summary>
        /// <param name="clone">Clone.</param>
        /// <param name="tag">Tag.</param>
        /// <param name="commit">Commit.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        public async Task PushTagAsync(string clone, string tag, string commit, CancellationToken token = default)
        {
            await RunAsync(clone, token, true, "push", "--quiet", "origin", commit + ":refs/tags/" + tag).ConfigureAwait(false);
            using (await SharedCloneLock.Default.AcquireAsync(clone, "release tag", token).ConfigureAwait(false))
                await RunAsync(clone, token, false, "update-ref", "refs/tags/" + tag, commit).ConfigureAwait(false);
        }

        /// <summary>
        /// Whether a name can be a tag.
        /// </summary>
        /// <param name="clone">Clone.</param>
        /// <param name="tag">Tag.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when git takes it.</returns>
        public async Task<bool> IsTagNameAsync(string clone, string tag, CancellationToken token = default)
        {
            return !tag.StartsWith('-') && (await ExecuteAsync(clone, token, "check-ref-format", "refs/tags/" + tag).ConfigureAwait(false)).Success;
        }

        #endregion

        #region Private-Methods

        private Task<HostCommandResult> ExecuteAsync(string directory, CancellationToken token, params string[] arguments)
        {
            return _Commands.RunAsync(new HostCommandRequest { Executable = "git", WorkingDirectory = directory, Arguments = arguments.ToList(), TimeoutMs = _TimeoutMs }, token);
        }

        private async Task<string> RunAsync(string directory, CancellationToken token, bool must, params string[] arguments)
        {
            HostCommandResult result = await ExecuteAsync(directory, token, arguments).ConfigureAwait(false);
            if (must && !result.Success) throw new InvalidOperationException("git " + arguments[0] + " failed: " + (result.TimedOut ? "it ran out of time" : SecretRedactor.Redact(result.StandardError.Trim())) + ".");
            return result.StandardOutput;
        }

        #endregion
    }
}
