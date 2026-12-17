namespace Armada.Core.Database.Interfaces
{
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for tenants.
    /// </summary>
    public interface ITenantMethods
    {
        /// <summary>
        /// Create a tenant.
        /// </summary>
        Task<TenantMetadata> CreateAsync(TenantMetadata tenant, CancellationToken token = default);

        /// <summary>
        /// Read a tenant by identifier.
        /// </summary>
        Task<TenantMetadata?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Read a tenant by name.
        /// </summary>
        Task<TenantMetadata?> ReadByNameAsync(string name, CancellationToken token = default);

        /// <summary>
        /// Update a tenant.
        /// </summary>
        Task<TenantMetadata> UpdateAsync(TenantMetadata tenant, CancellationToken token = default);

        /// <summary>
        /// Delete a tenant by identifier.
        /// </summary>
        Task DeleteAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Enumerate all tenants.
        /// </summary>
        Task<List<TenantMetadata>> EnumerateAsync(CancellationToken token = default);

        /// <summary>
        /// Enumerate tenants with pagination and filtering.
        /// </summary>
        Task<EnumerationResult<TenantMetadata>> EnumerateAsync(EnumerationQuery query, CancellationToken token = default);

        /// <summary>
        /// Check if a tenant exists by identifier.
        /// </summary>
        Task<bool> ExistsAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Check if any tenant exists in the database.
        /// Used for first-boot detection.
        /// </summary>
        Task<bool> ExistsAnyAsync(CancellationToken token = default);

        /// <summary>
        /// Read a tenant's entitlements (2.0.0); null when none are stored, which means unlimited.
        /// </summary>
        Task<TenantEntitlements?> ReadEntitlementsAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// Create or replace a tenant's entitlements (2.0.0).
        /// </summary>
        Task<TenantEntitlements> UpsertEntitlementsAsync(TenantEntitlements entitlements, CancellationToken token = default);

        /// <summary>
        /// Enumerate tenants in a lifecycle state (2.0.0), for example those pending deletion.
        /// </summary>
        Task<List<TenantMetadata>> EnumerateByStateAsync(TenantStateEnum state, CancellationToken token = default);

        /// <summary>
        /// Read the stored outcome of a tenant creation by its Idempotency-Key (2.0.0); null when the key is unknown.
        /// </summary>
        Task<TenantCreateRecord?> ReadCreateRecordAsync(string idempotencyKey, CancellationToken token = default);

        /// <summary>
        /// Claim an Idempotency-Key for a tenant creation (2.0.0). False when the key is already claimed.
        /// </summary>
        Task<bool> TryClaimCreateRecordAsync(TenantCreateRecord record, CancellationToken token = default);

        /// <summary>
        /// Store the response of a finished tenant creation under its Idempotency-Key (2.0.0).
        /// </summary>
        Task CompleteCreateRecordAsync(string idempotencyKey, string tenantId, string responseJson, CancellationToken token = default);

        /// <summary>
        /// Release a claimed Idempotency-Key whose creation failed, so the request can be retried (2.0.0).
        /// </summary>
        Task ReleaseCreateRecordAsync(string idempotencyKey, CancellationToken token = default);

        /// <summary>
        /// Delete tenant creation records older than the cutoff (2.0.0). Returns the number deleted.
        /// </summary>
        Task<int> PruneCreateRecordsAsync(DateTime olderThanUtc, CancellationToken token = default);

        /// <summary>
        /// Count a tenant's rows in one of the tables <see cref="TenantHostingStore"/> allows for usage (2.0.0),
        /// optionally only those created in [fromUtc, toUtc).
        /// </summary>
        Task<long> CountRowsAsync(string tenantId, string table, DateTime? fromUtc = null, DateTime? toUtc = null, CancellationToken token = default);

        /// <summary>
        /// Sum one column of a tenant's token usage rows created in [fromUtc, toUtc) (2.0.0).
        /// </summary>
        Task<long> SumTokenUsageAsync(string tenantId, string column, DateTime fromUtc, DateTime toUtc, CancellationToken token = default);

        /// <summary>
        /// Delete every row of the tenant from every table that has a tenant_id column, then the tenant row itself
        /// (2.0.0). Returns the rows deleted per table. Used by the purge after the entity-level cascade.
        /// </summary>
        Task<List<TenantPurgeTableCount>> PurgeRowsAsync(string tenantId, CancellationToken token = default);
    }
}
