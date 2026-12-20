namespace Armada.Onboarding.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Admiral;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Staff back office: the first staff user, accounts, account state and plan, and the audit log.
    /// </summary>
    public class StaffService
    {
        private readonly string _Header = "[StaffService] ";
        private readonly OnboardingContext _Context;
        private readonly BillingService _Billing;
        private readonly AccountStateService _States;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="billing">Billing.</param>
        /// <param name="states">Account states.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public StaffService(OnboardingContext context, BillingService billing, AccountStateService states)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Billing = billing ?? throw new ArgumentNullException(nameof(billing));
            _States = states ?? throw new ArgumentNullException(nameof(states));
        }

        /// <summary>
        /// Create the first staff user from an email and password when there are no staff users yet.
        /// </summary>
        /// <param name="email">Email, or null.</param>
        /// <param name="password">Password, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when a staff user was created.</returns>
        public async Task<bool> SeedAsync(string? email, string? password, CancellationToken token = default)
        {
            if (await _Context.Database.StaffUsers.CountAsync(token).ConfigureAwait(false) > 0) return false;
            if (String.IsNullOrWhiteSpace(email) || String.IsNullOrEmpty(password))
            {
                _Context.Logging.Warn(_Header + "there are no staff users; set ARMADA_ONBOARDING_STAFF_EMAIL and ARMADA_ONBOARDING_STAFF_PASSWORD to create one");
                return false;
            }

            if (password.Length < 12)
            {
                _Context.Logging.Warn(_Header + "ARMADA_ONBOARDING_STAFF_PASSWORD must be at least 12 characters; no staff user was created");
                return false;
            }

            StaffUser staff = new StaffUser
            {
                Id = OnboardingIds.New(OnboardingIds.Staff),
                Email = email.Trim().ToLowerInvariant(),
                Name = "Administrator",
                PasswordHash = StaffPasswordHasher.Hash(password),
                Role = "Admin",
                Active = true,
                CreatedUtc = _Context.Now
            };
            if (!await _Context.Database.StaffUsers.CreateIfAbsentAsync(staff, token).ConfigureAwait(false)) return false;
            await _Context.Audit.WriteAsync(null, RequestActor.System, "staff.seed", staff.Email, token).ConfigureAwait(false);
            _Context.Logging.Info(_Header + "created staff user " + staff.Email);
            return true;
        }

        /// <summary>
        /// Accounts, paged, optionally filtered by tenant name, tenant id or owner email.
        /// </summary>
        /// <param name="search">Search text, or null.</param>
        /// <param name="pageNumber">Page (1-based).</param>
        /// <param name="pageSize">Page size.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Page.</returns>
        public async Task<PagedResult<Account>> ListAccountsAsync(string? search, int pageNumber, int pageSize, CancellationToken token = default)
        {
            PagedResult<Account> page = await _Context.Database.Accounts.EnumerateAsync(search, Math.Max(1, pageNumber), Math.Clamp(pageSize, 1, 500), token).ConfigureAwait(false);
            foreach (Account account in page.Objects)
            {
                account.SubscriptionStatus = (await _Context.Database.Subscriptions.ReadByAccountAsync(account.Id, token).ConfigureAwait(false))?.Status;
            }

            return page;
        }

        /// <summary>
        /// One account with subscription, usage and recent audit entries.
        /// </summary>
        /// <param name="accountId">Account id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Detail.</returns>
        /// <exception cref="OnboardingException">404 when not found.</exception>
        public async Task<AccountDetail> GetAccountAsync(string accountId, CancellationToken token = default)
        {
            Account account = await RequireAccountAsync(accountId, token).ConfigureAwait(false);
            AccountDetail detail = new AccountDetail
            {
                Id = account.Id,
                TenantId = account.TenantId,
                TenantName = account.TenantName,
                AdmiralId = account.AdmiralId,
                OwnerUserId = account.OwnerUserId,
                OwnerEmail = account.OwnerEmail,
                PlanName = account.PlanName,
                State = account.State,
                StateReason = account.StateReason,
                StaffHold = account.StaffHold,
                SubscriptionStatus = account.SubscriptionStatus,
                CreatedUtc = account.CreatedUtc,
                LastUpdateUtc = account.LastUpdateUtc
            };

            if (account.State != AccountStateEnum.Deleted)
            {
                detail.Subscription = await _Billing.GetViewAsync(account, null, token).ConfigureAwait(false);
                detail.SubscriptionStatus = detail.Subscription.Status;
                detail.Usage = detail.Subscription.Usage;
            }

            PagedResult<AuditEntry> audit = await _Context.Database.Audit.EnumerateAsync(account.Id, 1, 50, token).ConfigureAwait(false);
            detail.AuditEntries = audit.Objects;
            return detail;
        }

        /// <summary>
        /// Suspend an account or make it active again. Only Active and Suspended may be set here; deletion is requested
        /// by the customer on the Data page.
        /// </summary>
        /// <param name="accountId">Account id.</param>
        /// <param name="request">State and reason.</param>
        /// <param name="actor">Staff member.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The account.</returns>
        /// <exception cref="OnboardingException">400 for another state, 404 when not found, 409 for a deleted or
        /// pending-deletion account.</exception>
        public async Task<Account> SetStateAsync(string accountId, AccountStateRequest request, RequestActor actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.State != AccountStateEnum.Active && request.State != AccountStateEnum.Suspended)
            {
                throw OnboardingException.BadRequest("Staff can set an account only to Active or Suspended.");
            }

            Account account = await RequireAccountAsync(accountId, token).ConfigureAwait(false);
            if (account.State == AccountStateEnum.Deleted || account.State == AccountStateEnum.PendingDeletion)
            {
                throw OnboardingException.Conflict("The account is " + account.State + "; its state cannot be changed here.");
            }

            string? reason = request.State == AccountStateEnum.Suspended ? InputRules.Optional(request.Reason, "Reason", 1000) ?? "Suspended by support" : null;
            account.StaffHold = request.State == AccountStateEnum.Suspended;
            await _States.SetAsync(account, request.State, reason, null, actor, token).ConfigureAwait(false);
            await _Context.Audit.WriteAsync(account.Id, actor, "staff.state", request.State + (reason != null ? ": " + reason : ""), token).ConfigureAwait(false);
            if (request.State == AccountStateEnum.Suspended)
            {
                await _Context.SendEmailAsync(_Context.Templates.Suspended(account.OwnerEmail, account.TenantName, reason!), token).ConfigureAwait(false);
            }
            else
            {
                await _Context.SendEmailAsync(_Context.Templates.Resumed(account.OwnerEmail, account.TenantName), token).ConfigureAwait(false);
                Subscription? subscription = await _Context.Database.Subscriptions.ReadByAccountAsync(account.Id, token).ConfigureAwait(false);
                if (subscription != null) await _Billing.EvaluateAsync(account, subscription, actor, token).ConfigureAwait(false);
            }

            return account;
        }

        /// <summary>
        /// Put an account on a plan without the payment provider.
        /// </summary>
        /// <param name="accountId">Account id.</param>
        /// <param name="planName">Plan.</param>
        /// <param name="actor">Staff member.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Subscription view.</returns>
        /// <exception cref="OnboardingException">400 for an unknown plan, 404 when not found.</exception>
        public async Task<SubscriptionView> SetPlanAsync(string accountId, string? planName, RequestActor actor, CancellationToken token = default)
        {
            Account account = await RequireAccountAsync(accountId, token).ConfigureAwait(false);
            if (account.State == AccountStateEnum.Deleted) throw OnboardingException.Conflict("The account was deleted.");
            return await _Billing.StaffSetPlanAsync(account, planName, actor, token).ConfigureAwait(false);
        }

        /// <summary>
        /// The audit log, paged.
        /// </summary>
        /// <param name="accountId">Account filter, or null.</param>
        /// <param name="pageNumber">Page (1-based).</param>
        /// <param name="pageSize">Page size.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Page.</returns>
        public Task<PagedResult<AuditEntry>> ListAuditAsync(string? accountId, int pageNumber, int pageSize, CancellationToken token = default)
        {
            return _Context.Database.Audit.EnumerateAsync(String.IsNullOrWhiteSpace(accountId) ? null : accountId, Math.Max(1, pageNumber), Math.Clamp(pageSize, 1, 500), token);
        }

        private async Task<Account> RequireAccountAsync(string accountId, CancellationToken token)
        {
            Account? account = await _Context.Database.Accounts.ReadAsync(accountId, token).ConfigureAwait(false);
            if (account == null) throw OnboardingException.NotFound("No such account.");
            return account;
        }
    }
}
