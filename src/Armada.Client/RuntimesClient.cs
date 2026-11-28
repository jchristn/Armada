namespace Armada.Client
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Models;

    /// <summary>
    /// Runtime inventory calls (1.6.0). Thread safe.
    /// </summary>
    public sealed class RuntimesClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal RuntimesClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// GET /api/v1/runtimes/installed: which runtimes the Admiral host has installed, in the shape a Harbor
        /// advertises them in its capabilities.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The Admiral host's runtime inventory.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getInstalledRuntimes")]
        public Task<AdmiralRuntimeInventory?> GetInstalledAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<AdmiralRuntimeInventory>("/api/v1/runtimes/installed", null, token);
        }

        #endregion
    }
}
