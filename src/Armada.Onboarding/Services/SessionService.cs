namespace Armada.Onboarding.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Portal sessions, kept in the database: the cookie carries a random token whose SHA-256 is stored, each session
    /// has a CSRF token, expiry slides on use, and the Admiral session token is stored encrypted and never sent to the
    /// browser.
    /// </summary>
    public class SessionService
    {
        #region Public-Members

        /// <summary>
        /// Cookie name.
        /// </summary>
        public const string CookieName = "armada_portal_session";

        #endregion

        #region Private-Members

        private readonly OnboardingContext _Context;
        private static readonly TimeSpan _TouchInterval = TimeSpan.FromMinutes(1);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <exception cref="ArgumentNullException">The context is null.</exception>
        public SessionService(OnboardingContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Create a session for an Armada user.
        /// </summary>
        /// <param name="template">Session fields (user, tenant, account, Admiral, restricted).</param>
        /// <param name="admiralToken">Admiral session token, or null for a restricted session.</param>
        /// <param name="ipAddress">Client address.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Session and cookie token.</returns>
        /// <exception cref="ArgumentNullException">The template is null.</exception>
        public async Task<SessionIssue> CreateUserSessionAsync(PortalSession template, string? admiralToken, string? ipAddress, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(template);
            template.Kind = SessionKindEnum.User;
            template.AdmiralTokenEncrypted = String.IsNullOrEmpty(admiralToken) ? null : _Context.Protector.Protect(admiralToken);
            template.Restricted = String.IsNullOrEmpty(admiralToken) || template.Restricted;
            return await IssueAsync(template, ipAddress, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Create a session for a staff member.
        /// </summary>
        /// <param name="staff">Staff user.</param>
        /// <param name="ipAddress">Client address.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Session and cookie token.</returns>
        /// <exception cref="ArgumentNullException">The staff user is null.</exception>
        public Task<SessionIssue> CreateStaffSessionAsync(StaffUser staff, string? ipAddress, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(staff);
            PortalSession session = new PortalSession
            {
                Kind = SessionKindEnum.Staff,
                StaffUserId = staff.Id,
                Email = staff.Email,
                FirstName = staff.Name
            };
            return IssueAsync(session, ipAddress, token);
        }

        /// <summary>
        /// Find the session for a cookie token, sliding its expiry. Null when there is none or it expired.
        /// </summary>
        /// <param name="cookieToken">Cookie token.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Session or null.</returns>
        public async Task<PortalSession?> ResolveAsync(string? cookieToken, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(cookieToken) || cookieToken.Length > 200) return null;
            PortalSession? session = await _Context.Database.Sessions.ReadByTokenHashAsync(SecretHasher.Sha256(cookieToken), token).ConfigureAwait(false);
            if (session == null) return null;
            DateTime now = _Context.Now;
            if (session.ExpiresUtc <= now)
            {
                await _Context.Database.Sessions.DeleteAsync(session.Id, token).ConfigureAwait(false);
                return null;
            }

            if (now - session.LastSeenUtc >= _TouchInterval)
            {
                session.LastSeenUtc = now;
                session.ExpiresUtc = now.AddHours(_Context.Settings.SessionLifetimeHours);
                await _Context.Database.Sessions.UpdateAsync(session, token).ConfigureAwait(false);
            }

            return session;
        }

        /// <summary>
        /// The Admiral session token of a session, or null for a restricted or staff session.
        /// </summary>
        /// <param name="session">Session.</param>
        /// <returns>Token or null.</returns>
        public string? AdmiralToken(PortalSession session)
        {
            ArgumentNullException.ThrowIfNull(session);
            return _Context.Protector.Unprotect(session.AdmiralTokenEncrypted);
        }

        /// <summary>
        /// The Admiral session token of an unrestricted session.
        /// </summary>
        /// <param name="session">Session.</param>
        /// <returns>Token.</returns>
        /// <exception cref="OnboardingException">403 for a restricted session, 401 when the token is unusable.</exception>
        public string RequireAdmiralToken(PortalSession session)
        {
            ArgumentNullException.ThrowIfNull(session);
            if (session.Restricted) throw RestrictedError(session);
            string? admiralToken = AdmiralToken(session);
            if (String.IsNullOrEmpty(admiralToken)) throw OnboardingException.NotAuthorized("Your session has ended. Sign in again.");
            return admiralToken;
        }

        /// <summary>
        /// The 403 returned to a restricted session for a page it cannot use.
        /// </summary>
        /// <param name="session">Session.</param>
        /// <returns>Exception.</returns>
        public static OnboardingException RestrictedError(PortalSession session)
        {
            return OnboardingException.Forbidden("This account is suspended or pending deletion. Only billing, data export, account deletion and support are available.");
        }

        /// <summary>
        /// End a session.
        /// </summary>
        /// <param name="session">Session.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public Task LogoutAsync(PortalSession session, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(session);
            return _Context.Database.Sessions.DeleteAsync(session.Id, token);
        }

        /// <summary>
        /// End every portal session of the session's user (or this one for staff).
        /// </summary>
        /// <param name="session">Session.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Sessions ended.</returns>
        public async Task<int> LogoutAllAsync(PortalSession session, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(session);
            if (session.Kind == SessionKindEnum.User && session.TenantId != null && session.UserId != null)
            {
                return await _Context.Database.Sessions.DeleteByUserAsync(session.TenantId, session.UserId, token).ConfigureAwait(false);
            }

            await _Context.Database.Sessions.DeleteAsync(session.Id, token).ConfigureAwait(false);
            return 1;
        }

        /// <summary>
        /// Signed-out session info with a CSRF token for the sign-in form.
        /// </summary>
        /// <returns>Info.</returns>
        public SessionInfo Anonymous()
        {
            return new SessionInfo { SignedIn = false, CsrfToken = TokenGenerator.NewToken(24) };
        }

        /// <summary>
        /// Build the session info the portal renders from.
        /// </summary>
        /// <param name="session">Session.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Info.</returns>
        public async Task<SessionInfo> InfoAsync(PortalSession session, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(session);
            SessionInfo info = new SessionInfo
            {
                SignedIn = true,
                IsStaff = session.Kind == SessionKindEnum.Staff,
                CsrfToken = session.CsrfToken,
                Email = session.Email,
                FirstName = session.FirstName,
                LastName = session.LastName,
                UserId = session.UserId,
                TenantId = session.TenantId,
                TenantName = session.TenantName,
                IsTenantAdmin = session.IsTenantAdmin,
                AccountId = session.AccountId,
                Restricted = session.Restricted
            };

            if (info.IsStaff) return info;
            if (session.Restricted) info.StateReason = session.StateReason;
            info.AdmiralUrl = _Context.Admirals.Get(session.AdmiralId).DisplayUrl;
            if (session.AccountId != null)
            {
                Account? account = await _Context.Database.Accounts.ReadAsync(session.AccountId, token).ConfigureAwait(false);
                if (account != null)
                {
                    info.AccountState = account.State;
                    info.PlanName = account.PlanName;
                    if (account.State != AccountStateEnum.Active) info.StateReason = account.StateReason ?? session.StateReason;
                }

                Subscription? subscription = await _Context.Database.Subscriptions.ReadByAccountAsync(session.AccountId, token).ConfigureAwait(false);
                if (subscription != null)
                {
                    info.SubscriptionStatus = subscription.Status;
                    info.PaymentWarning = subscription.Status == SubscriptionStatusEnum.PastDue;
                }
            }

            return info;
        }

        /// <summary>
        /// Set-Cookie value for a session.
        /// </summary>
        /// <param name="cookieToken">Cookie token.</param>
        /// <param name="expiresUtc">Expiry.</param>
        /// <returns>Header value.</returns>
        public string Cookie(string cookieToken, DateTime expiresUtc)
        {
            int maxAge = (int)Math.Max(0, (expiresUtc - _Context.Now).TotalSeconds);
            return CookieName + "=" + cookieToken + "; Path=/; Max-Age=" + maxAge + "; HttpOnly; SameSite=Strict" + (_Context.Settings.IsHttps ? "; Secure" : "");
        }

        /// <summary>
        /// Set-Cookie value that removes the session cookie.
        /// </summary>
        /// <returns>Header value.</returns>
        public string ClearCookie()
        {
            return CookieName + "=; Path=/; Max-Age=0; HttpOnly; SameSite=Strict" + (_Context.Settings.IsHttps ? "; Secure" : "");
        }

        /// <summary>
        /// Read the session token from a Cookie header.
        /// </summary>
        /// <param name="cookieHeader">Cookie header.</param>
        /// <returns>Token or null.</returns>
        public static string? ReadCookie(string? cookieHeader)
        {
            if (String.IsNullOrEmpty(cookieHeader)) return null;
            foreach (string part in cookieHeader.Split(';'))
            {
                string trimmed = part.Trim();
                if (trimmed.StartsWith(CookieName + "=", StringComparison.Ordinal))
                {
                    string value = trimmed.Substring(CookieName.Length + 1);
                    return value.Length == 0 ? null : value;
                }
            }

            return null;
        }

        #endregion

        #region Private-Methods

        private async Task<SessionIssue> IssueAsync(PortalSession session, string? ipAddress, CancellationToken token)
        {
            string cookieToken = TokenGenerator.NewToken(32);
            DateTime now = _Context.Now;
            session.Id = OnboardingIds.New(OnboardingIds.Session);
            session.TokenHash = SecretHasher.Sha256(cookieToken);
            session.CsrfToken = TokenGenerator.NewToken(24);
            session.IpAddress = ipAddress;
            session.CreatedUtc = now;
            session.LastSeenUtc = now;
            session.ExpiresUtc = now.AddHours(_Context.Settings.SessionLifetimeHours);
            await _Context.Database.Sessions.CreateAsync(session, token).ConfigureAwait(false);
            return new SessionIssue { Token = cookieToken, Session = session };
        }

        #endregion
    }
}
