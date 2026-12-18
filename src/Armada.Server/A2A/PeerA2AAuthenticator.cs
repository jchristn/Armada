namespace Armada.Server.A2A
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Peers;

    /// <summary>
    /// Peers on the A2A binding (AG-4.12, AG-4.20): a peer's bearer credential makes it a caller of its own tenant only, it
    /// sees the employees of its scope, and each task it sends is admitted against its rates, placed in the lineages and
    /// recorded with the peer as its principal.
    /// </summary>
    public sealed class PeerA2AAuthenticator : IA2APeerAuthenticator
    {
        /// <summary>
        /// The prefix of a peer caller's principal.
        /// </summary>
        public const string PrincipalPrefix = WaitingPeerReader.PrincipalPrefix;

        private const string _Bearer = "Bearer ";
        private readonly PeerService _Peers;
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="peers">The peer service.</param>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public PeerA2AAuthenticator(PeerService peers, DatabaseDriver database)
        {
            _Peers = peers ?? throw new ArgumentNullException(nameof(peers));
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <inheritdoc />
        public async Task<A2ACaller?> AuthenticateAsync(string tenantId, string? authorization, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(authorization) || !authorization.StartsWith(_Bearer, StringComparison.OrdinalIgnoreCase)) return null;
            A2APeer? peer = await _Peers.AuthenticateAsync(authorization.Substring(_Bearer.Length).Trim(), token).ConfigureAwait(false);
            if (peer == null || !String.Equals(peer.TenantId, tenantId, StringComparison.Ordinal)) return null;
            AuthContext auth = new AuthContext
            {
                IsAuthenticated = true,
                TenantId = peer.TenantId,
                AuthMethod = "Peer",
                CredentialId = peer.Id,
                PrincipalDisplay = peer.Name
            };
            return new A2ACaller(auth, AgentTaskCallerKindEnum.Peer, PrincipalPrefix + peer.Id);
        }

        /// <inheritdoc />
        public async Task<bool> MayAskAsync(A2ACaller peer, Employee employee, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(employee);
            A2APeer? found = await PeerOfAsync(peer, token).ConfigureAwait(false);
            return found != null && PeerService.Scope(found, employee, null).Allowed;
        }

        /// <inheritdoc />
        public async Task<PeerAdmission> AdmitAsync(A2ACaller peer, Employee employee, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(employee);
            A2APeer? found = await PeerOfAsync(peer, token).ConfigureAwait(false);
            if (found == null) return PeerAdmission.Refuse("Forbidden", "The peer is gone.");
            return await _Peers.AdmitAsync(found, employee, null, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<LineagePosition> PlaceAsync(A2ACaller peer, Employee employee, int? declaredHop, string? contextId, IReadOnlyList<string>? referenceTaskIds, CancellationToken token = default)
        {
            A2APeer found = await PeerOfAsync(peer, token).ConfigureAwait(false) ?? throw new InvalidOperationException("The peer is gone.");
            return await _Peers.PlaceAsync(found, employee, declaredHop, contextId, referenceTaskIds, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task TaskCreatedAsync(A2ACaller peer, AgentTask task, CancellationToken token = default)
        {
            A2APeer? found = await PeerOfAsync(peer, token).ConfigureAwait(false);
            if (found != null) await _Peers.TaskCreatedAsync(found, task, token).ConfigureAwait(false);
        }

        private async Task<A2APeer?> PeerOfAsync(A2ACaller peer, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(peer);
            if (peer.Kind != AgentTaskCallerKindEnum.Peer || !peer.Principal.StartsWith(PrincipalPrefix, StringComparison.Ordinal)) return null;
            return await _Database.A2APeers.ReadAsync(peer.Principal.Substring(PrincipalPrefix.Length), token).ConfigureAwait(false);
        }
    }
}
