namespace Test.Shared.Suites.Onboarding
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Onboarding.Admiral;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;
    using Armada.Onboarding.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Data: exports through a restricted session, deletion request and cancel, and the purge job.
    /// </summary>
    public sealed class OnboardingDataSuite : IArmadaTestSuite
    {
        private const string _Suite = "Onboarding.Data";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>Descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(OnboardingCases.Case(_Suite, "deletion_checks_name_and_password_and_can_be_cancelled", "Deletion needs the tenant name and password, schedules the purge, and can be cancelled", TestTags.Positive, async h =>
            {
                SessionIssue owner = await h.SignUpAsync("del@x.test", "Delete Co").ConfigureAwait(false);
                Account account = (await h.Database.Accounts.ReadAsync(owner.Session.AccountId!).ConfigureAwait(false))!;
                await OnboardingCases.ExpectStatusAsync(400, () => h.Services.Data.RequestDeletionAsync(owner.Session, account, new DeletionCreateRequest { ConfirmTenantName = "delete co", Password = "correct-horse-1" }, RequestActor.System), "name must match exactly").ConfigureAwait(false);
                await OnboardingCases.ExpectStatusAsync(403, () => h.Services.Data.RequestDeletionAsync(owner.Session, account, new DeletionCreateRequest { ConfirmTenantName = "Delete Co", Password = "wrong-pass-1" }, RequestActor.System), "password checked").ConfigureAwait(false);

                DateTime now = h.Time.GetUtcNow().UtcDateTime;
                DeletionStatus status = await h.Services.Data.RequestDeletionAsync(owner.Session, account, new DeletionCreateRequest { ConfirmTenantName = "Delete Co", Password = "correct-horse-1" }, RequestActor.System).ConfigureAwait(false);
                AssertTrue(status.Requested, "requested");
                AssertEqual(now.AddDays(14), status.PurgeAfterUtc, "grace period");
                AdmiralTenant tenant = h.Admiral.Tenants[account.TenantId].Tenant;
                AssertEqual(AdmiralTenantStateEnum.PendingDeletion, tenant.State, "Admiral pending deletion");
                AssertEqual(now.AddDays(14), tenant.DeletionScheduledUtc, "DeletionScheduledUtc sent");
                AssertTrue(h.Outbox.Sent().Any(m => m.Template == "deletion-requested"), "email");

                SessionIssue restricted = await h.Services.SignIn.LoginAsync(new LoginRequest { Email = "del@x.test", Password = "correct-horse-1" }, "10.0.0.1").ConfigureAwait(false);
                AssertTrue(restricted.Session.Restricted, "sign-in while pending deletion is restricted");
                await h.Services.Data.CancelDeletionAsync(account, RequestActor.System).ConfigureAwait(false);
                account = (await h.Database.Accounts.ReadAsync(account.Id).ConfigureAwait(false))!;
                AssertEqual(AccountStateEnum.Active, account.State, "active again");
                AssertEqual(AdmiralTenantStateEnum.Active, tenant.State, "Admiral active again");
                await OnboardingCases.ExpectStatusAsync(409, () => h.Services.Data.CancelDeletionAsync(account, RequestActor.System), "nothing to cancel").ConfigureAwait(false);
                h.Time.Advance(TimeSpan.FromDays(15));
                AssertEqual(0, await h.Services.Data.RunPurgeAsync().ConfigureAwait(false), "cancelled requests are not purged");
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "purge_job_deletes_after_the_grace_period", "The purge job runs after the grace period, stores the receipt and cancels billing", TestTags.Positive, async h =>
            {
                SessionIssue owner = await h.SignUpAsync("purge@x.test", "Purge Co").ConfigureAwait(false);
                Account account = (await h.Database.Accounts.ReadAsync(owner.Session.AccountId!).ConfigureAwait(false))!;
                await h.Services.Billing.CreateSetupAsync(account, RequestActor.System).ConfigureAwait(false);
                Subscription subscription = (await h.Database.Subscriptions.ReadByAccountAsync(account.Id).ConfigureAwait(false))!;
                h.Payments!.AddCard(subscription.ProviderCustomerId!);
                await h.Services.Billing.ChangePlanAsync(account, "Pro", RequestActor.System).ConfigureAwait(false);
                account = (await h.Database.Accounts.ReadAsync(account.Id).ConfigureAwait(false))!;
                await h.Services.Data.RequestDeletionAsync(owner.Session, account, new DeletionCreateRequest { ConfirmTenantName = "Purge Co", Password = "correct-horse-1" }, RequestActor.System).ConfigureAwait(false);

                h.Time.Advance(TimeSpan.FromDays(13));
                AssertEqual(0, await h.Services.Data.RunPurgeAsync().ConfigureAwait(false), "not before the grace period");
                h.Time.Advance(TimeSpan.FromDays(2));
                h.Admiral.PurgeStatus = 503;
                AssertEqual(0, await h.Services.Data.RunPurgeAsync().ConfigureAwait(false), "Admiral failure retried later");
                DeletionRequest failed = (await h.Database.DeletionRequests.ReadLatestByAccountAsync(account.Id).ConfigureAwait(false))!;
                AssertEqual(1, failed.Attempts, "attempt counted");
                h.Admiral.PurgeStatus = 0;
                h.Payments.FailCancel = true;
                AssertEqual(0, await h.Services.Data.RunPurgeAsync().ConfigureAwait(false), "a customer who is still billed is not deleted yet");
                AssertContains("could not be cancelled", (await h.Database.DeletionRequests.ReadLatestByAccountAsync(account.Id).ConfigureAwait(false))!.LastError ?? "");
                h.Payments.FailCancel = false;
                AssertEqual(1, await h.Services.Data.RunPurgeAsync().ConfigureAwait(false), "purged");

                account = (await h.Database.Accounts.ReadAsync(account.Id).ConfigureAwait(false))!;
                AssertEqual(AccountStateEnum.Deleted, account.State, "deleted");
                DeletionRequest done = (await h.Database.DeletionRequests.ReadLatestByAccountAsync(account.Id).ConfigureAwait(false))!;
                AssertTrue(done.Completed, "completed");
                AssertContains(account.TenantId, done.Receipt ?? "", "receipt stored");
                AssertFalse(h.Admiral.Tenants.ContainsKey(account.TenantId), "tenant purged");
                AssertEqual(1, h.Payments.CanceledNow.Count, "provider subscription canceled");
                AssertNull(await h.Database.Sessions.ReadByTokenHashAsync(SecretHasher.Sha256(owner.Token)).ConfigureAwait(false), "sessions removed");
                AssertTrue(h.Outbox.Sent().Any(m => m.Template == "deletion-completed"), "email");
                await OnboardingCases.ExpectStatusAsync(401, () => h.Services.SignIn.LoginAsync(new LoginRequest { Email = "purge@x.test", Password = "correct-horse-1" }, "10.0.0.1"), "cannot sign in").ConfigureAwait(false);
            }, billing: true, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "purge_treats_an_already_purged_tenant_as_done", "A 404 from the Admiral (its housekeeping purged first) completes the deletion", TestTags.Reliability, async h =>
            {
                SessionIssue owner = await h.SignUpAsync("gone@x.test", "Gone Co").ConfigureAwait(false);
                Account account = (await h.Database.Accounts.ReadAsync(owner.Session.AccountId!).ConfigureAwait(false))!;
                await h.Services.Data.RequestDeletionAsync(owner.Session, account, new DeletionCreateRequest { ConfirmTenantName = "Gone Co", Password = "correct-horse-1" }, RequestActor.System).ConfigureAwait(false);
                h.Admiral.Tenants.Remove(account.TenantId);
                h.Time.Advance(TimeSpan.FromDays(15));
                AssertEqual(1, await h.Services.Data.RunPurgeAsync().ConfigureAwait(false), "counted as purged");
                account = (await h.Database.Accounts.ReadAsync(account.Id).ConfigureAwait(false))!;
                AssertEqual(AccountStateEnum.Deleted, account.State, "deleted");
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "restricted_sessions_export_with_the_sysadmin_token", "A restricted session can start and list exports through the sysadmin token", TestTags.Positive, async h =>
            {
                SessionIssue owner = await h.SignUpAsync("exp@x.test", "Export Co").ConfigureAwait(false);
                h.Admiral.ForceState(owner.Session.TenantId!, AdmiralTenantStateEnum.Suspended, "Payment overdue");
                SessionIssue restricted = await h.Services.SignIn.LoginAsync(new LoginRequest { Email = "exp@x.test", Password = "correct-horse-1" }, "10.0.0.1").ConfigureAwait(false);
                TenantExport export = await h.Services.Data.StartExportAsync(restricted.Session, RequestActor.System).ConfigureAwait(false);
                AssertTrue(h.Admiral.Calls.Contains("StartExport " + owner.Session.TenantId + " sysadmin"), "sysadmin on the user's behalf");
                List<TenantExport> exports = await h.Services.Data.ListExportsAsync(restricted.Session).ConfigureAwait(false);
                AssertEqual(export.Id, exports.Single().Id, "listed");
                PagedResult<AuditEntry> audit = await h.Database.Audit.EnumerateAsync(owner.Session.AccountId, 1, 100).ConfigureAwait(false);
                AssertTrue(audit.Objects.Any(a => a.Action == "admiral.export.start"), "audited");
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "cancelled_deletion_keeps_a_suspension", "Cancelling a deletion does not lift the suspension the account had before", TestTags.Negative, async h =>
            {
                SessionIssue owner = await h.SignUpAsync("held@x.test", "Held Co").ConfigureAwait(false);
                await h.Services.Staff.SetStateAsync(owner.Session.AccountId!, new AccountStateRequest { State = AccountStateEnum.Suspended, Reason = "Abuse report" }, RequestActor.System).ConfigureAwait(false);
                Account account = (await h.Database.Accounts.ReadAsync(owner.Session.AccountId!).ConfigureAwait(false))!;
                await h.Services.Data.RequestDeletionAsync(owner.Session, account, new DeletionCreateRequest { ConfirmTenantName = "Held Co", Password = "correct-horse-1" }, RequestActor.System).ConfigureAwait(false);
                await h.Services.Data.CancelDeletionAsync(account, RequestActor.System).ConfigureAwait(false);
                AssertEqual(AccountStateEnum.Suspended, (await h.Database.Accounts.ReadAsync(account.Id).ConfigureAwait(false))!.State, "staff suspended it, so staff lift it");
                AssertEqual(AdmiralTenantStateEnum.Suspended, h.Admiral.Tenants[account.TenantId].Tenant.State, "on the Admiral too");

                SessionIssue ended = await h.SignUpAsync("ended@x.test", "Ended Co").ConfigureAwait(false);
                account = (await h.Database.Accounts.ReadAsync(ended.Session.AccountId!).ConfigureAwait(false))!;
                Subscription subscription = (await h.Database.Subscriptions.ReadByAccountAsync(account.Id).ConfigureAwait(false))!;
                subscription.Status = SubscriptionStatusEnum.Canceled;
                await h.Database.Subscriptions.UpdateAsync(subscription).ConfigureAwait(false);
                await h.Services.Data.RequestDeletionAsync(ended.Session, account, new DeletionCreateRequest { ConfirmTenantName = "Ended Co", Password = "correct-horse-1" }, RequestActor.System).ConfigureAwait(false);
                await h.Services.Data.CancelDeletionAsync(account, RequestActor.System).ConfigureAwait(false);
                AssertEqual(AccountStateEnum.Suspended, (await h.Database.Accounts.ReadAsync(account.Id).ConfigureAwait(false))!.State, "its subscription is still cancelled");
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "deletion_whose_answer_was_lost_is_undone_or_stands", "A deletion the Admiral applied without answering is undone, or stands and can be cancelled", TestTags.Reliability, async h =>
            {
                SessionIssue owner = await h.SignUpAsync("lost@x.test", "Lost Co").ConfigureAwait(false);
                Account account = (await h.Database.Accounts.ReadAsync(owner.Session.AccountId!).ConfigureAwait(false))!;
                DeletionCreateRequest request = new DeletionCreateRequest { ConfirmTenantName = "Lost Co", Password = "correct-horse-1" };
                h.Admiral.LoseStateAnswers = 1;
                await OnboardingCases.ExpectStatusAsync(502, () => h.Services.Data.RequestDeletionAsync(owner.Session, account, request, RequestActor.System), "no answer").ConfigureAwait(false);
                AssertEqual(AdmiralTenantStateEnum.Active, h.Admiral.Tenants[account.TenantId].Tenant.State, "the Admiral does not purge a tenant whose deletion failed");
                AssertEqual(AccountStateEnum.Active, (await h.Database.Accounts.ReadAsync(account.Id).ConfigureAwait(false))!.State);

                account = (await h.Database.Accounts.ReadAsync(account.Id).ConfigureAwait(false))!;
                h.Time.Advance(TimeSpan.FromMinutes(1));
                h.Admiral.LoseStateAnswers = 2;
                DeletionStatus stands = await h.Services.Data.RequestDeletionAsync(owner.Session, account, request, RequestActor.System).ConfigureAwait(false);
                AssertTrue(stands.Requested, "it could not be undone, so it stands");
                account = (await h.Database.Accounts.ReadAsync(account.Id).ConfigureAwait(false))!;
                AssertEqual(AccountStateEnum.PendingDeletion, account.State, "the person sees it");
                await h.Services.Data.CancelDeletionAsync(account, RequestActor.System).ConfigureAwait(false);
                AssertEqual(AdmiralTenantStateEnum.Active, h.Admiral.Tenants[account.TenantId].Tenant.State, "and can cancel it");
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            return new TestSuiteDescriptor(suiteId: _Suite, displayName: "Onboarding Data", cases: cases);
        }
    }
}
