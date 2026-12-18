namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Ends the sessions of a person whose password changed, so whoever signed in with the old one is out.
    /// </summary>
    public static class UserSessions
    {
        /// <summary>
        /// End every session of a user, with its elevation. Tokens keep working.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="elevation">Holds the elevations, or null when there are none.</param>
        /// <param name="tenantId">Tenant of the user.</param>
        /// <param name="userId">User.</param>
        /// <param name="keepCredentialId">The session that made the change, which goes on, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many sessions ended.</returns>
        /// <exception cref="ArgumentNullException">The database, tenant or user is missing.</exception>
        public static async Task<int> EndAsync(DatabaseDriver database, IElevationService? elevation, string tenantId, string userId, string? keepCredentialId, CancellationToken token = default)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            int ended = 0;
            foreach (Credential credential in await database.Credentials.EnumerateByUserAsync(tenantId, userId, token).ConfigureAwait(false))
            {
                if (credential.Kind != CredentialKindEnum.Session || String.Equals(credential.Id, keepCredentialId, StringComparison.Ordinal)) continue;
                await database.Credentials.DeleteAsync(tenantId, credential.Id, token).ConfigureAwait(false);
                elevation?.End(credential.Id);
                ended++;
            }

            return ended;
        }
    }
}
