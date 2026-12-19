namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Diagnostics;
    using System.Globalization;
    using System.Text.Json;
    using SyslogLogging;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Runs git and gh for GitService: the host command executor or a local process, the shared clone lock around
    /// ref-writing commands, and the expected non-zero exit codes. Split from GitService (R17-3.2).
    /// Thread safety: safe to call from any thread.
    /// </summary>
    internal sealed class GitProcessRunner
    {
        #region Private-Members

        private readonly string _Header = "[GitProcessRunner] ";
        private readonly GitService _Git;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="admiral">The Admiral service whose state and collaborators this class shares.</param>
        /// <exception cref="ArgumentNullException">Thrown when admiral is null.</exception>
        internal GitProcessRunner(GitService admiral)
        {
            _Git = admiral ?? throw new ArgumentNullException(nameof(admiral));
        }

        #endregion

        #region Internal-Methods

        internal async Task<string> RunGitAsync(string? workingDirectory, params string[] args)
        {
            return await RunProcessAsync(workingDirectory, "git", args).ConfigureAwait(false);
        }

        internal async Task<string> RunGitAsync(string? workingDirectory, CancellationToken token, params string[] args)
        {
            return await RunProcessAsync(workingDirectory, "git", token, args).ConfigureAwait(false);
        }

        /// <summary>
        /// Push one ref to a remote, which may be a checkout on this machine (<see cref="LocalRemotePush"/>).
        /// </summary>
        internal async Task<string> PushAsync(string workingDirectory, CancellationToken token, string remoteName, string refspec)
        {
            GitProcessResult url = await ExecuteProcessAsync(workingDirectory, "git", GitService.NoMatch, token, "config", "--get", "remote." + remoteName + ".url").ConfigureAwait(false);
            return await RunGitAsync(workingDirectory, token, LocalRemotePush.Arguments(url.Succeeded ? url.StandardOutput : null, remoteName, refspec)).ConfigureAwait(false);
        }

        internal async Task<string> RunProcessAsync(string? workingDirectory, string command, params string[] args)
        {
            return await RunProcessAsync(workingDirectory, command, CancellationToken.None, args).ConfigureAwait(false);
        }

        internal async Task<string> RunProcessAsync(string? workingDirectory, string command, CancellationToken token, params string[] args)
        {
            GitProcessResult result = await ExecuteProcessAsync(workingDirectory, command, token, args).ConfigureAwait(false);
            if (!result.Succeeded)
            {
                GitCommandException failure = new GitCommandException(command, args, result.ExitCode, result.StandardOutput, result.StandardError);
                // The exception carries the exit code and stderr; callers decide whether it is expected.
                _Git.Logging.Debug(_Header + failure.Message);
                throw failure;
            }

            return result.StandardOutput;
        }

        /// <summary>
        /// Run a git or gh process and return its exit code and output without throwing on a non-zero exit.
        /// Launches with LC_ALL=C. Throws <see cref="TimeoutException"/> after 120 seconds.
        /// </summary>
        internal async Task<GitProcessResult> ExecuteProcessAsync(string? workingDirectory, string command, CancellationToken token, params string[] args)
        {
            return await ExecuteProcessAsync(workingDirectory, command, null, token, args).ConfigureAwait(false);
        }

        /// <summary>
        /// Run a git or gh process as <see cref="ExecuteProcessAsync(string?, string, CancellationToken, string[])"/> does,
        /// declaring the non-zero exit codes the caller reads as an answer rather than a failure.
        /// </summary>
        internal async Task<GitProcessResult> ExecuteProcessAsync(string? workingDirectory, string command, int[]? expectedExitCodes, CancellationToken token, params string[] args)
        {
            if (String.Equals(command, "git", StringComparison.Ordinal)
                && !String.IsNullOrEmpty(workingDirectory)
                && GitRefWriteClassifier.WritesSharedRefs(args))
            {
                string clonePath = await ResolveClonePathAsync(workingDirectory, token).ConfigureAwait(false);
                string operation = "git " + String.Join(" ", args.Take(2));
                using (SharedCloneLockHandle held = await _Git.CloneLock.AcquireAsync(clonePath, operation, token).ConfigureAwait(false))
                {
                    return await ExecuteProcessCoreAsync(workingDirectory, command, expectedExitCodes, token, args).ConfigureAwait(false);
                }
            }

            return await ExecuteProcessCoreAsync(workingDirectory, command, expectedExitCodes, token, args).ConfigureAwait(false);
        }

        // The clone a working directory writes refs into: its common git directory (the shared bare clone for a dock,
        // .git for a plain checkout), as the canonical absolute path git reports, so a dock and its bare clone resolve
        // to one key even through a symlinked temp or home directory. A directory that is not a repository is its own
        // key. git older than 2.31 echoes the unknown --path-format option; the relative form is used there.
        internal async Task<string> ResolveClonePathAsync(string workingDirectory, CancellationToken token)
        {
            GitProcessResult absolute = await ExecuteProcessCoreAsync(workingDirectory, "git", GitService.NotARepository, token, "rev-parse", "--path-format=absolute", "--git-common-dir").ConfigureAwait(false);
            if (absolute.Succeeded)
            {
                string? line = absolute.StandardOutput
                    .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .FirstOrDefault(l => !l.StartsWith("--", StringComparison.Ordinal));
                if (!String.IsNullOrEmpty(line) && Path.IsPathRooted(line)) return line;
            }

            GitProcessResult common = await ExecuteProcessCoreAsync(workingDirectory, "git", GitService.NotARepository, token, "rev-parse", "--git-common-dir").ConfigureAwait(false);
            string dir = common.Succeeded ? common.StandardOutput.Trim() : String.Empty;
            if (String.IsNullOrEmpty(dir)) return workingDirectory;
            if (Path.IsPathRooted(dir)) return dir;
            return Path.Combine(workingDirectory, dir);
        }

        internal async Task<GitProcessResult> ExecuteProcessCoreAsync(string? workingDirectory, string command, int[]? expectedExitCodes, CancellationToken token, params string[] args)
        {
            if (_Git.CommandsExecutor != null)
            {
                HostCommandResult remote = await _Git.CommandsExecutor.RunAsync(new HostCommandRequest
                {
                    Executable = command,
                    WorkingDirectory = workingDirectory ?? String.Empty,
                    Arguments = new List<string>(args),
                    TimeoutMs = 120000,
                    ExpectedExitCodes = expectedExitCodes != null ? new List<int>(expectedExitCodes) : new List<int>()
                }, token).ConfigureAwait(false);
                if (remote.TimedOut) throw new TimeoutException(command + " timed out after 120 seconds: " + remote.StandardError.Trim());
                return new GitProcessResult
                {
                    ExitCode = remote.ExitCode,
                    StandardOutput = remote.StandardOutput,
                    StandardError = remote.StandardError
                };
            }

            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = command,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            GitProcessEnvironment.Apply(startInfo);

            if (!String.IsNullOrEmpty(workingDirectory))
                startInfo.WorkingDirectory = workingDirectory;

            foreach (string arg in args)
            {
                startInfo.ArgumentList.Add(arg);
            }

            // 120s timeout: clone/push/fetch of large repos over slow connections
            // can easily exceed 30s, especially in CI or container environments.
            using CancellationTokenSource timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(120));
            using CancellationTokenSource linkedCts = CancellationTokenSource.CreateLinkedTokenSource(token, timeoutCts.Token);

            using Process process = new Process { StartInfo = startInfo };
            process.Start();

            try
            {
                // Read both streams concurrently so a full stderr pipe cannot stall stdout.
                Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync(linkedCts.Token);
                Task<string> stderrTask = process.StandardError.ReadToEndAsync(linkedCts.Token);
                await process.WaitForExitAsync(linkedCts.Token).ConfigureAwait(false);
                string stdout = await stdoutTask.ConfigureAwait(false);
                string stderr = await stderrTask.ConfigureAwait(false);

                return new GitProcessResult
                {
                    ExitCode = process.ExitCode,
                    StandardOutput = stdout,
                    StandardError = stderr
                };
            }
            catch (OperationCanceledException)
            {
                try { process.Kill(entireProcessTree: true); } catch { }
                if (token.IsCancellationRequested) throw;
                throw new TimeoutException(command + " timed out after 120 seconds");
            }
        }

        #endregion
    }
}
