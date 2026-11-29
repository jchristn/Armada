namespace Armada.Core.Database.Interfaces
{
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for voyages.
    /// </summary>
    public interface IVoyageMethods
    {
        /// <summary>
        /// Create a voyage.
        /// </summary>
        Task<Voyage> CreateAsync(Voyage voyage, CancellationToken token = default);

        /// <summary>
        /// Read a voyage's per-persona captain assignment rows (voyage_captain_assignments), in assignment order. An
        /// empty list means the voyage has no rows: a voyage created before 1.6.0 without a backfill keeps its
        /// assignments in <see cref="Voyage.CaptainOverridesJson"/>.
        /// </summary>
        /// <param name="voyageId">Voyage identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The assignment rows, possibly empty.</returns>
        /// <exception cref="System.ArgumentNullException">The voyage identifier is null or empty.</exception>
        Task<List<CaptainAssignmentOverride>> ReadCaptainAssignmentsAsync(string voyageId, CancellationToken token = default);

        /// <summary>
        /// Read the captain assignments that apply to a voyage: its voyage_captain_assignments rows in assignment order,
        /// or, when it has no rows (a voyage created before 1.6.0 without a backfill), the assignments parsed from its
        /// <see cref="Voyage.CaptainOverridesJson"/> column. Both reads share one connection. A missing voyage, or a
        /// null, empty or malformed JSON column, reads as an empty list.
        /// </summary>
        /// <param name="voyageId">Voyage identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The assignments, possibly empty.</returns>
        /// <exception cref="System.ArgumentNullException">The voyage identifier is null or empty.</exception>
        Task<List<CaptainAssignmentOverride>> ReadEffectiveCaptainAssignmentsAsync(string voyageId, CancellationToken token = default);

        /// <summary>
        /// Read a voyage by identifier.
        /// </summary>
        Task<Voyage?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Update a voyage.
        /// </summary>
        Task<Voyage> UpdateAsync(Voyage voyage, CancellationToken token = default);

        /// <summary>
        /// Delete a voyage by identifier.
        /// </summary>
        Task DeleteAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Enumerate all voyages.
        /// </summary>
        Task<List<Voyage>> EnumerateAsync(CancellationToken token = default);

        /// <summary>
        /// Enumerate voyages with pagination and filtering.
        /// </summary>
        Task<EnumerationResult<Voyage>> EnumerateAsync(EnumerationQuery query, CancellationToken token = default);

        /// <summary>
        /// Enumerate voyages by status.
        /// </summary>
        Task<List<Voyage>> EnumerateByStatusAsync(VoyageStatusEnum status, CancellationToken token = default);

        /// <summary>
        /// Check if a voyage exists by identifier.
        /// </summary>
        Task<bool> ExistsAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Read a voyage by tenant and identifier (tenant-scoped).
        /// </summary>
        Task<Voyage?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Delete a voyage by tenant and identifier (tenant-scoped).
        /// </summary>
        Task DeleteAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Enumerate all voyages in a tenant (tenant-scoped).
        /// </summary>
        Task<List<Voyage>> EnumerateAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// Enumerate voyages with pagination and filtering (tenant-scoped).
        /// </summary>
        Task<EnumerationResult<Voyage>> EnumerateAsync(string tenantId, EnumerationQuery query, CancellationToken token = default);

        /// <summary>
        /// Enumerate voyages by tenant and status (tenant-scoped).
        /// </summary>
        Task<List<Voyage>> EnumerateByStatusAsync(string tenantId, VoyageStatusEnum status, CancellationToken token = default);

        /// <summary>
        /// Check if a voyage exists by tenant and identifier (tenant-scoped).
        /// </summary>
        Task<bool> ExistsAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Read a voyage by tenant, user, and identifier (user-scoped).
        /// </summary>
        Task<Voyage?> ReadAsync(string tenantId, string userId, string id, CancellationToken token = default);

        /// <summary>
        /// Delete a voyage by tenant, user, and identifier (user-scoped).
        /// </summary>
        Task DeleteAsync(string tenantId, string userId, string id, CancellationToken token = default);

        /// <summary>
        /// Enumerate all voyages owned by a user within a tenant (user-scoped).
        /// </summary>
        Task<List<Voyage>> EnumerateAsync(string tenantId, string userId, CancellationToken token = default);

        /// <summary>
        /// Enumerate voyages with pagination and filtering (user-scoped).
        /// </summary>
        Task<EnumerationResult<Voyage>> EnumerateAsync(string tenantId, string userId, EnumerationQuery query, CancellationToken token = default);
    }
}
