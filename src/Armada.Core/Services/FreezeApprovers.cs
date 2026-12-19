namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Who may release a freeze: the approver set of the frozen scope. <see cref="FreezeService"/> asks it before a release, and
    /// the inbox to list a guard's freeze for the people who can settle it.
    /// </summary>
    public sealed class FreezeApprovers
    {
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <exception cref="ArgumentNullException">database is null.</exception>
        public FreezeApprovers(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <summary>
        /// Why a person may not release a freeze.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="freeze">The freeze.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The reason, or null when they may.</returns>
        /// <exception cref="ArgumentNullException">caller or freeze is null.</exception>
        public async Task<string?> WhyNotAsync(AuthContext caller, Freeze freeze, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(freeze);
            if (caller.IsAdmin) return null;
            if (freeze.Scope == FreezeScopeEnum.Server) return "Only a global admin can release a freeze of the whole server.";
            if (caller.IsTenantAdmin) return null;
            if (freeze.Scope == FreezeScopeEnum.Tenant) return "Only a tenant admin can release a freeze of the whole tenant.";
            string? employeeId = freeze.ScopeId;
            if (freeze.Scope == FreezeScopeEnum.Lineage)
            {
                Lineage? lineage = await _Database.Lineages.ReadAsync(freeze.ScopeId!, token).ConfigureAwait(false);
                employeeId = lineage?.RootEmployeeId;
                if (lineage != null && employeeId == null)
                    return !String.IsNullOrEmpty(caller.UserId) && lineage.People.Any(p => p.UserId == caller.UserId) ? null : "Only the people this lineage runs for and the tenant admins can release this freeze.";
            }

            Employee? executive = employeeId == null || freeze.TenantId == null ? null : await ExecutiveOfAsync(freeze.TenantId, employeeId, token).ConfigureAwait(false);
            if (executive == null) return "Only a tenant admin can release this freeze.";
            if (!String.IsNullOrEmpty(caller.UserId) && executive.OwnerUserId == caller.UserId) return null;
            if (executive.HasOffice && !String.IsNullOrEmpty(caller.UserId))
            {
                OfficeMember? member = await _Database.OfficeMembers.ReadAsync(executive.TenantId!, executive.Id, caller.UserId, token).ConfigureAwait(false);
                if (member?.CanApprove == true) return null;
            }

            return "Only the approvers of " + executive.Name + " can release this freeze: its owner, the members of its office who may approve, and the tenant admins.";
        }

        // The executive that approves for an employee: itself when it has an office, the nearest one above it that does, or else
        // the top of its tree, as for a proposal.
        private async Task<Employee?> ExecutiveOfAsync(string tenantId, string employeeId, CancellationToken token)
        {
            Dictionary<string, Employee> chain = (await _Database.Employees.EnumerateChainAsync(tenantId, employeeId, token).ConfigureAwait(false)).ToDictionary(e => e.Id, StringComparer.Ordinal);
            chain.Remove(employeeId, out Employee? at);
            while (at != null && !at.HasOffice && at.ParentEmployeeId != null && chain.Remove(at.ParentEmployeeId, out Employee? parent)) at = parent;
            return at;
        }
    }
}
