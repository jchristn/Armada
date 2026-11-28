namespace Armada.Client.Models
{
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Paging and filters for listing runtime logins: the shared enumeration contract (PageNumber, PageSize 1 to 1000
    /// default 10, Order, CreatedAfter, CreatedBefore, and Status as a login status name) plus login filters. Sent as
    /// the querystring of <c>GET /api/v1/runtime-logins</c> or the body of <c>POST /api/v1/runtime-logins/enumerate</c>.
    /// Not thread safe.
    /// </summary>
    public class RuntimeLoginQuery : EnumerationQuery
    {
        #region Public-Members

        /// <summary>
        /// Only logins for this runtime, or null.
        /// </summary>
        public AgentRuntimeEnum? Runtime { get; set; } = null;

        /// <summary>
        /// Only logins on this Harbor (hbr_ prefix), or null.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// Only logins on the Admiral host. Default false.
        /// </summary>
        public bool AdmiralHostOnly { get; set; } = false;

        /// <summary>
        /// Only logins whose name contains this text, without regard to case, or null.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Only logins whose account email equals this value, without regard to case, or null.
        /// </summary>
        public string? AccountEmail { get; set; } = null;

        /// <summary>
        /// Only active (true) or inactive (false) logins, or null for both.
        /// </summary>
        public bool? Active { get; set; } = null;

        /// <summary>
        /// Field the page is ordered by: CreatedUtc (default), Name, LastVerifiedUtc, LoginExpiresUtc (unknown expiry
        /// last) or Usage (binding window percent used, unknown usage last, ranked by the Admiral over the whole match).
        /// Order sets the direction: CreatedAscending is ascending, CreatedDescending descending.
        /// </summary>
        public RuntimeLoginSortEnum SortBy { get; set; } = RuntimeLoginSortEnum.CreatedUtc;

        /// <summary>
        /// Whether each returned login carries its compact usage summary (<c>RuntimeLogin.Usage</c>). Default false.
        /// </summary>
        public bool IncludeUsage { get; set; } = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public RuntimeLoginQuery()
        {
        }

        #endregion
    }
}
