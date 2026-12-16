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
    using Armada.Core.Settings;

    /// <summary>
    /// Service for authenticating API requests via bearer tokens, session tokens, or API keys.
    /// </summary>
    public class AuthenticationService : IAuthenticationService
    {
        #region Private-Members

        private readonly string _Header = "[AuthenticationService] ";
        private readonly DatabaseDriver _Database;
        private readonly ISessionTokenService _SessionTokenService;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="sessionTokenService">Session token service.</param>
        /// <param name="settings">Application settings.</param>
        /// <param name="logging">Logging module.</param>
        public AuthenticationService(
            DatabaseDriver database,
            ISessionTokenService sessionTokenService,
            ArmadaSettings settings,
            LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _SessionTokenService = sessionTokenService ?? throw new ArgumentNullException(nameof(sessionTokenService));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<AuthContext> AuthenticateAsync(
            string? authorizationHeader,
            string? sessionTokenHeader,
            string? apiKeyHeader,
            CancellationToken token = default)
        {
            // 0. An Ask thread-scoped session token always wins. It marks the request as a thread call that the
            // approval gate turns into proposals, so another credential on the same request (for example the user's
            // own bearer token sent by a CLI's global config) must not be able to bypass the gate. A thread token
            // combined with a credential for a different identity is refused outright.
            if (!string.IsNullOrEmpty(sessionTokenHeader))
            {
                AuthContext? threadCtx = await AuthenticateBySessionTokenAsync(sessionTokenHeader, token).ConfigureAwait(false);
                if (threadCtx != null && !string.IsNullOrEmpty(threadCtx.AskThreadId))
                {
                    AuthContext? other = null;
                    if (!string.IsNullOrEmpty(authorizationHeader) && authorizationHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                    {
                        string otherBearer = authorizationHeader.Substring(7).Trim();
                        if (!string.IsNullOrEmpty(otherBearer)) other = await AuthenticateByBearerTokenAsync(otherBearer, token).ConfigureAwait(false);
                        if (other == null) return new AuthContext();
                    }

                    if (other == null && !string.IsNullOrEmpty(apiKeyHeader)) return new AuthContext();

                    if (other != null
                        && (!string.Equals(other.TenantId, threadCtx.TenantId, StringComparison.Ordinal)
                            || !string.Equals(other.UserId, threadCtx.UserId, StringComparison.Ordinal)))
                    {
                        return new AuthContext();
                    }

                    return threadCtx;
                }
            }

            // 1. Check Bearer token (canonical auth path)
            if (!string.IsNullOrEmpty(authorizationHeader) && authorizationHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                string bearerToken = authorizationHeader.Substring(7).Trim();
                if (!string.IsNullOrEmpty(bearerToken))
                {
                    AuthContext? bearerCtx = await AuthenticateByBearerTokenAsync(bearerToken, token).ConfigureAwait(false);
                    if (bearerCtx != null) return bearerCtx;
                }
            }

            // 2. Check session token (X-Token)
            if (!string.IsNullOrEmpty(sessionTokenHeader))
            {
                AuthContext? sessionCtx = await AuthenticateBySessionTokenAsync(sessionTokenHeader, token).ConfigureAwait(false);
                if (sessionCtx != null) return sessionCtx;
            }

            // 3. Check API key (X-Api-Key, deprecated but supported)
            // Hosted mode (1.8.0) never accepts the API key, even one set after startup.
            if (!string.IsNullOrEmpty(apiKeyHeader) && !string.IsNullOrEmpty(_Settings.ApiKey) && !_Settings.HostedMode)
            {
                if (System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
                    System.Text.Encoding.UTF8.GetBytes(apiKeyHeader),
                    System.Text.Encoding.UTF8.GetBytes(_Settings.ApiKey)))
                {
                    return AuthContext.Authenticated(
                        Constants.SystemTenantId,
                        Constants.SystemUserId,
                        true,
                        true,
                        "ApiKey",
                        null,
                        "API Key");
                }
            }

            // 4. Unauthenticated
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
                // The synthetic system identity backs the local API key only; it never accepts password login.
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
                // (1.8.0), so the caller can show a suspended account instead of a wrong password.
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
                credentialsCtx.PasswordChangeRequired = user.UsesDefaultPassword();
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

        private async Task<AuthContext?> AuthenticateByBearerTokenAsync(string bearerToken, CancellationToken token)
        {
            try
            {
                Credential? credential = await _Database.Credentials.ReadByBearerTokenAsync(bearerToken, token).ConfigureAwait(false);
                if (credential == null || !credential.Active) return null;

                UserMaster? user = await _Database.Users.ReadByIdAsync(credential.UserId, token).ConfigureAwait(false);
                if (user == null || !user.Active) return null;

                // The seeded default bearer token is disabled once its owner has changed the default password.
                if (IsSeededDefaultToken(credential) && !user.UsesDefaultPassword())
                {
                    _Logging.Debug(_Header + "rejected the seeded default bearer token: the default password has been changed");
                    return null;
                }

                TenantMetadata? tenant = await _Database.Tenants.ReadAsync(credential.TenantId, token).ConfigureAwait(false);
                if (tenant == null || !tenant.AllowsAccess) return null;

                return AuthContext.Authenticated(
                    credential.TenantId,
                    credential.UserId,
                    user.IsAdmin,
                    user.IsAdmin || user.IsTenantAdmin,
                    "Bearer",
                    credential.Id,
                    !string.IsNullOrEmpty(credential.Name) ? credential.Name : user.Email);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "bearer token authentication failed: " + ex.ToString());
                return null;
            }
        }

        private async Task<AuthContext?> AuthenticateBySessionTokenAsync(string encryptedToken, CancellationToken token)
        {
            try
            {
                AuthContext? ctx = _SessionTokenService.ValidateToken(encryptedToken);
                if (ctx == null) return null;

                // Verify user is still active
                UserMaster? user = await _Database.Users.ReadByIdAsync(ctx.UserId!, token).ConfigureAwait(false);
                if (user == null || !user.Active) return null;

                // Verify tenant is still active
                TenantMetadata? tenant = await _Database.Tenants.ReadAsync(ctx.TenantId!, token).ConfigureAwait(false);
                if (tenant == null || !tenant.AllowsAccess) return null;

                // A mission-scoped token lives only as long as its mission is assigned to or running on the captain it
                // was minted for; once the mission ends or is reassigned the token stops working, even before it expires.
                if (!string.IsNullOrEmpty(ctx.MissionId))
                {
                    Mission? mission = await _Database.Missions.ReadAsync(ctx.TenantId!, ctx.MissionId!, token).ConfigureAwait(false);
                    if (mission == null) return null;
                    if (mission.Status != MissionStatusEnum.Assigned && mission.Status != MissionStatusEnum.InProgress) return null;
                    if (!string.Equals(mission.CaptainId, ctx.MissionCaptainId, StringComparison.Ordinal)) return null;
                    if (!string.Equals(mission.UserId, ctx.UserId, StringComparison.Ordinal)) return null;
                }

                ctx.IsAdmin = user.IsAdmin;
                ctx.IsTenantAdmin = user.IsAdmin || user.IsTenantAdmin;

                // A mission captain is confined to the mission's tenant: an owner who is a global admin (for example the
                // API key's system identity) yields a tenant admin of that tenant, never a global admin.
                if (!string.IsNullOrEmpty(ctx.MissionId)) ctx.IsAdmin = false;
                ctx.PrincipalDisplay = user.Email;
                ctx.PasswordChangeRequired = user.UsesDefaultPassword();
                return ctx;
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "session token authentication failed: " + ex.ToString());
                return null;
            }
        }


        /// <summary>
        /// Whether a credential is the seeded default credential still carrying the well-known token.
        /// </summary>
        /// <param name="credential">Credential.</param>
        /// <returns>True for the seeded default token.</returns>
        public static bool IsSeededDefaultToken(Credential credential)
        {
            if (credential == null) return false;
            return String.Equals(credential.Id, Constants.DefaultCredentialId, StringComparison.Ordinal)
                && String.Equals(credential.BearerToken, Constants.DefaultBearerToken, StringComparison.Ordinal);
        }

        #endregion
    }
}
