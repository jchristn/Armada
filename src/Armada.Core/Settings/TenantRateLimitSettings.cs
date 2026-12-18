namespace Armada.Core.Settings
{
    using System;

    /// <summary>
    /// Per-tenant request budgets on a hosted Admiral (2.0.0). Applied only when <c>HostedMode</c> is on: the authenticated
    /// REST and MCP requests of a tenant's people count against one budget per minute and the calls of its employees' runs
    /// against another, and a request over its budget gets 429 with Retry-After. Global admins are not limited, their
    /// employees are.
    /// </summary>
    public class TenantRateLimitSettings
    {
        #region Public-Members

        /// <summary>
        /// Whether the limit applies (in hosted mode). Default true.
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// Requests per tenant per minute, 10 to 1000000. Default 600.
        /// </summary>
        public int RequestsPerMinute
        {
            get => _RequestsPerMinute;
            set
            {
                if (value < 10 || value > 1000000) throw new ArgumentOutOfRangeException(nameof(RequestsPerMinute), "RequestsPerMinute is 10 to 1000000.");
                _RequestsPerMinute = value;
            }
        }

        /// <summary>
        /// Calls per tenant per minute made with the tokens of employees' runs, 10 to 1000000. Default 3000. They have this
        /// budget to themselves, so a busy team of agents cannot use up the requests of the people.
        /// </summary>
        public int EmployeeRequestsPerMinute
        {
            get => _EmployeeRequestsPerMinute;
            set
            {
                if (value < 10 || value > 1000000) throw new ArgumentOutOfRangeException(nameof(EmployeeRequestsPerMinute), "EmployeeRequestsPerMinute is 10 to 1000000.");
                _EmployeeRequestsPerMinute = value;
            }
        }

        #endregion

        #region Private-Members

        private int _EmployeeRequestsPerMinute = 3000;
        private int _RequestsPerMinute = 600;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with the defaults.
        /// </summary>
        public TenantRateLimitSettings()
        {
        }

        #endregion
    }
}
