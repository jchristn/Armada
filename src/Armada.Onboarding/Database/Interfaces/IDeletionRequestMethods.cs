namespace Armada.Onboarding.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Deletion requests.
    /// </summary>
    public interface IDeletionRequestMethods
    {
        /// <summary>
        /// Insert a request.
        /// </summary>
        /// <param name="request">Request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The request.</returns>
        Task<DeletionRequest> CreateAsync(DeletionRequest request, CancellationToken token = default);

        /// <summary>
        /// An account's newest request.
        /// </summary>
        /// <param name="accountId">Account id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Request or null.</returns>
        Task<DeletionRequest?> ReadLatestByAccountAsync(string accountId, CancellationToken token = default);

        /// <summary>
        /// Update a request.
        /// </summary>
        /// <param name="request">Request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The request.</returns>
        Task<DeletionRequest> UpdateAsync(DeletionRequest request, CancellationToken token = default);

        /// <summary>
        /// Requests past their purge time, not cancelled and not completed.
        /// </summary>
        /// <param name="now">Now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Requests.</returns>
        Task<List<DeletionRequest>> ListDueAsync(DateTime now, CancellationToken token = default);
    }
}
