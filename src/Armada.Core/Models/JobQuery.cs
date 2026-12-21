namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Text;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Filter and page for listing background jobs (newest first). Used by <c>GET /api/v1/jobs</c> when the caller passes
    /// paging or filter parameters, by the dashboard's header indicator (active jobs only), and by maintenance that only
    /// needs jobs in particular states.
    /// </summary>
    public class JobQuery : PagedQuery
    {
        // Server-only inbox policy; callers cannot opt into or override this through JSON.
        internal bool NeedsAttentionOnly { get; set; }

        /// <summary>Server-set filter: job ids to leave out, applied before counting.</summary>
        internal IReadOnlyCollection<string>? ExcludeIds { get; set; } = null;

        /// <summary>Server-set filter: only jobs whose name starts with this text.</summary>
        internal string? NamePrefix { get; set; } = null;

        /// <summary>Server-set filter: only jobs created after the last change of this job.</summary>
        internal string? CreatedAfterJobId { get; set; } = null;

        #region Public-Members

        /// <summary>
        /// Restrict to one tenant. Null for every tenant (global admins and maintenance).
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Restrict to one user within the tenant. Null for every user.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Restrict to these statuses. Empty for every status.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<JobStatusEnum> Statuses
        {
            get { return _Statuses; }
            set { _Statuses = value ?? new List<JobStatusEnum>(); }
        }

        /// <summary>
        /// Restrict to one kind. Null for every kind.
        /// </summary>
        public JobKindEnum? Kind { get; set; } = null;
        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public JobQuery() : base(100)
        {
        }

        #endregion

        #region Private-Members

        private List<JobStatusEnum> _Statuses = new List<JobStatusEnum>();
        #endregion

        #region Public-Methods

        /// <summary>
        /// Read a query from querystring parameters: maxResults, skip, continuationToken, status (comma-separated JobStatusEnum names,
        /// case-insensitive), and kind (a JobKindEnum name).
        /// </summary>
        /// <param name="getter">Returns a querystring value by name, or null. Percent-decoding is done once by the REST
        /// query reader before this method runs. A literal plus sign is treated as a space.</param>
        /// <param name="query">The query, or null when a value is invalid. With no paging or filter parameter the query is
        /// the first page of the default size (there is no unpaged form).</param>
        /// <param name="error">Why a value was rejected, or null.</param>
        /// <returns>True when a query was built.</returns>
        /// <exception cref="ArgumentNullException">getter is null.</exception>
        public static bool TryFromQuerystring(Func<string, string?> getter, out JobQuery? query, out string? error)
        {
            if (getter == null) throw new ArgumentNullException(nameof(getter));
            query = null;
            error = null;

            string? status = Unescape(getter("status"));
            string? kind = Unescape(getter("kind"));
            JobQuery built = new JobQuery();
            built.ApplyPagingQuerystring(getter);
            if (!String.IsNullOrWhiteSpace(status))
            {
                foreach (string part in status.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    if (!Enum.TryParse<JobStatusEnum>(part, true, out JobStatusEnum parsed) || Int32.TryParse(part, out int _))
                    {
                        error = "unknown job status '" + part + "'";
                        return false;
                    }
                    if (!built.Statuses.Contains(parsed)) built.Statuses.Add(parsed);
                }
            }
            if (!String.IsNullOrWhiteSpace(kind))
            {
                if (!Enum.TryParse<JobKindEnum>(kind.Trim(), true, out JobKindEnum parsedKind) || Int32.TryParse(kind, out int _))
                {
                    error = "unknown job kind '" + kind + "'";
                    return false;
                }
                built.Kind = parsedKind;
            }

            query = built;
            return true;
        }

        /// <summary>
        /// Build the WHERE clause (including the leading " WHERE ", or empty) and its named parameters. Parameter names
        /// use the @ prefix, which every supported provider accepts; values are strings.
        /// </summary>
        /// <param name="parameters">Receives the parameters to bind.</param>
        /// <returns>The WHERE clause.</returns>
        public string BuildWhereClause(out List<KeyValuePair<string, object>> parameters)
        {
            parameters = new List<KeyValuePair<string, object>>();
            List<string> clauses = new List<string>();
            if (!String.IsNullOrEmpty(TenantId))
            {
                clauses.Add("tenant_id = @tenant_id");
                parameters.Add(new KeyValuePair<string, object>("@tenant_id", TenantId));
            }
            if (!String.IsNullOrEmpty(UserId))
            {
                clauses.Add("user_id = @user_id");
                parameters.Add(new KeyValuePair<string, object>("@user_id", UserId));
            }
            if (_Statuses.Count > 0)
            {
                StringBuilder inList = new StringBuilder();
                for (int i = 0; i < _Statuses.Count; i++)
                {
                    if (i > 0) inList.Append(", ");
                    inList.Append("@status").Append(i);
                    parameters.Add(new KeyValuePair<string, object>("@status" + i, _Statuses[i].ToString()));
                }
                clauses.Add("status IN (" + inList + ")");
            }
            if (Kind.HasValue)
            {
                clauses.Add("kind = @kind");
                parameters.Add(new KeyValuePair<string, object>("@kind", Kind.Value.ToString()));
            }
            if (!String.IsNullOrEmpty(NamePrefix))
            {
                // Not LIKE: an underscore in an id is a wildcard there.
                clauses.Add("SUBSTR(name, 1, " + NamePrefix.Length.ToString(CultureInfo.InvariantCulture) + ") = @name_prefix");
                parameters.Add(new KeyValuePair<string, object>("@name_prefix", NamePrefix));
            }
            if (!String.IsNullOrEmpty(CreatedAfterJobId))
            {
                clauses.Add("created_utc > (SELECT earlier.last_update_utc FROM jobs earlier WHERE earlier.id = @created_after_job)");
                parameters.Add(new KeyValuePair<string, object>("@created_after_job", CreatedAfterJobId));
            }
            List<KeyValuePair<string, object>> bound = parameters;
            string? excluded = ExcludedIds.Condition("id", ExcludeIds, (name, value) => bound.Add(new KeyValuePair<string, object>(name, value)));
            if (excluded != null) clauses.Add(excluded);
            if (NeedsAttentionOnly)
            {
                clauses.Add("status = 'Failed'");
                // A retry in the same tenant/user operation supersedes the previous attempt, even while running.
                clauses.Add("id IN (SELECT id FROM (SELECT id, ROW_NUMBER() OVER (PARTITION BY tenant_id, user_id, kind, name ORDER BY created_utc DESC, id DESC) AS attempt FROM jobs) ranked WHERE attempt = 1)");
                List<string> ignored = new List<string>();
                for (int i = 0; i < JobActivity.BenignUsageFailures.Length; i++)
                {
                    string key = "@benign_usage" + i;
                    ignored.Add(key);
                    parameters.Add(new KeyValuePair<string, object>(key, JobActivity.BenignUsageFailures[i]));
                }
                clauses.Add("(kind <> 'UsageProbe' OR error_reason IS NULL OR error_reason NOT IN (" + String.Join(",", ignored) + "))");
            }
            return clauses.Count == 0 ? String.Empty : " WHERE " + String.Join(" AND ", clauses);
        }

        /// <summary>
        /// Wrap a page of rows and the total count in an enumeration result for this query.
        /// </summary>
        /// <param name="page">Rows of the current page.</param>
        /// <param name="total">Total matching rows.</param>
        /// <returns>The result.</returns>
        public EnumerationResult<Job> ToResult(List<Job> page, long total)
        {
            return EnumerationResult<Job>.Create(this, page, total);
        }
        #endregion

        #region Private-Methods

        private static string? Unescape(string? value)
        {
            if (String.IsNullOrEmpty(value)) return value;
            return value.Replace('+', ' ');
        }
        #endregion
    }
}
