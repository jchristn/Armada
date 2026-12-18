namespace Armada.Core.Services.Authority
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Names the people whose messages opened a lineage. Lineages (AG-2.19) supply it. An act of the lineage must be one that
    /// every one of them could do.
    /// </summary>
    public interface ILineagePeople
    {
        /// <summary>
        /// The people behind a lineage.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="lineageId">Lineage id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>User ids. Empty when the employee acts for its owner alone.</returns>
        Task<List<string>> ReadUserIdsAsync(string tenantId, string lineageId, CancellationToken token = default);
    }
}
