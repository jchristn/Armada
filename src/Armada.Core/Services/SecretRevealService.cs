namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Reveals a secret of the vault (AG-4.2, D9). Two callers may: a tenant admin's elevated session, which gives a reason,
    /// and a personal token whose reveal scope names the secret, which gives none. Every other credential is refused, and so is
    /// traffic that came through the remote-access relay. Each reveal is recorded before the value leaves, names the token and
    /// the admin who scoped it when a token asked, and is announced through <see cref="OnRevealed"/>. On a hosted Admiral a
    /// global admin reveals only the secrets of their own tenant.
    /// </summary>
    public sealed class SecretRevealService
    {
        #region Public-Members

        /// <summary>
        /// Holds back accounts changed from outside their tenant, or null when nothing does.
        /// </summary>
        public AccountChangeService? AccountChanges { get; set; } = null;

        /// <summary>
        /// Called after a reveal was recorded, for example to send secret.revealed. Null calls nothing.
        /// </summary>
        public Action<Reveal>? OnRevealed { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly string _Header = "[SecretRevealService] ";
        private readonly DatabaseDriver _Database;
        private readonly ISecretStore _Store;
        private readonly IElevationService _Elevation;
        private readonly RevealScopeService _Scopes;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="store">Secret store.</param>
        /// <param name="elevation">Checks that a session's person is present.</param>
        /// <param name="scopes">Reveal scopes of personal tokens.</param>
        /// <param name="settings">Settings; hosted mode is read on every call.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public SecretRevealService(DatabaseDriver database, ISecretStore store, IElevationService elevation, RevealScopeService scopes, ArmadaSettings settings, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Store = store ?? throw new ArgumentNullException(nameof(store));
            _Elevation = elevation ?? throw new ArgumentNullException(nameof(elevation));
            _Scopes = scopes ?? throw new ArgumentNullException(nameof(scopes));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Reveal a secret to a caller, or say why not.
        /// </summary>
        /// <param name="caller">Authenticated caller.</param>
        /// <param name="idOrName">Secret id (sec_) or name.</param>
        /// <param name="reason">Reason: required from a person, optional from a token.</param>
        /// <param name="address">Address the call came from, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        /// <exception cref="ArgumentNullException">The caller is null.</exception>
        public async Task<SecretRevealResult> RevealAsync(AuthContext caller, string idOrName, string? reason, string? address, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            string? trimmed = String.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
            if (trimmed != null && trimmed.Length > RevealRequest.MaxReasonLength)
                return SecretRevealResult.Error(400, "Reason has at most " + RevealRequest.MaxReasonLength + " characters");
            if (caller.IsRelayed)
                return Refused(caller, 403, ActRefusal.PersonOnly, "A secret is not revealed through the remote-access relay. Connect to the Admiral directly.");

            bool session = caller.CredentialKind == CredentialKindEnum.Session;
            bool personal = caller.CredentialKind == CredentialKindEnum.Personal;
            if (!caller.IsAuthenticated || String.IsNullOrEmpty(caller.UserId) || String.IsNullOrEmpty(caller.TenantId) || (!session && !personal))
                return Refused(caller, 403, ActRefusal.PersonOnly, "Only a tenant admin who is signed in, or a personal token scoped to the secret, can reveal a secret.");

            if (session)
            {
                if (trimmed == null) return SecretRevealResult.Error(400, "Reason is required and has at most " + RevealRequest.MaxReasonLength + " characters");
                if (!caller.IsAdmin && !caller.IsTenantAdmin)
                    return Refused(caller, 403, ActRefusal.PersonOnly, "Only a tenant admin can reveal a secret from a session. A script reveals one with a personal token that an admin scoped to it.");
            }

            Secret? secret = await FindAsync(caller, idOrName, personal, token).ConfigureAwait(false);
            if (secret == null) return SecretRevealResult.Error(404, "Not found");

            SecretRevealScope? scope = null;
            if (session)
            {
                ActRefusal? refusal = _Elevation.Check(caller, true);
                if (refusal != null) return Refused(caller, 403, refusal.Code, refusal.Message);
                ActRefusal? held = AccountChanges == null ? null : await AccountChanges.CheckAsync(caller, token).ConfigureAwait(false);
                if (held != null) return Refused(caller, 403, held.Code, held.Message);
            }
            else
            {
                scope = await _Database.SecretRevealScopes.ReadAsync(caller.CredentialId ?? "", secret.Id, token).ConfigureAwait(false);
                if (scope == null)
                    return Refused(caller, 403, ActRefusal.OutsideRevealScope, "This token may not reveal " + secret.Name + ": its reveal scope does not name it. A tenant admin sets the scope with PUT /api/v1/credentials/{id}/reveal-scope.");
                if (!await _Scopes.SetterHoldsRoleAsync(scope, token).ConfigureAwait(false))
                    return Refused(caller, 403, ActRefusal.RevealScopeSuspended, "The admin who let this token reveal " + secret.Name + " is no longer an admin of the tenant. Another admin confirms the scope by setting it again.");
            }

            string? value;
            try
            {
                value = await _Store.ReadValueAsync(secret, token).ConfigureAwait(false);
            }
            catch (MasterKeyUnavailableException ex)
            {
                DecisionTelemetry.SecretReveal(caller.CredentialKind, RevealOutcomeEnum.Failed);
                return SecretRevealResult.Error(500, ex.Message);
            }

            if (value == null)
            {
                string where = secret.Location != Secret.LocationAdmiral ? Elsewhere(secret) : secret.HasValue
                    ? "The Admiral holds no copy it can read: the value was encrypted under another master key. Write the value again with PUT /api/v1/secrets/" + secret.Id + "."
                    : "The secret has no value stored in the Admiral. Write one with PUT /api/v1/secrets/" + secret.Id + ".";
                return Refused(caller, 409, ActRefusal.NotRevealable, where);
            }

            // Recorded before the value leaves. When that fails, nothing is shown.
            DateTime now = DateTime.UtcNow;
            Reveal reveal = await _Database.Reveals.CreateAsync(new Reveal
            {
                TenantId = secret.TenantId,
                RevealedByUserId = caller.UserId!,
                SubjectKind = Reveal.SecretKind,
                SubjectId = secret.Id,
                OwnerUserId = null,
                Reason = trimmed ?? "",
                Client = caller.CredentialClient?.ToString(),
                Address = address,
                TokenId = scope == null ? null : caller.CredentialId,
                ScopedByUserId = scope?.ScopedByUserId,
                CreatedUtc = now
            }, token).ConfigureAwait(false);
            secret.LastRevealedUtc = now;
            await _Database.VaultSecrets.MarkRevealedAsync(secret.Id, now, token).ConfigureAwait(false);
            if (scope != null) await _Database.SecretRevealScopes.MarkUsedAsync(scope.CredentialId, scope.SecretId, now, token).ConfigureAwait(false);
            DecisionTelemetry.SecretReveal(caller.CredentialKind, RevealOutcomeEnum.Revealed);
            _Logging.Info(_Header + "user " + caller.UserId + " revealed secret " + secret.Id + (scope == null ? "" : " with token " + caller.CredentialId + " scoped by " + scope.ScopedByUserId) + " (" + reveal.Id + ")");
            try
            {
                OnRevealed?.Invoke(reveal);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not announce reveal " + reveal.Id + ": " + ex.Message);
            }

            return SecretRevealResult.Revealed(new RevealedSecret { RevealId = reveal.Id, SecretId = secret.Id, Name = secret.Name, Value = value }, reveal);
        }

        #endregion

        #region Private-Methods

        private async Task<Secret?> FindAsync(AuthContext caller, string idOrName, bool personal, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(idOrName)) return null;
            string key = idOrName.Trim();

            // A global admin of an installation its owner runs reveals across tenants by id. On a hosted Admiral, and for
            // everyone else, only the caller's own tenant.
            if (!personal && caller.IsAdmin && !_Settings.HostedMode && key.StartsWith(Constants.SecretIdPrefix, StringComparison.Ordinal))
                return await _Database.VaultSecrets.ReadByIdAsync(key, token).ConfigureAwait(false);
            return await _Store.ReadAsync(caller.TenantId!, key, token).ConfigureAwait(false);
        }

        private static string Elsewhere(Secret secret)
        {
            switch (secret.Location)
            {
                case Secret.LocationHarbor: return "The value is only on the computer of Harbor " + secret.HarborId + ". A person at that computer reveals it in the Harbor app, under Secrets.";
                case Secret.LocationHost: return "The Admiral keeps no copy: the value is " + (secret.Provider == SecretProviderEnum.FilePath ? "the file " : "the variable ") + secret.ReferenceKey + " on " + (secret.HarborId == null ? "the Admiral's host." : "the host of Harbor " + secret.HarborId + ".");
                case Secret.LocationLease: return "There is no value to show: each use gets its own short-lived credential.";
                default: return "The Admiral keeps no copy: the value is in " + secret.Provider + " under " + secret.ReferenceKey + ". Read it there.";
            }
        }

        private static SecretRevealResult Refused(AuthContext caller, int status, string code, string message)
        {
            DecisionTelemetry.SecretReveal(caller.CredentialKind, code == ActRefusal.NotRevealable ? RevealOutcomeEnum.NotRevealable : RevealOutcomeEnum.Refused);
            return SecretRevealResult.Refused(status, new ActRefusal(code, message));
        }

        #endregion
    }
}
