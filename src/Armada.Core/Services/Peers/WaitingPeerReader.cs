namespace Armada.Core.Services.Peers
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Finds the peer whose task waits for a person's answer to a proposal, so that the person sees who is waiting (AG-4.29).
    /// Thread safe.
    /// </summary>
    public sealed class WaitingPeerReader
    {
        /// <summary>
        /// What a peer's principal begins with; its id follows.
        /// </summary>
        public const string PrincipalPrefix = "peer:";

        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public WaitingPeerReader(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <summary>
        /// The name of the peer that waits for an answer to a proposal. A task that already waits on it names its caller. Until
        /// the turn that proposed it ends no task does, and the root of the lineage names the peer.
        /// </summary>
        /// <param name="proposal">The proposal.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The name, or null when no peer waits or the proposal is answered.</returns>
        /// <exception cref="ArgumentNullException">Thrown when proposal is null.</exception>
        public async Task<string?> ReadNameAsync(Proposal proposal, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(proposal);
            if (proposal.Status != ProposalStatusEnum.Pending) return null;
            foreach (A2ATaskBinding binding in await _Database.A2A.EnumerateBindingsByProposalAsync(proposal.Id, token).ConfigureAwait(false))
            {
                if (binding.Principal == null || !binding.Principal.StartsWith(PrincipalPrefix, StringComparison.Ordinal)) continue;
                string? name = await NameAsync(binding.Principal.Substring(PrincipalPrefix.Length), proposal.TenantId, token).ConfigureAwait(false);
                if (name != null) return name;
            }

            Lineage? lineage = String.IsNullOrEmpty(proposal.LineageId) ? null : await _Database.Lineages.ReadAsync(proposal.LineageId, token).ConfigureAwait(false);
            if (lineage == null || lineage.RootKind != LineageRootKindEnum.Peer || String.IsNullOrEmpty(lineage.RootReference)) return null;
            return await NameAsync(lineage.RootReference, proposal.TenantId, token).ConfigureAwait(false);
        }

        private async Task<string?> NameAsync(string peerId, string? tenantId, CancellationToken token)
        {
            A2APeer? peer = await _Database.A2APeers.ReadAsync(peerId, token).ConfigureAwait(false);
            return peer != null && String.Equals(peer.TenantId ?? Constants.DefaultTenantId, tenantId ?? Constants.DefaultTenantId, StringComparison.Ordinal) ? peer.Name : null;
        }
    }
}
