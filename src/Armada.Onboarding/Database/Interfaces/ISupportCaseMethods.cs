namespace Armada.Onboarding.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Support cases.
    /// </summary>
    public interface ISupportCaseMethods
    {
        /// <summary>
        /// Insert a case.
        /// </summary>
        /// <param name="supportCase">Case.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The case.</returns>
        Task<SupportCase> CreateAsync(SupportCase supportCase, CancellationToken token = default);

        /// <summary>
        /// Read by id (without messages).
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Case or null.</returns>
        Task<SupportCase?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Update a case.
        /// </summary>
        /// <param name="supportCase">Case.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The case.</returns>
        Task<SupportCase> UpdateAsync(SupportCase supportCase, CancellationToken token = default);

        /// <summary>
        /// Cases, most recently updated first.
        /// </summary>
        /// <param name="tenantId">Only this tenant, or null.</param>
        /// <param name="userId">Only this user, or null.</param>
        /// <param name="status">Only this status, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Cases.</returns>
        Task<List<SupportCase>> ListAsync(string? tenantId, string? userId, SupportCaseStatusEnum? status, CancellationToken token = default);
    }
}
