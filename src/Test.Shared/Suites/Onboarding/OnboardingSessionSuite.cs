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
    /// Sign-in and sessions: tenant ambiguity, restricted sessions for suspended tenants, expiry, sign-out, and
    /// password reset and email change links.
    /// </summary>
    public sealed class OnboardingSessionSuite : IArmadaTestSuite
    {
        private const string _Suite = "Onboarding.Sessions";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>Descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(OnboardingCases.Case(_Suite, "email_in_two_tenants_answers_409_with_the_tenants", "Sign-in answers 409 with the tenants when the email is in several", TestTags.Negative, async h =>
            {
                AdmiralTenant one = h.Admiral.AddTenant("One");
                AdmiralTenant two = h.Admiral.AddTenant("Two");
                h.Admiral.AddUser(one.Id, "both@x.test", "pass-word-1", false);
                h.Admiral.AddUser(two.Id, "both@x.test", "pass-word-2", false);
                OnboardingException ambiguous = await OnboardingCases.ExpectStatusAsync(409, () => h.Services.SignIn.LoginAsync(new LoginRequest { Email = "both@x.test", Password = "pass-word-1" }, "10.0.0.1"), "ambiguous").ConfigureAwait(false);
                TenantChoiceError body = (TenantChoiceError)ambiguous.Body!;
                AssertEqual(2, body.Tenants.Count, "two tenants listed");
                SessionIssue issue = await h.Services.SignIn.LoginAsync(new LoginRequest { Email = "both@x.test", Password = "pass-word-2", TenantId = two.Id }, "10.0.0.1").ConfigureAwait(false);
                AssertEqual(two.Id, issue.Session.TenantId, "chosen tenant");
                AssertFalse(issue.Session.Restricted, "full session");
                AssertNotNull(h.Services.Sessions.AdmiralToken(issue.Session), "Admiral token kept server-side");
                await OnboardingCases.ExpectStatusAsync(401, () => h.Services.SignIn.LoginAsync(new LoginRequest { Email = "both@x.test", Password = "wrong-pass", TenantId = one.Id }, "10.0.0.1"), "wrong password").ConfigureAwait(false);
            }));

            cases.Add(OnboardingCases.Case(_Suite, "suspended_tenant_signs_in_restricted", "A suspended tenant's owner gets a restricted session with the reason", TestTags.Positive, async h =>
            {
                SessionIssue signup = await h.SignUpAsync("owner@x.test", "Paused Co").ConfigureAwait(false);
                h.Admiral.ForceState(signup.Session.TenantId!, AdmiralTenantStateEnum.Suspended, "Payment overdue");
                SessionIssue issue = await h.Services.SignIn.LoginAsync(new LoginRequest { Email = "owner@x.test", Password = "correct-horse-1" }, "10.0.0.1").ConfigureAwait(false);
                AssertTrue(issue.Session.Restricted, "restricted");
                AssertNull(h.Services.Sessions.AdmiralToken(issue.Session), "no Admiral token");
                AssertTrue(h.Admiral.Calls.Contains("VerifyPassword " + signup.Session.TenantId), "verify-password used");
                SessionInfo info = await h.Services.Sessions.InfoAsync(issue.Session).ConfigureAwait(false);
                AssertTrue(info.Restricted, "info restricted");
                AssertEqual("Payment overdue", info.StateReason, "state reason");
                OnboardingException blocked = AssertThrowsReturn(() => h.Services.Sessions.RequireAdmiralToken(issue.Session));
                AssertEqual(403, blocked.StatusCode, "restricted pages refused");
                await OnboardingCases.ExpectStatusAsync(401, () => h.Services.SignIn.LoginAsync(new LoginRequest { Email = "owner@x.test", Password = "not-the-password" }, "10.0.0.1"), "wrong password while suspended").ConfigureAwait(false);
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "sessions_slide_and_expire", "Sessions slide on use and expire after the lifetime", TestTags.Positive, async h =>
            {
                SessionIssue issue = await h.SignUpAsync("slide@x.test", "Slide Co").ConfigureAwait(false);
                h.Time.Advance(TimeSpan.FromHours(11));
                AssertNotNull(await h.Services.Sessions.ResolveAsync(issue.Token).ConfigureAwait(false), "still valid after 11 hours");
                h.Time.Advance(TimeSpan.FromHours(11));
                AssertNotNull(await h.Services.Sessions.ResolveAsync(issue.Token).ConfigureAwait(false), "slid forward");
                h.Time.Advance(TimeSpan.FromHours(13));
                AssertNull(await h.Services.Sessions.ResolveAsync(issue.Token).ConfigureAwait(false), "expired after 12 idle hours");
                AssertNull(await h.Services.Sessions.ResolveAsync("not-a-token").ConfigureAwait(false), "unknown token");
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "logout_all_ends_every_session_of_the_user", "Sign-out everywhere ends every session of the user", TestTags.Positive, async h =>
            {
                SessionIssue first = await h.SignUpAsync("all@x.test", "All Co").ConfigureAwait(false);
                SessionIssue second = await h.Services.SignIn.LoginAsync(new LoginRequest { Email = "all@x.test", Password = "correct-horse-1" }, "10.0.0.2").ConfigureAwait(false);
                AssertNotEqual(first.Token, second.Token, "two sessions");
                AssertFalse(String.Equals(first.Session.CsrfToken, second.Session.CsrfToken, StringComparison.Ordinal), "own CSRF tokens");
                AssertNotEqual(first.Token, first.Session.TokenHash, "only the hash is stored");
                await h.Services.Sessions.LogoutAllAsync(second.Session).ConfigureAwait(false);
                AssertNull(await h.Services.Sessions.ResolveAsync(first.Token).ConfigureAwait(false), "first ended");
                AssertNull(await h.Services.Sessions.ResolveAsync(second.Token).ConfigureAwait(false), "second ended");
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "password_reset_link_works_once", "A password reset link works once and expires after an hour", TestTags.Negative, async h =>
            {
                SessionIssue signup = await h.SignUpAsync("reset@x.test", "Reset Co").ConfigureAwait(false);
                await h.Services.Accounts.ForgotPasswordAsync("Reset@X.test", "10.0.0.1").ConfigureAwait(false);
                string token = h.TokenFromEmail("reset@x.test", "password-reset");
                await h.Services.Accounts.ResetPasswordAsync(new PasswordResetRequest { Token = token, NewPassword = "new-secret-99" }, "10.0.0.1").ConfigureAwait(false);
                AssertNull(await h.Services.Sessions.ResolveAsync(signup.Token).ConfigureAwait(false), "existing sessions ended");
                await OnboardingCases.ExpectStatusAsync(410, () => h.Services.Accounts.ResetPasswordAsync(new PasswordResetRequest { Token = token, NewPassword = "another-secret-1" }, "10.0.0.1"), "second use").ConfigureAwait(false);
                await h.Services.SignIn.LoginAsync(new LoginRequest { Email = "reset@x.test", Password = "new-secret-99" }, "10.0.0.1").ConfigureAwait(false);

                await h.Services.Accounts.ForgotPasswordAsync("reset@x.test", "10.0.0.1").ConfigureAwait(false);
                string late = h.TokenFromEmail("reset@x.test", "password-reset");
                h.Time.Advance(TimeSpan.FromMinutes(61));
                await OnboardingCases.ExpectStatusAsync(410, () => h.Services.Accounts.ResetPasswordAsync(new PasswordResetRequest { Token = late, NewPassword = "late-secret-1" }, "10.0.0.1"), "expired").ConfigureAwait(false);

                int before = h.Outbox.Sent().Count;
                await h.Services.Accounts.ForgotPasswordAsync("nobody@x.test", "10.0.0.1").ConfigureAwait(false);
                AssertEqual(before, h.Outbox.Sent().Count, "unknown email: no email, no error");
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "administrators_are_told_by_email", "An account notice of the Admiral is emailed to everybody it names, once", TestTags.Positive, async h =>
            {
                SessionIssue signup = await h.SignUpAsync("told@x.test", "Told Co").ConfigureAwait(false);
                h.Admiral.UnsentNotices.Add(new Armada.Onboarding.Admiral.AccountNotice
                {
                    Id = "acn_1",
                    TenantId = signup.Session.TenantId!,
                    Email = "planted@x.test",
                    Change = Armada.Core.Enums.AccountChangeEnum.Created,
                    Recipients = new List<string> { "planted@x.test", "told@x.test" },
                    HeldUntilUtc = new DateTime(2027, 1, 2, 3, 4, 0, DateTimeKind.Utc)
                });
                await h.Services.Jobs.RunOnceAsync().ConfigureAwait(false);
                h.Time.Advance(TimeSpan.FromHours(1));
                await h.Services.Jobs.RunOnceAsync().ConfigureAwait(false);
                List<Armada.Onboarding.Email.EmailMessage> sent = h.Outbox.Sent().Where(m => m.Template == "administrator-changed").ToList();
                AssertEqual("planted@x.test,told@x.test", String.Join(",", sent.Select(m => m.To).OrderBy(t => t, StringComparer.Ordinal)), "each of them once");
                AssertContains("Told Co", sent[0].Body, "names the tenant");
                AssertContains("2027-01-02 03:04 UTC", sent[0].Body, "says until when");
                AssertEqual(0, h.Admiral.UnsentNotices.Count, "marked as sent");
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "email_change_needs_the_link_from_the_new_address", "An email change takes effect from the link sent to the new address", TestTags.Positive, async h =>
            {
                SessionIssue signup = await h.SignUpAsync("old@x.test", "Mail Co").ConfigureAwait(false);
                RequestActor actor = new RequestActor { Type = "User", Email = "old@x.test" };
                await OnboardingCases.ExpectStatusAsync(403, () => h.Services.Accounts.RequestEmailChangeAsync(signup.Session, new EmailChangeRequest { NewEmail = "new@x.test", Password = "wrong-one-1" }, actor), "password checked").ConfigureAwait(false);
                await h.Services.Accounts.RequestEmailChangeAsync(signup.Session, new EmailChangeRequest { NewEmail = "new@x.test", Password = "correct-horse-1" }, actor).ConfigureAwait(false);
                AssertEqual("old@x.test", h.Admiral.FindUser(signup.Session.TenantId!, "old@x.test")?.User.Email, "unchanged before the link");
                await h.Services.Accounts.VerifyEmailChangeAsync(h.TokenFromEmail("new@x.test", "email-change-verify"), "10.0.0.1").ConfigureAwait(false);
                AssertNotNull(h.Admiral.FindUser(signup.Session.TenantId!, "new@x.test"), "changed on the Admiral");
                Account? account = await h.Database.Accounts.ReadAsync(signup.Session.AccountId!).ConfigureAwait(false);
                AssertEqual("new@x.test", account!.OwnerEmail, "owner email updated");
                AssertTrue(h.Outbox.Sent().Any(m => m.To == "old@x.test" && m.Template == "email-changed"), "old address told");
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "invitation_accept_creates_the_user_and_signs_in", "Accepting an invitation creates the user on the Admiral and signs them in", TestTags.Positive, async h =>
            {
                SessionIssue owner = await h.SignUpAsync("boss@x.test", "Invite Co").ConfigureAwait(false);
                Invitation invitation = await h.Services.Users.InviteAsync(owner.Session, new InvitationCreateRequest { Email = "new.hire@x.test" }, RequestActor.System).ConfigureAwait(false);
                string token = h.TokenFromEmail("new.hire@x.test", "invitation");
                InvitationLookup lookup = await h.Services.Users.LookupAsync(token).ConfigureAwait(false);
                AssertEqual("Invite Co", lookup.TenantName, "lookup");
                SessionIssue joined = await h.Services.Users.AcceptAsync(new InvitationAcceptRequest { Token = token, Password = "hire-secret-1" }, "10.0.0.3").ConfigureAwait(false);
                AssertEqual(owner.Session.TenantId, joined.Session.TenantId, "same tenant");
                AssertFalse(joined.Session.IsTenantAdmin, "not an admin");
                await OnboardingCases.ExpectStatusAsync(410, () => h.Services.Users.AcceptAsync(new InvitationAcceptRequest { Token = token, Password = "hire-secret-1" }, "10.0.0.3"), "used invitation").ConfigureAwait(false);
                AssertTrue(invitation.Id.StartsWith("ivt_", StringComparison.Ordinal), "id prefix");
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "demoted_admin_and_invalid_names", "A demoted tenant admin loses the admin session, and a name that is refused does not use the invitation up", TestTags.Negative, async h =>
            {
                SessionIssue owner = await h.SignUpAsync("chief@x.test", "Demote Co").ConfigureAwait(false);
                await h.Services.Users.InviteAsync(owner.Session, new InvitationCreateRequest { Email = "second@x.test", IsTenantAdmin = true }, RequestActor.System).ConfigureAwait(false);
                string token = h.TokenFromEmail("second@x.test", "invitation");
                await OnboardingCases.ExpectStatusAsync(400, () => h.Services.Users.AcceptAsync(new InvitationAcceptRequest { Token = token, Password = "hire-secret-1", FirstName = new string('n', 65) }, "10.0.0.3"), "name too long").ConfigureAwait(false);
                SessionIssue admin = await h.Services.Users.AcceptAsync(new InvitationAcceptRequest { Token = token, Password = "hire-secret-1" }, "10.0.0.3").ConfigureAwait(false);
                AssertTrue(admin.Session.IsTenantAdmin, "an admin");
                await h.Services.Users.UpdateAsync(owner.Session, admin.Session.UserId!, new UserUpdateRequest { IsTenantAdmin = false }, RequestActor.System).ConfigureAwait(false);
                AssertNull(await h.Database.Sessions.ReadByTokenHashAsync(SecretHasher.Sha256(admin.Token)).ConfigureAwait(false), "the session that says admin has ended");
                AssertNotNull(await h.Database.Sessions.ReadByTokenHashAsync(SecretHasher.Sha256(owner.Token)).ConfigureAwait(false), "the owner's stays");
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            return new TestSuiteDescriptor(suiteId: _Suite, displayName: "Onboarding Sessions", cases: cases);
        }

        private static OnboardingException AssertThrowsReturn(Action action)
        {
            try
            {
                action();
            }
            catch (OnboardingException e)
            {
                return e;
            }

            throw new AssertionException("expected an OnboardingException");
        }
    }
}
