namespace Armada.Core.Services.Authority
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;

    /// <summary>
    /// The part of an employee's authority that the runs of a lineage may use, when something narrower than the employee's
    /// own authority started it: a trigger, whose payload can come from a stranger (AG-5.7). Triggers supply it.
    /// </summary>
    public interface ILineageAuthorityLimit
    {
        /// <summary>
        /// The authority kinds the runs of a lineage may use.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="lineageId">Lineage id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The kinds, or null when nothing narrows the employee's authority.</returns>
        Task<HashSet<AuthorityKindEnum>?> ReadAllowedKindsAsync(string tenantId, string lineageId, CancellationToken token = default);
    }
}
