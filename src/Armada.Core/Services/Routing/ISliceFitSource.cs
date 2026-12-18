namespace Armada.Core.Services.Routing
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// What routing records about the slice a mission runs (AG-6.5): its estimate, its fit and who chose its employee and
    /// captain. <see cref="PlanSliceFitSource"/> reads it from the stored slices.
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
    }
}
