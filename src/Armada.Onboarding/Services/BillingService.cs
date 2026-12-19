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
    using Armada.Onboarding.Payments;

    /// <summary>
    /// Subscriptions, payment methods, billing details, invoices, the payment webhook and dunning.
    /// </summary>
    public class BillingService
    {
        #region Private-Members

        private readonly string _Header = "[BillingService] ";
        private readonly OnboardingContext _Context;
        private readonly PlanService _Plans;
        private readonly AccountStateService _States;
        private const string _BillingOff = "Billing is not enabled on this service; plans are informational.";
        private const string _PaymentReason = "Payment overdue";
        private const string _CanceledReason = "Subscription canceled";

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="plans">Plans.</param>
        /// <param name="states">Account states.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public BillingService(OnboardingContext context, PlanService plans, AccountStateService states)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Plans = plans ?? throw new ArgumentNullException(nameof(plans));
            _States = states ?? throw new ArgumentNullException(nameof(states));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The subscription page: plan, status, entitlements and usage.
        /// </summary>
        /// <param name="account">Account.</param>
        /// <param name="userToken">Admiral session token, or null to read usage with the sysadmin token.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>View.</returns>
        public async Task<SubscriptionView> GetViewAsync(Account account, string? userToken, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(account);
            Subscription subscription = await RequireSubscriptionAsync(account, token).ConfigureAwait(false);
            Plan? plan = await _Plans.FindAsync(subscription.PlanName, token).ConfigureAwait(false);
            SubscriptionView view = new SubscriptionView
            {
                PlanName = subscription.PlanName,
                Status = subscription.Status,
                CurrentPeriodEndUtc = subscription.CurrentPeriodEndUtc,
                CancelAtPeriodEnd = subscription.CancelAtPeriodEnd,
                Entitlements = plan?.Entitlements.Clone() ?? new PlanEntitlements(),
                PaymentWarning = subscription.Status == SubscriptionStatusEnum.PastDue || subscription.Status == SubscriptionStatusEnum.Unpaid,
                GraceEndsUtc = subscription.PastDueSinceUtc?.AddDays(_Context.Settings.PastDueGraceDays)
            };

            try
            {
                view.Usage = await _Context.GatewayFor(account).GetUsageAsync(account.TenantId, userToken, token).ConfigureAwait(false);
            }
            catch (AdmiralGatewayException e)
            {
                _Context.Logging.Debug(_Header + "usage for " + account.TenantId + " unavailable: " + e.Message);
            }

            return view;
        }

        /// <summary>
        /// Change plan.
        /// </summary>
        /// <param name="account">Account.</param>
        /// <param name="planName">New plan.</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>View.</returns>
        /// <exception cref="OnboardingException">400 when billing is off or the plan is unknown, 402 when a paid plan
        /// needs a card.</exception>
        public async Task<SubscriptionView> ChangePlanAsync(Account account, string? planName, RequestActor actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(account);
            RequireBilling();
            Plan plan = await _Plans.GetAsync(planName, token).ConfigureAwait(false);
            if (!plan.Public) throw OnboardingException.BadRequest("That plan is not available.");
            Subscription subscription = await RequireSubscriptionAsync(account, token).ConfigureAwait(false);
            // A subscription that ended cannot be changed, so the customer comes back with a new one.
            bool ended = subscription.Status == SubscriptionStatusEnum.Canceled;
            bool same = String.Equals(subscription.PlanName, plan.Name, StringComparison.Ordinal) && String.Equals(account.PlanName, plan.Name, StringComparison.Ordinal);
            if (same && !ended && !subscription.CancelAtPeriodEnd) return await GetViewAsync(account, null, token).ConfigureAwait(false);

            try
            {
                if (plan.MonthlyPriceCents <= 0)
                {
                    await ReleaseAsync(subscription, !ended, token).ConfigureAwait(false);
                    subscription.Status = SubscriptionStatusEnum.Active;
                    subscription.CancelAtPeriodEnd = false;
                    subscription.CurrentPeriodEndUtc = null;
                    subscription.PastDueSinceUtc = null;
                    subscription.PlanName = plan.Name;
                    await _Context.Database.Subscriptions.UpdateAsync(subscription, token).ConfigureAwait(false);
                    await ApplyPlanAsync(account, subscription, plan, actor, token).ConfigureAwait(false);
                    await EvaluateAsync(account, subscription, actor, token).ConfigureAwait(false);
                }
                else
                {
                    if (String.IsNullOrEmpty(plan.ProviderPriceId)) throw OnboardingException.BadRequest("That plan cannot be subscribed to yet.");
                    if (subscription.ProviderCustomerId == null) throw OnboardingException.PaymentRequired("Add a payment method first.");
                    List<PaymentMethodView> methods = await _Context.Payments.ListPaymentMethodsAsync(subscription.ProviderCustomerId, token).ConfigureAwait(false);
                    if (methods.Count == 0) throw OnboardingException.PaymentRequired("Add a payment method first.");

                    // The same request sent twice, at once or after a failure, makes one subscription and not two.
                    string key = subscription.Id + "-" + (subscription.ProviderSubscriptionId ?? "first") + "-" + plan.ProviderPriceId + "-" + subscription.LastUpdateUtc.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    ProviderSubscription provider = subscription.ProviderSubscriptionId == null || ended
                        ? await _Context.Payments.CreateSubscriptionAsync(subscription.ProviderCustomerId, plan.ProviderPriceId, account.Id, key, token).ConfigureAwait(false)
                        : await _Context.Payments.ChangePriceAsync(subscription.ProviderSubscriptionId, plan.ProviderPriceId, token).ConfigureAwait(false);
                    if (provider.CancelAtPeriodEnd) provider = await _Context.Payments.SetCancelAtPeriodEndAsync(provider.Id, false, token).ConfigureAwait(false);
                    await ApplyProviderAsync(account, subscription, provider, _Context.Now, actor, token).ConfigureAwait(false);
                }
            }
            catch (PaymentProviderException e)
            {
                // The provider answers a repeated key with the refusal it gave before, so a refusal ends this key. Any other
                // failure keeps it: that request may have arrived.
                if (e.UserFacing)
                {
                    Subscription refused = await RequireSubscriptionAsync(account, token).ConfigureAwait(false);
                    refused.LastUpdateUtc = _Context.Now;
                    await _Context.Database.Subscriptions.UpdateAsync(refused, token).ConfigureAwait(false);
                }

                throw OnboardingException.BadRequest(e.UserFacing ? e.Message : "The payment provider refused the change. Try again or contact support.");
            }

            await _Context.Audit.WriteAsync(account.Id, actor, "subscription.change", "plan " + plan.Name, token).ConfigureAwait(false);
            return await GetViewAsync(account, null, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Cancel at the end of the period, or undo that.
        /// </summary>
        /// <param name="account">Account.</param>
        /// <param name="cancel">True to cancel, false to resume.</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>View.</returns>
        /// <exception cref="OnboardingException">400 when billing is off or there is no paid subscription.</exception>
        public async Task<SubscriptionView> SetCancelAsync(Account account, bool cancel, RequestActor actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(account);
            RequireBilling();
            Subscription subscription = await RequireSubscriptionAsync(account, token).ConfigureAwait(false);
            if (subscription.ProviderSubscriptionId == null) throw OnboardingException.BadRequest("There is no paid subscription to " + (cancel ? "cancel." : "resume."));
            try
            {
                ProviderSubscription provider = await _Context.Payments.SetCancelAtPeriodEndAsync(subscription.ProviderSubscriptionId, cancel, token).ConfigureAwait(false);
                await ApplyProviderAsync(account, subscription, provider, _Context.Now, actor, token).ConfigureAwait(false);
            }
            catch (PaymentProviderException e)
            {
                throw OnboardingException.BadRequest(e.UserFacing ? e.Message : "The payment provider refused the change. Try again or contact support.");
            }

            await _Context.Audit.WriteAsync(account.Id, actor, cancel ? "subscription.cancel" : "subscription.resume", null, token).ConfigureAwait(false);
            return await GetViewAsync(account, null, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Staff: put an account on a plan without involving the payment provider (for example a complimentary plan).
        /// </summary>
        /// <param name="account">Account.</param>
        /// <param name="planName">Plan.</param>
        /// <param name="actor">Staff member.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>View.</returns>
        /// <exception cref="OnboardingException">400 for an unknown plan.</exception>
        public async Task<SubscriptionView> StaffSetPlanAsync(Account account, string? planName, RequestActor actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(account);
            Plan plan = await _Plans.GetAsync(planName, token).ConfigureAwait(false);
            Subscription subscription = await RequireSubscriptionAsync(account, token).ConfigureAwait(false);
            await ApplyPlanAsync(account, subscription, plan, actor, token).ConfigureAwait(false);
            await _Context.Audit.WriteAsync(account.Id, actor, "staff.plan", "plan " + plan.Name, token).ConfigureAwait(false);
            return await GetViewAsync(account, null, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Saved cards.
        /// </summary>
        /// <param name="account">Account.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Cards.</returns>
        public async Task<List<PaymentMethodView>> ListPaymentMethodsAsync(Account account, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(account);
            if (!_Context.Payments.Enabled) return new List<PaymentMethodView>();
            Subscription subscription = await RequireSubscriptionAsync(account, token).ConfigureAwait(false);
            if (subscription.ProviderCustomerId == null) return new List<PaymentMethodView>();
            return await ProviderAsync(() => _Context.Payments.ListPaymentMethodsAsync(subscription.ProviderCustomerId, token)).ConfigureAwait(false);
        }

        /// <summary>
        /// Start adding a card: creates the customer if needed and a setup intent.
        /// </summary>
        /// <param name="account">Account.</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Client secret and publishable key.</returns>
        /// <exception cref="OnboardingException">400 when billing is off.</exception>
        public async Task<PaymentSetup> CreateSetupAsync(Account account, RequestActor actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(account);
            RequireBilling();
            Subscription subscription = await RequireSubscriptionAsync(account, token).ConfigureAwait(false);
            string customerId = await EnsureCustomerAsync(account, subscription, token).ConfigureAwait(false);
            string secret = await ProviderAsync(() => _Context.Payments.CreateSetupIntentAsync(customerId, token)).ConfigureAwait(false);
            await _Context.Audit.WriteAsync(account.Id, actor, "payment.setup", null, token).ConfigureAwait(false);
            return new PaymentSetup { ClientSecret = secret, PublishableKey = _Context.Payments.PublishableKey };
        }

        /// <summary>
        /// Make a card the default.
        /// </summary>
        /// <param name="account">Account.</param>
        /// <param name="paymentMethodId">Card id.</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="OnboardingException">400 when billing is off or there is no customer.</exception>
        public async Task SetDefaultPaymentMethodAsync(Account account, string paymentMethodId, RequestActor actor, CancellationToken token = default)
        {
            string customerId = await RequireCustomerAsync(account, token).ConfigureAwait(false);
            await ProviderAsync(async () => { await _Context.Payments.SetDefaultPaymentMethodAsync(customerId, paymentMethodId, token).ConfigureAwait(false); return true; }).ConfigureAwait(false);
            await _Context.Audit.WriteAsync(account.Id, actor, "payment.default", paymentMethodId, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Remove a card.
        /// </summary>
        /// <param name="account">Account.</param>
        /// <param name="paymentMethodId">Card id.</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="OnboardingException">400 when billing is off or there is no customer.</exception>
        public async Task DetachPaymentMethodAsync(Account account, string paymentMethodId, RequestActor actor, CancellationToken token = default)
        {
            string customerId = await RequireCustomerAsync(account, token).ConfigureAwait(false);
            await ProviderAsync(async () => { await _Context.Payments.DetachPaymentMethodAsync(customerId, paymentMethodId, token).ConfigureAwait(false); return true; }).ConfigureAwait(false);
            await _Context.Audit.WriteAsync(account.Id, actor, "payment.detach", paymentMethodId, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Billing name, address and tax id.
        /// </summary>
        /// <param name="account">Account.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Details.</returns>
        public Task<BillingDetails> GetBillingDetailsAsync(Account account, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(account);
            return _Context.Database.Subscriptions.ReadBillingDetailsAsync(account.Id, token);
        }

        /// <summary>
        /// Save billing details, and send them to the payment provider when there is a customer.
        /// </summary>
        /// <param name="account">Account.</param>
        /// <param name="details">Details.</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Saved details.</returns>
        /// <exception cref="OnboardingException">400 for values that are too long.</exception>
        public async Task<BillingDetails> UpdateBillingDetailsAsync(Account account, BillingDetails details, RequestActor actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(account);
            ArgumentNullException.ThrowIfNull(details);
            BillingDetails clean = new BillingDetails
            {
                Name = InputRules.Optional(details.Name, "Name", 200),
                Email = details.Email == null || details.Email.Trim().Length == 0 ? null : InputRules.Email(details.Email),
                Line1 = InputRules.Optional(details.Line1, "Line1", 200),
                Line2 = InputRules.Optional(details.Line2, "Line2", 200),
                City = InputRules.Optional(details.City, "City", 100),
                State = InputRules.Optional(details.State, "State", 100),
                PostalCode = InputRules.Optional(details.PostalCode, "PostalCode", 20),
                Country = InputRules.Optional(details.Country, "Country", 2)?.ToUpperInvariant(),
                TaxId = InputRules.Optional(details.TaxId, "TaxId", 50)
            };
            await _Context.Database.Subscriptions.UpdateBillingDetailsAsync(account.Id, clean, token).ConfigureAwait(false);
            Subscription? subscription = await _Context.Database.Subscriptions.ReadByAccountAsync(account.Id, token).ConfigureAwait(false);
            if (_Context.Payments.Enabled && subscription?.ProviderCustomerId != null)
            {
                await ProviderAsync(async () => { await _Context.Payments.UpdateCustomerDetailsAsync(subscription.ProviderCustomerId, clean, token).ConfigureAwait(false); return true; }).ConfigureAwait(false);
            }

            await _Context.Audit.WriteAsync(account.Id, actor, "billing.details", null, token).ConfigureAwait(false);
            return clean;
        }

        /// <summary>
        /// Invoices, refreshed from the payment provider when possible.
        /// </summary>
        /// <param name="account">Account.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Invoices, newest first.</returns>
        public async Task<List<Invoice>> ListInvoicesAsync(Account account, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(account);
            Subscription? subscription = await _Context.Database.Subscriptions.ReadByAccountAsync(account.Id, token).ConfigureAwait(false);
            if (_Context.Payments.Enabled && subscription?.ProviderCustomerId != null)
            {
                try
                {
                    List<ProviderInvoice> invoices = await _Context.Payments.ListInvoicesAsync(subscription.ProviderCustomerId, token).ConfigureAwait(false);
                    foreach (ProviderInvoice invoice in invoices) await MirrorInvoiceAsync(account, invoice, _Context.Now, false, token).ConfigureAwait(false);
                }
                catch (PaymentProviderException e)
                {
                    _Context.Logging.Warn(_Header + "invoice refresh for " + account.Id + " failed: " + e.Message);
                }
            }

            return await _Context.Database.Invoices.ListByAccountAsync(account.Id, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Handle a payment provider webhook: signature checked, each event handled once, older events than what is
        /// already applied ignored.
        /// </summary>
        /// <param name="payload">Raw body.</param>
        /// <param name="signatureHeader">Signature header.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when handled, false when ignored or a duplicate.</returns>
        /// <exception cref="OnboardingException">400 for a bad signature or when billing is off.</exception>
        public async Task<bool> HandleWebhookAsync(string payload, string? signatureHeader, CancellationToken token = default)
        {
            RequireBilling();
            PaymentEvent evt;
            try
            {
                evt = _Context.Payments.ParseWebhook(payload ?? "", signatureHeader);
            }
            catch (PaymentSignatureException e)
            {
                _Context.Logging.Warn(_Header + "webhook rejected: " + e.Message);
                throw OnboardingException.BadRequest("Invalid signature.");
            }

            if (evt.Kind == PaymentEventKindEnum.Ignored) return false;
            if (!await _Context.Database.PaymentEvents.TryRecordAsync(evt.Id, evt.Type, _Context.Now, token).ConfigureAwait(false))
            {
                _Context.Logging.Debug(_Header + "duplicate webhook event " + evt.Id + " ignored");
                return false;
            }

            try
            {
                return await ProcessEventAsync(evt, token).ConfigureAwait(false);
            }
            catch (Exception e)
            {
                // Also when the provider hung up: an event that stays recorded is taken for handled when it is sent again.
                await _Context.Database.PaymentEvents.DeleteAsync(evt.Id, CancellationToken.None).ConfigureAwait(false);
                _Context.Logging.Warn(_Header + "webhook event " + evt.Id + " failed and will be retried by the provider: " + e.Message);
                throw;
            }
        }

        /// <summary>
        /// Apply the dunning rules to an account: Active or trialing keeps or restores Active; past due stays Active
        /// with reminders until the grace period ends; unpaid after the grace period or canceled is Suspended.
        /// </summary>
        /// <param name="account">Account.</param>
        /// <param name="subscription">Subscription.</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task EvaluateAsync(Account account, Subscription subscription, RequestActor actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(account);
            ArgumentNullException.ThrowIfNull(subscription);
            if (account.State == AccountStateEnum.PendingDeletion || account.State == AccountStateEnum.Deleted) return;
            DateTime now = _Context.Now;
            bool changed = false;

            switch (subscription.Status)
            {
                case SubscriptionStatusEnum.Active:
                case SubscriptionStatusEnum.Trialing:
                    if (subscription.PastDueSinceUtc != null || subscription.LastReminderUtc != null)
                    {
                        subscription.PastDueSinceUtc = null;
                        subscription.LastReminderUtc = null;
                        changed = true;
                    }

                    if (account.State == AccountStateEnum.Suspended && !account.StaffHold)
                    {
                        await _States.SetAsync(account, AccountStateEnum.Active, null, null, actor, token).ConfigureAwait(false);
                        await _Context.SendEmailAsync(_Context.Templates.Resumed(account.OwnerEmail, account.TenantName), token).ConfigureAwait(false);
                    }

                    break;

                case SubscriptionStatusEnum.PastDue:
                case SubscriptionStatusEnum.Unpaid:
                    if (subscription.PastDueSinceUtc == null)
                    {
                        subscription.PastDueSinceUtc = now;
                        changed = true;
                    }

                    DateTime suspendAfter = subscription.PastDueSinceUtc.Value.AddDays(_Context.Settings.PastDueGraceDays);
                    if (now >= suspendAfter)
                    {
                        if (account.State == AccountStateEnum.Active)
                        {
                            await _States.SetAsync(account, AccountStateEnum.Suspended, _PaymentReason, null, actor, token).ConfigureAwait(false);
                            await _Context.SendEmailAsync(_Context.Templates.Suspended(account.OwnerEmail, account.TenantName, _PaymentReason), token).ConfigureAwait(false);
                        }
                    }
                    else if (subscription.LastReminderUtc == null || now - subscription.LastReminderUtc.Value >= TimeSpan.FromDays(1))
                    {
                        subscription.LastReminderUtc = now;
                        changed = true;
                        await _Context.SendEmailAsync(_Context.Templates.PaymentFailed(account.OwnerEmail, account.TenantName, suspendAfter), token).ConfigureAwait(false);
                    }

                    break;

                case SubscriptionStatusEnum.Canceled:
                    if (account.State == AccountStateEnum.Active)
                    {
                        await _States.SetAsync(account, AccountStateEnum.Suspended, _CanceledReason, null, actor, token).ConfigureAwait(false);
                        await _Context.SendEmailAsync(_Context.Templates.Suspended(account.OwnerEmail, account.TenantName, _CanceledReason), token).ConfigureAwait(false);
                    }

                    break;
            }

            // Read from the subscription, never stored with the account: nothing here writes over an account that staff or
            // its owner changed meanwhile.
            account.SubscriptionStatus = subscription.Status;

            if (changed)
            {
                subscription.LastUpdateUtc = now;
                await _Context.Database.Subscriptions.UpdateAsync(subscription, token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Why an account's subscription keeps it suspended, or null when it does not.
        /// </summary>
        /// <param name="subscription">Subscription, or null.</param>
        /// <param name="now">Now.</param>
        /// <param name="graceDays">Days a past due account stays active.</param>
        /// <returns>Reason or null.</returns>
        public static string? SuspensionReason(Subscription? subscription, DateTime now, int graceDays)
        {
            if (subscription == null) return null;
            if (subscription.Status == SubscriptionStatusEnum.Canceled) return _CanceledReason;
            bool unpaid = subscription.Status == SubscriptionStatusEnum.PastDue || subscription.Status == SubscriptionStatusEnum.Unpaid;
            return unpaid && subscription.PastDueSinceUtc.HasValue && now >= subscription.PastDueSinceUtc.Value.AddDays(graceDays) ? _PaymentReason : null;
        }

        /// <summary>
        /// The periodic dunning pass: reminders and suspension after the grace period.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Subscriptions evaluated.</returns>
        public async Task<int> RunDunningAsync(CancellationToken token = default)
        {
            int count = 0;
            foreach (Subscription listed in await _Context.Database.Subscriptions.ListAsync(token).ConfigureAwait(false))
            {
                if (listed.Status != SubscriptionStatusEnum.PastDue && listed.Status != SubscriptionStatusEnum.Unpaid) continue;
                // The pass takes a while, and the customer may have paid since the list was read.
                Subscription? subscription = await _Context.Database.Subscriptions.ReadByAccountAsync(listed.AccountId, token).ConfigureAwait(false);
                if (subscription == null) continue;
                if (subscription.Status != SubscriptionStatusEnum.PastDue && subscription.Status != SubscriptionStatusEnum.Unpaid) continue;
                Account? account = await _Context.Database.Accounts.ReadAsync(subscription.AccountId, token).ConfigureAwait(false);
                if (account == null) continue;
                try
                {
                    await EvaluateAsync(account, subscription, RequestActor.System, token).ConfigureAwait(false);
                    count++;
                }
                catch (OnboardingException e)
                {
                    _Context.Logging.Warn(_Header + "dunning for " + account.Id + " failed: " + e.Message);
                }
            }

            return count;
        }

        /// <summary>
        /// Nightly reconciliation: subscriptions against the payment provider, and account state and entitlements
        /// against the Admiral. Fixes what it can and reports the rest.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Report.</returns>
        public async Task<ReconciliationReport> ReconcileAsync(CancellationToken token = default)
        {
            ReconciliationReport report = new ReconciliationReport();
            foreach (Account listed in await _Context.Database.Accounts.ListAllAsync(token).ConfigureAwait(false))
            {
                token.ThrowIfCancellationRequested();
                // The pass takes a while, and the account may have been suspended or deleted since the list was read.
                Account? account = await _Context.Database.Accounts.ReadAsync(listed.Id, token).ConfigureAwait(false);
                if (account == null || account.State == AccountStateEnum.Deleted) continue;
                report.Checked++;
                try
                {
                    await ReconcileAccountAsync(account, report, token).ConfigureAwait(false);
                }
                catch (Exception e) when (e is OnboardingException || e is AdmiralGatewayException || e is PaymentProviderException)
                {
                    report.Problems.Add(account.Id + ": " + e.Message);
                }
            }

            _Context.Logging.Info(_Header + "reconciliation checked " + report.Checked + ", fixed " + report.Fixed + ", problems " + report.Problems.Count);
            foreach (string problem in report.Problems) _Context.Logging.Warn(_Header + "reconciliation: " + problem);
            await _Context.Audit.WriteAsync(null, RequestActor.System, "reconcile", "checked " + report.Checked + ", fixed " + report.Fixed + ", problems " + report.Problems.Count, token).ConfigureAwait(false);
            return report;
        }

        #endregion

        #region Private-Methods

        private void RequireBilling()
        {
            if (!_Context.Payments.Enabled) throw OnboardingException.BadRequest(_BillingOff);
        }

        private async Task<Subscription> RequireSubscriptionAsync(Account account, CancellationToken token)
        {
            Subscription? subscription = await _Context.Database.Subscriptions.ReadByAccountAsync(account.Id, token).ConfigureAwait(false);
            if (subscription != null) return subscription;
            DateTime now = _Context.Now;
            subscription = new Subscription
            {
                Id = OnboardingIds.New(OnboardingIds.Subscription),
                AccountId = account.Id,
                PlanName = account.PlanName,
                Status = SubscriptionStatusEnum.Active,
                CreatedUtc = now,
                LastUpdateUtc = now
            };
            return await _Context.Database.Subscriptions.CreateAsync(subscription, token).ConfigureAwait(false);
        }

        // The subscription is let go before it is cancelled: the provider tells of the cancellation at once, and the account
        // would be suspended for a subscription its owner has just given up.
        private async Task ReleaseAsync(Subscription subscription, bool cancel, CancellationToken token)
        {
            string? provider = subscription.ProviderSubscriptionId;
            if (provider == null) return;
            subscription.ProviderSubscriptionId = null;
            subscription.ProviderUpdatedUtc = _Context.Now;
            await _Context.Database.Subscriptions.UpdateAsync(subscription, token).ConfigureAwait(false);
            if (!cancel) return;
            try
            {
                await _Context.Payments.CancelNowAsync(provider, token).ConfigureAwait(false);
            }
            catch
            {
                subscription.ProviderSubscriptionId = provider;
                await _Context.Database.Subscriptions.UpdateAsync(subscription, CancellationToken.None).ConfigureAwait(false);
                throw;
            }
        }

        private async Task<string> RequireCustomerAsync(Account account, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(account);
            RequireBilling();
            Subscription subscription = await RequireSubscriptionAsync(account, token).ConfigureAwait(false);
            if (subscription.ProviderCustomerId == null) throw OnboardingException.BadRequest("There are no saved payment methods.");
            return subscription.ProviderCustomerId;
        }

        private async Task<string> EnsureCustomerAsync(Account account, Subscription subscription, CancellationToken token)
        {
            if (subscription.ProviderCustomerId != null) return subscription.ProviderCustomerId;
            BillingDetails details = await _Context.Database.Subscriptions.ReadBillingDetailsAsync(account.Id, token).ConfigureAwait(false);
            string customerId = await ProviderAsync(() => _Context.Payments.CreateCustomerAsync(details.Email ?? account.OwnerEmail, details.Name ?? account.TenantName, account.Id, token)).ConfigureAwait(false);
            subscription.ProviderCustomerId = customerId;
            subscription.LastUpdateUtc = _Context.Now;
            await _Context.Database.Subscriptions.UpdateAsync(subscription, token).ConfigureAwait(false);
            return customerId;
        }

        private static async Task<T> ProviderAsync<T>(Func<Task<T>> call)
        {
            try
            {
                return await call().ConfigureAwait(false);
            }
            catch (PaymentProviderException e)
            {
                throw new OnboardingException(e.UserFacing ? 400 : 502, e.UserFacing ? "BadRequest" : "BadGateway", e.UserFacing ? e.Message : "The payment provider is not available right now. Try again in a minute.", e);
            }
        }

        private async Task<bool> ProcessEventAsync(PaymentEvent evt, CancellationToken token)
        {
            if ((evt.Kind == PaymentEventKindEnum.SubscriptionUpdated || evt.Kind == PaymentEventKindEnum.SubscriptionDeleted) && evt.Subscription != null)
            {
                ProviderSubscription provider = evt.Subscription;
                if (evt.Kind == PaymentEventKindEnum.SubscriptionDeleted) provider.Status = SubscriptionStatusEnum.Canceled;
                Subscription? subscription = await FindSubscriptionAsync(provider.Id, provider.CustomerId, provider.AccountId, token).ConfigureAwait(false);
                if (subscription == null)
                {
                    _Context.Logging.Warn(_Header + "webhook " + evt.Id + " for unknown subscription " + provider.Id);
                    return false;
                }

                if (subscription.ProviderSubscriptionId != null && !String.Equals(subscription.ProviderSubscriptionId, provider.Id, StringComparison.Ordinal))
                {
                    _Context.Logging.Debug(_Header + "webhook " + evt.Id + " is for replaced subscription " + provider.Id);
                    return false;
                }

                if (subscription.ProviderSubscriptionId == null && provider.Status == SubscriptionStatusEnum.Canceled)
                {
                    return false;
                }

                if (subscription.ProviderUpdatedUtc.HasValue && evt.CreatedUtc < subscription.ProviderUpdatedUtc.Value)
                {
                    _Context.Logging.Debug(_Header + "webhook " + evt.Id + " is older than the applied state; ignored");
                    return false;
                }

                Account? account = await _Context.Database.Accounts.ReadAsync(subscription.AccountId, token).ConfigureAwait(false);
                if (account == null) return false;
                await ApplyProviderAsync(account, subscription, provider, evt.CreatedUtc, new RequestActor { Type = "System", Id = "webhook:" + evt.Id }, token).ConfigureAwait(false);
                return true;
            }

            if (evt.Kind == PaymentEventKindEnum.InvoiceUpdated && evt.Invoice != null)
            {
                Subscription? subscription = await FindSubscriptionAsync(evt.Invoice.SubscriptionId, evt.Invoice.CustomerId, null, token).ConfigureAwait(false);
                if (subscription == null) return false;
                Account? account = await _Context.Database.Accounts.ReadAsync(subscription.AccountId, token).ConfigureAwait(false);
                if (account == null) return false;
                await MirrorInvoiceAsync(account, evt.Invoice, evt.CreatedUtc, true, token).ConfigureAwait(false);
                return true;
            }

            return false;
        }

        private async Task<Subscription?> FindSubscriptionAsync(string? subscriptionId, string? customerId, string? accountId, CancellationToken token)
        {
            Subscription? found = null;
            if (!String.IsNullOrEmpty(subscriptionId)) found = await _Context.Database.Subscriptions.ReadByProviderSubscriptionAsync(subscriptionId, token).ConfigureAwait(false);
            if (found == null && !String.IsNullOrEmpty(customerId)) found = await _Context.Database.Subscriptions.ReadByCustomerAsync(customerId, token).ConfigureAwait(false);
            if (found == null && !String.IsNullOrEmpty(accountId)) found = await _Context.Database.Subscriptions.ReadByAccountAsync(accountId, token).ConfigureAwait(false);
            return found;
        }

        private async Task ApplyProviderAsync(Account account, Subscription subscription, ProviderSubscription provider, DateTime providerTime, RequestActor actor, CancellationToken token)
        {
            subscription.ProviderSubscriptionId = provider.Id;
            if (!String.IsNullOrEmpty(provider.CustomerId)) subscription.ProviderCustomerId = provider.CustomerId;
            subscription.Status = provider.Status;
            subscription.CurrentPeriodEndUtc = provider.CurrentPeriodEndUtc;
            subscription.CancelAtPeriodEnd = provider.CancelAtPeriodEnd;
            if (!subscription.ProviderUpdatedUtc.HasValue || providerTime > subscription.ProviderUpdatedUtc.Value) subscription.ProviderUpdatedUtc = providerTime;
            subscription.LastUpdateUtc = _Context.Now;

            Plan? plan = await _Plans.FindByPriceAsync(provider.PriceId, token).ConfigureAwait(false);
            if (plan != null && provider.Status != SubscriptionStatusEnum.Canceled && !String.Equals(plan.Name, subscription.PlanName, StringComparison.Ordinal))
            {
                await ApplyPlanAsync(account, subscription, plan, actor, token).ConfigureAwait(false);
            }
            else
            {
                await _Context.Database.Subscriptions.UpdateAsync(subscription, token).ConfigureAwait(false);
            }

            await EvaluateAsync(account, subscription, actor, token).ConfigureAwait(false);
        }

        private async Task ApplyPlanAsync(Account account, Subscription subscription, Plan plan, RequestActor actor, CancellationToken token)
        {
            try
            {
                await _Context.GatewayFor(account).SetEntitlementsAsync(account.TenantId, PlanService.ToEntitlements(plan, account.TenantId), token).ConfigureAwait(false);
            }
            catch (AdmiralGatewayException e)
            {
                throw OnboardingContext.Translate(e);
            }

            await _Context.Audit.WriteAsync(account.Id, actor, "admiral.tenant.entitlements", "plan " + plan.Name, token).ConfigureAwait(false);
            subscription.PlanName = plan.Name;
            subscription.LastUpdateUtc = _Context.Now;
            await _Context.Database.Subscriptions.UpdateAsync(subscription, token).ConfigureAwait(false);
            account.PlanName = plan.Name;
            account.LastUpdateUtc = _Context.Now;
            await _Context.Database.Accounts.UpdateAsync(account, token).ConfigureAwait(false);
        }

        private async Task MirrorInvoiceAsync(Account account, ProviderInvoice provider, DateTime providerTime, bool notify, CancellationToken token)
        {
            Invoice? existing = await _Context.Database.Invoices.ReadByProviderIdAsync(provider.Id, token).ConfigureAwait(false);
            if (existing != null && existing.ProviderUpdatedUtc.HasValue && providerTime < existing.ProviderUpdatedUtc.Value) return;
            bool newlyPaid = String.Equals(provider.Status, "paid", StringComparison.OrdinalIgnoreCase) && (existing == null || !String.Equals(existing.Status, "paid", StringComparison.OrdinalIgnoreCase));
            Invoice invoice = existing ?? new Invoice { Id = OnboardingIds.New(OnboardingIds.Invoice), AccountId = account.Id, ProviderInvoiceId = provider.Id };
            invoice.Number = provider.Number;
            invoice.Status = provider.Status;
            invoice.AmountDueCents = provider.AmountDueCents;
            invoice.AmountPaidCents = provider.AmountPaidCents;
            invoice.Currency = provider.Currency;
            invoice.CreatedUtc = provider.CreatedUtc;
            invoice.PeriodStartUtc = provider.PeriodStartUtc;
            invoice.PeriodEndUtc = provider.PeriodEndUtc;
            invoice.PdfUrl = provider.PdfUrl;
            invoice.HostedUrl = provider.HostedUrl;
            invoice.ProviderUpdatedUtc = providerTime;
            await _Context.Database.Invoices.UpsertAsync(invoice, token).ConfigureAwait(false);
            if (notify && newlyPaid && provider.AmountPaidCents > 0)
            {
                await _Context.SendEmailAsync(_Context.Templates.Receipt(account.OwnerEmail, provider.Number, provider.AmountPaidCents, provider.Currency), token).ConfigureAwait(false);
            }
        }

        private async Task ReconcileAccountAsync(Account account, ReconciliationReport report, CancellationToken token)
        {
            IAdmiralGateway gateway = _Context.GatewayFor(account);
            Subscription subscription = await RequireSubscriptionAsync(account, token).ConfigureAwait(false);
            if (_Context.Payments.Enabled && subscription.ProviderSubscriptionId != null)
            {
                ProviderSubscription? provider = await _Context.Payments.GetSubscriptionAsync(subscription.ProviderSubscriptionId, token).ConfigureAwait(false);
                if (provider == null)
                {
                    report.Problems.Add(account.Id + ": provider subscription " + subscription.ProviderSubscriptionId + " not found");
                }
                else if (provider.Status != subscription.Status || provider.CancelAtPeriodEnd != subscription.CancelAtPeriodEnd || provider.CurrentPeriodEndUtc != subscription.CurrentPeriodEndUtc)
                {
                    await ApplyProviderAsync(account, subscription, provider, _Context.Now, RequestActor.System, token).ConfigureAwait(false);
                    report.Fixed++;
                }
            }

            AdmiralTenant? tenant = await gateway.GetTenantAsync(account.TenantId, token).ConfigureAwait(false);
            if (tenant == null)
            {
                report.Problems.Add(account.Id + ": tenant " + account.TenantId + " not found on " + gateway.AdmiralId);
                return;
            }

            AdmiralTenantStateEnum expected = account.State == AccountStateEnum.Active ? AdmiralTenantStateEnum.Active : account.State == AccountStateEnum.Suspended ? AdmiralTenantStateEnum.Suspended : AdmiralTenantStateEnum.PendingDeletion;
            if (tenant.State != expected)
            {
                if (expected == AdmiralTenantStateEnum.PendingDeletion || tenant.State == AdmiralTenantStateEnum.PendingDeletion)
                {
                    report.Problems.Add(account.Id + ": Admiral state " + tenant.State + ", onboarding state " + account.State);
                }
                else
                {
                    await _States.SetAsync(account, account.State, account.StateReason, null, RequestActor.System, token).ConfigureAwait(false);
                    report.Fixed++;
                }
            }

            if (account.State != AccountStateEnum.PendingDeletion)
            {
                Plan? plan = await _Plans.FindAsync(subscription.PlanName, token).ConfigureAwait(false);
                if (plan != null) await gateway.SetEntitlementsAsync(account.TenantId, PlanService.ToEntitlements(plan, account.TenantId), token).ConfigureAwait(false);
            }
        }

        #endregion
    }
}
