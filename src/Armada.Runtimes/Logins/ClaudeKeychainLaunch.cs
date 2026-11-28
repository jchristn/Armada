namespace Armada.Runtimes.Logins
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Runtimes.Interfaces;

    /// <summary>
    /// One Claude Code launch on a login directory, begun by <see cref="ClaudeKeychainBridge.BeginLaunchAsync"/>. Ending it
    /// saves the Keychain login back to the directory's file when the Keychain copy is at least as fresh. Thread safe;
    /// <see cref="EndAsync"/> runs once.
    /// </summary>
    public sealed class ClaudeKeychainLaunch : IRuntimeCredentialSession
    {
        #region Public-Members

        /// <summary>
        /// The login directory of the launch.
        /// </summary>
        public string Directory { get; }

        /// <summary>
        /// Whether this launch synchronized the Keychain at launch (false when another launch on the login was running).
        /// </summary>
        public bool Synchronized { get; }

        #endregion

        #region Private-Members

        private readonly ClaudeKeychainBridge _Bridge;
        private int _Ended = 0;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="bridge">Bridge that began the launch.</param>
        /// <param name="directory">Login directory.</param>
        /// <param name="synchronized">Whether the launch synchronized the Keychain.</param>
        /// <exception cref="ArgumentNullException">bridge or directory is null.</exception>
        internal ClaudeKeychainLaunch(ClaudeKeychainBridge bridge, string directory, bool synchronized)
        {
            _Bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));
            Directory = directory ?? throw new ArgumentNullException(nameof(directory));
            Synchronized = synchronized;
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public Task EndAsync(CancellationToken token = default)
        {
            if (Interlocked.Exchange(ref _Ended, 1) != 0) return Task.CompletedTask;
            return _Bridge.EndLaunchAsync(Directory, token);
        }

        #endregion
    }
}
