namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using SyslogLogging;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Authenticates a request by the credential it carries: a stored one, found by its hash, or the token of a captain's run.
    /// </summary>
    public class AuthenticationService : IAuthenticationService
    {
        #region Private-Members

        private static readonly TimeSpan _LastUsedResolution = TimeSpan.FromMinutes(5);
        private readonly string _Header = "[AuthenticationService] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly RunTokenService? _RunTokens;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="runTokens">Run token service, or null to accept no run token.</param>
        public AuthenticationService(
            DatabaseDriver database,
            LoggingModule logging,
            RunTokenService? runTokens = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _RunTokens = runTokens;
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<AuthContext> AuthenticateAsync(
            string? authorizationHeader,
            string? sessionTokenHeader,
            CancellationToken token = default)
        {
            // 0. A run token decides alone, whichever header carries it and whatever else the request carries. A CLI may
            // send its user's own credential from a global config beside the token Armada gave the run; that credential must
            // not lend the run more than it has, and it must not take over once the run is over.
            List<string> runTokens = PresentedRunTokens(authorizationHeader, sessionTokenHeader);
            if (runTokens.Count > 0) return await AuthenticateByRunTokenAsync(runTokens, token).ConfigureAwait(false);

            // 1. Authorization: Bearer (canonical auth path)
            if (!string.IsNullOrEmpty(authorizationHeader) && authorizationHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                string bearerToken = authorizationHeader.Substring(7).Trim();
                if (!string.IsNullOrEmpty(bearerToken))
                {
                    AuthContext? bearerCtx = await AuthenticateByCredentialAsync(bearerToken, token).ConfigureAwait(false);
                    if (bearerCtx != null) return bearerCtx;
                }
            }

            // 2. X-Token: a session or another stored credential.
            if (!string.IsNullOrEmpty(sessionTokenHeader))
            {
                AuthContext? tokenCtx = await AuthenticateByCredentialAsync(sessionTokenHeader.Trim(), token).ConfigureAwait(false);
                if (tokenCtx != null) return tokenCtx;
            }

            // 3. Unauthenticated
            return new AuthContext();
        }

        /// <inheritdoc />
        public async Task<AuthContext> AuthenticateWithCredentialsAsync(
            string tenantId,
            string email,
            string password,
            CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(tenantId) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
                return new AuthContext();

            // Email comparison is case-insensitive
            email = email.ToLowerInvariant();

            try
            {
                // The system identity is for the Admiral's own work; it never accepts password login.
                if (String.Equals(tenantId, Constants.SystemTenantId, StringComparison.Ordinal)) return new AuthContext();

                UserMaster? user = await _Database.Users.ReadByEmailAsync(tenantId, email, token).ConfigureAwait(false);
                if (user == null) return new AuthContext();
                if (String.Equals(user.Id, Constants.SystemUserId, StringComparison.Ordinal)) return new AuthContext();
                if (!user.Active) return new AuthContext();
                if (!user.VerifyPassword(password)) return new AuthContext();

                // Transparently upgrade a legacy unsalted (or weaker) hash now that the plaintext is known to be right.
                if (PasswordHasher.NeedsRehash(user.PasswordSha256))
                {
                    try
                    {
                        user.PasswordSha256 = PasswordHasher.HashPassword(password);
                        await _Database.Users.UpdateAsync(user, token).ConfigureAwait(false);
                        _Logging.Info(_Header + "upgraded the stored password hash of user " + user.Id + " to " + PasswordHasher.Scheme);
                    }
                    catch (Exception ex)
                    {
                        _Logging.Warn(_Header + "password rehash failed for user " + user.Id + ": " + ex.Message);
                    }
                }

                // Verify tenant is active. A right password on a tenant that is not Active reports the tenant's state
                // (2.0.0), so the caller can show a suspended account instead of a wrong password.
                TenantMetadata? tenant = await _Database.Tenants.ReadAsync(tenantId, token).ConfigureAwait(false);
                if (tenant == null) return new AuthContext();
                if (!tenant.AllowsAccess)
                {
                    AuthContext blocked = new AuthContext();
                    blocked.BlockedTenantState = tenant.State == Armada.Core.Enums.TenantStateEnum.Active ? Armada.Core.Enums.TenantStateEnum.Suspended : tenant.State;
                    blocked.BlockedTenantReason = tenant.StateReason;
                    return blocked;
                }

                AuthContext credentialsCtx = AuthContext.Authenticated(
                    tenantId,
                    user.Id,
                    user.IsAdmin,
                    user.IsAdmin || user.IsTenantAdmin,
                    "Credentials",
                    null,
                    user.Email);
                credentialsCtx.PasswordChangeRequired = !user.HasPassword();
                return credentialsCtx;
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "credential authentication failed: " + ex.ToString());
                return new AuthContext();
            }
        }

        #endregion

        #region Private-Methods

        private static List<string> PresentedRunTokens(string? authorizationHeader, string? sessionTokenHeader)
        {
            string? bearer = authorizationHeader?.Trim();
            if (bearer != null && bearer.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) bearer = bearer.Substring(7).Trim();
            List<string> presented = new List<string>();
            foreach (string? value in new[] { sessionTokenHeader?.Trim(), bearer })
                if (RunTokenService.IsRunToken(value) && !presented.Contains(value!)) presented.Add(value!);
            return presented;
        }

        private async Task<AuthContext> AuthenticateByRunTokenAsync(List<string> presented, CancellationToken token)
        {
            // Two different run tokens name two runs; nothing says which one is calling.
            if (_RunTokens == null || presented.Count > 1) return new AuthContext();
            try
            {
                RunTokenResolution resolution = await _RunTokens.ResolveAsync(presented[0], token).ConfigureAwait(false);
                return resolution.Caller ?? new AuthContext { RefusalCode = resolution.Code, RefusalMessage = resolution.Message };
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Warn(_Header + "run token authentication failed: " + ex.ToString());
                return new AuthContext();
            }
        }

        private async Task<AuthContext?> AuthenticateByCredentialAsync(string value, CancellationToken token)
        {
            try
            {
                if (value.Length == 0) return null;
                Credential? credential = await _Database.Credentials.ReadByBearerTokenAsync(value, token).ConfigureAwait(false);
                DateTime now = DateTime.UtcNow;
                if (credential == null || !credential.IsUsable(now)) return null;

                UserMaster? user = await _Database.Users.ReadByIdAsync(credential.UserId, token).ConfigureAwait(false);
                if (user == null || !user.Active) return null;

                TenantMetadata? tenant = await _Database.Tenants.ReadAsync(credential.TenantId, token).ConfigureAwait(false);
                if (tenant == null || !tenant.AllowsAccess) return null;

                if (credential.LastUsedUtc == null || now - credential.LastUsedUtc.Value > _LastUsedResolution)
                {
                    try
                    {
                        await _Database.Credentials.TouchAsync(credential.Id, now, token).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (!(ex is OperationCanceledException))
                    {
                        _Logging.Debug(_Header + "could not record the use of credential " + credential.Id + ": " + ex.Message);
                    }
                }

                // A Harbor credential stands for one machine, so it never carries its owner's administrator rights.
                bool machine = credential.Kind == CredentialKindEnum.Harbor;
                bool session = credential.Kind == CredentialKindEnum.Session;
                AuthContext ctx = AuthContext.Authenticated(
                    credential.TenantId,
                    credential.UserId,
                    user.IsAdmin && !machine,
                    (user.IsAdmin || user.IsTenantAdmin) && !machine,
                    session ? "Session" : "Bearer",
                    credential.Id,
                    !session && !string.IsNullOrEmpty(credential.Name) ? credential.Name : user.Email);
                ctx.CredentialKind = credential.Kind;
                ctx.CredentialScope = credential.Scope;
                ctx.CredentialClient = session ? credential.Client ?? CredentialClientEnum.Unknown : null;
                ctx.CredentialExpiresUtc = credential.ExpiresUtc;
                ctx.PasswordChangeRequired = session && !user.HasPassword();
                return ctx;
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "credential lookup failed: " + ex.ToString());
                return null;
            }
        }

        #endregion
    }
}
