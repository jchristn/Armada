namespace Armada.Onboarding.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Admiral;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Sign-up: validate, hold the code without using it, send the verification email; on verification provision the
    /// tenant and sign the person in.
    /// </summary>
    public class SignupService
    {
        private readonly OnboardingContext _Context;
        private readonly SignupCodeService _Codes;
        private readonly PlanService _Plans;
        private readonly ProvisioningService _Provisioning;
        private readonly SessionService _Sessions;
        private const string _CheckEmail = "Check your email for a link to finish signing up.";

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="codes">Codes.</param>
        /// <param name="plans">Plans.</param>
        /// <param name="provisioning">Provisioning.</param>
        /// <param name="sessions">Sessions.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public SignupService(OnboardingContext context, SignupCodeService codes, PlanService plans, ProvisioningService provisioning, SessionService sessions)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Codes = codes ?? throw new ArgumentNullException(nameof(codes));
            _Plans = plans ?? throw new ArgumentNullException(nameof(plans));
            _Provisioning = provisioning ?? throw new ArgumentNullException(nameof(provisioning));
            _Sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
        }

        /// <summary>
        /// Start a sign-up.
        /// </summary>
        /// <param name="request">Form.</param>
        /// <param name="ipAddress">Client address.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Message for the person.</returns>
        /// <exception cref="OnboardingException">403 when sign-ups are closed, 400 for invalid input or code, 429 over
        /// the rate limit.</exception>
        public async Task<MessageResult> SignupAsync(SignupRequest request, string? ipAddress, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (_Context.Settings.SignupMode == SignupModeEnum.Closed) throw OnboardingException.Forbidden("Sign-ups are closed.");
            string email = InputRules.Email(request.Email);
            string password = InputRules.NewPassword(request.Password);
            string tenantName = InputRules.Required(request.TenantName, "TenantName", 64);
            string? firstName = InputRules.Optional(request.FirstName, "FirstName", 64);
            string? lastName = InputRules.Optional(request.LastName, "LastName", 64);
            _Context.RateLimiter.Hit(_Context.Settings.RateLimits.Signup, "signup:ip:" + ipAddress, "signup:email:" + email);

            SignupCode? code = null;
            bool hasCode = !String.IsNullOrWhiteSpace(request.Code);
            if (_Context.Settings.SignupMode == SignupModeEnum.CodeRequired || hasCode)
            {
                if (!hasCode) throw OnboardingException.BadRequest("A sign-up code is required.");
                _Context.RateLimiter.Hit(_Context.Settings.RateLimits.CodeCheck, "code:ip:" + ipAddress, "code:email:" + email);
                code = await _Codes.FindUsableAsync(request.Code, token).ConfigureAwait(false);
                if (code == null) throw OnboardingException.BadRequest("The sign-up code is not valid.");
            }

            string planName = code?.PlanName ?? _Context.Settings.DefaultPlan;
            await _Plans.GetAsync(planName, token).ConfigureAwait(false);

            if (await IsRegisteredAsync(email, token).ConfigureAwait(false))
            {
                await _Context.SendEmailAsync(_Context.Templates.AlreadyRegistered(email), token).ConfigureAwait(false);
                return new MessageResult { Message = _CheckEmail };
            }

            DateTime now = _Context.Now;
            string verificationToken = TokenGenerator.NewToken(32);
            string id = OnboardingIds.New(OnboardingIds.PendingSignup);
            PendingSignup signup = new PendingSignup
            {
                Id = id,
                Email = email,
                FirstName = firstName,
                LastName = lastName,
                TenantName = tenantName,
                PasswordEncrypted = _Context.Protector.Protect(password),
                CodeId = code?.Id,
                CodeRedeemed = false,
                PlanName = planName,
                VerificationTokenHash = SecretHasher.Sha256(verificationToken),
                ExpiresUtc = now.AddHours(_Context.Settings.VerificationTokenHours),
                IdempotencyKey = "onboarding-" + id,
                Status = PendingSignupStatusEnum.Pending,
                IpAddress = ipAddress,
                CreatedUtc = now,
                LastUpdateUtc = now
            };
            await _Context.Database.PendingSignups.CreateAsync(signup, token).ConfigureAwait(false);
            await _Context.Database.PendingSignups.SupersedeOpenAsync(email, id, token).ConfigureAwait(false);
            await _Context.SendEmailAsync(_Context.Templates.SignupVerify(email, firstName, verificationToken, signup.ExpiresUtc), token).ConfigureAwait(false);
            await _Context.Audit.WriteAsync(null, new RequestActor { Type = "User", Email = email, IpAddress = ipAddress }, "signup.create", id + " plan " + planName + (code != null ? " code " + code.Id : ""), token).ConfigureAwait(false);
            return new MessageResult { Message = _CheckEmail };
        }

        /// <summary>
        /// Send a new verification link for the newest unverified sign-up of an email. Always succeeds (does not say
        /// whether the email has a sign-up).
        /// </summary>
        /// <param name="email">Email.</param>
        /// <param name="ipAddress">Client address.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="OnboardingException">429 over the rate limit.</exception>
        public async Task ResendAsync(string? email, string? ipAddress, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(email)) return;
            string normalized = email.Trim().ToLowerInvariant();
            _Context.RateLimiter.Hit(_Context.Settings.RateLimits.Signup, "signup:ip:" + ipAddress, "signup:email:" + normalized);
            PendingSignup? signup = await _Context.Database.PendingSignups.ReadLatestOpenByEmailAsync(normalized, token).ConfigureAwait(false);
            if (signup == null) return;
            string verificationToken = TokenGenerator.NewToken(32);
            signup.VerificationTokenHash = SecretHasher.Sha256(verificationToken);
            signup.ExpiresUtc = _Context.Now.AddHours(_Context.Settings.VerificationTokenHours);
            signup.LastUpdateUtc = _Context.Now;
            await _Context.Database.PendingSignups.UpdateAsync(signup, token).ConfigureAwait(false);
            await _Context.SendEmailAsync(_Context.Templates.SignupVerify(signup.Email, signup.FirstName, verificationToken, signup.ExpiresUtc), token).ConfigureAwait(false);
        }

        /// <summary>
        /// Verify the email, provision the tenant and sign the person in. The link works once; after a provisioning
        /// failure it keeps working until it expires.
        /// </summary>
        /// <param name="verificationToken">Token from the email.</param>
        /// <param name="ipAddress">Client address.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>New session.</returns>
        /// <exception cref="OnboardingException">410 for an unknown, used or expired link, 409 when the code is used up,
        /// 503 when provisioning failed and will be retried.</exception>
        public async Task<SessionIssue> VerifyAsync(string? verificationToken, string? ipAddress, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(verificationToken)) throw OnboardingException.BadRequest("Token is required.");
            PendingSignup? signup = await _Context.Database.PendingSignups.ReadByTokenHashAsync(SecretHasher.Sha256(verificationToken.Trim()), token).ConfigureAwait(false);
            if (signup == null || signup.Status == PendingSignupStatusEnum.Provisioned || signup.Status == PendingSignupStatusEnum.Superseded)
            {
                throw OnboardingException.Gone("This link is not valid or was already used.");
            }

            if (signup.Status == PendingSignupStatusEnum.Failed) throw OnboardingException.Conflict(signup.LastError ?? "This sign-up cannot be completed. Sign up again.");
            if (signup.ExpiresUtc <= _Context.Now) throw OnboardingException.Gone("This link has expired. Sign up again to get a new one.");

            if (signup.VerifiedUtc == null)
            {
                signup.VerifiedUtc = _Context.Now;
                signup.LastUpdateUtc = _Context.Now;
                await _Context.Database.PendingSignups.UpdateAsync(signup, token).ConfigureAwait(false);
            }

            string? password = _Context.Protector.Unprotect(signup.PasswordEncrypted);
            Account account = await _Provisioning.ProvisionAsync(signup.Id, token).ConfigureAwait(false);
            IAdmiralGateway gateway = _Context.Admirals.Get(account.AdmiralId);
            if (password == null) throw OnboardingException.NotAuthorized("Your account is ready. Sign in to continue.");

            try
            {
                AdmiralSignIn? signIn = await gateway.AuthenticateAsync(account.TenantId, signup.Email, password, token).ConfigureAwait(false);
                if (signIn == null) throw OnboardingException.NotAuthorized("Your account is ready. Sign in to continue.");
                AdmiralIdentity identity = await gateway.WhoAmIAsync(signIn.Token, token).ConfigureAwait(false);
                PortalSession template = new PortalSession
                {
                    UserId = identity.UserId,
                    TenantId = identity.TenantId,
                    TenantName = identity.TenantName,
                    Email = signup.Email,
                    FirstName = identity.FirstName,
                    LastName = identity.LastName,
                    IsTenantAdmin = identity.IsTenantAdmin,
                    AccountId = account.Id,
                    AdmiralId = account.AdmiralId
                };
                await _Context.Database.AccountUsers.UpsertAsync(new AccountUser { TenantId = identity.TenantId, UserId = identity.UserId, Email = signup.Email, AccountId = account.Id, LastSeenUtc = _Context.Now }, token).ConfigureAwait(false);
                SessionIssue issue = await _Sessions.CreateUserSessionAsync(template, signIn.Token, ipAddress, token).ConfigureAwait(false);
                await _Context.Audit.WriteAsync(account.Id, new RequestActor { Type = "User", Id = identity.UserId, Email = signup.Email, IpAddress = ipAddress }, "session.login", "after sign-up", token).ConfigureAwait(false);
                return issue;
            }
            catch (AdmiralGatewayException e)
            {
                throw OnboardingContext.Translate(e);
            }
        }

        private async Task<bool> IsRegisteredAsync(string email, CancellationToken token)
        {
            List<Account> owned = await _Context.Database.Accounts.ListByOwnerEmailAsync(email, token).ConfigureAwait(false);
            if (owned.Exists(a => a.State != AccountStateEnum.Deleted)) return true;
            List<AccountUser> known = await _Context.Database.AccountUsers.ListByEmailAsync(email, token).ConfigureAwait(false);
            return known.Count > 0;
        }
    }
}
