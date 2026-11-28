namespace Armada.Runtimes
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Per-login leases on one host (the Admiral process or a Harbor process). Launches and usage checks take a shared
    /// lease, so many missions can use one login at once. Sign-in, import, API key rotation, directory changes, deletion
    /// and token renewal take an exclusive lease, which is granted only when no shared lease is held.
    /// Thread safe. Leases are in-process: every launch and renewal for a host's logins runs in that host's process.
    /// </summary>
    public class RuntimeLoginLeases
    {
        #region Private-Members

        private readonly object _Lock = new object();
        private readonly Dictionary<string, RuntimeLoginLeaseState> _States = new Dictionary<string, RuntimeLoginLeaseState>(StringComparer.Ordinal);

        #endregion

        #region Public-Methods

        /// <summary>
        /// Take a shared lease on a login, waiting while an exclusive lease is held.
        /// </summary>
        /// <param name="loginId">Runtime login identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A handle that releases the lease when disposed.</returns>
        /// <exception cref="ArgumentNullException">loginId is null or empty.</exception>
        /// <exception cref="OperationCanceledException">The token was canceled while waiting.</exception>
        public async Task<IDisposable> AcquireSharedAsync(string loginId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(loginId)) throw new ArgumentNullException(nameof(loginId));
            while (true)
            {
                token.ThrowIfCancellationRequested();
                Task wait;
                lock (_Lock)
                {
                    RuntimeLoginLeaseState state = GetState(loginId);
                    if (!state.Exclusive)
                    {
                        state.SharedCount++;
                        return new RuntimeLoginLeaseRelease(() => ReleaseLease(loginId, false));
                    }
                    wait = state.Changed.Task;
                }
                await wait.WaitAsync(token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Try to take an exclusive lease on a login without waiting.
        /// </summary>
        /// <param name="loginId">Runtime login identifier.</param>
        /// <param name="lease">The lease handle when granted, otherwise null.</param>
        /// <returns>True when the lease was granted; false when any shared or exclusive lease is held.</returns>
        /// <exception cref="ArgumentNullException">loginId is null or empty.</exception>
        public bool TryAcquireExclusive(string loginId, out IDisposable? lease)
        {
            if (String.IsNullOrEmpty(loginId)) throw new ArgumentNullException(nameof(loginId));
            lock (_Lock)
            {
                RuntimeLoginLeaseState state = GetState(loginId);
                if (state.Exclusive || state.SharedCount > 0)
                {
                    lease = null;
                    return false;
                }
                state.Exclusive = true;
                lease = new RuntimeLoginLeaseRelease(() => ReleaseLease(loginId, true));
                return true;
            }
        }

        /// <summary>
        /// Number of shared leases currently held on a login (missions and usage checks in progress).
        /// </summary>
        /// <param name="loginId">Runtime login identifier.</param>
        /// <returns>The shared lease count, zero when none.</returns>
        /// <exception cref="ArgumentNullException">loginId is null or empty.</exception>
        public int SharedCount(string loginId)
        {
            if (String.IsNullOrEmpty(loginId)) throw new ArgumentNullException(nameof(loginId));
            lock (_Lock)
            {
                return _States.TryGetValue(loginId, out RuntimeLoginLeaseState? state) ? state.SharedCount : 0;
            }
        }

        #endregion

        #region Private-Methods

        private RuntimeLoginLeaseState GetState(string loginId)
        {
            if (!_States.TryGetValue(loginId, out RuntimeLoginLeaseState? state))
            {
                state = new RuntimeLoginLeaseState();
                _States[loginId] = state;
            }
            return state;
        }

        private void ReleaseLease(string loginId, bool exclusive)
        {
            lock (_Lock)
            {
                if (!_States.TryGetValue(loginId, out RuntimeLoginLeaseState? state)) return;
                if (exclusive) state.Exclusive = false;
                else if (state.SharedCount > 0) state.SharedCount--;
                TaskCompletionSource changed = state.Changed;
                state.Changed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                if (!state.Exclusive && state.SharedCount == 0) _States.Remove(loginId);
                changed.TrySetResult();
            }
        }

        #endregion
    }
}
