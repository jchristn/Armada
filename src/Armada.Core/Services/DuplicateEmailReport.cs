namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;

    /// <summary>
    /// Emails used by more than one user across tenants (1.8.0). With <c>UniqueEmailAcrossTenants</c> on, the Admiral
    /// logs them at startup: they keep working, but sign-in for them asks which tenant, and the owner should merge or
    /// rename them.
    /// </summary>
    public static class DuplicateEmailReport
    {
        /// <summary>
        /// Most duplicate emails a report returns.
        /// </summary>
        public const int MaxReported = 50;

        /// <summary>
        /// Find emails shared by users in more than one tenant, reading users one page at a time.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Up to <see cref="MaxReported"/> emails, sorted.</returns>
        /// <exception cref="ArgumentNullException">The database is null.</exception>
        public static async Task<List<string>> FindAsync(DatabaseDriver database, CancellationToken token = default)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            Dictionary<string, HashSet<string>> tenantsByEmail = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
            int pageNumber = 1;
            while (true)
            {
                EnumerationQuery query = new EnumerationQuery { PageNumber = pageNumber, PageSize = 1000 };
                EnumerationResult<UserMaster> page = await database.Users.EnumerateAsync(query, token).ConfigureAwait(false);
                foreach (UserMaster user in page.Objects)
                {
                    if (String.IsNullOrEmpty(user.Email) || String.Equals(user.TenantId, Constants.SystemTenantId, StringComparison.Ordinal)) continue;
                    if (!tenantsByEmail.TryGetValue(user.Email, out HashSet<string>? tenants))
                    {
                        tenants = new HashSet<string>(StringComparer.Ordinal);
                        tenantsByEmail[user.Email] = tenants;
                    }
                    tenants.Add(user.TenantId);
                }
                if (page.Objects.Count == 0 || pageNumber >= page.TotalPages) break;
                pageNumber++;
            }
            return tenantsByEmail.Where(kv => kv.Value.Count > 1).Select(kv => kv.Key)
                .OrderBy(e => e, StringComparer.OrdinalIgnoreCase).Take(MaxReported).ToList();
        }
    }
}
