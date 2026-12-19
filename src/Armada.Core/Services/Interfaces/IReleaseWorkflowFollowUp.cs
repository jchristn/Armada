namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Takes a release on after its workflow ended well (AG-8.20): confirm the version in the registry, record the release as
    /// shipped and open the updates of its dependents, as after a push of Armada's own. The Release pipeline implements it.
    /// </summary>
    public interface IReleaseWorkflowFollowUp
    {
        /// <summary>
        /// Take the release on. Called once per workflow that ended well.
        /// </summary>
        /// <param name="workflow">The workflow.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What to show on the workflow, or null.</returns>
        Task<string?> SucceededAsync(ReleaseWorkflow workflow, CancellationToken token = default);
    }
}
