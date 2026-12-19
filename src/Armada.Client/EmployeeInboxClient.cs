namespace Armada.Client
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Models;

    /// <summary>
    /// An employee's inbox and desk (AG-5.3, AG-5.4): what was filed for it, and the stored summary its prompt reads.
    /// </summary>
    public sealed class EmployeeInboxClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal EmployeeInboxClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// POST /api/v1/employees/{id}/inbox/enumerate: one page of an employee's inbox, newest first.
        /// </summary>
        /// <param name="employeeId">Employee id (emp_) or name.</param>
        /// <param name="query">Paging and filters (state, kind, urgency), or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateEmployeeInbox")]
        public Task<EnumerationResult<EmployeeInboxItem>?> EnumerateAsync(string employeeId, EmployeeInboxEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<EmployeeInboxItem>>($"/api/v1/employees/{ArmadaQueryString.Escape(employeeId)}/inbox/enumerate", query ?? new EmployeeInboxEnumerateRequest(), null, token);
        }

        /// <summary>
        /// GET /api/v1/employees/{id}/desk: an executive's or manager's desk, rebuilt from records when it is stale.
        /// </summary>
        /// <param name="employeeId">Employee id (emp_) or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The desk.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getEmployeeDesk")]
        public Task<Desk?> GetDeskAsync(string employeeId, CancellationToken token = default)
        {
            return _Transport.GetAsync<Desk>($"/api/v1/employees/{ArmadaQueryString.Escape(employeeId)}/desk", null, token);
        }

        #endregion
    }
}
