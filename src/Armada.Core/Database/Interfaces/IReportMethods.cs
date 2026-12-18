namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Reports and briefs (AG-5.10). A report is written once and never changed.
    /// </summary>
    public interface IReportMethods
    {
        /// <summary>
        /// Store a report.
        /// </summary>
        /// <param name="report">Report.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored report.</returns>
        /// <exception cref="ArgumentNullException">Thrown when report is null.</exception>
        Task<Report> CreateAsync(Report report, CancellationToken token = default);

        /// <summary>
        /// Read a report.
        /// </summary>
        /// <param name="id">Report id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The report, or null.</returns>
        Task<Report?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// One page of reports, newest first.
        /// </summary>
        /// <param name="criteria">Filters.</param>
        /// <param name="query">Paging and the created-time range.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        Task<EnumerationResult<Report>> EnumerateAsync(ReportCriteria criteria, EnumerationQuery query, CancellationToken token = default);

        /// <summary>
        /// The newest report of an employee, of one kind or of any.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="kind">Kind, or null for any.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The report, or null.</returns>
        Task<Report?> ReadLatestAsync(string employeeId, ReportKindEnum? kind, CancellationToken token = default);

        /// <summary>
        /// Remove reports filed before a time.
        /// </summary>
        /// <param name="beforeUtc">Time, UTC.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many were removed.</returns>
        Task<int> DeleteBeforeAsync(DateTime beforeUtc, CancellationToken token = default);
    }
}
