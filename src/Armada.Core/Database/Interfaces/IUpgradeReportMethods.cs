namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Stored upgrade reports (AG-1.7).
    /// </summary>
    public interface IUpgradeReportMethods
    {
        /// <summary>
        /// The report of the upgrade that began last.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The report, or null when the database was never upgraded.</returns>
        Task<UpgradeReport?> ReadLatestAsync(CancellationToken token = default);

        /// <summary>
        /// Change the report of the upgrade in progress, or begin one, and store it. The read and the write are one
        /// transaction.
        /// </summary>
        /// <param name="change">Changes the report in place.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored report.</returns>
        /// <exception cref="ArgumentNullException">Thrown when change is null.</exception>
        Task<UpgradeReport> ChangeAsync(Action<UpgradeReport> change, CancellationToken token = default);

        /// <summary>
        /// The report a person has seen last on one kind of client.
        /// </summary>
        /// <param name="userId">Person.</param>
        /// <param name="client">Kind of client.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The report's id, or null when the person has seen none there.</returns>
        /// <exception cref="ArgumentNullException">Thrown when userId is empty.</exception>
        Task<string?> ReadSeenAsync(string userId, CredentialClientEnum client, CancellationToken token = default);

        /// <summary>
        /// Record that a person has seen a report on one kind of client. Safe to repeat.
        /// </summary>
        /// <param name="tenantId">Tenant of the person.</param>
        /// <param name="userId">Person.</param>
        /// <param name="client">Kind of client.</param>
        /// <param name="reportId">Report.</param>
        /// <param name="seenUtc">When.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an id is empty.</exception>
        Task MarkSeenAsync(string tenantId, string userId, CredentialClientEnum client, string reportId, DateTime seenUtc, CancellationToken token = default);
    }
}
