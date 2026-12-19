namespace Armada.Core.Services
{
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;

    /// <summary>
    /// Who may read a record that employees made between themselves: an administrator of its tenant, the person it runs for,
    /// the employees in it, and the people its lineage answers to.
    /// </summary>
    internal static class OrganizationRecordAccess
    {
        internal static async Task<bool> CanSeeAsync(DatabaseDriver database, AuthContext caller, string? tenantId, string? userId, string? lineageId, Func<string, bool> takesPart, CancellationToken token)
        {
            if (caller.IsAdmin) return true;
            if (!String.Equals(caller.TenantId, tenantId, StringComparison.Ordinal)) return false;
            if (caller.IsTenantAdmin) return true;
            if (!String.IsNullOrEmpty(caller.EmployeeId) && takesPart(caller.EmployeeId)) return true;
            if (String.IsNullOrEmpty(caller.UserId)) return false;
            if (caller.UserId == userId) return true;
            if (String.IsNullOrEmpty(lineageId)) return false;
            Lineage? lineage = await database.Lineages.ReadAsync(lineageId, token).ConfigureAwait(false);
            return lineage != null && lineage.People.Any(p => p.UserId == caller.UserId);
        }
    }
}
