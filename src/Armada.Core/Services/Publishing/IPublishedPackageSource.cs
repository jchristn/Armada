namespace Armada.Core.Services.Publishing
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Names packages that a vessel publishes and that its manifests do not say, such as an image that is named in a registry's
    /// settings (AG-8.10). The registries implement it.
    /// </summary>
    public interface IPublishedPackageSource
    {
        /// <summary>
        /// The packages of one vessel.
        /// </summary>
        /// <param name="vessel">Vessel.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Packages.</returns>
        Task<List<FleetPackage>> ListAsync(Vessel vessel, CancellationToken token = default);
    }
}
