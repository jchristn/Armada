namespace Armada.Core.Services.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;

    /// <summary>
    /// What a caller may see in Insights. It is always the caller's own tenant, also for an administrator of the server. A
    /// tenant administrator sees all of it, another person the organizations whose executive they may talk to, and an employee
    /// its own subtree unless it holds ReadAcross.
    /// </summary>
    internal sealed class InsightsAccess
    {
        private const int _MaxScopes = 100;
        private readonly DatabaseDriver _Database;
        private readonly AuthorityService? _Authority;

        internal InsightsAccess(DatabaseDriver database, AuthorityService? authority)
        {
            _Database = database;
            _Authority = authority;
        }

        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is the run of no employee.</exception>
        internal async Task<InsightScope> ResolveAsync(AuthContext caller, OrganizationTree tree, CancellationToken token)
        {
            string tenantId = caller.TenantId ?? Constants.DefaultTenantId;
            if (CallerKinds.IsRun(caller))
            {
                if (String.IsNullOrEmpty(caller.EmployeeId)) throw new UnauthorizedAccessException("This run belongs to no employee, so it has no team whose Insights it could read.");
                List<string> tops = new List<string> { caller.EmployeeId };
                List<AuthorityItem> held = (await _Database.AuthorityItems.EnumerateHeldAsync(tenantId, caller.EmployeeId, token).ConfigureAwait(false)).Where(i => i.Kind == AuthorityKindEnum.ReadAcross).ToList();
                if (held.Count > 0 && _Authority != null) await _Authority.ResolveAsync(held, DateTime.UtcNow, token).ConfigureAwait(false);
                foreach (AuthorityItem item in held.Where(i => _Authority != null && i.State == AuthorityItemStateEnum.Active))
                {
                    // An item with no scope, or with any, reads the whole tenant.
                    List<string> values = item.Scopes.Where(s => s.Kind == AuthorityScopeKindEnum.Subtree).Select(s => s.Value).ToList();
                    if (values.Count == 0 || values.Contains(AuthorityScope.Any)) return new InsightScope();
                    tops.AddRange(values);
                }

                return new InsightScope { Kind = InsightScopeKindEnum.Subtree, EmployeeIds = tops.Distinct(StringComparer.Ordinal).Take(_MaxScopes).ToList(), IncludesDirect = false };
            }

            if (caller.IsAdmin || caller.IsTenantAdmin) return new InsightScope();
            OfficeService offices = new OfficeService(_Database);
            List<string> executives = new List<string>();
            foreach (OrganizationPlace place in tree.Places.Where(p => p.HasOffice && !p.Retired).OrderBy(p => p.Id, StringComparer.Ordinal))
            {
                // An executive with no owner, such as the built-in one after an upgrade, has no office yet: its work is many people's.
                Employee? executive = await _Database.Employees.ReadAsync(tenantId, place.Id, token).ConfigureAwait(false);
                if (executive?.OwnerUserId != null && await offices.CanConverseAsync(caller, executive, token).ConfigureAwait(false)) executives.Add(place.Id);
            }

            return new InsightScope { Kind = InsightScopeKindEnum.Offices, EmployeeIds = executives.Take(_MaxScopes).ToList(), IncludesDirect = false };
        }

        /// <exception cref="KeyNotFoundException">Thrown when a filter names an employee that the caller does not see.</exception>
        internal static void Check(InsightScope scope, OrganizationTree tree, string? employeeId, bool executive)
        {
            if (employeeId == null) return;
            if (executive && (employeeId == InsightScopes.Direct || employeeId == InsightScopes.Unattributed))
            {
                if (scope.IncludesDirect) return;
                throw new KeyNotFoundException("Only a tenant administrator sees the work that has no executive.");
            }

            List<string> chain = tree.ChainOf(employeeId);
            bool visible = chain.Count > 0 && (scope.Kind == InsightScopeKindEnum.Tenant || chain.Any(id => scope.EmployeeIds.Contains(id)));
            if (!visible) throw new KeyNotFoundException("Employee not found: " + employeeId);
        }
    }
}
