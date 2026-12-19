namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// The desk of each executive and manager (AG-5.4): stored, and rebuilt from the records when one of them changed since it
    /// was built (a record's change marks the tenant's desks stale) or when it is older than <see cref="MaxAge"/>. A model's
    /// recollection never writes it. The prompt's organization section and the office's desk panel read it here.
    /// </summary>
    public sealed class DeskService
    {
        #region Public-Members

        /// <summary>
        /// Oldest a stored desk is read without a rebuild, as a net for a change no event announced.
        /// </summary>
        public static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(5);

        /// <summary>
        /// The reader of wake outcomes (the wake scheduler's), or null for none.
        /// </summary>
        public IDeskWakeReader? Wakes { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly string _Header = "[DeskService] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule? _Logging;
        private readonly TimeProvider _Time;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="logging">Logging module, or null.</param>
        /// <param name="time">Clock, or null for the system's.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public DeskService(DatabaseDriver database, LoggingModule? logging = null, TimeProvider? time = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging;
            _Time = time ?? TimeProvider.System;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether an employee keeps a desk: an executive, or a manager with direct reports.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it does.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employee is null.</exception>
        public async Task<bool> KeepsDeskAsync(Employee employee, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(employee);
            if (employee.HasOffice) return true;
            return (await _Database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(employee.TenantId ?? Constants.DefaultTenantId),
                new EmployeeCriteria { ParentEmployeeId = employee.Id, ExcludeRetired = true }, token).ConfigureAwait(false)).Count > 0;
        }

        /// <summary>
        /// Read an employee's desk: the stored one while it is current, else one rebuilt from the records and stored.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The desk.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employee is null.</exception>
        public async Task<Desk> ReadAsync(Employee employee, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(employee);
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            StoredDesk? stored = await _Database.Desks.ReadAsync(employee.Id, token).ConfigureAwait(false);
            if (stored != null && !stored.Stale && now - stored.Desk.BuiltUtc < MaxAge) return stored.Desk;
            return await RebuildAsync(employee, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Rebuild an employee's desk from the records and store it.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The desk.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employee is null.</exception>
        public async Task<Desk> RebuildAsync(Employee employee, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(employee);
            Desk desk = await new DeskBuilder(_Database, Wakes).BuildAsync(employee, _Time.GetUtcNow().UtcDateTime, token).ConfigureAwait(false);
            try
            {
                await _Database.Desks.UpsertAsync(desk, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                // The desk is still right; only the stored copy is older.
                _Logging?.Warn(_Header + "could not store the desk of " + employee.Id + ": " + ex.Message);
            }

            return desk;
        }

        /// <summary>
        /// Mark the desks of a tenant stale after a record they read changed: a mission, a voyage, an objective, a task, a
        /// proposal, an escalation, a freeze, a wake or a report.
        /// </summary>
        /// <param name="tenantId">Tenant id, or null for every tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task MarkStaleAsync(string? tenantId, CancellationToken token = default)
        {
            try
            {
                await _Database.Desks.MarkStaleAsync(tenantId, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging?.Debug(_Header + "could not mark desks stale: " + ex.Message);
            }
        }

        #endregion
    }
}
