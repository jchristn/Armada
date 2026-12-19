namespace Armada.Core.Services.Releases
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Harbor;

    /// <summary>
    /// Has a Harbor ask a package registry with a key that only that Harbor can read.
    /// </summary>
    public interface IHarborRegistryProbe
    {
        /// <summary>
        /// Ask the Harbor.
        /// </summary>
        /// <param name="harborId">The Harbor that holds the key.</param>
        /// <param name="request">What to ask.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer. Its Error says why the registry was not asked.</returns>
        Task<HarborRegistryProbeResult> ProbeAsync(string harborId, HarborRegistryProbeRequest request, CancellationToken token = default);
    }
}
