namespace Armada.Core.Services
{
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Whether a person denied the held landing of a stage's current run: its landing proposal (<c>retry_landing</c>)
    /// was rejected after the run started. A denied landing no longer keeps its voyage open (<see cref="VoyageSettlement"/>).
    /// Thread safe: no state.
    /// </summary>
    public static class HeldLandingDenials
    {
        /// <summary>
        /// The tool name of a landing proposal.
        /// </summary>
        public const string LandingToolName = "retry_landing";

        /// <summary>
        /// True when the landing of the mission's current run was denied.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="mission">The mission whose landing is held.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when a landing proposal of this run was rejected.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database or mission is null.</exception>
        public static async Task<bool> IsDeniedAsync(DatabaseDriver database, Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(mission);
            ProposalQuery query = new ProposalQuery { TenantId = mission.TenantId, MissionId = mission.Id, ToolName = LandingToolName, Status = ProposalStatusEnum.Rejected };
            EnumerationResult<Proposal> rejected = await database.Proposals.EnumerateAsync(query, token).ConfigureAwait(false);
            return rejected.Objects.Any(p => !mission.StartedUtc.HasValue || p.CreatedUtc >= mission.StartedUtc.Value);
        }
    }
}
