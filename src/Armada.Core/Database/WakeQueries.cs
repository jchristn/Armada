namespace Armada.Core.Database
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// SQL pieces the lists of standing orders and wakes share.
    /// </summary>
    internal static class WakeQueries
    {
        // A viewer sees what belongs to the employees they can see: tenant-wide ones and their own.
        internal static void RestrictToVisibleEmployees(ScopedEnumerationFilter filter, List<string> conditions, List<QueryParameter> parameters)
        {
            if (!filter.RestrictToViewer) return;
            conditions.Add("employee_id IN (SELECT id FROM employees WHERE scope IS NULL OR scope <> @wq_user_specific OR user_id = @wq_viewer)");
            parameters.Add(new QueryParameter("@wq_user_specific", ScopeEnum.UserSpecific.ToString()));
            parameters.Add(new QueryParameter("@wq_viewer", filter.ViewerUserId ?? ""));
        }

        internal static ScopedEnumerationFilter TenantOnly(ScopedEnumerationFilter filter)
        {
            return new ScopedEnumerationFilter { RestrictTenant = filter.RestrictTenant, TenantId = filter.TenantId, ExcludeTenantId = filter.ExcludeTenantId };
        }

        internal static void Equal(List<string> conditions, List<QueryParameter> parameters, string column, string? value)
        {
            if (value == null) return;
            conditions.Add(column + " = @" + column);
            parameters.Add(new QueryParameter("@" + column, value));
        }
    }
}
