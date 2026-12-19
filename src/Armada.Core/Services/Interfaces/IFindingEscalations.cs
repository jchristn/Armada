namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Takes over a finding that its author and its addressee cannot settle. Without one a
    /// disputed finding stays in dispute, and a finding about a plan waits for a person, who can answer it.
    /// </summary>
    public interface IFindingEscalations
    {
        /// <summary>
        /// A finding became a dispute. The decision is given back through FindingService.DecideAsync.
        /// </summary>
        /// <param name="finding">The disputed finding.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task DisputedAsync(Finding finding, CancellationToken token = default);

        /// <summary>
        /// A plan was amended as often as it may be, or its planner could not change it, and a blocking finding about it is
        /// still unanswered.
        /// </summary>
        /// <param name="finding">The finding.</param>
        /// <param name="reason">Why no further amendment is made.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task AmendmentRefusedAsync(Finding finding, string reason, CancellationToken token = default);
    }
}
