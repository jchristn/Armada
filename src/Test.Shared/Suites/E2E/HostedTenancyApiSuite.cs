namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.IO.Compression;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Onboarding.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;
    using Portal = Armada.Onboarding.Admiral;

    /// <summary>
    /// Hosted platform tenancy (2.0.0) against a running Admiral: tenant creation with an owner and a credential in one
    /// idempotent call, cross-tenant email uniqueness, tenant state enforcement, entitlements, data export, purge, the
    /// password check the onboarding service uses for suspended owners, and hosted mode's per-tenant request limit.
    /// </summary>
    public sealed class HostedTenancyApiSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.HostedTenancyApi";
        private const string OwnerPassword = "Owner-Pass-1234";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("create_with_owner_and_credential", "Creating a tenant with an owner returns a working owner credential and seeds no admin@armada", TestTags.Positive, async () =>
            {
                using (SecurityTestServer server = await StartAsync(null).ConfigureAwait(false))
                using (HttpClient admin = server.CreateRestClient(true))
                {
                    TenantCreateResult created = await CreateTenantAsync(admin, "Owner Co", "owner-" + Guid.NewGuid().ToString("N") + "@example.com", null).ConfigureAwait(false);
                    AssertNotNull(created.Credential, "credential returned");
                    AssertTrue(!String.IsNullOrEmpty(created.OwnerUserId), "owner id returned");
                    AssertNull(created.AdminEmail, "no seeded admin@armada with an owner");
                    AssertEqual(TenantStateEnum.Active, created.State);

                    using (HttpClient owner = Bearer(server, created.Credential!.BearerToken))
                    {
                        HttpResponseMessage whoami = await owner.GetAsync("/api/v1/whoami").ConfigureAwait(false);
                        AssertEqual(200, (int)whoami.StatusCode, "owner credential authenticates");
                        string body = await whoami.Content.ReadAsStringAsync().ConfigureAwait(false);
                        AssertContains(created.Id, body);
                    }
                }
            }));

            cases.Add(CaseAsync("signup_service_works_with_its_credential", "The sign-up service creates a tenant and a token for its signed-in person with a provisioning credential, and reads nothing else", TestTags.Positive, async () =>
            {
                using (SecurityTestServer server = await StartAsync(settings => settings.HostedMode = true).ConfigureAwait(false))
                using (HttpClient admin = server.CreateRestClient(true))
                {
                    HttpResponseMessage made = await admin.PostAsync("/api/v1/credentials/provisioning", JsonHelper.ToJsonContent(new { Name = "onboarding" })).ConfigureAwait(false);
                    AssertEqual(201, (int)made.StatusCode, "provisioning credential");
                    string service = (await JsonHelper.DeserializeAsync<Credential>(made).ConfigureAwait(false)).BearerToken!;
                    Portal.AdmiralGateway gateway = new Portal.AdmiralGateway(new AdmiralEntry { BaseUrl = server.BaseUrl, SysadminToken = service });
                    string email = "signup-" + Guid.NewGuid().ToString("N") + "@example.com";
                    Portal.AdmiralTenantCreateResult tenant = await gateway.CreateTenantAsync(new Portal.AdmiralTenantCreateRequest
                    {
                        Name = "Signed Up",
                        Owner = new Portal.AdmiralOwnerRequest { Email = email, FirstName = "Sign", LastName = "Up", Password = OwnerPassword }
                    }, "signup-" + Guid.NewGuid().ToString("N")).ConfigureAwait(false);
                    Portal.AdmiralSignIn person = (await gateway.AuthenticateAsync(tenant.Id, email, OwnerPassword).ConfigureAwait(false))!;
                    Portal.AdmiralCredential token = await gateway.CreateCredentialAsync(person.Token, tenant.Id, tenant.OwnerUserId!, "laptop").ConfigureAwait(false);
                    using (HttpClient laptop = Bearer(server, token.BearerToken!))
                        AssertEqual(200, (int)(await laptop.GetAsync("/api/v1/fleets").ConfigureAwait(false)).StatusCode, "the person's token works");
                    List<Portal.AdmiralCredential> listed = await gateway.ListCredentialsAsync(person.Token).ConfigureAwait(false);
                    AssertEqual(1, listed.Count, "tokens only, without the session");
                    await AssertThrowsAsync<Portal.AdmiralGatewayException>(() => gateway.CreateCredentialAsync(person.Token, "default", "default", "stolen"), "no token for somebody else").ConfigureAwait(false);
                    using (HttpClient portal = Bearer(server, service))
                        AssertEqual(403, (int)(await portal.GetAsync("/api/v1/fleets").ConfigureAwait(false)).StatusCode, "the service reads no fleet");
                }
            }));

            cases.Add(CaseAsync("create_is_idempotent", "The same Idempotency-Key and body return the id of the first tenant without its credential; a different body is 409", TestTags.Negative, async () =>
            {
                using (SecurityTestServer server = await StartAsync(null).ConfigureAwait(false))
                using (HttpClient admin = server.CreateRestClient(true))
                {
                    string key = "idem-" + Guid.NewGuid().ToString("N");
                    string email = "idem-" + Guid.NewGuid().ToString("N") + "@example.com";
                    TenantCreateResult first = await CreateTenantAsync(admin, "Idem Co", email, key).ConfigureAwait(false);
                    HttpResponseMessage repeated = await PostTenantAsync(admin, "Idem Co", email, key).ConfigureAwait(false);
                    AssertEqual(208, (int)repeated.StatusCode, "the answer held a credential, so it was not kept");
                    string replay = await repeated.Content.ReadAsStringAsync().ConfigureAwait(false);
                    IdempotentReplayNotice second = JsonHelper.Deserialize<IdempotentReplayNotice>(replay);
                    AssertEqual(first.Id, second.Id, "replay returns the same tenant");
                    AssertNotNull(first.Credential?.BearerToken, "the first answer has the credential");
                    AssertFalse(replay.Contains(first.Credential!.BearerToken, StringComparison.Ordinal), "a replay never has the credential");

                    HttpResponseMessage different = await PostTenantAsync(admin, "Other Co", email, key).ConfigureAwait(false);
                    AssertEqual(409, (int)different.StatusCode, "same key with a different body");

                    EnumerationResult<TenantMetadata> tenants = await JsonHelper.DeserializeAsync<EnumerationResult<TenantMetadata>>(await admin.GetAsync("/api/v1/tenants").ConfigureAwait(false)).ConfigureAwait(false);
                    int matches = 0;
                    foreach (TenantMetadata tenant in tenants.Objects) if (tenant.Name == "Idem Co") matches++;
                    AssertEqual(1, matches, "exactly one tenant created");
                }
            }));

            cases.Add(CaseAsync("email_unique_across_tenants", "With UniqueEmailAcrossTenants an owner email already used in another tenant is 409", TestTags.Negative, async () =>
            {
                using (SecurityTestServer server = await StartAsync(s => s.UniqueEmailAcrossTenants = true).ConfigureAwait(false))
                using (HttpClient admin = server.CreateRestClient(true))
                {
                    string email = "dup-" + Guid.NewGuid().ToString("N") + "@example.com";
                    await CreateTenantAsync(admin, "First Co", email, null).ConfigureAwait(false);
                    HttpResponseMessage duplicate = await PostTenantAsync(admin, "Second Co", email.ToUpperInvariant(), null).ConfigureAwait(false);
                    AssertEqual(409, (int)duplicate.StatusCode, "duplicate owner email");
                }
            }));

            cases.Add(CaseAsync("suspended_tenant_is_locked_out", "A suspended tenant's credential is refused, verify-password still answers, and reactivation restores access", TestTags.Negative, async () =>
            {
                using (SecurityTestServer server = await StartAsync(null).ConfigureAwait(false))
                using (HttpClient admin = server.CreateRestClient(true))
                {
                    string email = "susp-" + Guid.NewGuid().ToString("N") + "@example.com";
                    TenantCreateResult created = await CreateTenantAsync(admin, "Suspend Co", email, null).ConfigureAwait(false);
                    using (HttpClient owner = Bearer(server, created.Credential!.BearerToken))
                    {
                        // A tenant admin cannot change its own state.
                        HttpResponseMessage selfSuspend = await owner.PutAsync("/api/v1/tenants/" + created.Id + "/state",
                            JsonHelper.ToJsonContent(new { State = "Suspended", Reason = "self" })).ConfigureAwait(false);
                        AssertEqual(403, (int)selfSuspend.StatusCode, "tenant admin cannot set state");

                        HttpResponseMessage suspend = await admin.PutAsync("/api/v1/tenants/" + created.Id + "/state",
                            JsonHelper.ToJsonContent(new { State = "Suspended", Reason = "Payment failed" })).ConfigureAwait(false);
                        AssertEqual(200, (int)suspend.StatusCode, "suspend");
                        TenantMetadata suspended = await JsonHelper.DeserializeAsync<TenantMetadata>(suspend).ConfigureAwait(false);
                        AssertEqual(TenantStateEnum.Suspended, suspended.State);
                        AssertEqual("Payment failed", suspended.StateReason);

                        HttpResponseMessage refused = await owner.GetAsync("/api/v1/whoami").ConfigureAwait(false);
                        AssertEqual(401, (int)refused.StatusCode, "suspended tenant credential refused");

                        using (HttpClient mcp = server.CreateMcpClient(false))
                        {
                            mcp.DefaultRequestHeaders.Add("Authorization", "Bearer " + created.Credential.BearerToken);
                            HttpResponseMessage mcpRefused = await mcp.PostAsync("/mcp", JsonHelper.ToJsonContent(new { jsonrpc = "2.0", id = 1, method = "tools/list" })).ConfigureAwait(false);
                            AssertEqual(401, (int)mcpRefused.StatusCode, "suspended tenant credential refused on MCP");
                        }

                        HttpResponseMessage verify = await admin.PostAsync("/api/v1/users/verify-password", JsonHelper.ToJsonContent(new
                        {
                            TenantId = created.Id,
                            Email = email,
                            Password = OwnerPassword
                        })).ConfigureAwait(false);
                        AssertEqual(200, (int)verify.StatusCode, "verify-password");
                        PasswordVerifyResult result = await JsonHelper.DeserializeAsync<PasswordVerifyResult>(verify).ConfigureAwait(false);
                        AssertTrue(result.Valid, "password matches while suspended");
                        AssertEqual(TenantStateEnum.Suspended, result.TenantState);

                        HttpResponseMessage wrong = await admin.PostAsync("/api/v1/users/verify-password", JsonHelper.ToJsonContent(new
                        {
                            TenantId = created.Id,
                            Email = email,
                            Password = "not-the-password"
                        })).ConfigureAwait(false);
                        PasswordVerifyResult wrongResult = await JsonHelper.DeserializeAsync<PasswordVerifyResult>(wrong).ConfigureAwait(false);
                        AssertFalse(wrongResult.Valid, "wrong password");

                        HttpResponseMessage renamed = await admin.PutAsync("/api/v1/tenants/" + created.Id, JsonHelper.ToJsonContent(new { Name = "Suspend Co 2", Active = true })).ConfigureAwait(false);
                        AssertEqual(200, (int)renamed.StatusCode, "rename");
                        AssertEqual(TenantStateEnum.Suspended, (await JsonHelper.DeserializeAsync<TenantMetadata>(renamed).ConfigureAwait(false)).State, "a rename does not lift the suspension");
                        HttpResponseMessage reactivate = await admin.PutAsync("/api/v1/tenants/" + created.Id + "/state",
                            JsonHelper.ToJsonContent(new { State = "Active" })).ConfigureAwait(false);
                        AssertEqual(200, (int)reactivate.StatusCode, "reactivate");
                        HttpResponseMessage restored = await owner.GetAsync("/api/v1/whoami").ConfigureAwait(false);
                        AssertEqual(200, (int)restored.StatusCode, "access restored");
                    }
                }
            }));

            cases.Add(CaseAsync("suspended_sign_in_names_the_state", "A right password on a suspended tenant is 403 with the state, reason and portal URL; a wrong one stays 401", TestTags.Negative, async () =>
            {
                using (SecurityTestServer server = await StartAsync(s => s.PortalUrl = "https://accounts.example.com/").ConfigureAwait(false))
                using (HttpClient admin = server.CreateRestClient(true))
                using (HttpClient anonymous = server.CreateRestClient(false))
                {
                    HttpResponseMessage health = await anonymous.GetAsync("/api/v1/status/health").ConfigureAwait(false);
                    AssertContains("https://accounts.example.com", await health.Content.ReadAsStringAsync().ConfigureAwait(false));

                    string email = "signin-" + Guid.NewGuid().ToString("N") + "@example.com";
                    TenantCreateResult created = await CreateTenantAsync(admin, "Sign In Co", email, null).ConfigureAwait(false);
                    HttpResponseMessage suspend = await admin.PutAsync("/api/v1/tenants/" + created.Id + "/state",
                        JsonHelper.ToJsonContent(new { State = "Suspended", Reason = "Payment failed" })).ConfigureAwait(false);
                    AssertEqual(200, (int)suspend.StatusCode, "suspend");

                    HttpResponseMessage lookup = await anonymous.PostAsync("/api/v1/tenants/lookup", JsonHelper.ToJsonContent(new { Email = email })).ConfigureAwait(false);
                    AssertContains(created.Id, await lookup.Content.ReadAsStringAsync().ConfigureAwait(false));

                    HttpResponseMessage right = await anonymous.PostAsync("/api/v1/authenticate", JsonHelper.ToJsonContent(new
                    {
                        TenantId = created.Id,
                        Email = email,
                        Password = OwnerPassword
                    })).ConfigureAwait(false);
                    AssertEqual(403, (int)right.StatusCode, "right password, suspended tenant");
                    AuthenticateResult blocked = await JsonHelper.DeserializeAsync<AuthenticateResult>(right).ConfigureAwait(false);
                    AssertFalse(blocked.Success);
                    AssertNull(blocked.Token, "no session for a suspended tenant");
                    AssertEqual(TenantStateEnum.Suspended, blocked.AccountState);
                    AssertEqual("Payment failed", blocked.StateReason);
                    AssertEqual("https://accounts.example.com", blocked.PortalUrl);

                    HttpResponseMessage wrong = await anonymous.PostAsync("/api/v1/authenticate", JsonHelper.ToJsonContent(new
                    {
                        TenantId = created.Id,
                        Email = email,
                        Password = "wrong-password-123"
                    })).ConfigureAwait(false);
                    AssertEqual(401, (int)wrong.StatusCode, "wrong password reveals nothing");
                    AssertFalse((await wrong.Content.ReadAsStringAsync().ConfigureAwait(false)).Contains("Suspended"), "no state on a wrong password");
                }
            }));

            cases.Add(CaseAsync("pending_deletion_needs_future_date", "PendingDeletion without a future deletion time is 400", TestTags.Negative, async () =>
            {
                using (SecurityTestServer server = await StartAsync(null).ConfigureAwait(false))
                using (HttpClient admin = server.CreateRestClient(true))
                {
                    TenantCreateResult created = await CreateTenantAsync(admin, "Pending Co", "pend-" + Guid.NewGuid().ToString("N") + "@example.com", null).ConfigureAwait(false);
                    HttpResponseMessage missing = await admin.PutAsync("/api/v1/tenants/" + created.Id + "/state",
                        JsonHelper.ToJsonContent(new { State = "PendingDeletion" })).ConfigureAwait(false);
                    AssertEqual(400, (int)missing.StatusCode, "no deletion time");
                    HttpResponseMessage past = await admin.PutAsync("/api/v1/tenants/" + created.Id + "/state",
                        JsonHelper.ToJsonContent(new { State = "PendingDeletion", DeletionScheduledUtc = DateTime.UtcNow.AddDays(-1) })).ConfigureAwait(false);
                    AssertEqual(400, (int)past.StatusCode, "past deletion time");
                    HttpResponseMessage future = await admin.PutAsync("/api/v1/tenants/" + created.Id + "/state",
                        JsonHelper.ToJsonContent(new { State = "PendingDeletion", DeletionScheduledUtc = DateTime.UtcNow.AddDays(30) })).ConfigureAwait(false);
                    AssertEqual(200, (int)future.StatusCode, "future deletion time");
                    HttpResponseMessage protectedTenant = await admin.PutAsync("/api/v1/tenants/default/state",
                        JsonHelper.ToJsonContent(new { State = "Suspended" })).ConfigureAwait(false);
                    AssertTrue((int)protectedTenant.StatusCode == 403 || (int)protectedTenant.StatusCode == 400, "the protected default tenant cannot be suspended");
                }
            }));

            cases.Add(CaseAsync("entitlements_limit_users", "A tenant at MaxUsers gets 409 TenantLimitExceeded; only a global admin sets entitlements", TestTags.Negative, async () =>
            {
                using (SecurityTestServer server = await StartAsync(null).ConfigureAwait(false))
                using (HttpClient admin = server.CreateRestClient(true))
                {
                    TenantCreateResult created = await CreateTenantAsync(admin, "Limit Co", "limit-" + Guid.NewGuid().ToString("N") + "@example.com", null).ConfigureAwait(false);
                    using (HttpClient owner = Bearer(server, created.Credential!.BearerToken))
                    {
                        HttpResponseMessage selfRaise = await owner.PutAsync("/api/v1/tenants/" + created.Id + "/entitlements",
                            JsonHelper.ToJsonContent(new { MaxUsers = 100 })).ConfigureAwait(false);
                        AssertEqual(403, (int)selfRaise.StatusCode, "tenant admin cannot set entitlements");

                        HttpResponseMessage set = await admin.PutAsync("/api/v1/tenants/" + created.Id + "/entitlements",
                            JsonHelper.ToJsonContent(new { PlanName = "Free", MaxUsers = 1 })).ConfigureAwait(false);
                        AssertEqual(200, (int)set.StatusCode, "set entitlements");

                        HttpResponseMessage read = await owner.GetAsync("/api/v1/tenants/" + created.Id + "/entitlements").ConfigureAwait(false);
                        AssertEqual(200, (int)read.StatusCode, "tenant admin reads its entitlements");
                        TenantEntitlements entitlements = await JsonHelper.DeserializeAsync<TenantEntitlements>(read).ConfigureAwait(false);
                        AssertEqual(1, entitlements.MaxUsers);

                        string email = created.OwnerEmail!;
                        HttpResponseMessage signIn = await owner.PostAsync("/api/v1/authenticate", JsonHelper.ToJsonContent(new { TenantId = created.Id, Email = email, Password = OwnerPassword })).ConfigureAwait(false);
                        AssertEqual(200, (int)signIn.StatusCode, "the owner signs in");
                        owner.DefaultRequestHeaders.Remove("Authorization");
                        owner.DefaultRequestHeaders.Add("X-Token", (await JsonHelper.DeserializeAsync<AuthenticateResult>(signIn).ConfigureAwait(false)).Token!);
                        ElevationResult elevated = await JsonHelper.DeserializeAsync<ElevationResult>(await owner.PostAsync("/api/v1/account/elevate", JsonHelper.ToJsonContent(new { Password = OwnerPassword })).ConfigureAwait(false)).ConfigureAwait(false);
                        owner.DefaultRequestHeaders.Add(Armada.Core.Services.ElevationService.HeaderName, elevated.Elevation);
                        HttpResponseMessage second = await owner.PostAsync("/api/v1/users", JsonHelper.ToJsonContent(new
                        {
                            TenantId = created.Id,
                            Email = "second-" + Guid.NewGuid().ToString("N") + "@example.com",
                            Password = "Second-Pass-1234"
                        })).ConfigureAwait(false);
                        AssertEqual(409, (int)second.StatusCode, "over MaxUsers");
                        AssertContains("TenantLimitExceeded", await second.Content.ReadAsStringAsync().ConfigureAwait(false));
                    }
                }
            }));

            cases.Add(CaseAsync("other_tenant_is_hidden", "A tenant admin cannot read another tenant's entitlements, usage or exports", TestTags.Negative, async () =>
            {
                using (SecurityTestServer server = await StartAsync(null).ConfigureAwait(false))
                using (HttpClient admin = server.CreateRestClient(true))
                {
                    TenantCreateResult a = await CreateTenantAsync(admin, "A Co", "a-" + Guid.NewGuid().ToString("N") + "@example.com", null).ConfigureAwait(false);
                    TenantCreateResult b = await CreateTenantAsync(admin, "B Co", "b-" + Guid.NewGuid().ToString("N") + "@example.com", null).ConfigureAwait(false);
                    using (HttpClient ownerA = Bearer(server, a.Credential!.BearerToken))
                    {
                        foreach (string path in new[] { "/entitlements", "/usage", "/exports" })
                        {
                            HttpResponseMessage response = await ownerA.GetAsync("/api/v1/tenants/" + b.Id + path).ConfigureAwait(false);
                            AssertTrue((int)response.StatusCode == 403 || (int)response.StatusCode == 404, "cross-tenant " + path + " refused, got " + (int)response.StatusCode);
                        }
                        HttpResponseMessage start = await ownerA.PostAsync("/api/v1/tenants/" + b.Id + "/exports", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false);
                        AssertTrue((int)start.StatusCode == 403 || (int)start.StatusCode == 404, "cross-tenant export start refused");
                        HttpResponseMessage verify = await ownerA.PostAsync("/api/v1/users/verify-password", JsonHelper.ToJsonContent(new
                        {
                            TenantId = b.Id,
                            Email = b.OwnerEmail,
                            Password = OwnerPassword
                        })).ConfigureAwait(false);
                        AssertEqual(403, (int)verify.StatusCode, "verify-password is global admin only");
                    }
                }
            }));

            cases.Add(CaseAsync("export_contains_data_without_secrets", "A tenant export becomes Completed, downloads as a zip with a manifest, and holds no credential token", TestTags.Positive, async () =>
            {
                using (SecurityTestServer server = await StartAsync(null).ConfigureAwait(false))
                using (HttpClient admin = server.CreateRestClient(true))
                {
                    TenantCreateResult created = await CreateTenantAsync(admin, "Export Co", "exp-" + Guid.NewGuid().ToString("N") + "@example.com", null).ConfigureAwait(false);
                    using (HttpClient owner = Bearer(server, created.Credential!.BearerToken))
                    {
                        HttpResponseMessage fleet = await owner.PostAsync("/api/v1/fleets", JsonHelper.ToJsonContent(new { Name = "export-fleet" })).ConfigureAwait(false);
                        AssertEqual(201, (int)fleet.StatusCode, "fleet create");

                        HttpResponseMessage start = await owner.PostAsync("/api/v1/tenants/" + created.Id + "/exports", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false);
                        AssertEqual(202, (int)start.StatusCode, "export accepted");
                        TenantExport export = await JsonHelper.DeserializeAsync<TenantExport>(start).ConfigureAwait(false);

                        MonotonicDeadline deadline = MonotonicDeadline.After(TimeSpan.FromSeconds(30));
                        while (export.Status != TenantExportStatusEnum.Completed && export.Status != TenantExportStatusEnum.Failed && !deadline.Passed)
                        {
                            await Task.Delay(200).ConfigureAwait(false);
                            export = await JsonHelper.DeserializeAsync<TenantExport>(await owner.GetAsync("/api/v1/tenants/" + created.Id + "/exports/" + export.Id).ConfigureAwait(false)).ConfigureAwait(false);
                        }
                        AssertEqual(TenantExportStatusEnum.Completed, export.Status, "export finished: " + export.Error);

                        HttpResponseMessage download = await owner.GetAsync("/api/v1/tenants/" + created.Id + "/exports/" + export.Id + "/download").ConfigureAwait(false);
                        AssertEqual(200, (int)download.StatusCode, "download");
                        byte[] zipBytes = await download.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                        bool manifest = false;
                        bool fleetSeen = false;
                        using (MemoryStream stream = new MemoryStream(zipBytes))
                        using (ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Read))
                        {
                            foreach (ZipArchiveEntry entry in zip.Entries)
                            {
                                if (entry.FullName == "manifest.json") manifest = true;
                                using (StreamReader reader = new StreamReader(entry.Open()))
                                {
                                    string text = await reader.ReadToEndAsync().ConfigureAwait(false);
                                    AssertFalse(text.Contains(created.Credential.BearerToken), "export entry " + entry.FullName + " holds no bearer token");
                                    if (text.Contains("export-fleet")) fleetSeen = true;
                                }
                            }
                        }
                        AssertTrue(manifest, "manifest.json present");
                        AssertTrue(fleetSeen, "tenant data present");
                    }
                }
            }));

            cases.Add(CaseAsync("purge_removes_tenant_rows", "DELETE ?purge=true removes the tenant, its rows and its credential, and returns a receipt", TestTags.Positive, async () =>
            {
                using (SecurityTestServer server = await StartAsync(null).ConfigureAwait(false))
                using (HttpClient admin = server.CreateRestClient(true))
                {
                    TenantCreateResult created = await CreateTenantAsync(admin, "Purge Co", "purge-" + Guid.NewGuid().ToString("N") + "@example.com", null).ConfigureAwait(false);
                    using (HttpClient owner = Bearer(server, created.Credential!.BearerToken))
                    {
                        HttpResponseMessage fleet = await owner.PostAsync("/api/v1/fleets", JsonHelper.ToJsonContent(new { Name = "purge-fleet" })).ConfigureAwait(false);
                        AssertEqual(201, (int)fleet.StatusCode, "fleet create");

                        HttpResponseMessage purge = await admin.DeleteAsync("/api/v1/tenants/" + created.Id + "?purge=true").ConfigureAwait(false);
                        AssertEqual(200, (int)purge.StatusCode, "purge");
                        TenantPurgeReceipt receipt = await JsonHelper.DeserializeAsync<TenantPurgeReceipt>(purge).ConfigureAwait(false);
                        AssertEqual(created.Id, receipt.TenantId);
                        long fleets = 0;
                        foreach (TenantPurgeTableCount table in receipt.Tables) if (table.Table == "fleets") fleets = table.Rows;
                        AssertTrue(fleets >= 1, "fleet rows counted in the receipt");

                        HttpResponseMessage gone = await admin.GetAsync("/api/v1/tenants/" + created.Id).ConfigureAwait(false);
                        AssertEqual(404, (int)gone.StatusCode, "tenant gone");
                        HttpResponseMessage refused = await owner.GetAsync("/api/v1/whoami").ConfigureAwait(false);
                        AssertEqual(401, (int)refused.StatusCode, "credential gone");
                    }
                }
            }));

            cases.Add(CaseAsync("hosted_mode_limits_tenant_requests", "In hosted mode a tenant over its requests per minute gets 429 with Retry-After; a global admin does not", TestTags.Negative, async () =>
            {
                string adminPassword = "Admin-Pass-" + Guid.NewGuid().ToString("N").Substring(0, 8);
                using (SecurityTestServer server = await StartAsync(s =>
                {
                    s.HostedMode = true;
                    s.TenantRateLimit.RequestsPerMinute = 10;
                    s.ApplyHostedMode(null);
                }, adminPassword).ConfigureAwait(false))
                using (HttpClient anonymous = server.CreateRestClient(false))
                {
                    HttpResponseMessage health = await anonymous.GetAsync("/api/v1/status/health").ConfigureAwait(false);
                    AssertContains("\"HostedMode\":true", (await health.Content.ReadAsStringAsync().ConfigureAwait(false)).Replace(" ", ""));

                    HttpResponseMessage login = await anonymous.PostAsync("/api/v1/authenticate", JsonHelper.ToJsonContent(new
                    {
                        TenantId = Armada.Core.Constants.DefaultTenantId,
                        Email = "admin@armada",
                        Password = adminPassword
                    })).ConfigureAwait(false);
                    AssertEqual(200, (int)login.StatusCode, "admin sign-in");
                    AuthenticateResult session = await JsonHelper.DeserializeAsync<AuthenticateResult>(login).ConfigureAwait(false);
                    using (HttpClient admin = server.CreateRestClient(false))
                    {
                        admin.DefaultRequestHeaders.Add("X-Token", session.Token);
                        ElevationResult proof = await JsonHelper.DeserializeAsync<ElevationResult>(await admin.PostAsync("/api/v1/account/elevate", JsonHelper.ToJsonContent(new { Password = adminPassword })).ConfigureAwait(false)).ConfigureAwait(false);
                        admin.DefaultRequestHeaders.Add(Armada.Core.Services.ElevationService.HeaderName, proof.Elevation);
                        TenantCreateResult created = await CreateTenantAsync(admin, "Busy Co", "busy-" + Guid.NewGuid().ToString("N") + "@example.com", null).ConfigureAwait(false);
                        using (HttpClient owner = Bearer(server, created.Credential!.BearerToken))
                        {
                            HttpResponseMessage? limited = null;
                            for (int i = 0; i < 15 && limited == null; i++)
                            {
                                HttpResponseMessage response = await owner.GetAsync("/api/v1/whoami").ConfigureAwait(false);
                                if ((int)response.StatusCode == 429) limited = response;
                                else AssertEqual(200, (int)response.StatusCode, "request " + i);
                            }
                            AssertNotNull(limited, "tenant limited within 15 requests");
                            AssertTrue(limited!.Headers.Contains("Retry-After"), "Retry-After header");
                        }

                        for (int i = 0; i < 15; i++)
                        {
                            HttpResponseMessage response = await admin.GetAsync("/api/v1/whoami").ConfigureAwait(false);
                            AssertEqual(200, (int)response.StatusCode, "global admin request " + i + " not limited");
                        }
                    }
                }
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Hosted Tenancy API",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task<SecurityTestServer> StartAsync(Action<Armada.Core.Settings.ArmadaSettings>? configure, string? adminPassword = null)
        {
            SecurityTestServer server = await SecurityTestServer.PrepareAsync("127.0.0.1", adminPassword).ConfigureAwait(false);
            try
            {
                configure?.Invoke(server.Settings);
                await server.StartAsync().ConfigureAwait(false);
                return server;
            }
            catch
            {
                server.Dispose();
                throw;
            }
        }

        private static HttpClient Bearer(SecurityTestServer server, string token)
        {
            HttpClient client = server.CreateRestClient(false);
            client.DefaultRequestHeaders.Add("Authorization", "Bearer " + token);
            return client;
        }

        private static Task<HttpResponseMessage> PostTenantAsync(HttpClient admin, string name, string email, string? idempotencyKey)
        {
            HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/tenants");
            request.Content = JsonHelper.ToJsonContent(new
            {
                Name = name,
                Owner = new { Email = email, FirstName = "Owner", LastName = "Person", Password = OwnerPassword },
                CreateCredential = true,
                CredentialName = "onboarding"
            });
            if (!String.IsNullOrEmpty(idempotencyKey)) request.Headers.Add("Idempotency-Key", idempotencyKey);
            return admin.SendAsync(request);
        }

        private static async Task<TenantCreateResult> CreateTenantAsync(HttpClient admin, string name, string email, string? idempotencyKey)
        {
            HttpResponseMessage response = await PostTenantAsync(admin, name, email, idempotencyKey).ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertEqual(201, (int)response.StatusCode, "tenant create: " + body);
            return JsonHelper.Deserialize<TenantCreateResult>(body);
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { tag });
        }

        #endregion
    }
}
