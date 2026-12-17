namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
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
    }
}
