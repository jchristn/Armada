namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Carries a decided dispute out. The findings service implements it: it records the decision on the finding, and starts
    /// the fix, or the amendment of the plan or the specification, that the decision asks for.
    /// </summary>
    public interface IDisputeOutcomes
    {
        /// <summary>
        /// Why a decision cannot be carried out, asked before it is stored.
        /// </summary>
        /// <param name="dispute">The open dispute.</param>
        /// <param name="decision">The decision somebody wants to make.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The problem, or null.</returns>
        Task<string?> ProblemWithAsync(Dispute dispute, DisputeDecisionEnum decision, CancellationToken token = default);

        /// <summary>
        /// Apply a decision. It may be called again for a decision it already applied.
        /// </summary>
        /// <param name="dispute">The decided dispute.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task ApplyAsync(Dispute dispute, CancellationToken token = default);
    }
}
