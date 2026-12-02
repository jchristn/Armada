namespace Armada.Server.Hosting
{
    using System;
    using Armada.Core.Models;
    using Armada.Core.Services.Hosting;

    /// <summary>
    /// The Admiral server's <see cref="IRemoteTunnelStatusSource"/> (R17-3.1), from the remote tunnel manager once it
    /// exists. Thread safety: every member is safe to call from any thread.
    /// </summary>
    internal sealed class ServerRemoteTunnelStatusSource : IRemoteTunnelStatusSource
    {
        #region Private-Members

        private readonly Func<RemoteTunnelManager?> _Tunnel;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="tunnel">Resolves the remote tunnel manager.</param>
        /// <exception cref="ArgumentNullException">Thrown when tunnel is null.</exception>
        internal ServerRemoteTunnelStatusSource(Func<RemoteTunnelManager?> tunnel)
        {
            _Tunnel = tunnel ?? throw new ArgumentNullException(nameof(tunnel));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public RemoteTunnelStatus? GetRemoteTunnelStatus()
        {
            return _Tunnel()?.GetStatus();
        }

        #endregion
    }
}
