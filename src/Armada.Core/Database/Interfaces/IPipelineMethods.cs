namespace Armada.Core.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for pipelines and their stages.
    /// </summary>
    public interface IPipelineMethods
    {
        /// <summary>
        /// Create a pipeline with its stages.
        /// </summary>
        Task<Pipeline> CreateAsync(Pipeline pipeline, CancellationToken token = default);

        /// <summary>
        /// Read a pipeline by identifier, including its stages.
        /// </summary>
        Task<Pipeline?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Read a pipeline by name, including its stages.
        /// </summary>
        Task<Pipeline?> ReadByNameAsync(string name, CancellationToken token = default);

        /// <summary>
        /// Read a pipeline by tenant and name, including its stages.
        /// </summary>
        Task<Pipeline?> ReadByNameAsync(string tenantId, string name, CancellationToken token = default);

        /// <summary>
        /// Update a pipeline and its stages.
        /// </summary>
        Task<Pipeline> UpdateAsync(Pipeline pipeline, CancellationToken token = default);

        /// <summary>
        /// Give a composed pipeline to the one voyage it runs (AG-6.6), in one conditional update: of two dispatches at once, one
        /// gets it.
        /// </summary>
        /// <param name="id">Pipeline identifier.</param>
        /// <param name="voyageId">Voyage that runs it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when this voyage got it; false when another voyage has it, or it is not composed.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when id or voyageId is null or empty.</exception>
        Task<bool> ClaimComposedAsync(string id, string voyageId, CancellationToken token = default);

        /// <summary>
        /// Delete a pipeline and its stages by identifier.
        /// </summary>
        Task DeleteAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Enumerate all pipelines, including their stages.
        /// </summary>
        Task<List<Pipeline>> EnumerateAsync(CancellationToken token = default);

        /// <summary>
        /// Enumerate pipelines with pagination and filtering, including their stages.
        /// </summary>
        Task<EnumerationResult<Pipeline>> EnumerateAsync(EnumerationQuery query, CancellationToken token = default);

        /// <summary>
        /// Enumerate the pipelines (with their stages) one caller may see, paged in the data source with the visibility applied before
        /// counting: rows in <paramref name="tenantId"/>, and when <paramref name="viewerUserId"/> is set only the
        /// tenant-wide rows plus that user's own (the ScopedVisibility.CanView rule for a regular user). Ordered by
        /// creation time in the query order with the id as the tie-break.
        /// </summary>
        /// <param name="tenantId">Visible tenant.</param>
        /// <param name="viewerUserId">Regular user's id, or null for a tenant admin's view of the whole tenant.</param>
        /// <param name="query">Paging and created-range filters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page of visible pipelines (with their stages).</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when <paramref name="tenantId"/> is null or empty.</exception>
        Task<EnumerationResult<Pipeline>> EnumerateVisibleAsync(string tenantId, string? viewerUserId, EnumerationQuery query, CancellationToken token = default);

        /// <summary>
        /// Check if a pipeline exists by identifier.
        /// </summary>
        Task<bool> ExistsAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Check if a pipeline exists by name.
        /// </summary>
        Task<bool> ExistsByNameAsync(string name, CancellationToken token = default);
    }
}
