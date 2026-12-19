namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics.Metrics;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Employee and organization telemetry on the Armada meter (AG-1.33): <c>armada.employees.count</c> by status and kind,
    /// <c>armada.org.depth</c> and <c>armada.org.span</c>. The health check refreshes them at most once per
    /// <see cref="RefreshInterval"/>, and a scrape reads the last values and never the database. No name or id becomes a
    /// label. Thread safe.
    /// </summary>
    public sealed class OrganizationTelemetry
    {
        #region Public-Members

        /// <summary>
        /// Shortest time between two reads of the database.
        /// </summary>
        public static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(1);

        /// <summary>
        /// Kind of an employee with an office.
        /// </summary>
        public const string ExecutiveKind = "executive";

        /// <summary>
        /// Kind of an employee that others report to.
        /// </summary>
        public const string ManagerKind = "manager";

        /// <summary>
        /// Kind of an employee that nobody reports to.
        /// </summary>
        public const string ContributorKind = "contributor";

        /// <summary>
        /// Kind of an employee that another system runs.
        /// </summary>
        public const string RemoteKind = "remote";

        #endregion

        #region Private-Members

        private static readonly string[] _Kinds = { ExecutiveKind, ManagerKind, ContributorKind, RemoteKind };
        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Histogram<long> _Span = _Meter.CreateHistogram<long>("armada.org.span", null, "Direct reports per manager", null,
            new InstrumentAdvice<long> { HistogramBucketBoundaries = new long[] { 1, 2, 3, 5, 8, 12, 20, 35, 50, 100 } });
        private static volatile EmployeeCensus? _Census;
        private static readonly ObservableGauge<long> _Count = _Meter.CreateObservableGauge<long>("armada.employees.count", ObserveCount, null, "Employees by status and kind");
        private static readonly ObservableGauge<long> _Depth = _Meter.CreateObservableGauge<long>("armada.org.depth", ObserveDepth, null, "Levels below the root in the deepest organization");

        private readonly DatabaseDriver _Database;
        private readonly SemaphoreSlim _Gate = new SemaphoreSlim(1, 1);
        private DateTime? _RefreshedUtc = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public OrganizationTelemetry(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Count the employees and publish the result, unless the last count is younger than <see cref="RefreshInterval"/>.
        /// </summary>
        /// <param name="nowUtc">Current time.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the database was read.</returns>
        public async Task<bool> RefreshAsync(DateTime nowUtc, CancellationToken token = default)
        {
            await _Gate.WaitAsync(token).ConfigureAwait(false);
            try
            {
                if (_RefreshedUtc.HasValue && nowUtc >= _RefreshedUtc.Value && nowUtc - _RefreshedUtc.Value < RefreshInterval) return false;
                Publish(await _Database.Employees.ReadCensusAsync(token).ConfigureAwait(false));
                _RefreshedUtc = nowUtc;
                return true;
            }
            finally
            {
                _Gate.Release();
            }
        }

        /// <summary>
        /// Publish a census: the gauges show it until the next one, and the span histogram gets one value per manager.
        /// </summary>
        /// <param name="census">Census.</param>
        /// <exception cref="ArgumentNullException">Thrown when census is null.</exception>
        public static void Publish(EmployeeCensus census)
        {
            if (census == null) throw new ArgumentNullException(nameof(census));
            _Census = census;
            if (!_Span.Enabled) return;
            foreach (ManagerSpan span in census.Spans)
                for (long i = 0; i < span.Managers; i++) _Span.Record(span.DirectReports);
        }

        /// <summary>
        /// The kind label of a group. An office comes first, then running elsewhere, then managing others.
        /// </summary>
        /// <param name="group">Group.</param>
        /// <returns>One of the four kinds.</returns>
        /// <exception cref="ArgumentNullException">Thrown when group is null.</exception>
        public static string KindOf(EmployeeCensusGroup group)
        {
            if (group == null) throw new ArgumentNullException(nameof(group));
            if (group.HasOffice) return ExecutiveKind;
            if (group.RuntimeKind == EmployeeRuntimeKindEnum.Remote) return RemoteKind;
            return group.HasReports ? ManagerKind : ContributorKind;
        }

        #endregion

        #region Private-Methods

        // Every status and kind is reported, zeros included, so a group that empties does not keep its last value.
        private static IEnumerable<Measurement<long>> ObserveCount()
        {
            EmployeeCensus? census = _Census;
            if (census == null) yield break;
            foreach (EmployeeStatusEnum status in Enum.GetValues<EmployeeStatusEnum>())
            {
                foreach (string kind in _Kinds)
                {
                    long employees = 0;
                    foreach (EmployeeCensusGroup group in census.Groups)
                        if (group.Status == status && KindOf(group) == kind) employees += group.Employees;
                    yield return new Measurement<long>(employees,
                        new KeyValuePair<string, object?>("status", TelemetryLabel.Name(status)),
                        new KeyValuePair<string, object?>("kind", kind));
                }
            }
        }

        private static IEnumerable<Measurement<long>> ObserveDepth()
        {
            EmployeeCensus? census = _Census;
            if (census == null) yield break;
            yield return new Measurement<long>(census.Depth);
        }

        #endregion
    }
}
