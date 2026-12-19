namespace Test.Shared.Suites.Onboarding
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;
    using Armada.Onboarding.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Billing: plan changes, the payment webhook (signature, duplicates, order) and dunning.
    /// </summary>
    public sealed class OnboardingBillingSuite : IArmadaTestSuite
    {
        private const string _Suite = "Onboarding.Billing";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>Descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(OnboardingCases.Case(_Suite, "paid_plan_needs_a_card_then_sets_entitlements", "A paid plan needs a card (402) and then sets the plan's entitlements", TestTags.Positive, async h =>
            {
                SessionIssue owner = await h.SignUpAsync("pay@x.test", "Pay Co").ConfigureAwait(false);
                Account account = (await h.Database.Accounts.ReadAsync(owner.Session.AccountId!).ConfigureAwait(false))!;
                await OnboardingCases.ExpectStatusAsync(402, () => h.Services.Billing.ChangePlanAsync(account, "Pro", RequestActor.System), "no customer").ConfigureAwait(false);
                PaymentSetup setup = await h.Services.Billing.CreateSetupAsync(account, RequestActor.System).ConfigureAwait(false);
                AssertEqual("pk_test_onboarding", setup.PublishableKey, "publishable key");
                await OnboardingCases.ExpectStatusAsync(402, () => h.Services.Billing.ChangePlanAsync(account, "Pro", RequestActor.System), "no card").ConfigureAwait(false);
                Subscription subscription = (await h.Database.Subscriptions.ReadByAccountAsync(account.Id).ConfigureAwait(false))!;
                h.Payments!.AddCard(subscription.ProviderCustomerId!);
                SubscriptionView view = await h.Services.Billing.ChangePlanAsync(account, "Pro", RequestActor.System).ConfigureAwait(false);
                AssertEqual("Pro", view.PlanName, "plan");
                AssertEqual(25, h.Admiral.Tenants[account.TenantId].Entitlements!.MaxUsers ?? 0, "entitlements pushed");
                await OnboardingCases.ExpectStatusAsync(400, () => h.Services.Billing.ChangePlanAsync(account, "Partner", RequestActor.System), "non-public plan").ConfigureAwait(false);
                List<Plan> publicPlans = await h.Services.Plans.ListAsync(false).ConfigureAwait(false);
                List<Plan> staffPlans = await h.Services.Plans.ListAsync(true).ConfigureAwait(false);
                AssertFalse(publicPlans.Any(p => p.Name == "Partner"), "hidden from customers");
                AssertTrue(staffPlans.Any(p => p.Name == "Partner"), "shown to staff");
            }, billing: true, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "billing_off_refuses_plan_changes", "With billing off, plan changes, cancel and resume answer 400", TestTags.Negative, async h =>
            {
                SessionIssue owner = await h.SignUpAsync("free@x.test", "Free Co").ConfigureAwait(false);
                Account account = (await h.Database.Accounts.ReadAsync(owner.Session.AccountId!).ConfigureAwait(false))!;
                OnboardingException off = await OnboardingCases.ExpectStatusAsync(400, () => h.Services.Billing.ChangePlanAsync(account, "Free", RequestActor.System), "change").ConfigureAwait(false);
                AssertContains("not enabled", off.Message, "clear message");
                await OnboardingCases.ExpectStatusAsync(400, () => h.Services.Billing.SetCancelAsync(account, true, RequestActor.System), "cancel").ConfigureAwait(false);
                await OnboardingCases.ExpectStatusAsync(400, () => h.Services.Billing.SetCancelAsync(account, false, RequestActor.System), "resume").ConfigureAwait(false);
                AssertEqual(1, (await h.Services.Plans.ListAsync(true).ConfigureAwait(false)).Count, "only the free plan is seeded");
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "webhook_rejects_a_bad_signature", "The webhook refuses a missing or wrong signature", TestTags.Negative, async h =>
            {
                string payload = FakePaymentProvider.SubscriptionEvent("evt_bad", "customer.subscription.updated", DateTime.UtcNow, "sub_x", "cus_x", "active", "price_pro");
                await OnboardingCases.ExpectStatusAsync(400, () => h.Services.Billing.HandleWebhookAsync(payload, null), "missing").ConfigureAwait(false);
                await OnboardingCases.ExpectStatusAsync(400, () => h.Services.Billing.HandleWebhookAsync(payload, FakePaymentProvider.Sign(payload, "whsec_someone_else")), "wrong secret").ConfigureAwait(false);
                await OnboardingCases.ExpectStatusAsync(400, () => h.Services.Billing.HandleWebhookAsync(payload + " ", FakePaymentProvider.Sign(payload)), "tampered body").ConfigureAwait(false);
            }, billing: true));

            cases.Add(OnboardingCases.Case(_Suite, "webhook_ignores_duplicates_and_older_events", "The webhook handles each event once and ignores events older than the applied state", TestTags.Reliability, async h =>
            {
                Paid paid = await PaidAccountAsync(h).ConfigureAwait(false);
                DateTime now = h.Time.GetUtcNow().UtcDateTime;
                string pastDue = FakePaymentProvider.SubscriptionEvent("evt_2", "customer.subscription.updated", now.AddMinutes(10), paid.SubscriptionId, paid.CustomerId, "past_due", "price_pro");
                AssertTrue(await h.Services.Billing.HandleWebhookAsync(pastDue, FakePaymentProvider.Sign(pastDue)).ConfigureAwait(false), "applied");
                AssertFalse(await h.Services.Billing.HandleWebhookAsync(pastDue, FakePaymentProvider.Sign(pastDue)).ConfigureAwait(false), "duplicate ignored");
                AssertEqual(1, h.Outbox.Sent().Count(m => m.Template == "payment-failed"), "one reminder");

                string olderActive = FakePaymentProvider.SubscriptionEvent("evt_1", "customer.subscription.updated", now.AddMinutes(5), paid.SubscriptionId, paid.CustomerId, "active", "price_pro");
                AssertFalse(await h.Services.Billing.HandleWebhookAsync(olderActive, FakePaymentProvider.Sign(olderActive)).ConfigureAwait(false), "older event ignored");
                Subscription subscription = (await h.Database.Subscriptions.ReadByAccountAsync(paid.Account.Id).ConfigureAwait(false))!;
                AssertEqual(SubscriptionStatusEnum.PastDue, subscription.Status, "newer state kept");
            }, billing: true, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "dunning_suspends_after_grace_and_resumes_on_payment", "Past due stays active through the grace period, then suspends, and payment resumes it", TestTags.Positive, async h =>
            {
                Paid paid = await PaidAccountAsync(h).ConfigureAwait(false);
                DateTime now = h.Time.GetUtcNow().UtcDateTime;
                string pastDue = FakePaymentProvider.SubscriptionEvent("evt_pd", "customer.subscription.updated", now.AddSeconds(1), paid.SubscriptionId, paid.CustomerId, "past_due", "price_pro");
                await h.Services.Billing.HandleWebhookAsync(pastDue, FakePaymentProvider.Sign(pastDue)).ConfigureAwait(false);
                Account account = (await h.Database.Accounts.ReadAsync(paid.Account.Id).ConfigureAwait(false))!;
                AssertEqual(AccountStateEnum.Active, account.State, "still active while past due");
                SessionInfo info = await h.Services.Sessions.InfoAsync(paid.Session).ConfigureAwait(false);
                AssertTrue(info.PaymentWarning, "banner");

                h.Time.Advance(TimeSpan.FromDays(3));
                await h.Services.Billing.RunDunningAsync().ConfigureAwait(false);
                AssertEqual(2, h.Outbox.Sent().Count(m => m.Template == "payment-failed"), "daily reminder");
                h.Time.Advance(TimeSpan.FromDays(5));
                await h.Services.Billing.RunDunningAsync().ConfigureAwait(false);
                account = (await h.Database.Accounts.ReadAsync(paid.Account.Id).ConfigureAwait(false))!;
                AssertEqual(AccountStateEnum.Suspended, account.State, "suspended after the grace period");
                AssertEqual(AdmiralTenantStateEnum.Suspended, h.Admiral.Tenants[account.TenantId].Tenant.State, "Admiral suspended");
                PortalSession? restricted = await h.Database.Sessions.ReadByTokenHashAsync(SecretHasher.Sha256(paid.Token)).ConfigureAwait(false);
                AssertNotNull(restricted, "session row");
                AssertTrue(restricted.Restricted, "open sessions restricted");
                AssertNull(restricted.AdmiralTokenEncrypted, "Admiral token dropped");
                AssertTrue(h.Outbox.Sent().Any(m => m.Template == "account-suspended"), "suspension email");

                string paidEvent = FakePaymentProvider.SubscriptionEvent("evt_ok", "customer.subscription.updated", h.Time.GetUtcNow().UtcDateTime, paid.SubscriptionId, paid.CustomerId, "active", "price_pro");
                await h.Services.Billing.HandleWebhookAsync(paidEvent, FakePaymentProvider.Sign(paidEvent)).ConfigureAwait(false);
                account = (await h.Database.Accounts.ReadAsync(paid.Account.Id).ConfigureAwait(false))!;
                AssertEqual(AccountStateEnum.Active, account.State, "resumed");
                AssertEqual(AdmiralTenantStateEnum.Active, h.Admiral.Tenants[account.TenantId].Tenant.State, "Admiral active");
                AssertTrue(h.Outbox.Sent().Any(m => m.Template == "account-resumed"), "resumed email");
            }, billing: true, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "canceled_subscription_suspends_and_staff_hold_survives_payment", "A canceled subscription suspends; a staff suspension is not lifted by a payment", TestTags.Positive, async h =>
            {
                Paid paid = await PaidAccountAsync(h).ConfigureAwait(false);
                DateTime now = h.Time.GetUtcNow().UtcDateTime;
                string deleted = FakePaymentProvider.SubscriptionEvent("evt_del", "customer.subscription.deleted", now.AddSeconds(1), paid.SubscriptionId, paid.CustomerId, "canceled", "price_pro");
                await h.Services.Billing.HandleWebhookAsync(deleted, FakePaymentProvider.Sign(deleted)).ConfigureAwait(false);
                Account account = (await h.Database.Accounts.ReadAsync(paid.Account.Id).ConfigureAwait(false))!;
                AssertEqual(AccountStateEnum.Suspended, account.State, "canceled suspends");

                Paid other = await PaidAccountAsync(h, "held@x.test").ConfigureAwait(false);
                await h.Services.Staff.SetStateAsync(other.Account.Id, new AccountStateRequest { State = AccountStateEnum.Suspended, Reason = "Abuse report" }, RequestActor.System).ConfigureAwait(false);
                string active = FakePaymentProvider.SubscriptionEvent("evt_held", "customer.subscription.updated", h.Time.GetUtcNow().UtcDateTime.AddSeconds(5), other.SubscriptionId, other.CustomerId, "active", "price_pro");
                await h.Services.Billing.HandleWebhookAsync(active, FakePaymentProvider.Sign(active)).ConfigureAwait(false);
                Account held = (await h.Database.Accounts.ReadAsync(other.Account.Id).ConfigureAwait(false))!;
                AssertEqual(AccountStateEnum.Suspended, held.State, "staff hold kept");
                AssertEqual("Abuse report", held.StateReason, "reason kept");
            }, billing: true, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "downgrade_and_return_keep_the_customer_in", "Going to the free plan does not suspend the customer, a customer whose subscription ended can come back, and two clicks buy one subscription", TestTags.Reliability, async h =>
            {
                Paid paid = await PaidAccountAsync(h).ConfigureAwait(false);
                h.Payments!.Canceling = async id =>
                {
                    string gone = FakePaymentProvider.SubscriptionEvent("evt_gone", "customer.subscription.deleted", h.Time.GetUtcNow().UtcDateTime.AddSeconds(1), id, paid.CustomerId, "canceled", "price_pro");
                    await h.Services.Billing.HandleWebhookAsync(gone, FakePaymentProvider.Sign(gone)).ConfigureAwait(false);
                };
                Account account = (await h.Database.Accounts.ReadAsync(paid.Account.Id).ConfigureAwait(false))!;
                await h.Services.Billing.ChangePlanAsync(account, "Free", RequestActor.System).ConfigureAwait(false);
                AssertEqual(AdmiralTenantStateEnum.Active, h.Admiral.Tenants[account.TenantId].Tenant.State, "the downgrade does not suspend");
                AssertEqual("Free", (await h.Database.Subscriptions.ReadByAccountAsync(account.Id).ConfigureAwait(false))!.PlanName, "free");

                Paid other = await PaidAccountAsync(h, "back@x.test").ConfigureAwait(false);
                string ended = FakePaymentProvider.SubscriptionEvent("evt_ended", "customer.subscription.deleted", h.Time.GetUtcNow().UtcDateTime.AddSeconds(1), other.SubscriptionId, other.CustomerId, "canceled", "price_pro");
                await h.Services.Billing.HandleWebhookAsync(ended, FakePaymentProvider.Sign(ended)).ConfigureAwait(false);
                Account one = (await h.Database.Accounts.ReadAsync(other.Account.Id).ConfigureAwait(false))!;
                Account two = (await h.Database.Accounts.ReadAsync(other.Account.Id).ConfigureAwait(false))!;
                AssertEqual(AccountStateEnum.Suspended, one.State, "ended");
                int before = h.Payments.Subscriptions.Count;
                await Task.WhenAll(h.Services.Billing.ChangePlanAsync(one, "Pro", RequestActor.System), h.Services.Billing.ChangePlanAsync(two, "Pro", RequestActor.System)).ConfigureAwait(false);
                AssertEqual(before + 1, h.Payments.Subscriptions.Count, "one new subscription");
                AssertEqual(AccountStateEnum.Active, (await h.Database.Accounts.ReadAsync(one.Id).ConfigureAwait(false))!.State, "back in");
            }, billing: true, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "reconciliation_keeps_a_suspension_made_meanwhile", "An account that staff suspend while the reconciliation runs stays suspended", TestTags.Negative, async h =>
            {
                SessionIssue first = await h.SignUpAsync("one@x.test", "One Co").ConfigureAwait(false);
                SessionIssue second = await h.SignUpAsync("two@x.test", "Two Co").ConfigureAwait(false);
                string? suspended = null;
                h.Admiral.ReadingTenant = async tenantId =>
                {
                    if (suspended != null) return;
                    suspended = tenantId == first.Session.TenantId ? second.Session.AccountId! : first.Session.AccountId!;
                    await h.Services.Staff.SetStateAsync(suspended, new AccountStateRequest { State = AccountStateEnum.Suspended, Reason = "Abuse report" }, RequestActor.System).ConfigureAwait(false);
                };
                await h.Services.Billing.ReconcileAsync().ConfigureAwait(false);
                Account held = (await h.Database.Accounts.ReadAsync(suspended!).ConfigureAwait(false))!;
                AssertEqual(AccountStateEnum.Suspended, held.State, "still suspended");
                AssertTrue(held.StaffHold, "by staff");
                AssertEqual(AdmiralTenantStateEnum.Suspended, h.Admiral.Tenants[held.TenantId].Tenant.State, "on the Admiral too");
                AssertEqual(SubscriptionStatusEnum.Active, (await h.Services.Staff.ListAccountsAsync(null, 1, 10).ConfigureAwait(false)).Objects.First().SubscriptionStatus, "staff see the subscription's status");
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "declined_card_can_be_replaced", "After a declined card the same plan can be bought with another one", TestTags.Negative, async h =>
            {
                SessionIssue owner = await h.SignUpAsync("card@x.test", "Card Co").ConfigureAwait(false);
                Account account = (await h.Database.Accounts.ReadAsync(owner.Session.AccountId!).ConfigureAwait(false))!;
                await h.Services.Billing.CreateSetupAsync(account, RequestActor.System).ConfigureAwait(false);
                h.Payments!.AddCard((await h.Database.Subscriptions.ReadByAccountAsync(account.Id).ConfigureAwait(false))!.ProviderCustomerId!);
                h.Payments.DeclineCreate = true;
                h.Time.Advance(TimeSpan.FromSeconds(1));
                await OnboardingCases.ExpectStatusAsync(400, () => h.Services.Billing.ChangePlanAsync(account, "Pro", RequestActor.System), "declined").ConfigureAwait(false);
                h.Payments.DeclineCreate = false;
                h.Time.Advance(TimeSpan.FromMinutes(1));
                SubscriptionView bought = await h.Services.Billing.ChangePlanAsync(account, "Pro", RequestActor.System).ConfigureAwait(false);
                AssertEqual("Pro", bought.PlanName);
            }, billing: true, configure: s => s.SignupMode = SignupModeEnum.Open));

            return new TestSuiteDescriptor(suiteId: _Suite, displayName: "Onboarding Billing", cases: cases);
        }

        private static async Task<Paid> PaidAccountAsync(OnboardingTestHarness h, string email = "paid@x.test")
        {
            SessionIssue owner = await h.SignUpAsync(email, "Tenant " + email).ConfigureAwait(false);
            Account account = (await h.Database.Accounts.ReadAsync(owner.Session.AccountId!).ConfigureAwait(false))!;
            await h.Services.Billing.CreateSetupAsync(account, RequestActor.System).ConfigureAwait(false);
            Subscription subscription = (await h.Database.Subscriptions.ReadByAccountAsync(account.Id).ConfigureAwait(false))!;
            h.Payments!.AddCard(subscription.ProviderCustomerId!);
            await h.Services.Billing.ChangePlanAsync(account, "Pro", RequestActor.System).ConfigureAwait(false);
            subscription = (await h.Database.Subscriptions.ReadByAccountAsync(account.Id).ConfigureAwait(false))!;
            return new Paid
            {
                Account = account,
                Session = owner.Session,
                Token = owner.Token,
                SubscriptionId = subscription.ProviderSubscriptionId!,
                CustomerId = subscription.ProviderCustomerId!
            };
        }
    }
}
