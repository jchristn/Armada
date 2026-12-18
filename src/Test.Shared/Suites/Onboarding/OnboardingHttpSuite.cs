namespace Test.Shared.Suites.Onboarding
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Threading.Tasks;
    using Armada.Onboarding;
    using Armada.Onboarding.Admiral;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;
    using Armada.Onboarding.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The HTTP surface on a real listener: CSRF, roles, restricted sessions, cookies, security headers, errors,
    /// downloads and the portal files.
    /// </summary>
    public sealed class OnboardingHttpSuite : IArmadaTestSuite
    {
        private const string _Suite = "Onboarding.Http";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>Descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(OnboardingCases.Case(_Suite, "state_changing_requests_need_the_csrf_token", "POST, PUT and DELETE need the session's CSRF token", TestTags.Negative, async h =>
            {
                await h.StartServerAsync().ConfigureAwait(false);
                await h.SignUpAsync("csrf@x.test", "Csrf Co").ConfigureAwait(false);
                using (HttpClient browser = h.NewBrowser())
                {
                    SessionInfo info = await LoginAsync(browser, "csrf@x.test", "correct-horse-1").ConfigureAwait(false);
                    AssertTrue(info.SignedIn, "signed in");
                    using (HttpResponseMessage missing = await browser.PostAsync("/api/v1/credentials", Json(new CredentialCreateRequest { Name = "ci" })).ConfigureAwait(false))
                    {
                        AssertEqual(HttpStatusCode.Forbidden, missing.StatusCode, "no token");
                    }

                    using (HttpRequestMessage wrong = new HttpRequestMessage(HttpMethod.Post, "/api/v1/credentials") { Content = Json(new CredentialCreateRequest { Name = "ci" }) })
                    {
                        wrong.Headers.Add("X-CSRF-Token", "not-the-token");
                        using (HttpResponseMessage response = await browser.SendAsync(wrong).ConfigureAwait(false)) AssertEqual(HttpStatusCode.Forbidden, response.StatusCode, "wrong token");
                    }

                    using (HttpRequestMessage right = new HttpRequestMessage(HttpMethod.Post, "/api/v1/credentials") { Content = Json(new CredentialCreateRequest { Name = "ci" }) })
                    {
                        right.Headers.Add("X-CSRF-Token", info.CsrfToken);
                        using (HttpResponseMessage response = await browser.SendAsync(right).ConfigureAwait(false))
                        {
                            AssertEqual(HttpStatusCode.OK, response.StatusCode, "right token");
                            CredentialCreated created = Read<CredentialCreated>(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
                            AssertStartsWith("bearer_", created.BearerToken, "token returned once");
                        }
                    }

                    using (HttpResponseMessage executives = await browser.GetAsync("/api/v1/executives").ConfigureAwait(false))
                    {
                        AssertEqual(HttpStatusCode.OK, executives.StatusCode, "executives");
                        AssertEqual("Armada", Read<PortalExecutives>(await executives.Content.ReadAsStringAsync().ConfigureAwait(false)).BuiltInName, "Getting started names the built-in one");
                    }

                    using (HttpResponseMessage listed = await browser.GetAsync("/api/v1/credentials").ConfigureAwait(false))
                    {
                        string text = await listed.Content.ReadAsStringAsync().ConfigureAwait(false);
                        AssertFalse(text.Contains("bearer_", StringComparison.Ordinal), "token not listed again");
                    }
                }
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "staff_endpoints_refuse_users_and_anonymous_callers", "Staff endpoints answer 401 to anonymous callers and 403 to users; staff get in", TestTags.Negative, async h =>
            {
                await h.StartServerAsync().ConfigureAwait(false);
                await h.Services.Staff.SeedAsync("staff@onboarding.test", "staff-password-123").ConfigureAwait(false);
                await h.SignUpAsync("user@x.test", "User Co").ConfigureAwait(false);
                using (HttpClient anonymous = h.NewBrowser())
                using (HttpResponseMessage response = await anonymous.GetAsync("/api/v1/staff/accounts").ConfigureAwait(false))
                {
                    AssertEqual(HttpStatusCode.Unauthorized, response.StatusCode, "anonymous");
                }

                using (HttpClient user = h.NewBrowser())
                {
                    await LoginAsync(user, "user@x.test", "correct-horse-1").ConfigureAwait(false);
                    foreach (string path in new[] { "/api/v1/staff/accounts", "/api/v1/staff/codes", "/api/v1/staff/audit", "/api/v1/staff/support/cases" })
                    {
                        using (HttpResponseMessage response = await user.GetAsync(path).ConfigureAwait(false)) AssertEqual(HttpStatusCode.Forbidden, response.StatusCode, "user on " + path);
                    }
                }

                using (HttpClient staff = h.NewBrowser())
                {
                    using (HttpResponseMessage login = await staff.PostAsync("/api/v1/staff/session/login", Json(new StaffLoginRequest { Email = "staff@onboarding.test", Password = "staff-password-123" })).ConfigureAwait(false))
                    {
                        AssertEqual(HttpStatusCode.OK, login.StatusCode, "staff login");
                        SessionInfo info = Read<SessionInfo>(await login.Content.ReadAsStringAsync().ConfigureAwait(false));
                        AssertTrue(info.IsStaff, "IsStaff");
                    }

                    using (HttpResponseMessage page = await staff.GetAsync("/api/v1/staff/accounts?pageSize=10").ConfigureAwait(false))
                    {
                        AssertEqual(HttpStatusCode.OK, page.StatusCode, "staff list");
                        PagedResult<Account> accounts = Read<PagedResult<Account>>(await page.Content.ReadAsStringAsync().ConfigureAwait(false));
                        AssertEqual(1, accounts.TotalRecords, "one account");
                        AssertEqual(1, accounts.PageNumber, "page number");
                    }

                    using (HttpResponseMessage page = await staff.GetAsync("/api/v1/credentials").ConfigureAwait(false))
                    {
                        AssertEqual(HttpStatusCode.Forbidden, page.StatusCode, "staff cannot use customer pages");
                    }
                }
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "restricted_sessions_reach_billing_data_and_support_only", "A restricted session gets billing, data and support pages and 403 elsewhere", TestTags.Negative, async h =>
            {
                await h.StartServerAsync().ConfigureAwait(false);
                SessionIssue owner = await h.SignUpAsync("susp@x.test", "Susp Co").ConfigureAwait(false);
                h.Admiral.ForceState(owner.Session.TenantId!, AdmiralTenantStateEnum.Suspended, "Payment overdue");
                using (HttpClient browser = h.NewBrowser())
                {
                    SessionInfo info = await LoginAsync(browser, "susp@x.test", "correct-horse-1").ConfigureAwait(false);
                    AssertTrue(info.Restricted, "restricted");
                    AssertEqual("Payment overdue", info.StateReason, "reason");
                    foreach (string path in new[] { "/api/v1/subscription", "/api/v1/invoices", "/api/v1/billing/details", "/api/v1/data/exports", "/api/v1/data/deletion", "/api/v1/support/cases", "/api/v1/plans" })
                    {
                        using (HttpResponseMessage response = await browser.GetAsync(path).ConfigureAwait(false)) AssertEqual(HttpStatusCode.OK, response.StatusCode, path);
                    }

                    foreach (string path in new[] { "/api/v1/credentials", "/api/v1/users", "/api/v1/invitations", "/api/v1/executives" })
                    {
                        using (HttpResponseMessage response = await browser.GetAsync(path).ConfigureAwait(false))
                        {
                            AssertEqual(HttpStatusCode.Forbidden, response.StatusCode, path);
                            AssertContains("suspended", await response.Content.ReadAsStringAsync().ConfigureAwait(false), "message for " + path);
                        }
                    }
                }
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            cases.Add(OnboardingCases.Case(_Suite, "login_conflict_cookie_flags_and_security_headers", "Sign-in conflicts list tenants; the cookie is HttpOnly and SameSite=Strict; security headers are set", TestTags.Positive, async h =>
            {
                await h.StartServerAsync().ConfigureAwait(false);
                AdmiralTenant one = h.Admiral.AddTenant("Alpha");
                AdmiralTenant two = h.Admiral.AddTenant("Beta");
                h.Admiral.AddUser(one.Id, "twin@x.test", "twin-pass-1", true);
                h.Admiral.AddUser(two.Id, "twin@x.test", "twin-pass-1", true);
                using (HttpClient browser = h.NewBrowser())
                {
                    using (HttpResponseMessage conflict = await browser.PostAsync("/api/v1/session/login", Json(new LoginRequest { Email = "twin@x.test", Password = "twin-pass-1" })).ConfigureAwait(false))
                    {
                        AssertEqual(HttpStatusCode.Conflict, conflict.StatusCode, "409");
                        TenantChoiceError body = Read<TenantChoiceError>(await conflict.Content.ReadAsStringAsync().ConfigureAwait(false));
                        AssertEqual(2, body.Tenants.Count, "tenants listed");
                    }

                    using (HttpResponseMessage login = await browser.PostAsync("/api/v1/session/login", Json(new LoginRequest { Email = "twin@x.test", Password = "twin-pass-1", TenantId = one.Id })).ConfigureAwait(false))
                    {
                        AssertEqual(HttpStatusCode.OK, login.StatusCode, "login");
                        string cookie = login.Headers.GetValues("Set-Cookie").Single();
                        AssertContains("armada_portal_session=", cookie, "cookie name");
                        AssertContains("HttpOnly", cookie, "HttpOnly");
                        AssertContains("SameSite=Strict", cookie, "SameSite");
                        AssertContains("Secure", cookie, "Secure because the public URL is https");
                        AssertContains("frame-ancestors 'none'", login.Headers.GetValues("Content-Security-Policy").Single(), "CSP");
                        AssertContains("https://js.stripe.com", login.Headers.GetValues("Content-Security-Policy").Single(), "Stripe allowed");
                        AssertEqual("nosniff", login.Headers.GetValues("X-Content-Type-Options").Single(), "nosniff");
                        AssertTrue(login.Headers.Contains("Referrer-Policy"), "referrer policy");
                        AssertTrue(login.Headers.Contains("Strict-Transport-Security"), "HSTS on https");
                        AssertFalse(login.Headers.Contains("Access-Control-Allow-Origin"), "no CORS");
                        string text = await login.Content.ReadAsStringAsync().ConfigureAwait(false);
                        AssertFalse(text.Contains("tok_", StringComparison.Ordinal), "Admiral token never sent to the browser");
                    }
                }
            }, configure: s => s.PublicUrl = "https://portal.example.test"));

            cases.Add(OnboardingCases.Case(_Suite, "errors_downloads_and_portal_files", "Unknown API routes are JSON 404s; exports stream; the portal falls back to index.html", TestTags.Positive, async h =>
            {
                await h.StartServerAsync().ConfigureAwait(false);
                using (HttpClient browser = h.NewBrowser())
                {
                    using (HttpResponseMessage notBuilt = await browser.GetAsync("/").ConfigureAwait(false))
                    {
                        AssertContains("Portal not built", await notBuilt.Content.ReadAsStringAsync().ConfigureAwait(false), "not built page");
                    }

                    Directory.CreateDirectory(Path.Combine(h.Settings.PortalDirectory, "assets"));
                    File.WriteAllText(Path.Combine(h.Settings.PortalDirectory, "index.html"), "<html>portal index</html>");
                    File.WriteAllText(Path.Combine(h.Settings.PortalDirectory, "assets", "app.js"), "console.log(1)");
                    using (HttpResponseMessage spa = await browser.GetAsync("/support/sup_123").ConfigureAwait(false))
                    {
                        AssertContains("portal index", await spa.Content.ReadAsStringAsync().ConfigureAwait(false), "SPA fallback");
                    }

                    using (HttpResponseMessage asset = await browser.GetAsync("/assets/app.js").ConfigureAwait(false))
                    {
                        AssertEqual("application/javascript", asset.Content.Headers.ContentType?.MediaType, "content type");
                    }

                    using (HttpResponseMessage traversal = await browser.GetAsync("/assets/..%2F..%2Fonboarding.db").ConfigureAwait(false))
                    {
                        AssertFalse((await traversal.Content.ReadAsStringAsync().ConfigureAwait(false)).Contains("SQLite", StringComparison.Ordinal), "no traversal");
                    }

                    using (HttpResponseMessage missing = await browser.GetAsync("/api/v1/does-not-exist").ConfigureAwait(false))
                    {
                        AssertEqual(HttpStatusCode.NotFound, missing.StatusCode, "404");
                        AssertContains("\"Error\":\"NotFound\"", await missing.Content.ReadAsStringAsync().ConfigureAwait(false), "JSON error");
                    }

                    using (HttpResponseMessage health = await browser.GetAsync("/api/v1/health").ConfigureAwait(false))
                    {
                        AssertContains("Healthy", await health.Content.ReadAsStringAsync().ConfigureAwait(false), "health");
                    }
                }

                await h.SignUpAsync("zip@x.test", "Zip Co").ConfigureAwait(false);
                using (HttpClient owner = h.NewBrowser())
                {
                    SessionInfo info = await LoginAsync(owner, "zip@x.test", "correct-horse-1").ConfigureAwait(false);
                    TenantExport export;
                    using (HttpRequestMessage start = new HttpRequestMessage(HttpMethod.Post, "/api/v1/data/exports"))
                    {
                        start.Headers.Add("X-CSRF-Token", info.CsrfToken);
                        using (HttpResponseMessage response = await owner.SendAsync(start).ConfigureAwait(false))
                        {
                            AssertEqual(HttpStatusCode.OK, response.StatusCode, "export started");
                            export = Read<TenantExport>(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
                        }
                    }

                    using (HttpResponseMessage zip = await owner.GetAsync("/api/v1/data/exports/" + export.Id + "/download").ConfigureAwait(false))
                    {
                        AssertEqual(HttpStatusCode.OK, zip.StatusCode, "download");
                        AssertEqual("application/zip", zip.Content.Headers.ContentType?.MediaType, "zip");
                        AssertContains("PK-fake-zip-" + export.Id, await zip.Content.ReadAsStringAsync().ConfigureAwait(false), "streamed body");
                    }
                }
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            return new TestSuiteDescriptor(suiteId: _Suite, displayName: "Onboarding HTTP", cases: cases);
        }

        private static async Task<SessionInfo> LoginAsync(HttpClient browser, string email, string password)
        {
            using (HttpResponseMessage response = await browser.PostAsync("/api/v1/session/login", Json(new LoginRequest { Email = email, Password = password })).ConfigureAwait(false))
            {
                string text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (response.StatusCode != HttpStatusCode.OK) throw new AssertionException("login failed: " + (int)response.StatusCode + " " + text);
                return Read<SessionInfo>(text);
            }
        }

        private static StringContent Json(object body)
        {
            return new StringContent(OnboardingJson.Serialize(body), Encoding.UTF8, "application/json");
        }

        private static T Read<T>(string text)
        {
            T? value = OnboardingJson.Deserialize<T>(text);
            if (value == null) throw new AssertionException("empty body");
            return value;
        }
    }
}
