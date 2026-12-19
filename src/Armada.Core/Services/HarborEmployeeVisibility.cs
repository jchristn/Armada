namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Metrics;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Insights;

    /// <summary>
    /// Which employees a caller sees by name in a Harbor's metrics (AG-9.19). Only callers of the Harbor's own tenant see any, also
    /// when a global administrator asks. The Harbor itself, its owner and an administrator of the tenant see all of them, anyone
    /// else the ones Insights shows them.
    /// </summary>
    internal sealed class HarborEmployeeVisibility
    {
        internal const string OtherTenant = "Only people of this Harbor's own tenant see its work by employee.";
        private readonly DatabaseDriver _Database;
        private readonly AuthorityService? _Authority;

        internal HarborEmployeeVisibility(DatabaseDriver database, AuthorityService? authority)
        {
            _Database = database;
            _Authority = authority;
        }

        internal async Task<HarborEmployeeNames> ResolveAsync(AuthContext caller, Harbor harbor, CancellationToken token)
        {
            string tenantId = harbor.TenantId ?? Constants.DefaultTenantId;
            if (!String.Equals(caller.TenantId ?? Constants.DefaultTenantId, tenantId, StringComparison.Ordinal)) return new HarborEmployeeNames { Withheld = OtherTenant };

            List<OrganizationPlace> places = await _Database.Insights.EnumeratePlacesAsync(tenantId, token).ConfigureAwait(false);
            if (SeesAll(caller, harbor)) return new HarborEmployeeNames { Names = places.ToDictionary(p => p.Id, p => p.Name, StringComparer.Ordinal) };

            OrganizationTree tree = new OrganizationTree(places);
            InsightScope scope;
            try
            {
                scope = await new InsightsAccess(_Database, _Authority).ResolveAsync(caller, tree, token).ConfigureAwait(false);
            }
            catch (UnauthorizedAccessException ex)
            {
                return new HarborEmployeeNames { Withheld = ex.Message };
            }

            HashSet<string> tops = scope.EmployeeIds.ToHashSet(StringComparer.Ordinal);
            return new HarborEmployeeNames
            {
                Names = places.Where(p => scope.Kind == InsightScopeKindEnum.Tenant || tree.ChainOf(p.Id).Any(tops.Contains)).ToDictionary(p => p.Id, p => p.Name, StringComparer.Ordinal),
                IncludesUnattributed = scope.IncludesDirect
            };
        }

        private static bool SeesAll(AuthContext caller, Harbor harbor)
        {
            if (CallerKinds.IsRun(caller)) return false;
            if (caller.CredentialKind == CredentialKindEnum.Harbor) return String.Equals(caller.CredentialScope, harbor.Id, StringComparison.Ordinal);
            return caller.IsAdmin || caller.IsTenantAdmin || (!String.IsNullOrEmpty(caller.UserId) && String.Equals(caller.UserId, harbor.UserId, StringComparison.Ordinal));
        }
    }
}
