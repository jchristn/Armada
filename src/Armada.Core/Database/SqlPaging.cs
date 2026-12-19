namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The tenant, the created range and the page of a list, the same for every table with tenant_id, created_utc and id.
    /// </summary>
    internal static class SqlPaging
    {
        internal static string Where(EnumerationQuery query, string? tenantId, List<string>? extra)
        {
            List<string> conditions = new List<string>();
            if (tenantId != null) conditions.Add("tenant_id = @tenant_id");
            if (query.CreatedAfter.HasValue) conditions.Add("created_utc > @created_after");
            if (query.CreatedBefore.HasValue) conditions.Add("created_utc < @created_before");
            if (extra != null) conditions.AddRange(extra);
            return conditions.Count == 0 ? "" : "WHERE " + String.Join(" AND ", conditions);
        }

        internal static void Bind(BlackBoxSqlDialect sql, DbCommand cmd, EnumerationQuery query, string? tenantId)
        {
            if (tenantId != null) sql.Add(cmd, "@tenant_id", tenantId);
            if (query.CreatedAfter.HasValue) sql.AddDate(cmd, "@created_after", query.CreatedAfter);
            if (query.CreatedBefore.HasValue) sql.AddDate(cmd, "@created_before", query.CreatedBefore);
        }

        internal static string Order(BlackBoxSqlDialect sql, EnumerationQuery query)
        {
            string direction = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
            return " ORDER BY created_utc " + direction + ", id " + direction + sql.Page(query.Offset, query.Limit);
        }
    }
}
