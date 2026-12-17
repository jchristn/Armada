namespace Armada.Server
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Body of <c>POST /api/v1/runtime-logins/enumerate</c> and the query of <c>GET /api/v1/runtime-logins</c>: the shared
    /// paging contract (MaxResults 1 to 1000 default 10, Skip, ContinuationToken, Order, CreatedAfter, CreatedBefore) plus login filters.
    /// <see cref="EnumerationQuery.Status"/> filters by login status (Unverified, SignedIn, SignedOut, Expired,
    /// Unreachable, Error). Querystring values override the body. Not thread safe.
    /// </summary>
    public class RuntimeLoginEnumerateRequest : EnumerationQuery
    {
        /// <summary>
        /// Only logins for this runtime, or null for every runtime.
        /// </summary>
        public AgentRuntimeEnum? Runtime { get; set; } = null;

        /// <summary>
        /// Only logins hosted on this Harbor (hbr_ prefix), or null for every host.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// Only logins hosted on the Admiral host. Default false.
        /// </summary>
        public bool AdmiralHostOnly { get; set; } = false;

        /// <summary>
        /// Only logins whose name contains this text, without regard to case.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Only logins whose account email equals this value, without regard to case.
        /// </summary>
        public string? AccountEmail { get; set; } = null;

        /// <summary>
        /// Only active (true) or inactive (false) logins, or null for both.
        /// </summary>
        public bool? Active { get; set; } = null;

        /// <summary>
        /// Field the page is ordered by: CreatedUtc (default), Name, LastVerifiedUtc, LoginExpiresUtc (unknown expiry last) or Usage (binding window percent used, unknown usage last). Order sets the direction: CreatedAscending is ascending, CreatedDescending descending.
        /// </summary>
        public RuntimeLoginSortEnum SortBy { get; set; } = RuntimeLoginSortEnum.CreatedUtc;

        /// <summary>
        /// Whether each row carries <see cref="RuntimeLogin.Usage"/>, its compact usage summary. Default false (rows have
        /// no Usage field).
        /// </summary>
        public bool IncludeUsage { get; set; } = false;

        /// <summary>
        /// Apply querystring overrides for the paging fields and the login filters.
        /// </summary>
        /// <param name="queryGetter">Returns a querystring value by key, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="queryGetter"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a filter value is not valid.</exception>
        public void ApplyLoginQuerystring(Func<string, string?> queryGetter)
        {
            ArgumentNullException.ThrowIfNull(queryGetter);
            ApplyQuerystringOverrides(queryGetter);
            string? val = queryGetter("runtime");
            if (!String.IsNullOrEmpty(val))
                Runtime = Enum.TryParse(val, true, out AgentRuntimeEnum runtime) && Enum.IsDefined(runtime) ? runtime : throw new ArgumentException("Invalid runtime: " + val + ".");
            val = queryGetter("harborId");
            if (!String.IsNullOrEmpty(val)) HarborId = val;
            val = queryGetter("admiralHostOnly");
            if (!String.IsNullOrEmpty(val)) AdmiralHostOnly = Boolean.TryParse(val, out bool admiral) ? admiral : throw new ArgumentException("admiralHostOnly must be true or false.");
            val = queryGetter("name");
            if (!String.IsNullOrEmpty(val)) Name = val;
            val = queryGetter("accountEmail");
            if (!String.IsNullOrEmpty(val)) AccountEmail = val;
            val = queryGetter("active");
            if (!String.IsNullOrEmpty(val)) Active = Boolean.TryParse(val, out bool active) ? active : throw new ArgumentException("active must be true or false.");
            val = queryGetter("sortBy");
            if (!String.IsNullOrEmpty(val))
                SortBy = Enum.TryParse(val, true, out RuntimeLoginSortEnum sort) && Enum.IsDefined(sort) ? sort : throw new ArgumentException("sortBy must be CreatedUtc, Name, LastVerifiedUtc, LoginExpiresUtc or Usage.");
            val = queryGetter("includeUsage");
            if (!String.IsNullOrEmpty(val)) IncludeUsage = Boolean.TryParse(val, out bool usage) ? usage : throw new ArgumentException("includeUsage must be true or false.");
        }

        /// <summary>
        /// Build the storage filter.
        /// </summary>
        /// <returns>The filter.</returns>
        /// <exception cref="ArgumentException">Thrown when Status is not a login status.</exception>
        public RuntimeLoginFilter ToFilter()
        {
            RuntimeLoginStatusEnum? status = null;
            if (!String.IsNullOrWhiteSpace(Status))
                status = Enum.TryParse(Status, true, out RuntimeLoginStatusEnum parsed) && Enum.IsDefined(parsed) ? parsed
                    : throw new ArgumentException("status must be one of " + String.Join(", ", Enum.GetNames<RuntimeLoginStatusEnum>()) + ".");
            return new RuntimeLoginFilter
            {
                Runtime = Runtime,
                HarborId = HarborId,
                AdmiralHostOnly = AdmiralHostOnly,
                Status = status,
                Name = Name,
                AccountEmail = AccountEmail,
                Active = Active,
                SortBy = SortBy
            };
        }
    }
}
