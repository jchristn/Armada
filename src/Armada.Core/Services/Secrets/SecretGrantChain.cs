namespace Armada.Core.Services.Secrets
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
    /// Whether a secret grant still gives anything (AG-8.4), which for one that was passed down depends on every grant and
    /// manager above it. Thread safe.
    /// </summary>
    internal sealed class SecretGrantChain
    {
        private const int _MaxDepth = 64;
        private readonly DatabaseDriver _Database;

        internal SecretGrantChain(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <summary>
        /// The state of a grant now.
        /// </summary>
        /// <param name="grant">Grant.</param>
        /// <param name="nowUtc">Now, in UTC.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The state.</returns>
        internal async Task<SecretGrantStateEnum> ReadStateAsync(SecretGrant grant, DateTime nowUtc, CancellationToken token)
        {
            if (grant.RevokedUtc.HasValue) return SecretGrantStateEnum.Revoked;
            if (grant.ExpiresUtc.HasValue && grant.ExpiresUtc.Value <= nowUtc) return SecretGrantStateEnum.Expired;
            SecretGrant at = grant;
            for (int depth = 0; at.SourceGrantId != null; depth++)
            {
                SecretGrant? source = depth >= _MaxDepth ? null : await _Database.SecretGrants.ReadAsync(grant.TenantId, at.SourceGrantId, token).ConfigureAwait(false);
                if (source == null || source.RevokedUtc.HasValue || (source.ExpiresUtc.HasValue && source.ExpiresUtc.Value <= nowUtc)) return SecretGrantStateEnum.Ended;
                if (!source.Delegable || source.EmployeeId == null || at.EmployeeId == null || source.SecretId != grant.SecretId) return SecretGrantStateEnum.Ended;
                List<Employee> above = await _Database.Employees.EnumerateChainAsync(grant.TenantId, at.EmployeeId, token).ConfigureAwait(false);
                Employee? manager = above.FirstOrDefault(e => e.Id == source.EmployeeId);
                if (manager == null || manager.Id == at.EmployeeId || manager.Status != EmployeeStatusEnum.Active) return SecretGrantStateEnum.Ended;
                at = source;
            }

            return SecretGrantStateEnum.Active;
        }

        /// <summary>
        /// Whether a reference that a check declares means a secret of the vault: by its id or name, or by the same place.
        /// </summary>
        /// <param name="reference">Reference.</param>
        /// <param name="secret">Secret.</param>
        /// <returns>True when it does.</returns>
        internal static bool Names(SecretReference reference, Secret secret)
        {
            if (reference.SecretId != null && reference.SecretId == secret.Id) return true;
            if (reference.Provider == SecretProviderEnum.Stored) return reference.Name != null && (reference.Name == secret.Name || reference.Name == secret.Id);
            return reference.Provider == secret.Provider && reference.Key != null && String.Equals(reference.Key, secret.ReferenceKey, StringComparison.Ordinal)
                && (reference.Field == null || reference.Field == secret.ReferenceField);
        }
    }
}
