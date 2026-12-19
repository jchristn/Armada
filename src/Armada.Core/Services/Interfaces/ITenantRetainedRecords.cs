namespace Armada.Core.Services.Interfaces
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;

    /// <summary>
    /// Records that a tenant's plan keeps for a number of days of its own (AG-7.17).
    /// </summary>
    public interface ITenantRetainedRecords
    {
        /// <summary>
        /// What they are.
        /// </summary>
        TenantRetentionKindEnum Kind { get; }

        /// <summary>
        /// Days the server keeps them, read on every pass, or 0 when it keeps them for good.
        /// </summary>
        int ServerDays { get; }

        /// <summary>
        /// Delete those of one tenant that were settled before a time. Open ones stay.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="beforeUtc">Settled before then (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Rows deleted.</returns>
        Task<int> DeleteBeforeAsync(string tenantId, DateTime beforeUtc, CancellationToken token = default);
    }
}
