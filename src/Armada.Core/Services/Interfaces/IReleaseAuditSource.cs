namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Adds what one part of Armada knows to the record of a release (AG-8.21): the approvals and the publish intents, or the
    /// deliveries of secrets.
    /// </summary>
    public interface IReleaseAuditSource
    {
        /// <summary>
        /// Add the acts this source knows. A source adds names and hashes and never a secret value.
        /// </summary>
        /// <param name="audit">The record to add to.</param>
        /// <param name="release">The release.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task AddAsync(ReleaseAudit audit, Release release, CancellationToken token = default);
    }
}
