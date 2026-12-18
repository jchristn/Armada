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
    using Armada.Core.Settings;

    /// <summary>
    /// The secrets a personal token may reveal (AG-4.2). A tenant admin sets a token's scope from an elevated session, which
    /// the person-only rules check before this class runs. A scope is suspended while the admin who set it is no longer an
    /// admin of the tenant, until another admin confirms it by setting it again. Only a personal token holds one.
    /// </summary>
    public sealed class RevealScopeService
    {
        #region Public-Members

        /// <summary>
        /// Holds back accounts changed from outside their tenant, or null when nothing does.
        /// </summary>
        public AccountChangeService? AccountChanges { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="settings">Settings; hosted mode is read on every call.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public RevealScopeService(DatabaseDriver database, ArmadaSettings settings)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read the scope of a token: for its owner, the tenant's admins and a global admin.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="credentialId">Token.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The scope, or null when the caller may not know the token.</returns>
        /// <exception cref="ArgumentNullException">The caller is null.</exception>
        public async Task<RevealScope?> ReadAsync(AuthContext caller, string credentialId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            Credential? credential = await FindAsync(caller, credentialId, token).ConfigureAwait(false);
            if (credential == null) return null;
            if (!caller.IsAdmin && !caller.IsTenantAdmin && credential.UserId != caller.UserId) return null;
            return await ScopeOfAsync(credential.Id, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Set the whole scope of a personal token.
        /// </summary>
        /// <param name="caller">A tenant admin's session; the route has checked that it is elevated.</param>
        /// <param name="credentialId">Token.</param>
        /// <param name="secrets">Secrets by id or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The scope, or a refusal.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public async Task<RevealScopeChange> SetAsync(AuthContext caller, string credentialId, List<string> secrets, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(secrets);
            Credential? credential = await FindAsync(caller, credentialId, token).ConfigureAwait(false);
            if (credential == null) return RevealScopeChange.Error(404, "Not found");
            if (!caller.IsAdmin && !caller.IsTenantAdmin) return RevealScopeChange.Error(403, "Only a tenant admin can let a token reveal secrets");
            if (credential.Kind != CredentialKindEnum.Personal) return RevealScopeChange.Error(400, "Only a personal token can reveal secrets. A " + credential.Kind + " credential cannot");
            if (!caller.IsAdmin)
            {
                UserMaster? owner = await _Database.Users.ReadByIdAsync(credential.UserId, token).ConfigureAwait(false);
                if (owner != null && owner.IsAdmin) return RevealScopeChange.Error(403, "Only a global admin may do this with a global admin's credential");
            }

            if (secrets.Count > RevealScopeRequest.MaxSecrets) return RevealScopeChange.Error(400, "A token names at most " + RevealScopeRequest.MaxSecrets + " secrets");
            ActRefusal? held = AccountChanges == null || secrets.Count == 0 ? null : await AccountChanges.CheckAsync(caller, token).ConfigureAwait(false);
            if (held != null) return RevealScopeChange.Refused(held);

            Dictionary<string, SecretRevealScope> before = (await _Database.SecretRevealScopes.EnumerateByCredentialAsync(credential.Id, token).ConfigureAwait(false))
                .ToDictionary(s => s.SecretId, StringComparer.Ordinal);
            List<SecretRevealScope> rows = new List<SecretRevealScope>();
            DateTime now = DateTime.UtcNow;
            foreach (string entry in secrets)
            {
                string key = (entry ?? String.Empty).Trim();
                Secret? secret = key.Length == 0 ? null
                    : key.StartsWith(Constants.SecretIdPrefix, StringComparison.Ordinal)
                        ? await _Database.VaultSecrets.ReadAsync(credential.TenantId, key, token).ConfigureAwait(false)
                        : await _Database.VaultSecrets.ReadByNameAsync(credential.TenantId, key, token).ConfigureAwait(false);
                if (secret == null) return RevealScopeChange.Error(400, "No secret " + (key.Length == 0 ? "with an empty name" : key) + " in the token's tenant");
                if (rows.Any(r => r.SecretId == secret.Id)) continue;
                before.TryGetValue(secret.Id, out SecretRevealScope? previous);
                rows.Add(new SecretRevealScope
                {
                    CredentialId = credential.Id,
                    SecretId = secret.Id,
                    TenantId = credential.TenantId,
                    ScopedByUserId = caller.UserId!,
                    ScopedUtc = now,
                    LastRevealedUtc = previous?.LastRevealedUtc
                });
            }

            await _Database.SecretRevealScopes.ReplaceAsync(credential.TenantId, credential.Id, rows, token).ConfigureAwait(false);
            return RevealScopeChange.Changed(await ScopeOfAsync(credential.Id, token).ConfigureAwait(false));
        }

        /// <summary>
        /// Whether the admin who set a scope still holds the role that let them set it.
        /// </summary>
        /// <param name="scope">Scope row.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the scope is in force.</returns>
        /// <exception cref="ArgumentNullException">The scope is null.</exception>
        public async Task<bool> SetterHoldsRoleAsync(SecretRevealScope scope, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(scope);
            UserMaster? setter = String.IsNullOrEmpty(scope.ScopedByUserId) ? null : await _Database.Users.ReadByIdAsync(scope.ScopedByUserId, token).ConfigureAwait(false);
            if (setter == null || !setter.Active) return false;
            bool sameTenant = String.Equals(setter.TenantId, scope.TenantId, StringComparison.Ordinal);
            if (setter.IsAdmin) return sameTenant || !_Settings.HostedMode;
            return setter.IsTenantAdmin && sameTenant;
        }

        #endregion

        #region Private-Methods

        private async Task<Credential?> FindAsync(AuthContext caller, string credentialId, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(credentialId)) return null;
            Credential? credential = caller.IsAdmin && !_Settings.HostedMode
                ? await _Database.Credentials.ReadByIdAsync(credentialId.Trim(), token).ConfigureAwait(false)
                : await _Database.Credentials.ReadAsync(caller.TenantId ?? "", credentialId.Trim(), token).ConfigureAwait(false);
            return credential;
        }

        private async Task<RevealScope> ScopeOfAsync(string credentialId, CancellationToken token)
        {
            List<SecretRevealScope> rows = await _Database.SecretRevealScopes.EnumerateByCredentialAsync(credentialId, token).ConfigureAwait(false);
            foreach (SecretRevealScope row in rows) row.Suspended = !await SetterHoldsRoleAsync(row, token).ConfigureAwait(false);
            return new RevealScope { CredentialId = credentialId, Secrets = rows };
        }

        #endregion
    }
}
