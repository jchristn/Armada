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
    /// Sign-up: modes and codes, code exhaustion under concurrency, verification links, and idempotent provisioning
    /// after an Admiral failure.
    /// </summary>
    public sealed class OnboardingSignupSuite : IArmadaTestSuite
    {
        private const string _Suite = "Onboarding.Signup";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>Descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(OnboardingCases.Case(_Suite, "code_required_refuses_missing_and_bad_codes", "CodeRequired refuses a missing or unknown code", TestTags.Negative, async h =>
            {
                await OnboardingCases.ExpectStatusAsync(400, () => h.Services.Signup.SignupAsync(Request("a@x.test", null), "10.0.0.1"), "missing code").ConfigureAwait(false);
                await OnboardingCases.ExpectStatusAsync(400, () => h.Services.Signup.SignupAsync(Request("a@x.test", "AAAA-BBBB-CCCC-DDDD-EEEE"), "10.0.0.1"), "unknown code").ConfigureAwait(false);
                AssertEqual(0, h.Outbox.Sent().Count, "no email sent");
            }));

            cases.Add(OnboardingCases.Case(_Suite, "code_check_and_signup_do_not_consume_the_code", "Checking a code and signing up do not use it; verification does", TestTags.Positive, async h =>
            {
                string code = await h.CreateCodeAsync(1).ConfigureAwait(false);
                AssertEqual(24, code.Length, "20 characters in groups of four");
                CodeCheckResult check = await h.Services.Codes.CheckAsync(code.ToLowerInvariant().Replace("-", " "), null, "10.0.0.1").ConfigureAwait(false);
                AssertTrue(check.Valid, "code valid regardless of case and separators");
                AssertEqual("Free", check.PlanName, "default plan");
                await h.Services.Signup.SignupAsync(Request("a@x.test", code), "10.0.0.1").ConfigureAwait(false);
                await h.Services.Signup.SignupAsync(Request("b@x.test", code), "10.0.0.1").ConfigureAwait(false);
                SignupCode stored = (await h.Services.Codes.ListAsync().ConfigureAwait(false)).Single();
                AssertEqual(0, stored.Uses, "not used yet");
                await h.Services.Signup.VerifyAsync(h.TokenFromEmail("a@x.test", "signup-verify"), "10.0.0.1").ConfigureAwait(false);
                stored = (await h.Services.Codes.ListAsync().ConfigureAwait(false)).Single();
                AssertEqual(1, stored.Uses, "used once by verification");
                AssertFalse((await h.Services.Codes.CheckAsync(code, null, "10.0.0.1").ConfigureAwait(false)).Valid, "used up");
                await OnboardingCases.ExpectStatusAsync(409, () => h.Services.Signup.VerifyAsync(h.TokenFromEmail("b@x.test", "signup-verify"), "10.0.0.1"), "second sign-up finds the code used up").ConfigureAwait(false);
            }));

            cases.Add(OnboardingCases.Case(_Suite, "open_mode_accepts_a_null_code", "Open mode signs up without a code", TestTags.Positive, async h =>
            {
                SessionIssue issue = await h.SignUpAsync("open@x.test", "Open Co").ConfigureAwait(false);
                AssertNotNull(issue.Session.AccountId, "account linked");
                Account? account = await h.Database.Accounts.ReadAsync(issue.Session.AccountId!).ConfigureAwait(false);
                AssertNotNull(account, "account");
                AssertEqual("Free", account.PlanName, "free plan");
                AssertEqual(AccountStateEnum.Active, account.State, "active");
                AssertEqual("Free", h.Admiral.Tenants[account.TenantId].Entitlements!.PlanName, "entitlements set");
                AssertTrue(h.Admiral.Calls.Any(c => c.StartsWith("CreateTenant onboarding-psu_", StringComparison.Ordinal)), "idempotency key derived from the sign-up");
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "closed_mode_refuses_signups", "Closed mode refuses sign-ups", TestTags.Negative, async h =>
            {
                string code = await h.CreateCodeAsync().ConfigureAwait(false);
                await OnboardingCases.ExpectStatusAsync(403, () => h.Services.Signup.SignupAsync(Request("a@x.test", code), "10.0.0.1"), "closed").ConfigureAwait(false);
            }, configure: s => s.SignupMode = SignupModeEnum.Closed));

            cases.Add(OnboardingCases.Case(_Suite, "weak_passwords_are_refused", "Passwords under 8 characters or equal to the default are refused", TestTags.Negative, async h =>
            {
                SignupRequest shortPassword = Request("a@x.test", null);
                shortPassword.Password = "short";
                await OnboardingCases.ExpectStatusAsync(400, () => h.Services.Signup.SignupAsync(shortPassword, "10.0.0.1"), "short").ConfigureAwait(false);
                SignupRequest defaultPassword = Request("a@x.test", null);
                defaultPassword.Password = "password";
                await OnboardingCases.ExpectStatusAsync(400, () => h.Services.Signup.SignupAsync(defaultPassword, "10.0.0.1"), "default").ConfigureAwait(false);
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "concurrent_verifications_use_a_code_at_most_max_uses_times", "Concurrent verifications redeem a code exactly MaxUses times", TestTags.Reliability, async h =>
            {
                string code = await h.CreateCodeAsync(3).ConfigureAwait(false);
                List<string> tokens = new List<string>();
                for (int i = 0; i < 10; i++)
                {
                    string email = "user" + i + "@x.test";
                    await h.Services.Signup.SignupAsync(Request(email, code), "10.0.0." + i).ConfigureAwait(false);
                    tokens.Add(h.TokenFromEmail(email, "signup-verify"));
                }

                Task<bool>[] attempts = tokens.Select(t => Task.Run(async () =>
                {
                    try
                    {
                        await h.Services.Signup.VerifyAsync(t, "10.0.0.1").ConfigureAwait(false);
                        return true;
                    }
                    catch (OnboardingException)
                    {
                        return false;
                    }
                })).ToArray();
                bool[] results = await Task.WhenAll(attempts).ConfigureAwait(false);
                AssertEqual(3, results.Count(r => r), "exactly MaxUses sign-ups succeed");
                AssertEqual(3, h.Admiral.TenantsCreated, "three tenants");
                SignupCode stored = (await h.Services.Codes.ListAsync().ConfigureAwait(false)).Single();
                AssertEqual(3, stored.Uses, "three uses recorded");
            }));

            cases.Add(OnboardingCases.Case(_Suite, "verification_link_expires_and_works_once", "A verification link expires and works once", TestTags.Negative, async h =>
            {
                await h.Services.Signup.SignupAsync(Request("late@x.test", null), "10.0.0.1").ConfigureAwait(false);
                string late = h.TokenFromEmail("late@x.test", "signup-verify");
                h.Time.Advance(TimeSpan.FromHours(25));
                await OnboardingCases.ExpectStatusAsync(410, () => h.Services.Signup.VerifyAsync(late, "10.0.0.1"), "expired").ConfigureAwait(false);

                await h.Services.Signup.SignupAsync(Request("once@x.test", null), "10.0.0.1").ConfigureAwait(false);
                string once = h.TokenFromEmail("once@x.test", "signup-verify");
                SessionIssue issue = await h.Services.Signup.VerifyAsync(once, "10.0.0.1").ConfigureAwait(false);
                AssertFalse(issue.Session.Restricted, "full session after sign-up");
                await OnboardingCases.ExpectStatusAsync(410, () => h.Services.Signup.VerifyAsync(once, "10.0.0.1"), "second use").ConfigureAwait(false);
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "provisioning_is_idempotent_after_an_admiral_failure", "A failed provisioning stays retryable and creates one tenant and one code use", TestTags.Reliability, async h =>
            {
                string code = await h.CreateCodeAsync(5).ConfigureAwait(false);
                await h.Services.Signup.SignupAsync(Request("retry@x.test", code), "10.0.0.1").ConfigureAwait(false);
                string token = h.TokenFromEmail("retry@x.test", "signup-verify");
                h.Admiral.FailCreateTenant = 1;
                OnboardingException failed = await OnboardingCases.ExpectStatusAsync(503, () => h.Services.Signup.VerifyAsync(token, "10.0.0.1"), "Admiral down").ConfigureAwait(false);
                AssertEqual(30, failed.RetryAfterSeconds ?? 0, "Retry-After");

                SessionIssue issue = await h.Services.Signup.VerifyAsync(token, "10.0.0.1").ConfigureAwait(false);
                AssertNotNull(issue.Session.AccountId, "account after retry");
                AssertEqual(1, h.Admiral.TenantsCreated, "one tenant");
                AssertEqual(2, h.Admiral.Calls.Count(c => c.StartsWith("CreateTenant ", StringComparison.Ordinal)), "two attempts with the same key");
                AssertEqual(1, h.Admiral.Calls.Where(c => c.StartsWith("CreateTenant ", StringComparison.Ordinal)).Distinct().Count(), "same Idempotency-Key");
                SignupCode stored = (await h.Services.Codes.ListAsync().ConfigureAwait(false)).Single();
                AssertEqual(1, stored.Uses, "code used once");
                await OnboardingCases.ExpectStatusAsync(410, () => h.Services.Signup.VerifyAsync(token, "10.0.0.1"), "link spent after success").ConfigureAwait(false);
            }));

            cases.Add(OnboardingCases.Case(_Suite, "background_retry_finishes_a_verified_signup", "The provisioning job finishes a verified sign-up and emails the owner", TestTags.Reliability, async h =>
            {
                await h.Services.Signup.SignupAsync(Request("bg@x.test", null), "10.0.0.1").ConfigureAwait(false);
                string token = h.TokenFromEmail("bg@x.test", "signup-verify");
                h.Admiral.FailCreateTenant = 1;
                await OnboardingCases.ExpectStatusAsync(503, () => h.Services.Signup.VerifyAsync(token, "10.0.0.1"), "first attempt").ConfigureAwait(false);
                int done = await h.Services.Provisioning.RetryPendingAsync().ConfigureAwait(false);
                AssertEqual(1, done, "provisioned by the job");
                AssertTrue(h.Outbox.Sent().Any(m => m.To == "bg@x.test" && m.Template == "account-ready"), "account ready email");
                List<Account> accounts = await h.Database.Accounts.ListByOwnerEmailAsync("bg@x.test").ConfigureAwait(false);
                AssertEqual(1, accounts.Count, "one account");
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "existing_owner_gets_an_already_registered_email", "Signing up again with a registered email sends a different email and creates nothing", TestTags.Negative, async h =>
            {
                await h.SignUpAsync("dup@x.test", "Dup Co").ConfigureAwait(false);
                MessageResult result = await h.Services.Signup.SignupAsync(Request("dup@x.test", null), "10.0.0.1").ConfigureAwait(false);
                AssertContains("Check your email", result.Message, "same answer");
                AssertTrue(h.Outbox.Sent().Any(m => m.To == "dup@x.test" && m.Template == "signup-existing"), "already registered email");
                AssertEqual(1, h.Outbox.Sent().Count(m => m.To == "dup@x.test" && m.Template == "signup-verify"), "no second verification email");
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "code_checks_are_rate_limited", "Code checks are rate-limited per address", TestTags.Negative, async h =>
            {
                for (int i = 0; i < 3; i++) await h.Services.Codes.CheckAsync("NOPE-NOPE-NOPE", null, "10.9.9.9").ConfigureAwait(false);
                OnboardingException limited = await OnboardingCases.ExpectStatusAsync(429, () => h.Services.Codes.CheckAsync("NOPE-NOPE-NOPE", null, "10.9.9.9"), "fourth check").ConfigureAwait(false);
                AssertTrue((limited.RetryAfterSeconds ?? 0) > 0, "Retry-After");
                await h.Services.Codes.CheckAsync("NOPE-NOPE-NOPE", null, "10.9.9.8").ConfigureAwait(false);
            }, configure: s => s.RateLimits.CodeCheck = new Armada.Onboarding.Settings.RateLimitRule { MaxRequests = 3, WindowSeconds = 900 }));

            cases.Add(OnboardingCases.Case(_Suite, "second_click_changes_nothing_of_a_claimed_signup", "A second click and a resend leave a sign-up that is being set up alone", TestTags.Negative, async h =>
            {
                await h.Services.Signup.SignupAsync(Request("twice@x.test", null), "10.0.0.1").ConfigureAwait(false);
                PendingSignup signup = (await h.Database.PendingSignups.ReadLatestOpenByEmailAsync("twice@x.test").ConfigureAwait(false))!;
                DateTime now = h.Time.GetUtcNow().UtcDateTime;
                AssertTrue(await h.Database.PendingSignups.SetVerifiedAsync(signup.Id, now).ConfigureAwait(false), "the first click verifies");
                AssertTrue(await h.Database.PendingSignups.TryClaimAsync(signup.Id, now, now.AddMinutes(-5)).ConfigureAwait(false), "and claims");
                AssertFalse(await h.Database.PendingSignups.SetVerifiedAsync(signup.Id, now).ConfigureAwait(false), "the second click is late");
                AssertFalse(await h.Database.PendingSignups.TryRenewLinkAsync(signup.Id, "other", now.AddHours(1), now).ConfigureAwait(false), "so is a resend");
                PendingSignup after = (await h.Database.PendingSignups.ReadAsync(signup.Id).ConfigureAwait(false))!;
                AssertEqual(PendingSignupStatusEnum.Provisioning, after.Status, "still claimed");
                AssertEqual(signup.VerificationTokenHash, after.VerificationTokenHash, "with its link");
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "long_admiral_outage_does_not_fail_a_signup", "A verified sign-up survives an Admiral outage that outlasts the attempt limit", TestTags.Reliability, async h =>
            {
                await h.Services.Signup.SignupAsync(Request("outage@x.test", null), "10.0.0.1").ConfigureAwait(false);
                h.Admiral.FailCreateTenant = 20;
                await OnboardingCases.ExpectStatusAsync(503, () => h.Services.Signup.VerifyAsync(h.TokenFromEmail("outage@x.test", "signup-verify"), "10.0.0.1"), "first attempt").ConfigureAwait(false);
                for (int minute = 0; minute < 19; minute++)
                {
                    h.Time.Advance(TimeSpan.FromMinutes(1));
                    AssertEqual(0, await h.Services.Provisioning.RetryPendingAsync().ConfigureAwait(false), "the Admiral is down");
                }

                h.Time.Advance(TimeSpan.FromMinutes(1));
                AssertEqual(1, await h.Services.Provisioning.RetryPendingAsync().ConfigureAwait(false), "provisioned when it is back");
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            return new TestSuiteDescriptor(suiteId: _Suite, displayName: "Onboarding Sign-up", cases: cases);
        }

        private static SignupRequest Request(string email, string? code)
        {
            return new SignupRequest { Email = email, Password = "correct-horse-1", TenantName = "Tenant " + email, FirstName = "Ada", LastName = "Lovelace", Code = code };
        }
    }
}
