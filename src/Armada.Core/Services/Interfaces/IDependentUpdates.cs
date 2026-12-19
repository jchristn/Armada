namespace Armada.Core.Services.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// The update work that a release opens in the repositories that depend on it (AG-8.16). The Propagate stage of the
    /// Release pipeline calls <see cref="OpenAsync"/>, the release preview calls <see cref="PreviewAsync"/>, and every path
    /// that ships a release calls <see cref="ReleaseRefusalAsync"/> first.
    /// </summary>
    public interface IDependentUpdates
    {
        /// <summary>
        /// Open the propagation of a shipped release, or return the one it already has. Every update is a lineage whose cause
        /// is the release. A repository in a cycle, and one that was released earlier in the same chain, is left for a person.
        /// </summary>
        /// <param name="opening">The release and where the run that released it stands.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The propagation, with its targets.</returns>
        /// <exception cref="System.ArgumentNullException">opening is null.</exception>
        /// <exception cref="System.Collections.Generic.KeyNotFoundException">The release or its vessel is not in the tenant.</exception>
        /// <exception cref="System.InvalidOperationException">The release has not shipped.</exception>
        Task<Propagation> OpenAsync(PropagationOpening opening, CancellationToken token = default);

        /// <summary>
        /// The repositories a release would update, in order and in batches. Nothing is stored or started.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="vesselId">The vessel that would be released.</param>
        /// <param name="packages">The packages it would publish, by name, or null for all of them.</param>
        /// <param name="lineageId">The lineage of the release, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The targets.</returns>
        Task<List<PropagationTarget>> PreviewAsync(string tenantId, string vesselId, IReadOnlyCollection<string>? packages, string? lineageId, CancellationToken token = default);

        /// <summary>
        /// Why a release may not ship, when it belongs to a chain that a propagation started. A dependent is never released
        /// on the strength of the release that caused its update: it needs an approval of its own, by a person, for that vessel
        /// and version, given after the update was opened and bound to the update's lineage. A release outside such a chain is
        /// not judged here.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="vesselId">The vessel that would be released.</param>
        /// <param name="version">The version that would be published.</param>
        /// <param name="lineageId">The lineage of the release, or null.</param>
        /// <param name="approval">The approval the release was given, or null when it has none.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The reason, or null when nothing here stands in the way.</returns>
        Task<string?> ReleaseRefusalAsync(string tenantId, string vesselId, string? version, string? lineageId, ReleaseApprovalFacts? approval, CancellationToken token = default);
    }
}
