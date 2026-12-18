namespace Test.Shared.Infrastructure
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Routing;

    /// <summary>
    /// Fit source with one estimate for every mission.
    /// </summary>
    public sealed class StubSliceFitSource : ISliceFitSource
    {
        /// <summary>
        /// Estimate of every mission.
        /// </summary>
        public SliceFitFacts? Facts { get; set; } = null;

        /// <inheritdoc />
        public Task<SliceFitFacts?> ReadMissionAsync(Mission mission, CancellationToken token = default)
        {
            return Task.FromResult(Facts);
        }
    }
}
