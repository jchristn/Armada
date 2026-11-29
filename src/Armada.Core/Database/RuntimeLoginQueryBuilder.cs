namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Provider-neutral SQL for runtime login pages and lookups: the caller's visibility, the created-time window, the
    /// <see cref="RuntimeLoginFilter"/> conditions and the sort, shared by all four providers so their pages agree.
    /// </summary>
    internal static class RuntimeLoginQueryBuilder
    {
        #region Internal-Members

        /// <summary>
        /// Columns written on insert, in order. The API key itself is never a column.
        /// </summary>
        internal const string Columns = "id, tenant_id, user_id, name, runtime, harbor_id, host_key, host_platform, mode, config_directory, has_api_key, api_key_preview, api_key_updated_utc, account_email, account_organization, account_plan, status, status_detail, login_expires_utc, last_verified_utc, last_renewed_utc, last_renewal_attempt_utc, last_renewal_outcome, renewal_failure_streak, max_concurrent_missions, notes, active, created_utc, last_update_utc";

        /// <summary>
        /// Parameter names for <see cref="Columns"/>, in order.
        /// </summary>
        internal const string Values = "@id, @tenant_id, @user_id, @name, @runtime, @harbor_id, @host_key, @host_platform, @mode, @config_directory, @has_api_key, @api_key_preview, @api_key_updated_utc, @account_email, @account_organization, @account_plan, @status, @status_detail, @login_expires_utc, @last_verified_utc, @last_renewed_utc, @last_renewal_attempt_utc, @last_renewal_outcome, @renewal_failure_streak, @max_concurrent_missions, @notes, @active, @created_utc, @last_update_utc";

        /// <summary>
        /// SET list for a full update by id.
        /// </summary>
        internal const string UpdateSet = "tenant_id = @tenant_id, user_id = @user_id, name = @name, runtime = @runtime, harbor_id = @harbor_id, host_key = @host_key, host_platform = @host_platform, mode = @mode, config_directory = @config_directory, has_api_key = @has_api_key, api_key_preview = @api_key_preview, api_key_updated_utc = @api_key_updated_utc, account_email = @account_email, account_organization = @account_organization, account_plan = @account_plan, status = @status, status_detail = @status_detail, login_expires_utc = @login_expires_utc, last_verified_utc = @last_verified_utc, last_renewed_utc = @last_renewed_utc, last_renewal_attempt_utc = @last_renewal_attempt_utc, last_renewal_outcome = @last_renewal_outcome, renewal_failure_streak = @renewal_failure_streak, max_concurrent_missions = @max_concurrent_missions, notes = @notes, active = @active, created_utc = @created_utc, last_update_utc = @last_update_utc";

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Host key stored for a Harbor id: the id, or the empty string for the Admiral host.
        /// </summary>
        /// <param name="harborId">Harbor id or null.</param>
        /// <returns>Host key.</returns>
        internal static string HostKey(string? harborId)
        {
            return String.IsNullOrWhiteSpace(harborId) ? String.Empty : harborId.Trim();
        }

        /// <summary>
        /// Build the WHERE and ORDER BY fragments for a page.
        /// </summary>
        /// <param name="query">Paging, order direction and created-time window.</param>
        /// <param name="filter">Filters and sort field.</param>
        /// <param name="scope">Caller visibility.</param>
        /// <param name="idOrder">The id expression for tie breaks; MySQL passes <c>BINARY id</c> so ids compare by byte, as on
        /// the other providers, instead of by its case-insensitive collation.</param>
        /// <returns>The fragments with their parameters.</returns>
        internal static ScopedEnumerationSqlQuery Build(EnumerationQuery query, RuntimeLoginFilter filter, ScopedEnumerationFilter scope, string idOrder = "id")
        {
            if (query == null) query = new EnumerationQuery();
            if (filter == null) filter = new RuntimeLoginFilter();

            List<string> conditions = new List<string>();
            List<QueryParameter> parameters = new List<QueryParameter>();

            if (filter.Runtime.HasValue)
            {
                conditions.Add("runtime = @f_runtime");
                parameters.Add(new QueryParameter("@f_runtime", filter.Runtime.Value.ToString()));
            }

            if (filter.AdmiralHostOnly)
            {
                conditions.Add("host_key = @f_host_key");
                parameters.Add(new QueryParameter("@f_host_key", String.Empty));
            }
            else if (filter.HarborId != null)
            {
                conditions.Add("host_key = @f_host_key");
                parameters.Add(new QueryParameter("@f_host_key", filter.HarborId));
            }

            if (filter.Status.HasValue)
            {
                conditions.Add("status = @f_status");
                parameters.Add(new QueryParameter("@f_status", filter.Status.Value.ToString()));
            }

            if (filter.Name != null)
            {
                conditions.Add("LOWER(name) LIKE @f_name ESCAPE '!'");
                parameters.Add(new QueryParameter("@f_name", "%" + EscapeLike(filter.Name.ToLowerInvariant()) + "%"));
            }

            if (filter.AccountEmail != null)
            {
                conditions.Add("LOWER(account_email) = @f_account_email");
                parameters.Add(new QueryParameter("@f_account_email", filter.AccountEmail.ToLowerInvariant()));
            }

            if (filter.Active.HasValue)
            {
                conditions.Add("active = @f_active");
                parameters.Add(new QueryParameter("@f_active", filter.Active.Value));
            }

            ScopedEnumerationSqlQuery result = ScopedEnumerationQueryBuilder.Build(query, scope, false, conditions);
            result.Parameters.AddRange(parameters);

            string direction = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
            switch (filter.SortBy)
            {
                case RuntimeLoginSortEnum.Name:
                    result.OrderBy = " ORDER BY name " + direction + ", " + idOrder + " " + direction;
                    break;
                case RuntimeLoginSortEnum.LastVerifiedUtc:
                    result.OrderBy = " ORDER BY CASE WHEN last_verified_utc IS NULL THEN 0 ELSE 1 END " + direction + ", last_verified_utc " + direction + ", " + idOrder + " " + direction;
                    break;
                case RuntimeLoginSortEnum.LoginExpiresUtc:
                    // Unknown expiry sorts last in both directions.
                    result.OrderBy = " ORDER BY CASE WHEN login_expires_utc IS NULL THEN 1 ELSE 0 END ASC, login_expires_utc " + direction + ", " + idOrder + " " + direction;
                    break;
                default:
                    // CreatedUtc, and Usage, which the Admiral orders in memory after reading every matching login.
                    break;
            }

            return result;
        }

        #endregion

        #region Private-Methods

        private static string EscapeLike(string value)
        {
            return value.Replace("!", "!!").Replace("%", "!%").Replace("_", "!_");
        }

        #endregion
    }
}
