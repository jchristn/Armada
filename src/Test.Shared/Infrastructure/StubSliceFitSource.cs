namespace Test.Shared.Infrastructure
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Routing;

    /// <summary>
    /// Fit source with one estimate for every mission and one lowest tier that fits.
    /// </summary>
    public sealed class StubSliceFitSource : ISliceFitSource
    {
        /// <summary>
        /// Estimate of every mission.
        /// </summary>
        public SliceFitFacts? Facts { get; set; } = null;

        /// <summary>
        /// Lowest tier that fits, or null when none does.
        /// </summary>
        public CaptainTierEnum? FitsFrom { get; set; } = null;

        /// <inheritdoc />
        public Task<SliceFitFacts?> ReadMissionAsync(Mission mission, CancellationToken token = default)
        {
            return Task.FromResult(Facts);
        }

        /// <inheritdoc />
        public Task<bool?> FitsAsync(SliceTierQuery query, CancellationToken token = default)
        {
            return Task.FromResult<bool?>(FitsFrom.HasValue && query.Tier >= FitsFrom.Value);
        }
    }
}
