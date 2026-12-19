namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for what reviews of seeded changes found (AG-7.15).
    /// </summary>
    public interface IReviewDetectionMethods
    {
        /// <summary>
        /// Store what one review found.
        /// </summary>
        /// <param name="detection">Review.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The review.</returns>
        /// <exception cref="ArgumentNullException">detection is null.</exception>
        Task<ReviewDetection> CreateAsync(ReviewDetection detection, CancellationToken token = default);

        /// <summary>
        /// The reviews of an employee, counted per duty, captain, model and revision, the group measured last first.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="employeeId">Employee.</param>
        /// <param name="limit">Most groups.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The groups.</returns>
        /// <exception cref="ArgumentNullException">tenantId or employeeId is missing.</exception>
        Task<List<ReviewerDetection>> SummarizeAsync(string tenantId, string employeeId, int limit, CancellationToken token = default);

        /// <summary>
        /// The detection rate of an employee on each captain and model, over every revision. The key is that of
        /// <see cref="Services.ReviewerDetectionService.RateKey"/>. A captain whose reviews met no seeded defect is left out.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="employeeId">Employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The rates.</returns>
        /// <exception cref="ArgumentNullException">tenantId or employeeId is missing.</exception>
        Task<Dictionary<string, TrackRecordRate>> ReadRatesAsync(string tenantId, string employeeId, CancellationToken token = default);

        /// <summary>
        /// The tokens that reviews of seeded changes used on a captain and model, whichever employee reviewed. A review whose use was
        /// not recorded is left out.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="captainId">Captain.</param>
        /// <param name="modelIdentity">Identity of its model.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The use, with zero reviews when none is known.</returns>
        /// <exception cref="ArgumentNullException">tenantId, captainId or modelIdentity is missing.</exception>
        Task<ReviewerTokenUse> ReadTokenUseAsync(string tenantId, string captainId, string modelIdentity, CancellationToken token = default);
    }
}
