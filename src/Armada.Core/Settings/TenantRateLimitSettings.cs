namespace Armada.Core.Settings
{
    using System;

    /// <summary>
    /// Per-tenant request budget on a hosted Admiral (2.0.0). Applied only when <c>HostedMode</c> is on: each tenant's
    /// authenticated REST and MCP requests count against one budget per minute, and a request over it gets 429 with
    /// Retry-After. Global admins are not limited.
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

        #endregion

        #region Private-Members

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
