namespace Armada.Core.Services.Releases
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// The keys of registries as releases see them (AG-8.12): whether an employee holds a grant that reaches a registry, and the
    /// value for one push. Secret grants decide; a release only asks. An implementation never logs a value.
    /// </summary>
    public interface IReleaseKeys
    {
        /// <summary>
        /// Whether an employee holds a grant of the registry's secret whose scope reaches the registry and the vessel.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="registry">The registry. It names a secret.</param>
        /// <param name="employeeId">The employee that publishes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Null when it does, else what is missing.</returns>
        Task<string?> MissingGrantAsync(ReleaseRun run, PackageRegistry registry, string employeeId, CancellationToken token = default);

        /// <summary>
        /// The value of the registry's key for one run. Called only after every condition of the publish holds, or to probe or
        /// install from a registry that answers nobody without a key.
        /// </summary>
        /// <param name="registry">The registry.</param>
        /// <param name="runId">The mission or release it is for.</param>
        /// <param name="employeeId">The employee that gets it, or null when Armada uses it itself.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The value, or why there is none.</returns>
        Task<SecretResolution> ResolveAsync(PackageRegistry registry, string runId, string? employeeId, CancellationToken token = default);

        /// <summary>
        /// What holds against the captain that gets the key, in one sentence.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The sentence.</returns>
        Task<string> ContainmentAsync(ReleaseRun run, CancellationToken token = default);
    }
}
