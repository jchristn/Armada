namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Reads the persona a mission runs as, honoring tenant and user scope: a tenant persona visible to the user first,
    /// then a shared persona in the same tenant. Used by routing and by stage time resolution.
    /// </summary>
    public static class PersonaScopeLookup
    {
        #region Public-Methods

        /// <summary>
        /// Read a persona by name as seen by a tenant and user.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="tenantId">Tenant, or null.</param>
        /// <param name="personaName">Persona name.</param>
        /// <param name="userId">User, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The persona, or null when none is visible.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public static async Task<Persona?> ReadAsync(DatabaseDriver database, string? tenantId, string personaName, string? userId = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            if (String.IsNullOrWhiteSpace(personaName)) return null;
            if (!String.IsNullOrEmpty(tenantId))
            {
                Persona? scoped = await database.Personas.ReadByNameAsync(tenantId, personaName, token).ConfigureAwait(false);
                if (scoped != null && (scoped.UserId == null || scoped.UserId == userId || scoped.Scope == ScopeEnum.TenantWide)) return scoped;
            }

            Persona? shared = await database.Personas.ReadByNameAsync(personaName, token).ConfigureAwait(false);
            return shared != null && shared.TenantId == tenantId &&
                (shared.UserId == null || shared.UserId == userId || shared.Scope == ScopeEnum.TenantWide) ? shared : null;
        }

        #endregion
    }
}
