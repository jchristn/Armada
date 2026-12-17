namespace Armada.Client
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Organization API calls (<c>/api/v1/organization</c>): who reports to whom, as far as the caller may see.
    /// </summary>
    public sealed class OrganizationClient
    {
        #region Private-Members

        private const string Root = "/api/v1/organization/tree";
        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal OrganizationClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// GET /api/v1/organization/tree: one page of whole trees, by the name of the root.
        /// </summary>
        /// <param name="page">Paging: MaxResults (1 to 1000), then Skip or ContinuationToken. Null for the first records.</param>
        /// <param name="includeRetired">Whether retired employees are shown.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getOrganizationTree")]
        public Task<EnumerationResult<OrganizationTreeNode>?> GetTreeAsync(PagedQuery? page = null, bool includeRetired = false, CancellationToken token = default)
        {
            string paging = PagingArguments.Querystring(page ?? new PagedQuery(100));
            return _Transport.GetAsync<EnumerationResult<OrganizationTreeNode>>($"{Root}{paging}{(includeRetired ? "&includeRetired=true" : "")}", null, token);
        }

        /// <summary>
        /// GET /api/v1/organization/tree/{id}: an employee with everyone below it.
        /// </summary>
        /// <param name="employeeId">Employee at the top (emp_ prefix).</param>
        /// <param name="includeRetired">Whether retired employees are shown.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee and its team.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="employeeId"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (404 when not visible), timeout, or transport failure.</exception>
        [DashboardExport("getOrganizationSubtree")]
        public Task<OrganizationTreeNode?> GetSubtreeAsync(string employeeId, bool includeRetired = false, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(employeeId);
            return _Transport.GetAsync<OrganizationTreeNode>($"{Root}/{ArmadaQueryString.Escape(employeeId)}{(includeRetired ? "?includeRetired=true" : "")}", null, token);
        }

        #endregion
    }
}
