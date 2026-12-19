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
    /// Turns a verified sign-up into a tenant, owner, entitlements, account and subscription. Safe to repeat and to
    /// run on several replicas: the sign-up is claimed with a conditional update, the code is redeemed once, and the
    /// Admiral call carries an Idempotency-Key derived from the sign-up id.
    /// </summary>
    public class ProvisioningService
    {
        #region Public-Members

        /// <summary>
        /// Provisioning attempts before a sign-up is left for staff. Attempts that an unavailable Admiral ended are not
        /// counted for 7 days.
        /// </summary>
        public const int MaxAttempts = 10;

        #endregion

        #region Private-Members

        private readonly string _Header = "[ProvisioningService] ";
        private readonly OnboardingContext _Context;
        private readonly PlanService _Plans;
        private readonly SignupCodeService _Codes;
        private static readonly TimeSpan _OutageLimit = TimeSpan.FromDays(7);
        private static readonly TimeSpan _StaleClaim = TimeSpan.FromMinutes(5);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="plans">Plans.</param>
        /// <param name="codes">Codes.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public ProvisioningService(OnboardingContext context, PlanService plans, SignupCodeService codes)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Plans = plans ?? throw new ArgumentNullException(nameof(plans));
            _Codes = codes ?? throw new ArgumentNullException(nameof(codes));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Provision a verified sign-up.
        /// </summary>
        /// <param name="signupId">Pending sign-up id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The account.</returns>
        /// <exception cref="OnboardingException">409 when another worker holds it or its code is used up, 503 when the
        /// Admiral failed (the sign-up stays pending and is retried).</exception>
        public async Task<Account> ProvisionAsync(string signupId, CancellationToken token = default)
        {
            DateTime now = _Context.Now;
            PendingSignup? existing = await _Context.Database.PendingSignups.ReadAsync(signupId, token).ConfigureAwait(false);
            if (existing == null) throw OnboardingException.NotFound("No such sign-up.");
            if (existing.Status == PendingSignupStatusEnum.Provisioned && existing.AccountId != null)
            {
                Account? done = await _Context.Database.Accounts.ReadAsync(existing.AccountId, token).ConfigureAwait(false);
                if (done != null) return done;
            }

            if (existing.Status == PendingSignupStatusEnum.Failed) throw OnboardingException.Conflict(existing.LastError ?? "This sign-up cannot be completed.");
            if (!await _Context.Database.PendingSignups.TryClaimAsync(signupId, now, now - _StaleClaim, token).ConfigureAwait(false))
            {
                throw OnboardingException.Conflict("Your account is being set up. Try again in a moment.");
            }

            PendingSignup signup = (await _Context.Database.PendingSignups.ReadAsync(signupId, token).ConfigureAwait(false))!;
            signup.Attempts++;
            signup.LastUpdateUtc = now;
            await _Context.Database.PendingSignups.UpdateAsync(signup, token).ConfigureAwait(false);
            RequestActor actor = new RequestActor { Type = "System", Email = signup.Email };

            if (signup.CodeId != null && !signup.CodeRedeemed)
            {
                if (!await _Codes.RedeemAsync(signup.CodeId, token).ConfigureAwait(false))
                {
                    await FailAsync(signup, "The sign-up code is no longer valid.", token).ConfigureAwait(false);
                    throw OnboardingException.Conflict("The sign-up code is no longer valid.");
                }

                signup.CodeRedeemed = true;
                await _Context.Database.PendingSignups.UpdateAsync(signup, token).ConfigureAwait(false);
                await _Context.Audit.WriteAsync(null, actor, "code.redeem", signup.CodeId + " for " + signup.Id, token).ConfigureAwait(false);
            }

            string? password = _Context.Protector.Unprotect(signup.PasswordEncrypted);
            if (password == null)
            {
                await FailAsync(signup, "The sign-up can no longer be completed. Sign up again.", token).ConfigureAwait(false);
                throw OnboardingException.Conflict("The sign-up can no longer be completed. Sign up again.");
            }

            IAdmiralGateway gateway = _Context.Admirals.Default;
            try
            {
                Plan plan = await _Plans.GetAsync(signup.PlanName, token).ConfigureAwait(false);
                AdmiralTenantCreateRequest request = new AdmiralTenantCreateRequest
                {
                    Name = signup.TenantName,
                    Owner = new AdmiralOwnerRequest { Email = signup.Email, FirstName = signup.FirstName, LastName = signup.LastName, Password = password },
                    CreateCredential = false
                };
                AdmiralTenantCreateResult tenant = await gateway.CreateTenantAsync(request, signup.IdempotencyKey, token).ConfigureAwait(false);
                await _Context.Audit.WriteAsync(null, actor, "admiral.tenant.create", "tenant " + tenant.Id + " on " + gateway.AdmiralId + " for " + signup.Id, token).ConfigureAwait(false);

                Account? account = await _Context.Database.Accounts.ReadByTenantAsync(tenant.Id, gateway.AdmiralId, token).ConfigureAwait(false);
                if (account == null)
                {
                    account = new Account
                    {
                        Id = OnboardingIds.New(OnboardingIds.Account),
                        TenantId = tenant.Id,
                        TenantName = tenant.Name,
                        AdmiralId = gateway.AdmiralId,
                        OwnerUserId = tenant.OwnerUserId,
                        OwnerEmail = signup.Email,
                        PlanName = plan.Name,
                        State = AccountStateEnum.Active,
                        CreatedUtc = now,
                        LastUpdateUtc = now
                    };
                    await _Context.Database.Accounts.CreateAsync(account, token).ConfigureAwait(false);
                }

                await gateway.SetEntitlementsAsync(tenant.Id, PlanService.ToEntitlements(plan, tenant.Id), token).ConfigureAwait(false);
                await _Context.Audit.WriteAsync(account.Id, actor, "admiral.tenant.entitlements", "plan " + plan.Name, token).ConfigureAwait(false);

                Subscription? subscription = await _Context.Database.Subscriptions.ReadByAccountAsync(account.Id, token).ConfigureAwait(false);
                if (subscription == null)
                {
                    await _Context.Database.Subscriptions.CreateAsync(new Subscription
                    {
                        Id = OnboardingIds.New(OnboardingIds.Subscription),
                        AccountId = account.Id,
                        PlanName = plan.Name,
                        Status = SubscriptionStatusEnum.Active,
                        CreatedUtc = now,
                        LastUpdateUtc = now
                    }, token).ConfigureAwait(false);
                }

                if (!String.IsNullOrEmpty(tenant.OwnerUserId))
                {
                    await _Context.Database.AccountUsers.UpsertAsync(new AccountUser { TenantId = tenant.Id, UserId = tenant.OwnerUserId!, Email = signup.Email, AccountId = account.Id, LastSeenUtc = now }, token).ConfigureAwait(false);
                }

                signup.Status = PendingSignupStatusEnum.Provisioned;
                signup.AccountId = account.Id;
                signup.PasswordEncrypted = null;
                signup.VerificationTokenHash = null;
                signup.ClaimUtc = null;
                signup.LastError = null;
                signup.LastUpdateUtc = _Context.Now;
                await _Context.Database.PendingSignups.UpdateAsync(signup, token).ConfigureAwait(false);
                await _Context.Audit.WriteAsync(account.Id, actor, "account.create", "from sign-up " + signup.Id + ", plan " + plan.Name, token).ConfigureAwait(false);
                return account;
            }
            catch (Exception e) when (e is AdmiralGatewayException || e is OnboardingException)
            {
                // An Admiral that does not answer says nothing about the sign-up, so waiting for it uses no attempt up.
                bool outage = e is AdmiralGatewayException down && (down.StatusCode == 0 || down.StatusCode >= 500);
                if (outage && _Context.Now - (signup.VerifiedUtc ?? signup.CreatedUtc) < _OutageLimit) signup.Attempts--;
                signup.Status = signup.Attempts >= MaxAttempts ? PendingSignupStatusEnum.Failed : PendingSignupStatusEnum.Pending;
                signup.LastError = e.Message;
                signup.ClaimUtc = null;
                signup.LastUpdateUtc = _Context.Now;
                await _Context.Database.PendingSignups.UpdateAsync(signup, token).ConfigureAwait(false);
                _Context.Logging.Warn(_Header + "provisioning " + signup.Id + " attempt " + signup.Attempts + " failed: " + e.Message);
                await _Context.Audit.WriteAsync(null, actor, "signup.provision-failed", signup.Id + ": " + e.Message, token).ConfigureAwait(false);
                AdmiralGatewayException? admiral = e as AdmiralGatewayException;
                string message = admiral != null && admiral.StatusCode == 409
                    ? "The Admiral could not create the account: " + admiral.Message
                    : "We could not finish creating your account. Use the link again in a minute; we will also keep retrying.";
                throw new OnboardingException(503, "ServiceUnavailable", message, e) { RetryAfterSeconds = 30 };
            }
        }

        /// <summary>
        /// Retry verified sign-ups whose provisioning failed. Sends "your account is ready" on success.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Sign-ups provisioned.</returns>
        public async Task<int> RetryPendingAsync(CancellationToken token = default)
        {
            DateTime now = _Context.Now;
            List<PendingSignup> retryable = await _Context.Database.PendingSignups.ListRetryableAsync(MaxAttempts, now - _StaleClaim, token).ConfigureAwait(false);
            int done = 0;
            foreach (PendingSignup signup in retryable)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    Account account = await ProvisionAsync(signup.Id, token).ConfigureAwait(false);
                    await _Context.SendEmailAsync(_Context.Templates.AccountReady(signup.Email, account.TenantName), token).ConfigureAwait(false);
                    done++;
                }
                catch (OnboardingException e)
                {
                    _Context.Logging.Debug(_Header + "retry of " + signup.Id + " did not complete: " + e.Message);
                }
            }

            return done;
        }

        #endregion

        #region Private-Methods

        private async Task FailAsync(PendingSignup signup, string reason, CancellationToken token)
        {
            signup.Status = PendingSignupStatusEnum.Failed;
            signup.LastError = reason;
            signup.PasswordEncrypted = null;
            signup.ClaimUtc = null;
            signup.LastUpdateUtc = _Context.Now;
            await _Context.Database.PendingSignups.UpdateAsync(signup, token).ConfigureAwait(false);
            await _Context.Audit.WriteAsync(null, RequestActor.System, "signup.failed", signup.Id + ": " + reason, token).ConfigureAwait(false);
        }

        #endregion
    }
}
