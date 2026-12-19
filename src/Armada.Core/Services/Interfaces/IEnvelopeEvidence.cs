namespace Armada.Core.Services.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Where the measured envelope reads an employee's attempts from (AG-6.1). The default reads the dispatched plan
    /// slices and their missions; the first-pass rate by size band of AG-6.5 can replace it.
    /// </summary>
    public interface IEnvelopeEvidence
    {
        /// <summary>
        /// The latest first attempts of an employee at slices with an estimate, newest first.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="employeeId">Employee.</param>
        /// <param name="limit">Most attempts.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Attempts.</returns>
        Task<List<EnvelopeAttempt>> ReadAttemptsAsync(string tenantId, string employeeId, int limit, CancellationToken token = default);
    }
}
