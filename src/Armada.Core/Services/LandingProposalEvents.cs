namespace Armada.Core.Services
{
    using System;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Proposes a landing with a stored event, addressed to the first person who may allow it. Thread safe.
    /// </summary>
    public sealed class LandingProposalEvents : ILandingProposals
    {
        /// <summary>
        /// Event written for a proposal. Its payload is the <see cref="LandingProposal"/> without the diff.
        /// </summary>
        public const string ProposedEvent = "mission.landing_proposed";

        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when the database is null.</exception>
        public LandingProposalEvents(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <inheritdoc />
        public async Task ProposeAsync(LandingProposal proposal, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(proposal);
            AuthorityApprover? person = proposal.Approvers.FirstOrDefault(a => a.Kind == AuthorityApproverKindEnum.Person);
            await _Database.Events.CreateAsync(new ArmadaEvent(ProposedEvent, "The work of mission \"" + proposal.Title + "\" is finished and waits for someone to allow its landing ("
                + proposal.LandingMode + ", " + proposal.FilesChanged + " files, +" + proposal.LinesAdded + " -" + proposal.LinesRemoved + ")")
            {
                TenantId = proposal.TenantId,
                UserId = person?.Id ?? proposal.UserId,
                EntityType = "mission",
                EntityId = proposal.MissionId,
                MissionId = proposal.MissionId,
                VoyageId = proposal.VoyageId,
                VesselId = proposal.VesselId,
                Payload = JsonSerializer.Serialize(proposal)
            }, token).ConfigureAwait(false);
        }
    }
}
