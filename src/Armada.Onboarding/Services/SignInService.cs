namespace Armada.Onboarding.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Admiral;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Sign-in through the Admiral. The Admiral stays the only store of passwords: a normal sign-in uses
    /// <c>POST /api/v1/authenticate</c>; when that answers 403 with the tenant's state (suspended or pending deletion)
    /// the password is confirmed with the sysadmin <c>verify-password</c> call and the session is restricted (no
    /// Admiral token).
    /// </summary>
    public class SignInService
    {
        private readonly OnboardingContext _Context;
        private readonly SessionService _Sessions;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="sessions">Sessions.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public SignInService(OnboardingContext context, SessionService sessions)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
        }

        /// <summary>
        /// Sign a person in.
        /// </summary>
        /// <param name="request">Email, password and optional tenant.</param>
        /// <param name="ipAddress">Client address.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>New session.</returns>
        /// <exception cref="OnboardingException">400 for missing fields, 401 for wrong credentials, 409 (with the
        /// tenants) when the email is in several tenants and none was chosen, 429 over the rate limit.</exception>
        public async Task<SessionIssue> LoginAsync(LoginRequest request, string? ipAddress, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (String.IsNullOrWhiteSpace(request.Email) || String.IsNullOrEmpty(request.Password)) throw OnboardingException.BadRequest("Email and Password are required.");
            string email = request.Email.Trim().ToLowerInvariant();
            _Context.RateLimiter.Hit(_Context.Settings.RateLimits.SignIn, "signin:ip:" + ipAddress, "signin:email:" + email);

            List<TenantCandidate> candidates = await FindTenantsAsync(email, request.TenantId, token).ConfigureAwait(false);
            if (candidates.Count == 0) throw OnboardingException.NotAuthorized("The email or password is incorrect.");
            if (candidates.Count > 1)
            {
                OnboardingException ambiguous = OnboardingException.Conflict("This email belongs to several tenants. Choose one.");
                ambiguous.Body = new TenantChoiceError
                {
                    Error = "Conflict",
                    Message = ambiguous.Message,
                    Tenants = candidates.Select(c => new TenantChoice { Id = c.TenantId, Name = c.TenantName }).ToList()
                };
                throw ambiguous;
            }

            TenantCandidate chosen = candidates[0];
            IAdmiralGateway gateway = _Context.Admirals.Get(chosen.AdmiralId);
            Account? account = await _Context.Database.Accounts.ReadByTenantAsync(chosen.TenantId, chosen.AdmiralId, token).ConfigureAwait(false);
            if (account != null && account.State == AccountStateEnum.Deleted) throw OnboardingException.NotAuthorized("The email or password is incorrect.");
            RequestActor actor = new RequestActor { Type = "User", Email = email, IpAddress = ipAddress };

            AdmiralSignIn? signIn;
            try
            {
                signIn = await gateway.AuthenticateAsync(chosen.TenantId, email, request.Password, token).ConfigureAwait(false);
            }
            catch (AdmiralGatewayException e)
            {
                throw OnboardingContext.Translate(e);
            }

            if (signIn != null && !signIn.TenantBlocked)
            {
                AdmiralIdentity identity;
                try
                {
                    identity = await gateway.WhoAmIAsync(signIn.Token, token).ConfigureAwait(false);
                }
                catch (AdmiralGatewayException e)
                {
                    throw OnboardingContext.Translate(e);
                }

                PortalSession template = new PortalSession
                {
                    UserId = identity.UserId,
                    TenantId = identity.TenantId,
                    TenantName = identity.TenantName,
                    Email = identity.Email.ToLowerInvariant(),
                    FirstName = identity.FirstName,
                    LastName = identity.LastName,
                    IsTenantAdmin = identity.IsTenantAdmin,
                    AccountId = account?.Id,
                    AdmiralId = gateway.AdmiralId,
                    Restricted = false
                };
                await RememberAsync(template, token).ConfigureAwait(false);
                SessionIssue issue = await _Sessions.CreateUserSessionAsync(template, signIn.Token, ipAddress, token).ConfigureAwait(false);
                actor.Id = identity.UserId;
                await _Context.Audit.WriteAsync(account?.Id, actor, "session.login", "tenant " + identity.TenantId, token).ConfigureAwait(false);
                return issue;
            }

            if (signIn == null) throw OnboardingException.NotAuthorized("The email or password is incorrect.");

            // The Admiral answered 403 with the tenant's state: the password is right but the tenant is suspended or
            // pending deletion. Confirm with the sysadmin verify-password call and open a restricted session so the
            // person can still reach billing, data and support.
            VerifyPasswordResult verified;
            try
            {
                verified = await gateway.VerifyPasswordAsync(chosen.TenantId, email, request.Password, token).ConfigureAwait(false);
            }
            catch (AdmiralGatewayException e)
            {
                throw OnboardingContext.Translate(e);
            }

            await _Context.Audit.WriteAsync(account?.Id, actor, "admiral.verify-password", "restricted sign-in, valid " + verified.Valid, token).ConfigureAwait(false);
            if (!verified.Valid || String.IsNullOrEmpty(verified.UserId)) throw OnboardingException.NotAuthorized("The email or password is incorrect.");

            PortalSession restricted = new PortalSession
            {
                UserId = verified.UserId,
                TenantId = chosen.TenantId,
                TenantName = account?.TenantName ?? chosen.TenantName,
                Email = (verified.Email ?? email).ToLowerInvariant(),
                FirstName = verified.FirstName,
                LastName = verified.LastName,
                IsTenantAdmin = verified.IsTenantAdmin,
                AccountId = account?.Id,
                AdmiralId = gateway.AdmiralId,
                Restricted = true,
                StateReason = signIn.StateReason ?? account?.StateReason
            };
            await RememberAsync(restricted, token).ConfigureAwait(false);
            SessionIssue restrictedIssue = await _Sessions.CreateUserSessionAsync(restricted, null, ipAddress, token).ConfigureAwait(false);
            actor.Id = verified.UserId;
            await _Context.Audit.WriteAsync(account?.Id, actor, "session.login", "restricted, tenant " + chosen.TenantId, token).ConfigureAwait(false);
            return restrictedIssue;
        }

        /// <summary>
        /// Sign a staff member in.
        /// </summary>
        /// <param name="request">Email and password.</param>
        /// <param name="ipAddress">Client address.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>New staff session.</returns>
        /// <exception cref="OnboardingException">401 for wrong credentials, 429 over the rate limit.</exception>
        public async Task<SessionIssue> StaffLoginAsync(StaffLoginRequest request, string? ipAddress, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (String.IsNullOrWhiteSpace(request.Email) || String.IsNullOrEmpty(request.Password)) throw OnboardingException.BadRequest("Email and Password are required.");
            string email = request.Email.Trim().ToLowerInvariant();
            _Context.RateLimiter.Hit(_Context.Settings.RateLimits.SignIn, "staff:ip:" + ipAddress, "staff:email:" + email);
            StaffUser? staff = await _Context.Database.StaffUsers.ReadByEmailAsync(email, token).ConfigureAwait(false);
            if (staff == null || !staff.Active || !StaffPasswordHasher.Verify(request.Password, staff.PasswordHash)) throw OnboardingException.NotAuthorized("The email or password is incorrect.");
            staff.LastLoginUtc = _Context.Now;
            await _Context.Database.StaffUsers.UpdateAsync(staff, token).ConfigureAwait(false);
            await _Context.Audit.WriteAsync(null, new RequestActor { Type = "Staff", Id = staff.Id, Email = staff.Email, IpAddress = ipAddress }, "staff.login", null, token).ConfigureAwait(false);
            return await _Sessions.CreateStaffSessionAsync(staff, ipAddress, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Tenants an email may sign in to: the Admirals' tenant lookups (active tenants), plus accounts and users this
        /// service has seen (which covers suspended tenants the lookup leaves out).
        /// </summary>
        /// <param name="email">Lowercased email.</param>
        /// <param name="tenantId">Chosen tenant, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Candidates.</returns>
        public async Task<List<TenantCandidate>> FindTenantsAsync(string email, string? tenantId, CancellationToken token = default)
        {
            List<TenantCandidate> found = new List<TenantCandidate>();
            foreach (IAdmiralGateway gateway in _Context.Admirals.All)
            {
                try
                {
                    List<TenantChoice> tenants = await gateway.LookupTenantsAsync(email, token).ConfigureAwait(false);
                    foreach (TenantChoice tenant in tenants) Add(found, tenant.Id, tenant.Name, gateway.AdmiralId);
                }
                catch (AdmiralGatewayException e) when (e.StatusCode == 429)
                {
                    throw OnboardingContext.Translate(e);
                }
                catch (AdmiralGatewayException e)
                {
                    _Context.Logging.Warn("[SignInService] tenant lookup on " + gateway.AdmiralId + " failed: " + e.Message);
                }
            }

            foreach (AccountUser known in await _Context.Database.AccountUsers.ListByEmailAsync(email, token).ConfigureAwait(false))
            {
                Account? account = known.AccountId != null ? await _Context.Database.Accounts.ReadAsync(known.AccountId, token).ConfigureAwait(false) : null;
                if (account != null && account.State != AccountStateEnum.Deleted) Add(found, account.TenantId, account.TenantName, account.AdmiralId);
            }

            foreach (Account owned in await _Context.Database.Accounts.ListByOwnerEmailAsync(email, token).ConfigureAwait(false))
            {
                if (owned.State != AccountStateEnum.Deleted) Add(found, owned.TenantId, owned.TenantName, owned.AdmiralId);
            }

            if (!String.IsNullOrWhiteSpace(tenantId))
            {
                TenantCandidate? chosen = found.FirstOrDefault(c => String.Equals(c.TenantId, tenantId.Trim(), StringComparison.Ordinal));
                return chosen != null ? new List<TenantCandidate> { chosen } : new List<TenantCandidate>();
            }

            return found;
        }

        private async Task RememberAsync(PortalSession session, CancellationToken token)
        {
            if (session.TenantId == null || session.UserId == null || session.Email == null) return;
            await _Context.Database.AccountUsers.UpsertAsync(new AccountUser
            {
                TenantId = session.TenantId,
                UserId = session.UserId,
                Email = session.Email,
                AccountId = session.AccountId,
                LastSeenUtc = _Context.Now
            }, token).ConfigureAwait(false);
        }

        private static void Add(List<TenantCandidate> list, string tenantId, string tenantName, string admiralId)
        {
            if (list.Any(c => String.Equals(c.TenantId, tenantId, StringComparison.Ordinal))) return;
            list.Add(new TenantCandidate { TenantId = tenantId, TenantName = tenantName, AdmiralId = admiralId });
        }
    }
}
