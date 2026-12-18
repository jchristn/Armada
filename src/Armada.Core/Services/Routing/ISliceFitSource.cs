namespace Armada.Core.Services.Routing
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// What routing reads from the envelopes, the stored slices and the fit check (AG-6.1 to AG-6.3). Routing never computes a
    /// fit itself: <see cref="PlanSliceFitSource"/> asks the fit check.
    /// </summary>
    public interface ISliceFitSource
    {
        /// <summary>
        /// The estimate and the fit result of the slice a mission runs.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The facts, or null when the mission has no estimate and no fit result.</returns>
        Task<SliceFitFacts?> ReadMissionAsync(Mission mission, CancellationToken token = default);

        /// <summary>
        /// Whether a slice of this size fits the envelope of an employee on a tier.
        /// </summary>
        /// <param name="query">Employee, duty, tier and estimate.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it fits, false when it is too large, null when the envelope or the estimate is not known.</returns>
        Task<bool?> FitsAsync(SliceTierQuery query, CancellationToken token = default);
    }
}
