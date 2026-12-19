namespace Armada.Core.Services.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Reads the findings, disputes and escalations of lineages for a retrospective (AG-7.13).
    /// </summary>
    public interface ILineageFeedback
    {
        /// <summary>
        /// What was raised in some lineages, and what became of it.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="lineageIds">The lineages.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The feedback.</returns>
        Task<LineageFeedback> ReadAsync(string? tenantId, IReadOnlyList<string> lineageIds, CancellationToken token = default);
    }
}
