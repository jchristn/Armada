namespace Armada.Runtimes.Logins
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Keeps a Claude Code login directory's scoped macOS Keychain item and its <c>.credentials.json</c> in step. Claude Code
    /// reads and refreshes the Keychain item, so the item is authoritative while it holds non-empty access and refresh
    /// tokens; the file is the durable copy that replaces the item only at launch and only when the item is missing,
    /// blanked or older (by <c>expiresAt</c>). An unreadable Keychain stops the launch. Secrets go to <c>security</c> on
    /// stdin only. Several missions can share one login, so the bridge serializes work per directory with a preparation
    /// lock and skips the launch-time restore while another launch on the same directory is running. Without a Keychain
    /// (every OS other than macOS) every method is a no-op. Thread safe.
    /// </summary>
    public class ClaudeKeychainBridge
    {
        #region Public-Members

        /// <summary>
        /// The process-wide bridge: the user's login Keychain on macOS, a no-op bridge elsewhere. Every launch and renewal
        /// in a host process must use one bridge so the per-login preparation lock is shared.
        /// </summary>
        public static ClaudeKeychainBridge Default { get; } = new ClaudeKeychainBridge(OperatingSystem.IsMacOS() ? new SecurityKeychain() : null);

        /// <summary>
        /// The Keychain the bridge synchronizes with, or null when it is a no-op.
        /// </summary>
        public IClaudeKeychain? Keychain
        {
            get => _Keychain;
        }

        /// <summary>
        /// Whether the bridge synchronizes with a Keychain.
        /// </summary>
        public bool Enabled
        {
            get => _Keychain != null;
        }

        #endregion

        #region Private-Members

        private readonly IClaudeKeychain? _Keychain;
        private readonly ConcurrentDictionary<string, SemaphoreSlim> _Locks = new ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _Active = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly object _ActiveLock = new object();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="keychain">Keychain to synchronize with, or null for a no-op bridge.</param>
        public ClaudeKeychainBridge(IClaudeKeychain? keychain)
        {
            _Keychain = keychain;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Take the per-login preparation lock for a directory, waiting while a launch or renewal holds it.
        /// </summary>
        /// <param name="directory">Login directory exactly as given to <c>CLAUDE_CONFIG_DIR</c>.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A handle that releases the lock when disposed.</returns>
        /// <exception cref="ArgumentNullException">directory is null or empty.</exception>
        /// <exception cref="OperationCanceledException">The token was canceled while waiting.</exception>
        public async Task<IDisposable> LockAsync(string directory, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(directory)) throw new ArgumentNullException(nameof(directory));
            SemaphoreSlim gate = _Locks.GetOrAdd(directory, _ => new SemaphoreSlim(1, 1));
            await gate.WaitAsync(token).ConfigureAwait(false);
            return new RuntimeLoginLeaseRelease(() => gate.Release());
        }

        /// <summary>
        /// Number of launches on a directory that have begun and not yet ended.
        /// </summary>
        /// <param name="directory">Login directory.</param>
        /// <returns>The count.</returns>
        /// <exception cref="ArgumentNullException">directory is null or empty.</exception>
        public int ActiveLaunches(string directory)
        {
            if (String.IsNullOrWhiteSpace(directory)) throw new ArgumentNullException(nameof(directory));
            lock (_ActiveLock) return _Active.TryGetValue(directory, out int count) ? count : 0;
        }

        /// <summary>
        /// Synchronize a login directory: save the Keychain login to the file when the Keychain copy is at least as fresh,
        /// and, when <paramref name="restore"/> is set, write the file back to the Keychain when the Keychain copy is
        /// missing, blanked or older. Callers hold <see cref="LockAsync"/> or use <see cref="BeginLaunchAsync"/>. A directory
        /// that does not exist is left alone: it is never created from the Keychain copy.
        /// </summary>
        /// <param name="directory">Login directory exactly as given to <c>CLAUDE_CONFIG_DIR</c>.</param>
        /// <param name="restore">Whether the file may replace the Keychain item (launch time only).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">directory is null or empty.</exception>
        /// <exception cref="InvalidOperationException">The Keychain could not be read or written; nothing was changed.</exception>
        public async Task SynchronizeAsync(string directory, bool restore, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(directory)) throw new ArgumentNullException(nameof(directory));
            if (_Keychain == null) return;
            // A missing directory is reported by the caller (signed out), never recreated from a Keychain item.
            if (!Directory.Exists(directory)) return;
            string service = ClaudeCredentialStore.ServiceName(directory);
            string? file = await ClaudeCredentialStore.ReadFileAsync(directory, token).ConfigureAwait(false);
            string? live;
            try { live = (await _Keychain.ReadAsync(service, token).ConfigureAwait(false))?.Trim(); }
            catch (IOException)
            {
                throw new InvalidOperationException("Unable to read this login from the macOS Keychain. Unlock the login keychain and try again.");
            }

            long? liveFreshness = ClaudeCredentialStore.Freshness(live);
            long? fileFreshness = ClaudeCredentialStore.Freshness(file);
            if (liveFreshness != null && (fileFreshness == null || liveFreshness.Value >= fileFreshness.Value))
            {
                // Claude Code refreshed or replaced the login while it ran: keep the durable copy current.
                if (!String.Equals(live, file, StringComparison.Ordinal)) ClaudeCredentialStore.WriteFile(directory, live!);
                return;
            }

            if (restore && fileFreshness != null)
            {
                try { await _Keychain.WriteAsync(service, file!, token).ConfigureAwait(false); }
                catch (IOException)
                {
                    throw new InvalidOperationException("Unable to write this login to the macOS Keychain. Unlock the login keychain and try again.");
                }
            }
        }

        /// <summary>
        /// Prepare a Claude Code launch on a login directory under its preparation lock: synchronize with restore when no
        /// other launch on the directory is running, then count the launch as active. End the returned session after the
        /// process exits (or fails to start).
        /// </summary>
        /// <param name="directory">Login directory exactly as given to <c>CLAUDE_CONFIG_DIR</c>.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The launch session.</returns>
        /// <exception cref="ArgumentNullException">directory is null or empty.</exception>
        /// <exception cref="InvalidOperationException">The Keychain could not be read or written; the launch must not start.</exception>
        public async Task<ClaudeKeychainLaunch> BeginLaunchAsync(string directory, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(directory)) throw new ArgumentNullException(nameof(directory));
            using (await LockAsync(directory, token).ConfigureAwait(false))
            {
                bool synchronize = ActiveLaunches(directory) == 0;
                if (synchronize) await SynchronizeAsync(directory, true, token).ConfigureAwait(false);
                lock (_ActiveLock) _Active[directory] = (_Active.TryGetValue(directory, out int count) ? count : 0) + 1;
                return new ClaudeKeychainLaunch(this, directory, synchronize);
            }
        }

        /// <summary>
        /// Finish a launch: save a fresher Keychain login to the file under the preparation lock and stop counting the
        /// launch. A Keychain that cannot be read leaves both copies unchanged. Prefer <see cref="ClaudeKeychainLaunch.EndAsync"/>.
        /// </summary>
        /// <param name="directory">Login directory.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">directory is null or empty.</exception>
        public async Task EndLaunchAsync(string directory, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(directory)) throw new ArgumentNullException(nameof(directory));
            using (await LockAsync(directory, token).ConfigureAwait(false))
            {
                try { await SynchronizeAsync(directory, false, token).ConfigureAwait(false); }
                catch (InvalidOperationException) { }
                finally
                {
                    lock (_ActiveLock)
                    {
                        int count = _Active.TryGetValue(directory, out int current) ? current - 1 : 0;
                        if (count <= 0) _Active.Remove(directory);
                        else _Active[directory] = count;
                    }
                }
            }
        }

        /// <summary>
        /// Delete the scoped Keychain item of a login directory (when the login is deleted). The default login's item is
        /// never touched.
        /// </summary>
        /// <param name="directory">Login directory exactly as given to <c>CLAUDE_CONFIG_DIR</c>.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">directory is null or empty.</exception>
        /// <exception cref="IOException">The Keychain item could not be deleted.</exception>
        public async Task DeleteScopedAsync(string directory, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(directory)) throw new ArgumentNullException(nameof(directory));
            if (_Keychain == null) return;
            using (await LockAsync(directory, token).ConfigureAwait(false))
            {
                await _Keychain.DeleteAsync(ClaudeCredentialStore.ServiceName(directory), token).ConfigureAwait(false);
            }
        }

        #endregion
    }
}
