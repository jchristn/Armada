namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for the attention ledger. Rows are only added.
    /// </summary>
    public interface IAttentionEventMethods
    {
        /// <summary>Add one human act.</summary>
        Task<AttentionEvent> CreateAsync(AttentionEvent attention, CancellationToken token = default);

        /// <summary>The acts of a tenant in [fromUtc, toUtc), oldest first.</summary>
        Task<List<AttentionEvent>> EnumerateAsync(string tenantId, DateTime fromUtc, DateTime toUtc, CancellationToken token = default);
    }
}
