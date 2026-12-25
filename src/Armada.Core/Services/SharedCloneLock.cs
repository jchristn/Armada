namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// One async lock per git repository (keyed by the normalized path of its common git directory). Vessels with the
    /// same repository URL share one clone, and every dock of every such vessel shares that clone's refs, so two git
    /// processes that write refs (fetch, push, prune, update-ref, branch) at the same moment fail with "cannot lock ref".
    /// <see cref="GitService"/> and <see cref="HarborDockManager"/> take this lock around each such process; nothing else holds it, and it is never held
    /// while waiting for another lock.
    /// Thread safety: every member is safe to call from any thread.
    /// </summary>
    public sealed class SharedCloneLock
    {
        #region Public-Members

        /// <summary>
        /// The lock shared by every <see cref="GitService"/> in this process.
        /// </summary>
        public static SharedCloneLock Default { get; } = new SharedCloneLock();

        /// <summary>
        /// How long a git command waits for the clone's lock before failing with
        /// <see cref="SharedCloneLockTimeoutException"/>. Default 10 minutes, minimum 1 second, maximum 1 hour. A
        /// single fetch or push may run for up to 120 seconds, so the default allows several queued commands.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside 1 second to 1 hour.</exception>
        public TimeSpan WaitTimeout
        {
            get
            {
                return _WaitTimeout;
            }
            set
            {
                if (value < TimeSpan.FromSeconds(1) || value > TimeSpan.FromHours(1))
                    throw new ArgumentOutOfRangeException(nameof(WaitTimeout), value, "WaitTimeout must be between 1 second and 1 hour.");
                _WaitTimeout = value;
            }
        }

        #endregion

        #region Private-Members

        private readonly ConcurrentDictionary<string, SemaphoreSlim> _Locks = new ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.OrdinalIgnoreCase);
        private TimeSpan _WaitTimeout = TimeSpan.FromMinutes(10);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate a lock registry independent of <see cref="Default"/> (tests, or a host that wants its own).
        /// </summary>
        public SharedCloneLock()
        {
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Normalize a clone path into the key its lock is stored under: the full path without trailing separators.
        /// Comparison ignores case, so one clone reached through two spellings on a case-insensitive host shares a lock;
        /// on a case-sensitive host two clones whose paths differ only in case wait for each other, which is safe.
        /// </summary>
        /// <param name="clonePath">Path of the repository's common git directory.</param>
        /// <returns>The key.</returns>
        /// <exception cref="ArgumentNullException">Thrown when clonePath is null or empty.</exception>
        public static string NormalizeKey(string clonePath)
        {
            if (String.IsNullOrEmpty(clonePath)) throw new ArgumentNullException(nameof(clonePath));
            string full;
            try
            {
                full = Path.GetFullPath(clonePath);
            }
            catch (ArgumentException)
            {
                full = clonePath;
            }
            catch (NotSupportedException)
            {
                full = clonePath;
            }

            string trimmed = full.TrimEnd('/', '\\');
            return trimmed.Length == 0 ? full : trimmed;
        }

        /// <summary>
        /// Wait for the lock of one clone. Dispose the result to release it.
        /// </summary>
        /// <param name="clonePath">Path of the repository's common git directory.</param>
        /// <param name="operation">What will run under the lock, for the timeout message (for example "git fetch").</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A handle that releases the lock when disposed.</returns>
        /// <exception cref="ArgumentNullException">Thrown when clonePath is null or empty.</exception>
        /// <exception cref="SharedCloneLockTimeoutException">Thrown when the lock is not free within <see cref="WaitTimeout"/>.</exception>
        /// <exception cref="OperationCanceledException">Thrown when the token is cancelled while waiting.</exception>
        public async Task<SharedCloneLockHandle> AcquireAsync(string clonePath, string operation, CancellationToken token = default)
        {
            string key = NormalizeKey(clonePath);
            SemaphoreSlim gate = _Locks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
            TimeSpan timeout = _WaitTimeout;
            bool acquired = await gate.WaitAsync(timeout, token).ConfigureAwait(false);
            if (!acquired) throw new SharedCloneLockTimeoutException(key, operation ?? String.Empty, timeout);
            return new SharedCloneLockHandle(gate);
        }

        /// <summary>
        /// Whether the lock of one clone is held right now (diagnostics and tests).
        /// </summary>
        /// <param name="clonePath">Path of the repository's common git directory.</param>
        /// <returns>True while a command holds the lock.</returns>
        /// <exception cref="ArgumentNullException">Thrown when clonePath is null or empty.</exception>
        public bool IsHeld(string clonePath)
        {
            string key = NormalizeKey(clonePath);
            return _Locks.TryGetValue(key, out SemaphoreSlim? gate) && gate.CurrentCount == 0;
        }

        #endregion
    }
}
