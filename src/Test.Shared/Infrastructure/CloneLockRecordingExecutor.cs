namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services;

    /// <summary>
    /// Runs host commands on this machine and records, for each git command that writes shared refs, whether the clone's
    /// <see cref="SharedCloneLock"/> was held while it ran.
    /// </summary>
    public sealed class CloneLockRecordingExecutor : IHostCommandExecutor
    {
        /// <summary>
        /// Every ref-writing git command seen, as its arguments.
        /// </summary>
        public List<string> Writes { get; } = new List<string>();

        /// <summary>
        /// The ref-writing git commands that ran while the clone's lock was free.
        /// </summary>
        public List<string> Unlocked { get; } = new List<string>();

        private readonly SharedCloneLock _CloneLock;
        private readonly LocalHostCommandExecutor _Inner = new LocalHostCommandExecutor();
        private readonly object _Sync = new object();

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="cloneLock">The lock registry the code under test should hold.</param>
        /// <exception cref="ArgumentNullException">The lock is null.</exception>
        public CloneLockRecordingExecutor(SharedCloneLock cloneLock)
        {
            _CloneLock = cloneLock ?? throw new ArgumentNullException(nameof(cloneLock));
        }

        /// <inheritdoc />
        public async Task<HostCommandResult> RunAsync(HostCommandRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.Executable == "git" && GitRefWriteClassifier.WritesSharedRefs(request.Arguments))
            {
                HostCommandResult common = await _Inner.RunAsync(new HostCommandRequest
                {
                    Executable = "git",
                    WorkingDirectory = request.WorkingDirectory,
                    Arguments = new List<string> { "rev-parse", "--path-format=absolute", "--git-common-dir" },
                    TimeoutMs = 30000
                }, token).ConfigureAwait(false);
                string clone = common.Success ? common.StandardOutput.Trim() : request.WorkingDirectory;
                string seen = String.Join(" ", request.Arguments);
                lock (_Sync)
                {
                    Writes.Add(seen);
                    if (!_CloneLock.IsHeld(clone)) Unlocked.Add(seen + " (clone " + clone + ")");
                }
            }

            return await _Inner.RunAsync(request, token).ConfigureAwait(false);
        }
    }
}
