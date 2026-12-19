namespace Armada.Core.Services.Releases
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// The keys of registries as releases see them (AG-8.12): whether an employee holds a grant that reaches a registry, and the
    /// value for one push. Secret grants decide; a release only asks. An implementation never logs a value, and registers every
    /// value it reads with the redactor.
    /// </summary>
    public interface IReleaseKeys
    {
        /// <summary>
        /// The grant through which an employee may publish to a registry from a vessel.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="registry">The registry. It names a secret.</param>
        /// <param name="employeeId">The employee that publishes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The grant, or what is missing.</returns>
        Task<ReleaseKeyGrant> FindGrantAsync(ReleaseRun run, PackageRegistry registry, string employeeId, CancellationToken token = default);

        /// <summary>
        /// The value of the registry's key for an act that Armada does itself: a brokered push after every condition holds, a
        /// withdrawal a person approved, or a question to a registry that answers nobody without a key.
        /// </summary>
        /// <param name="registry">The registry.</param>
        /// <param name="runId">The mission or release it is for.</param>
        /// <param name="run">The release whose employee publishes, or null when Armada only asks.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The value, or why there is none.</returns>
        Task<SecretResolution> ResolveAsync(PackageRegistry registry, string runId, ReleaseRun? run, CancellationToken token = default);

        /// <summary>
        /// The name of the registry's key for an act that a Harbor does: its value stays there and is never read here (AG-8.22). The
        /// use is recorded.
        /// </summary>
        /// <param name="registry">The registry.</param>
        /// <param name="harborId">The Harbor of the release.</param>
        /// <param name="runId">The mission or release it is for.</param>
        /// <param name="run">The release whose employee publishes, or null when Armada only asks.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The reference, without a value.</returns>
        /// <exception cref="ReleaseBlockedException">Thrown when the Harbor does not hold the key, or the employee has no grant for it.</exception>
        Task<SecretReference> ReferAsync(PackageRegistry registry, string harborId, string runId, ReleaseRun? run, CancellationToken token = default);

        /// <summary>
        /// What holds against the captain that gets the key, in one sentence.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The sentence.</returns>
        Task<string> ContainmentAsync(ReleaseRun run, CancellationToken token = default);
    }
}
