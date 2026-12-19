namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Runtimes.Mcp;
    using Armada.Server;
    using McpToolCallResult = Armada.Runtimes.Mcp.McpToolCallResult;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// End-to-end runtime logins through the real server (ML-6.9): every REST route with its status codes, paging and
    /// filters; tenant isolation; captain binding with the Login summary and loginId filter; host operations answering 503
    /// until an implementation is registered; the write-only API key that is never returned and never in request history;
    /// drain, usage and health; the mission-less captain selection preview; target validation on mission create; employee
    /// SelectionStrategy clearing; and the MCP tools with the same rules.
    /// </summary>
    public sealed class RuntimeLoginApiSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.RuntimeLogin";
        private const string FakeKey = "sk-example-runtime-login-key-7Q9z";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("rest_crud_paging_filters_and_tenancy", "REST create, list, enumerate, get, update with paging, filters, permissions and tenant isolation", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser adminA = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlg-admin-a", true).ConfigureAwait(false);
                E2ETenantUser userA = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlg-user-a", false, adminA.TenantId).ConfigureAwait(false);
                E2ETenantUser adminB = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlg-admin-b", true).ConfigureAwait(false);
                using HttpClient a = adminA.CreateClient(fx.BaseUrl);
                using HttpClient u = userA.CreateClient(fx.BaseUrl);
                using HttpClient b = adminB.CreateClient(fx.BaseUrl);

                RuntimeLogin personal = await CreateAsync(a, new { Name = "personal", Runtime = "ClaudeCode", ConfigDirectory = TestLoginPaths.For("personal") }).ConfigureAwait(false);
                RuntimeLogin foundation = await CreateAsync(a, new { Name = "foundation", Runtime = "ClaudeCode", ConfigDirectory = TestLoginPaths.For("foundation"), MaxConcurrentMissions = 2 }).ConfigureAwait(false);
                RuntimeLogin codex = await CreateAsync(a, new { Name = "codex-a", Runtime = "Codex", ConfigDirectory = TestLoginPaths.For("codex-a") }).ConfigureAwait(false);
                AssertStartsWith("rlg_", personal.Id, "id prefix");
                AssertEqual(RuntimeLoginStatusEnum.Unverified, personal.Status, "a new login is unverified");
                AssertEqual(adminA.TenantId, personal.TenantId, "created in the caller's tenant");
                AssertEqual((int?)2, foundation.MaxConcurrentMissions, "cap stored");

                EnumerationResult<RuntimeLogin> all = await GetAsync<EnumerationResult<RuntimeLogin>>(u, "/api/v1/runtime-logins").ConfigureAwait(false);
                AssertEqual(3L, all.TotalRecords, "three logins in tenant A, readable by a regular user");
                EnumerationResult<RuntimeLogin> page2 = await GetAsync<EnumerationResult<RuntimeLogin>>(u, "/api/v1/runtime-logins?maxResults=1&skip=1").ConfigureAwait(false);
                AssertEqual(1, page2.Objects.Count, "one row per page");
                AssertEqual(3, PageCount.Of(page2), "three pages");
                EnumerationResult<RuntimeLogin> codexOnly = await GetAsync<EnumerationResult<RuntimeLogin>>(u, "/api/v1/runtime-logins?runtime=codex").ConfigureAwait(false);
                AssertEqual(codex.Id, codexOnly.Objects.Single().Id, "runtime filter");
                EnumerationResult<RuntimeLogin> byName = await GetAsync<EnumerationResult<RuntimeLogin>>(u, "/api/v1/runtime-logins?name=FOUND&sortBy=Name").ConfigureAwait(false);
                AssertEqual(foundation.Id, byName.Objects.Single().Id, "name filter");
                AssertStatusCode(HttpStatusCode.BadRequest, await u.GetAsync("/api/v1/runtime-logins?status=Sleeping").ConfigureAwait(false), "bad status");
                AssertStatusCode(HttpStatusCode.BadRequest, await u.GetAsync("/api/v1/runtime-logins?runtime=Nope").ConfigureAwait(false), "bad runtime");

                HttpResponseMessage enumerated = await u.PostAsync("/api/v1/runtime-logins/enumerate", JsonHelper.ToJsonContent(new { Runtime = "ClaudeCode", SortBy = "Name", Order = "CreatedAscending", MaxResults = 10 })).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.OK, enumerated, "enumerate");
                EnumerationResult<RuntimeLogin> claude = await JsonHelper.DeserializeAsync<EnumerationResult<RuntimeLogin>>(enumerated).ConfigureAwait(false);
                AssertEqual(2L, claude.TotalRecords, "two Claude Code logins");
                AssertEqual("foundation", claude.Objects[0].Name, "sorted by name ascending");
                AssertStatusCode(HttpStatusCode.OK, await u.PostAsync("/api/v1/runtime-logins/enumerate", null).ConfigureAwait(false), "empty body is the defaults");
                AssertStatusCode(HttpStatusCode.BadRequest, await u.PostAsync("/api/v1/runtime-logins/enumerate", new StringContent("{not json", Encoding.UTF8, "application/json")).ConfigureAwait(false), "malformed body");

                RuntimeLogin got = await GetAsync<RuntimeLogin>(u, "/api/v1/runtime-logins/" + personal.Id).ConfigureAwait(false);
                AssertEqual(TestLoginPaths.For("personal"), got.ConfigDirectory, "directory");
                AssertStatusCode(HttpStatusCode.NotFound, await u.GetAsync("/api/v1/runtime-logins/rlg_missing").ConfigureAwait(false), "missing");

                AssertStatusCode(HttpStatusCode.Forbidden, await u.PostAsync("/api/v1/runtime-logins", JsonHelper.ToJsonContent(new { Name = "x" })).ConfigureAwait(false), "a regular user cannot create");
                AssertStatusCode(HttpStatusCode.Unauthorized, await fx.UnauthClient.GetAsync("/api/v1/runtime-logins").ConfigureAwait(false), "anonymous");
                AssertStatusCode(HttpStatusCode.BadRequest, await a.PostAsync("/api/v1/runtime-logins", JsonHelper.ToJsonContent(new { Runtime = "ClaudeCode" })).ConfigureAwait(false), "name required");
                AssertStatusCode(HttpStatusCode.BadRequest, await a.PostAsync("/api/v1/runtime-logins", JsonHelper.ToJsonContent(new { Name = "endpoint", Runtime = "ApiEndpoint" })).ConfigureAwait(false), "not a harness");
                AssertStatusCode(HttpStatusCode.BadRequest, await a.PostAsync("/api/v1/runtime-logins", JsonHelper.ToJsonContent(new { Name = "bad", Runtime = "ClaudeCode", Mode = "HostDefault", ConfigDirectory = TestLoginPaths.For("host-default") })).ConfigureAwait(false), "host default takes no directory");
                AssertStatusCode(HttpStatusCode.BadRequest, await a.PostAsync("/api/v1/runtime-logins", JsonHelper.ToJsonContent(new { Name = "opencode-key", Runtime = "OpenCode", Mode = "ApiKey" })).ConfigureAwait(false), "OpenCode has no default API key variable");
                AssertStatusCode(HttpStatusCode.BadRequest, await a.PostAsync("/api/v1/runtime-logins", JsonHelper.ToJsonContent(new { Name = "cap", Runtime = "ClaudeCode", MaxConcurrentMissions = 99 })).ConfigureAwait(false), "cap out of range");
                AssertStatusCode(HttpStatusCode.Conflict, await a.PostAsync("/api/v1/runtime-logins", JsonHelper.ToJsonContent(new { Name = "personal", Runtime = "ClaudeCode" })).ConfigureAwait(false), "duplicate name on the host");

                HttpResponseMessage updated = await a.PutAsync("/api/v1/runtime-logins/" + foundation.Id, JsonHelper.ToJsonContent(new { Notes = "Foundation account", MaxConcurrentMissions = 0 })).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.OK, updated, "update");
                RuntimeLogin afterUpdate = await JsonHelper.DeserializeAsync<RuntimeLogin>(updated).ConfigureAwait(false);
                AssertEqual("Foundation account", afterUpdate.Notes, "notes");
                AssertNull(afterUpdate.MaxConcurrentMissions, "0 clears the cap");
                AssertEqual("foundation", afterUpdate.Name, "omitted fields kept");
                AssertStatusCode(HttpStatusCode.Forbidden, await u.PutAsync("/api/v1/runtime-logins/" + foundation.Id, JsonHelper.ToJsonContent(new { Notes = "x" })).ConfigureAwait(false), "regular user cannot update");

                AssertStatusCode(HttpStatusCode.NotFound, await b.GetAsync("/api/v1/runtime-logins/" + personal.Id).ConfigureAwait(false), "tenant B cannot read tenant A's login");
                AssertStatusCode(HttpStatusCode.NotFound, await b.PutAsync("/api/v1/runtime-logins/" + personal.Id, JsonHelper.ToJsonContent(new { Notes = "x" })).ConfigureAwait(false), "tenant B cannot update it");
                AssertStatusCode(HttpStatusCode.NotFound, await b.DeleteAsync("/api/v1/runtime-logins/" + personal.Id).ConfigureAwait(false), "tenant B cannot delete it");
                AssertStatusCode(HttpStatusCode.NotFound, await b.GetAsync("/api/v1/runtime-logins/" + personal.Id + "/captains").ConfigureAwait(false), "tenant B cannot list its captains");
                AssertStatusCode(HttpStatusCode.NotFound, await b.PostAsync("/api/v1/runtime-logins/" + personal.Id + "/drain", null).ConfigureAwait(false), "tenant B cannot drain it");
                AssertEqual(0L, (await GetAsync<EnumerationResult<RuntimeLogin>>(b, "/api/v1/runtime-logins").ConfigureAwait(false)).TotalRecords, "tenant B lists nothing");
                AssertEqual(personal.Id, (await GetAsync<RuntimeLogin>(fx.AuthClient, "/api/v1/runtime-logins/" + personal.Id).ConfigureAwait(false)).Id, "a global admin reads any tenant");

                AssertStatusCode(HttpStatusCode.OK, await a.DeleteAsync("/api/v1/runtime-logins/" + codex.Id).ConfigureAwait(false), "delete an unbound login");
                AssertStatusCode(HttpStatusCode.NotFound, await a.GetAsync("/api/v1/runtime-logins/" + codex.Id).ConfigureAwait(false), "deleted");
            }));

            cases.Add(CaseAsync("captain_binding_summary_filter_and_delete_options", "Captains carry LoginId and a Login summary, the loginId filter and captains route list them, and delete needs a replacement or unbind", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlg-bind", true).ConfigureAwait(false);
                using HttpClient a = admin.CreateClient(fx.BaseUrl);
                RuntimeLogin login = await CreateAsync(a, new { Name = "work", Runtime = "ClaudeCode", ConfigDirectory = TestLoginPaths.For("work") }).ConfigureAwait(false);
                RuntimeLogin spare = await CreateAsync(a, new { Name = "spare", Runtime = "ClaudeCode", ConfigDirectory = TestLoginPaths.For("spare") }).ConfigureAwait(false);
                RuntimeLogin codex = await CreateAsync(a, new { Name = "codex-b", Runtime = "Codex", ConfigDirectory = TestLoginPaths.For("codex-b") }).ConfigureAwait(false);

                HttpResponseMessage createdCaptain = await a.PostAsync("/api/v1/captains", JsonHelper.ToJsonContent(new { Name = "rlg-bound-captain", Runtime = "ClaudeCode", LoginId = login.Id })).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.Created, createdCaptain, "bound captain");
                Captain bound = await JsonHelper.DeserializeAsync<Captain>(createdCaptain).ConfigureAwait(false);
                HttpResponseMessage unbound = await a.PostAsync("/api/v1/captains", JsonHelper.ToJsonContent(new { Name = "rlg-default-captain", Runtime = "ClaudeCode" })).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.Created, unbound, "host default captain");
                AssertStatusCode(HttpStatusCode.BadRequest, await a.PostAsync("/api/v1/captains", JsonHelper.ToJsonContent(new { Name = "rlg-mismatch", Runtime = "ClaudeCode", LoginId = codex.Id })).ConfigureAwait(false), "runtime mismatch");

                Captain read = await GetAsync<Captain>(a, "/api/v1/captains/" + bound.Id).ConfigureAwait(false);
                AssertEqual(login.Id, read.LoginId, "LoginId");
                AssertNotNull(read.Login, "Login summary");
                AssertEqual("work", read.Login!.Name, "summary name");
                AssertEqual("Admiral", read.Login.HostName, "summary host");
                AssertEqual(RuntimeLoginStatusEnum.Unverified, read.Login.Status, "summary status");

                EnumerationResult<Captain> filtered = await GetAsync<EnumerationResult<Captain>>(a, "/api/v1/captains?loginId=" + login.Id).ConfigureAwait(false);
                AssertEqual(bound.Id, filtered.Objects.Single().Id, "GET captains loginId filter");
                HttpResponseMessage enumerateCaptains = await a.PostAsync("/api/v1/captains/enumerate", JsonHelper.ToJsonContent(new { LoginId = login.Id })).ConfigureAwait(false);
                EnumerationResult<Captain> enumeratedCaptains = await JsonHelper.DeserializeAsync<EnumerationResult<Captain>>(enumerateCaptains).ConfigureAwait(false);
                AssertEqual(bound.Id, enumeratedCaptains.Objects.Single().Id, "POST captains/enumerate LoginId filter");
                AssertNotNull(enumeratedCaptains.Objects.Single().Login, "enumerate carries the summary");
                AssertEqual(0L, (await GetAsync<EnumerationResult<Captain>>(a, "/api/v1/captains?loginId=" + spare.Id).ConfigureAwait(false)).TotalRecords, "no captain on the spare login");

                EnumerationResult<Captain> onLogin = await GetAsync<EnumerationResult<Captain>>(a, "/api/v1/runtime-logins/" + login.Id + "/captains?maxResults=10").ConfigureAwait(false);
                AssertEqual(bound.Id, onLogin.Objects.Single().Id, "captains route");
                AssertStatusCode(HttpStatusCode.BadRequest, await a.GetAsync("/api/v1/runtime-logins/" + login.Id + "/captains?maxResults=many").ConfigureAwait(false), "bad page size");

                HttpResponseMessage inUse = await a.DeleteAsync("/api/v1/runtime-logins/" + login.Id).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.Conflict, inUse, "bound captains block a plain delete");
                AssertContains("RuntimeLoginInUse", await inUse.Content.ReadAsStringAsync().ConfigureAwait(false), "error code");
                AssertContains(bound.Id, await inUse.Content.ReadAsStringAsync().ConfigureAwait(false), "names the captain");
                AssertStatusCode(HttpStatusCode.BadRequest, await a.DeleteAsync("/api/v1/runtime-logins/" + login.Id + "?replacementLoginId=" + codex.Id).ConfigureAwait(false), "replacement of another runtime");
                AssertStatusCode(HttpStatusCode.BadRequest, await a.DeleteAsync("/api/v1/runtime-logins/" + login.Id + "?replacementLoginId=" + spare.Id + "&unbind=true").ConfigureAwait(false), "both options");

                HttpResponseMessage moved = await a.DeleteAsync("/api/v1/runtime-logins/" + login.Id + "?replacementLoginId=" + spare.Id).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.OK, moved, "delete with replacement");
                RuntimeLoginDeleteResult movedResult = await JsonHelper.DeserializeAsync<RuntimeLoginDeleteResult>(moved).ConfigureAwait(false);
                AssertEqual(spare.Id, movedResult.ReplacementLoginId, "replacement recorded");
                AssertEqual(spare.Id, (await GetAsync<Captain>(a, "/api/v1/captains/" + bound.Id).ConfigureAwait(false)).LoginId, "captain moved");

                HttpResponseMessage unbind = await a.DeleteAsync("/api/v1/runtime-logins/" + spare.Id + "?unbind=true").ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.OK, unbind, "delete with unbind");
                Captain afterUnbind = await GetAsync<Captain>(a, "/api/v1/captains/" + bound.Id).ConfigureAwait(false);
                AssertNull(afterUnbind.LoginId, "back to the host default login");
                AssertNull(afterUnbind.Login, "no summary without a login");
            }));

            cases.Add(CaseAsync("host_operations_503_then_registered", "Verify, sign-in, discover, adopt, import and api-key answer 503 without host operations, then work once registered", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                RuntimeLoginAccessService access = fx.Server.RuntimeLoginAccess ?? throw new InvalidOperationException("runtime login access missing");
                E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlg-ops", true).ConfigureAwait(false);
                E2ETenantUser other = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlg-ops-b", true).ConfigureAwait(false);
                using HttpClient a = admin.CreateClient(fx.BaseUrl);
                using HttpClient b = other.CreateClient(fx.BaseUrl);
                RuntimeLogin login = await CreateAsync(a, new { Name = "ops", Runtime = "ClaudeCode", ConfigDirectory = TestLoginPaths.For("ops") }).ConfigureAwait(false);
                string path = "/api/v1/runtime-logins/" + login.Id;

                RuntimeLoginOperationsSnapshot holder = new RuntimeLoginOperationsSnapshot(access);
                try
                {
                    access.Operations = null;
                    access.Logins.ApiKeyWriter = null;
                    await Expect503Async(a.PostAsync(path + "/verify", null), "verify").ConfigureAwait(false);
                    await Expect503Async(a.GetAsync(path + "/sign-in"), "sign-in").ConfigureAwait(false);
                    await Expect503Async(a.PostAsync(path + "/open-terminal", null), "open-terminal").ConfigureAwait(false);
                    await Expect503Async(a.GetAsync("/api/v1/runtime-logins/discover"), "discover").ConfigureAwait(false);
                    await Expect503Async(a.PostAsync("/api/v1/runtime-logins/adopt", JsonHelper.ToJsonContent(new { Name = "adopted", Runtime = "Codex", Mode = "ConfigDirectory", ConfigDirectory = TestLoginPaths.For("codex-a") })), "adopt").ConfigureAwait(false);
                    await Expect503Async(a.PostAsync(path + "/import", JsonHelper.ToJsonContent(new { Source = "CurrentLogin" })), "import").ConfigureAwait(false);
                    await Expect503Async(a.PutAsync(path + "/api-key", JsonHelper.ToJsonContent(new { apiKey = FakeKey })), "api-key").ConfigureAwait(false);
                    AssertStatusCode(HttpStatusCode.NotFound, await b.PostAsync(path + "/verify", null).ConfigureAwait(false), "another tenant is 404 before 503");

                    FakeRuntimeLoginOperations fake = new FakeRuntimeLoginOperations(access.Logins);
                    access.Operations = fake;
                    HttpResponseMessage verified = await a.PostAsync(path + "/verify", null).ConfigureAwait(false);
                    AssertStatusCode(HttpStatusCode.OK, verified, "verify");
                    RuntimeLogin verifiedLogin = await JsonHelper.DeserializeAsync<RuntimeLogin>(verified).ConfigureAwait(false);
                    AssertEqual(RuntimeLoginStatusEnum.SignedIn, verifiedLogin.Status, "signed in");
                    AssertEqual("personal@example.com", verifiedLogin.AccountEmail, "full identity by default");
                    AssertStatusCode(HttpStatusCode.Forbidden, await (await E2ETenantUser.CreateAsync(fx.AuthClient, "rlg-ops-user", false, admin.TenantId).ConfigureAwait(false)).CreateClient(fx.BaseUrl).PostAsync(path + "/verify", null).ConfigureAwait(false), "verify needs captain write");

                    RuntimeLoginIdentityDisplayEnum previous = fx.Settings.RuntimeLogins.IdentityDisplay;
                    fx.Settings.RuntimeLogins.IdentityDisplay = RuntimeLoginIdentityDisplayEnum.Masked;
                    try
                    {
                        RuntimeLogin masked = await GetAsync<RuntimeLogin>(a, path).ConfigureAwait(false);
                        AssertEqual("p***@example.com", masked.AccountEmail, "masked identity");
                    }
                    finally
                    {
                        fx.Settings.RuntimeLogins.IdentityDisplay = previous;
                    }

                    RuntimeLoginSignIn signIn = await GetAsync<RuntimeLoginSignIn>(a, path + "/sign-in").ConfigureAwait(false);
                    AssertEqual(login.Id, signIn.LoginId, "sign-in login");
                    AssertTrue(signIn.Commands.Count > 0, "commands");
                    HttpResponseMessage noTerminal = await a.PostAsync(path + "/open-terminal", null).ConfigureAwait(false);
                    AssertStatusCode(HttpStatusCode.Conflict, noTerminal, "a host that cannot open terminals is 409");
                    AssertContains(Armada.Server.Routes.RuntimeLoginRoutes.UnsupportedOnHostCode, await noTerminal.Content.ReadAsStringAsync().ConfigureAwait(false), "typed code");
                    AssertStatusCode(HttpStatusCode.NotFound, await b.PostAsync(path + "/open-terminal", null).ConfigureAwait(false), "another tenant's login");
                    RuntimeLoginDiscoveryResult discovered = await GetAsync<RuntimeLoginDiscoveryResult>(a, "/api/v1/runtime-logins/discover").ConfigureAwait(false);
                    AssertEqual("codex-a@example.com", discovered.Candidates.Single().AccountEmail, "candidate");
                    HttpResponseMessage adopted = await a.PostAsync("/api/v1/runtime-logins/adopt", JsonHelper.ToJsonContent(new { Name = "adopted", Runtime = "Codex", Mode = "ConfigDirectory", ConfigDirectory = TestLoginPaths.For("codex-a") })).ConfigureAwait(false);
                    AssertStatusCode(HttpStatusCode.Created, adopted, "adopt");
                    RuntimeLogin adoptedLogin = await JsonHelper.DeserializeAsync<RuntimeLogin>(adopted).ConfigureAwait(false);
                    AssertEqual(admin.TenantId, adoptedLogin.TenantId, "adopted into the caller's tenant");
                    AssertStatusCode(HttpStatusCode.BadRequest, await a.PostAsync("/api/v1/runtime-logins/adopt", JsonHelper.ToJsonContent(new { Runtime = "Codex" })).ConfigureAwait(false), "adopt needs a name");
                    HttpResponseMessage imported = await a.PostAsync(path + "/import", JsonHelper.ToJsonContent(new { Source = "CurrentLogin" })).ConfigureAwait(false);
                    AssertStatusCode(HttpStatusCode.OK, imported, "import");
                    AssertTrue(fake.Verifications >= 3, "verify, adopt and import verified");
                }
                finally
                {
                    holder.Restore();
                }
            }));

            cases.Add(CaseAsync("api_key_is_write_only", "The API key goes to the host once, comes back only as a preview, and never appears in a response or request history", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                RuntimeLoginAccessService access = fx.Server.RuntimeLoginAccess ?? throw new InvalidOperationException("runtime login access missing");
                E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlg-key", true).ConfigureAwait(false);
                using HttpClient a = admin.CreateClient(fx.BaseUrl);
                List<string> written = new List<string>();
                RuntimeLoginOperationsSnapshot holder = new RuntimeLoginOperationsSnapshot(access);
                try
                {
                    access.Logins.ApiKeyWriter = (login, key, token) => { lock (written) written.Add(key); return Task.CompletedTask; };
                    RuntimeLogin plain = await CreateAsync(a, new { Name = "subscription", Runtime = "ClaudeCode" }).ConfigureAwait(false);
                    AssertStatusCode(HttpStatusCode.BadRequest, await a.PutAsync("/api/v1/runtime-logins/" + plain.Id + "/api-key", JsonHelper.ToJsonContent(new { apiKey = FakeKey })).ConfigureAwait(false), "only ApiKey logins take a key");

                    HttpResponseMessage created = await a.PostAsync("/api/v1/runtime-logins?trace=rlg-create-key", JsonHelper.ToJsonContent(new { Name = "billing", Runtime = "Codex", Mode = "ApiKey", apiKey = FakeKey })).ConfigureAwait(false);
                    string createdBody = await created.Content.ReadAsStringAsync().ConfigureAwait(false);
                    AssertStatusCode(HttpStatusCode.Created, created, "create with key");
                    AssertFalse(createdBody.Contains(FakeKey, StringComparison.Ordinal), "create response never carries the key");
                    RuntimeLogin billing = JsonHelper.Deserialize<RuntimeLogin>(createdBody);
                    AssertTrue(billing.HasApiKey, "HasApiKey");
                    AssertEqual("7Q9z", billing.ApiKeyPreview, "four-character preview");

                    string rotated = FakeKey + "-rotated-W8k2";
                    HttpResponseMessage set = await a.PutAsync("/api/v1/runtime-logins/" + billing.Id + "/api-key?trace=rlg-set-key", JsonHelper.ToJsonContent(new { apiKey = rotated })).ConfigureAwait(false);
                    string setBody = await set.Content.ReadAsStringAsync().ConfigureAwait(false);
                    AssertStatusCode(HttpStatusCode.OK, set, "set key");
                    AssertFalse(setBody.Contains(rotated, StringComparison.Ordinal), "api-key response never carries the key");
                    RuntimeLoginApiKeyResult preview = JsonHelper.Deserialize<RuntimeLoginApiKeyResult>(setBody);
                    AssertEqual("W8k2", preview.ApiKeyPreview, "rotated preview");
                    AssertTrue(preview.HasApiKey, "still has a key");
                    AssertStatusCode(HttpStatusCode.BadRequest, await a.PutAsync("/api/v1/runtime-logins/" + billing.Id + "/api-key", JsonHelper.ToJsonContent(new { apiKey = "" })).ConfigureAwait(false), "empty key");
                    lock (written) AssertEqual(2, written.Count, "the key reached the host twice");

                    string got = await (await a.GetAsync("/api/v1/runtime-logins/" + billing.Id).ConfigureAwait(false)).Content.ReadAsStringAsync().ConfigureAwait(false);
                    AssertFalse(got.Contains(FakeKey, StringComparison.Ordinal), "get never carries the key");
                    string listed = await (await a.GetAsync("/api/v1/runtime-logins").ConfigureAwait(false)).Content.ReadAsStringAsync().ConfigureAwait(false);
                    AssertFalse(listed.Contains(FakeKey, StringComparison.Ordinal), "list never carries the key");

                    await AssertHistoryHasNoKeyAsync(fx, "/api/v1/runtime-logins/" + billing.Id + "/api-key", "rlg-set-key", new[] { FakeKey, rotated }).ConfigureAwait(false);
                    await AssertHistoryHasNoKeyAsync(fx, "/api/v1/runtime-logins", "rlg-create-key", new[] { FakeKey }).ConfigureAwait(false);
                }
                finally
                {
                    holder.Restore();
                }
            }));

            cases.Add(CaseAsync("drain_usage_and_health", "Drain stops new missions and reports running ones; usage reads empty; health warns about signed-out logins without failing", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                RuntimeLoginAccessService access = fx.Server.RuntimeLoginAccess ?? throw new InvalidOperationException("runtime login access missing");
                E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlg-drain", true).ConfigureAwait(false);
                using HttpClient a = admin.CreateClient(fx.BaseUrl);
                RuntimeLogin login = await CreateAsync(a, new { Name = "drained", Runtime = "ClaudeCode", ConfigDirectory = TestLoginPaths.For("drained") }).ConfigureAwait(false);

                HttpResponseMessage drained = await a.PostAsync("/api/v1/runtime-logins/" + login.Id + "/drain", null).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.OK, drained, "drain");
                RuntimeLoginDrainResult drain = await JsonHelper.DeserializeAsync<RuntimeLoginDrainResult>(drained).ConfigureAwait(false);
                AssertFalse(drain.Active, "inactive after drain");
                AssertTrue(drain.Idle, "nothing running");
                AssertFalse((await GetAsync<RuntimeLogin>(a, "/api/v1/runtime-logins/" + login.Id).ConfigureAwait(false)).Active, "stored inactive");
                AssertTrue((await JsonHelper.DeserializeAsync<RuntimeLogin>(await a.PutAsync("/api/v1/runtime-logins/" + login.Id, JsonHelper.ToJsonContent(new { Active = true })).ConfigureAwait(false)).ConfigureAwait(false)).Active, "reactivated");

                RuntimeLoginUsage usage = await GetAsync<RuntimeLoginUsage>(a, "/api/v1/runtime-logins/" + login.Id + "/usage").ConfigureAwait(false);
                AssertEqual(login.Id, usage.LoginId, "usage login");
                AssertEqual(0, usage.Snapshots.Count, "nothing captured");

                HttpResponseMessage bound = await a.PostAsync("/api/v1/captains", JsonHelper.ToJsonContent(new { Name = "drained-captain", Runtime = "ClaudeCode", LoginId = login.Id })).ConfigureAwait(false);
                AssertTrue(bound.IsSuccessStatusCode, "bind a captain: " + await bound.Content.ReadAsStringAsync().ConfigureAwait(false));
                AssertEqual(1, (await GetAsync<RuntimeLoginUsage>(a, "/api/v1/runtime-logins/" + login.Id + "/usage").ConfigureAwait(false)).CaptainIds.Count, "the tenant admin sees the bound captain");
                E2ETenantUser member = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlg-drain-u", false, admin.TenantId).ConfigureAwait(false);
                using (HttpClient m = member.CreateClient(fx.BaseUrl))
                    AssertEqual(0, (await GetAsync<RuntimeLoginUsage>(m, "/api/v1/runtime-logins/" + login.Id + "/usage").ConfigureAwait(false)).CaptainIds.Count, "ML-13.7: a regular user sees only their own captains, as on the captains route");

                await access.Logins.RecordObservationAsync(null, login.Id, new RuntimeLoginObservation { Status = RuntimeLoginStatusEnum.SignedOut, StatusDetail = "sign in again" }).ConfigureAwait(false);
                HttpResponseMessage health = await fx.UnauthClient.GetAsync("/api/v1/status/health").ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.OK, health, "health stays 200");
                string healthBody = await health.Content.ReadAsStringAsync().ConfigureAwait(false);
                AssertContains("\"healthy\"", healthBody, "server stays healthy");
                AssertContains("Warning", healthBody, "login warning");
                AssertFalse(healthBody.Contains("drained", StringComparison.Ordinal), "health never names a login");

                RuntimeLoginHealth expiring = RuntimeLoginAccessService.BuildHealth(new[]
                {
                    new RuntimeLogin { Name = "soon", Status = RuntimeLoginStatusEnum.SignedIn, LoginExpiresUtc = DateTime.UtcNow.AddDays(1) },
                    new RuntimeLogin { Name = "later", Status = RuntimeLoginStatusEnum.SignedIn, LoginExpiresUtc = DateTime.UtcNow.AddDays(60) },
                    new RuntimeLogin { Name = "off", Status = RuntimeLoginStatusEnum.SignedOut, Active = false }
                }, 7, DateTime.UtcNow);
                AssertEqual(1, expiring.Expiring, "one login expires within the window");
                AssertEqual(0, expiring.SignedOut, "inactive logins are not counted");
                AssertEqual("Warning", expiring.Status, "expiring is a warning");
                AssertEqual("Ok", RuntimeLoginAccessService.BuildHealth(new RuntimeLogin[0], 7, DateTime.UtcNow).Status, "no logins is Ok");
            }));

            cases.Add(CaseAsync("captain_selection_preview_and_target_validation", "The mission-less preview answers for a target, rejects invalid or foreign targets, and mission create rejects an invalid target", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlg-preview", true).ConfigureAwait(false);
                E2ETenantUser other = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlg-preview-b", true).ConfigureAwait(false);
                using HttpClient a = admin.CreateClient(fx.BaseUrl);
                using HttpClient b = other.CreateClient(fx.BaseUrl);
                RuntimeLogin login = await CreateAsync(a, new { Name = "preview", Runtime = "ClaudeCode", ConfigDirectory = TestLoginPaths.For("preview") }).ConfigureAwait(false);

                HttpResponseMessage previewed = await a.PostAsync("/api/v1/captain-selection/preview", JsonHelper.ToJsonContent(new { Target = new { Kind = "Runtime", Runtime = "ClaudeCode", Strategy = "MostRemainingAllowance" }, EmployeeName = "Worker" })).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.OK, previewed, "runtime preview");
                CaptainSelectionPreview preview = await JsonHelper.DeserializeAsync<CaptainSelectionPreview>(previewed).ConfigureAwait(false);
                AssertTrue(preview.IsPreview, "is a preview");
                AssertEqual(String.Empty, preview.MissionId, "no mission");
                AssertEqual(preview.Candidates.TotalRecords, (long)preview.CandidateCount, "CandidateCount counts every candidate");
                AssertTrue(preview.EligibleCount <= preview.CandidateCount, "eligible is a subset");

                // Three captains on one signed-in login: a login preview counts all three as matching now, whatever the page size.
                using (Armada.Core.Database.DatabaseDriver db = await UsageTestData.OpenAsync(fx).ConfigureAwait(false))
                {
                    RuntimeLogin stored = (await db.RuntimeLogins.ReadAsync(login.Id).ConfigureAwait(false))!;
                    stored.Status = RuntimeLoginStatusEnum.SignedIn;
                    await db.RuntimeLogins.UpdateAsync(stored).ConfigureAwait(false);
                }
                List<string> bound = new List<string>();
                for (int i = 0; i < 3; i++)
                {
                    HttpResponseMessage made = await a.PostAsync("/api/v1/captains", JsonHelper.ToJsonContent(new { Name = "preview-captain-" + i + "-" + Guid.NewGuid().ToString("N").Substring(0, 6), Runtime = "ClaudeCode", LoginId = login.Id })).ConfigureAwait(false);
                    AssertTrue(made.IsSuccessStatusCode, "captain " + i + " created: " + await made.Content.ReadAsStringAsync().ConfigureAwait(false));
                    bound.Add((await JsonHelper.DeserializeAsync<Captain>(made).ConfigureAwait(false)).Id);
                }
                HttpResponseMessage counted = await a.PostAsync("/api/v1/captain-selection/preview", JsonHelper.ToJsonContent(new { Target = new { Kind = "Login", LoginId = login.Id }, MaxResults = 1 })).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.OK, counted, "login preview with one row per page");
                CaptainSelectionPreview matches = await JsonHelper.DeserializeAsync<CaptainSelectionPreview>(counted).ConfigureAwait(false);
                AssertEqual(1, matches.Candidates.Objects.Count, "one row on the page (" + matches.ReasonCode + ")");
                AssertEqual(3, matches.CandidateCount, "every captain on the login is a candidate: " + matches.ReasonCode);
                AssertEqual(3, matches.EligibleCount, "all three match now, not just the pick and the runner-up");
                foreach (string id in bound) await a.DeleteAsync("/api/v1/captains/" + id).ConfigureAwait(false);

                AssertStatusCode(HttpStatusCode.OK, await a.PostAsync("/api/v1/captain-selection/preview", null).ConfigureAwait(false), "no target previews general routing");
                AssertStatusCode(HttpStatusCode.OK, await a.PostAsync("/api/v1/captain-selection/preview", JsonHelper.ToJsonContent(new { Target = new { Kind = "Login", LoginId = login.Id } })).ConfigureAwait(false), "login preview");
                AssertStatusCode(HttpStatusCode.BadRequest, await a.PostAsync("/api/v1/captain-selection/preview", JsonHelper.ToJsonContent(new { Target = new { Kind = "Login" } })).ConfigureAwait(false), "login target without a login");
                AssertStatusCode(HttpStatusCode.NotFound, await b.PostAsync("/api/v1/captain-selection/preview", JsonHelper.ToJsonContent(new { Target = new { Kind = "Login", LoginId = login.Id } })).ConfigureAwait(false), "another tenant's login");
                AssertStatusCode(HttpStatusCode.Unauthorized, await fx.UnauthClient.PostAsync("/api/v1/captain-selection/preview", null).ConfigureAwait(false), "anonymous");

                AssertStatusCode(HttpStatusCode.BadRequest, await a.PostAsync("/api/v1/missions", JsonHelper.ToJsonContent(new { Title = "invalid target", Description = "x", CaptainTarget = new { Kind = "Runtime" } })).ConfigureAwait(false), "mission with an invalid target");
                AssertStatusCode(HttpStatusCode.BadRequest, await a.PostAsync("/api/v1/voyages", JsonHelper.ToJsonContent(new { Title = "invalid voyage target", CaptainTarget = new { Kind = "Captain" }, Missions = new[] { new { Title = "m", Description = "d" } } })).ConfigureAwait(false), "voyage with an invalid default target");
                AssertStatusCode(HttpStatusCode.BadRequest, await a.PostAsync("/api/v1/pipelines", JsonHelper.ToJsonContent(new { Name = "rlg-bad-stage-target", Stages = new[] { new { Order = 1, EmployeeName = "Worker", CaptainTarget = new { Kind = "Login" } } } })).ConfigureAwait(false), "pipeline with an invalid stage target");
            }));

            cases.Add(CaseAsync("employee_selection_strategy_can_be_cleared", "An employee's SelectionStrategy is kept when omitted, set when sent, and cleared by an explicit null", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlg-employee", true).ConfigureAwait(false);
                using HttpClient a = admin.CreateClient(fx.BaseUrl);
                string name = "RlgEmployee" + Guid.NewGuid().ToString("N").Substring(0, 6);
                AssertStatusCode(HttpStatusCode.Created, await a.PostAsync("/api/v1/employees", JsonHelper.ToJsonContent(new { Name = name, Description = "d", PromptTemplateName = "employee.worker" })).ConfigureAwait(false), "create employee");
                Employee set = await JsonHelper.DeserializeAsync<Employee>(await a.PutAsync(await EmployeeStore.PathOfAsync(a, name).ConfigureAwait(false), JsonHelper.ToJsonContent(new { SelectionStrategy = "MostRemainingAllowance" })).ConfigureAwait(false)).ConfigureAwait(false);
                AssertEqual((CaptainSelectionStrategyEnum?)CaptainSelectionStrategyEnum.MostRemainingAllowance, set.SelectionStrategy, "set");
                Employee kept = await JsonHelper.DeserializeAsync<Employee>(await a.PutAsync(await EmployeeStore.PathOfAsync(a, name).ConfigureAwait(false), JsonHelper.ToJsonContent(new { Description = "kept" })).ConfigureAwait(false)).ConfigureAwait(false);
                AssertEqual((CaptainSelectionStrategyEnum?)CaptainSelectionStrategyEnum.MostRemainingAllowance, kept.SelectionStrategy, "omitted keeps it");
                Employee cleared = await JsonHelper.DeserializeAsync<Employee>(await a.PutAsync(await EmployeeStore.PathOfAsync(a, name).ConfigureAwait(false), new StringContent("{\"SelectionStrategy\":null}", Encoding.UTF8, "application/json")).ConfigureAwait(false)).ConfigureAwait(false);
                AssertNull(cleared.SelectionStrategy, "explicit null clears it");
            }));

            cases.Add(CaseAsync("mcp_tools_and_tenant_scope", "MCP runtime login tools and enumerate runtime_logins follow the REST rules and stay tenant scoped", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                RuntimeLoginAccessService access = fx.Server.RuntimeLoginAccess ?? throw new InvalidOperationException("runtime login access missing");
                E2ETenantUser adminA = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlg-mcp-a", true).ConfigureAwait(false);
                E2ETenantUser adminB = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlg-mcp-b", true).ConfigureAwait(false);
                RuntimeLoginOperationsSnapshot holder = new RuntimeLoginOperationsSnapshot(access);
                try
                {
                    access.Operations = null;
                    using McpToolClient a = Mcp(fx, adminA);
                    using McpToolClient b = Mcp(fx, adminB);
                    await a.InitializeAsync().ConfigureAwait(false);
                    await b.InitializeAsync().ConfigureAwait(false);

                    RuntimeLogin created = await OkAsync<RuntimeLogin>(a, "create_runtime_login", new { name = "mcp-personal", runtime = "ClaudeCode", configDirectory = TestLoginPaths.For("mcp-personal") }).ConfigureAwait(false);
                    AssertEqual(adminA.TenantId, created.TenantId, "tenant");
                    RuntimeLogin got = await OkAsync<RuntimeLogin>(a, "get_runtime_login", new { loginId = created.Id }).ConfigureAwait(false);
                    AssertEqual("mcp-personal", got.Name, "get");
                    RuntimeLogin updated = await OkAsync<RuntimeLogin>(a, "update_runtime_login", new { loginId = created.Id, notes = "via MCP" }).ConfigureAwait(false);
                    AssertEqual("via MCP", updated.Notes, "update");
                    await ErrorAsync(a, "create_runtime_login", new { name = "mcp-personal", runtime = "ClaudeCode" }, McpToolErrorCodeEnum.Conflict).ConfigureAwait(false);
                    await ErrorAsync(a, "verify_runtime_login", new { loginId = created.Id }, McpToolErrorCodeEnum.Unavailable).ConfigureAwait(false);
                    await ErrorAsync(a, "discover_runtime_logins", new { }, McpToolErrorCodeEnum.Unavailable).ConfigureAwait(false);
                    await ErrorAsync(b, "get_runtime_login", new { loginId = created.Id }, McpToolErrorCodeEnum.NotFound).ConfigureAwait(false);
                    await ErrorAsync(b, "update_runtime_login", new { loginId = created.Id, notes = "x" }, McpToolErrorCodeEnum.NotFound).ConfigureAwait(false);
                    await ErrorAsync(b, "delete_runtime_login", new { loginId = created.Id }, McpToolErrorCodeEnum.NotFound).ConfigureAwait(false);
                    await ErrorAsync(b, "verify_runtime_login", new { loginId = created.Id }, McpToolErrorCodeEnum.NotFound).ConfigureAwait(false);
                    await ErrorAsync(b, "get_runtime_login_sign_in", new { loginId = created.Id }, McpToolErrorCodeEnum.NotFound).ConfigureAwait(false);
                    await ErrorAsync(b, "open_runtime_login_terminal", new { loginId = created.Id }, McpToolErrorCodeEnum.NotFound).ConfigureAwait(false);

                    McpToolCallResult listA = await a.CallToolResultAsync("enumerate", JsonHelper.Serialize(new { entityType = "runtime_logins", maxResults = 10 })).ConfigureAwait(false);
                    AssertContains(created.Id, listA.Text, "enumerate lists the login");
                    AssertFalse(listA.Text.Contains("via MCP", StringComparison.Ordinal), "notes excluded by default");
                    AssertContains("NotesLength", listA.Text, "notes length hint");
                    McpToolCallResult withNotes = await a.CallToolResultAsync("enumerate", JsonHelper.Serialize(new { entityType = "runtime_logins", includeNotes = true, runtime = "ClaudeCode" })).ConfigureAwait(false);
                    AssertContains("via MCP", withNotes.Text, "includeNotes");
                    McpToolCallResult listB = await b.CallToolResultAsync("enumerate", JsonHelper.Serialize(new { entityType = "runtime_logins", maxResults = 10 })).ConfigureAwait(false);
                    AssertFalse(listB.Text.Contains(created.Id, StringComparison.Ordinal), "tenant B does not see tenant A's login");

                    McpToolCallResult preview = await a.CallToolResultAsync("preview_captain_selection", JsonHelper.Serialize(new { target = new { kind = "Runtime", runtime = "Codex" }, employee = "Judge" })).ConfigureAwait(false);
                    AssertFalse(preview.IsError, "preview without a mission: " + preview.Text);
                    AssertContains("IsPreview", preview.Text, "a preview body");
                    await ErrorAsync(a, "preview_captain_selection", new { target = new { kind = "Login" } }, McpToolErrorCodeEnum.InvalidArgument).ConfigureAwait(false);

                    access.Operations = new FakeRuntimeLoginOperations(access.Logins);
                    RuntimeLogin verified = await OkAsync<RuntimeLogin>(a, "verify_runtime_login", new { loginId = created.Id }).ConfigureAwait(false);
                    AssertEqual(RuntimeLoginStatusEnum.SignedIn, verified.Status, "verified over MCP");
                    RuntimeLoginDiscoveryResult discovered = await OkAsync<RuntimeLoginDiscoveryResult>(a, "discover_runtime_logins", new { }).ConfigureAwait(false);
                    AssertEqual(1, discovered.Candidates.Count, "discovered");
                    RuntimeLoginSignIn signIn = await OkAsync<RuntimeLoginSignIn>(a, "get_runtime_login_sign_in", new { loginId = created.Id }).ConfigureAwait(false);
                    AssertEqual(created.Id, signIn.LoginId, "sign-in");
                    await ErrorAsync(a, "open_runtime_login_terminal", new { loginId = created.Id }, McpToolErrorCodeEnum.Conflict).ConfigureAwait(false);

                    RuntimeLoginDeleteResult deleted = await OkAsync<RuntimeLoginDeleteResult>(a, "delete_runtime_login", new { loginId = created.Id }).ConfigureAwait(false);
                    AssertEqual(created.Id, deleted.LoginId, "deleted");
                    await ErrorAsync(a, "get_runtime_login", new { loginId = created.Id }, McpToolErrorCodeEnum.NotFound).ConfigureAwait(false);
                }
                finally
                {
                    holder.Restore();
                }
            }));

            cases.Add(CaseAsync("list_include_usage", "includeUsage adds each login's compact usage summary on REST list, enumerate and MCP enumerate; without it rows carry no Usage", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlg-usage-a", true).ConfigureAwait(false);
                using HttpClient a = admin.CreateClient(fx.BaseUrl);
                string directory = TestLoginPaths.For("usage-" + Guid.NewGuid().ToString("N"));
                RuntimeLogin login = await CreateAsync(a, new { Name = "usage-personal", Runtime = "ClaudeCode", ConfigDirectory = directory }).ConfigureAwait(false);
                HttpResponseMessage captain = await a.PostAsync("/api/v1/captains", JsonHelper.ToJsonContent(new { Name = "usage-captain", Runtime = "ClaudeCode", LoginId = login.Id })).ConfigureAwait(false);
                AssertTrue(captain.IsSuccessStatusCode, "bind a captain: " + await captain.Content.ReadAsStringAsync().ConfigureAwait(false));

                HttpResponseMessage plain = await a.GetAsync("/api/v1/runtime-logins?name=usage-personal").ConfigureAwait(false);
                string plainText = await plain.Content.ReadAsStringAsync().ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.OK, plain, plainText);
                AssertFalse(plainText.Contains("\"Usage\"", StringComparison.OrdinalIgnoreCase), "no Usage unless asked: " + plainText);

                EnumerationResult<RuntimeLogin> withUsage = await GetAsync<EnumerationResult<RuntimeLogin>>(a, "/api/v1/runtime-logins?name=usage-personal&includeUsage=true").ConfigureAwait(false);
                RuntimeLogin row = withUsage.Objects.Single();
                AssertNotNull(row.Usage, "Usage attached");
                AssertEqual(UsageSelectionBandEnum.Unknown, row.Usage!.Band, "no capture yet is Unknown");
                AssertEqual(0, row.Usage.SnapshotCount, "nothing captured");
                AssertTrue(row.Usage.Stale, "no observation is stale");
                AssertNull(row.Usage.FiveHourUsedPercent, "no five-hour window yet");
                AssertStatusCode(HttpStatusCode.BadRequest, await a.GetAsync("/api/v1/runtime-logins?includeUsage=maybe").ConfigureAwait(false), "includeUsage must be a boolean");

                HttpResponseMessage enumerated = await a.PostAsync("/api/v1/runtime-logins/enumerate", JsonHelper.ToJsonContent(new { Name = "usage-personal", IncludeUsage = true })).ConfigureAwait(false);
                EnumerationResult<RuntimeLogin> body = await JsonHelper.DeserializeAsync<EnumerationResult<RuntimeLogin>>(enumerated).ConfigureAwait(false);
                AssertNotNull(body.Objects.Single().Usage, "enumerate body flag");

                using McpToolClient mcp = Mcp(fx, admin);
                await mcp.InitializeAsync().ConfigureAwait(false);
                McpToolCallResult without = await mcp.CallToolResultAsync("enumerate", JsonHelper.Serialize(new { entityType = "runtime_logins", name = "usage-personal" })).ConfigureAwait(false);
                AssertFalse(without.Text.Contains("SnapshotCount", StringComparison.OrdinalIgnoreCase), "MCP rows have no usage by default");
                McpToolCallResult with = await mcp.CallToolResultAsync("enumerate", JsonHelper.Serialize(new { entityType = "runtime_logins", name = "usage-personal", includeUsage = true })).ConfigureAwait(false);
                AssertContains("SnapshotCount", with.Text, "MCP includeUsage");
                AssertContains("Unknown", with.Text, "MCP band");
            }));

            cases.Add(CaseAsync("list_sorts_by_usage_and_expiry_and_names_hosts", "sortBy Usage and LoginExpiresUtc order the whole match in both directions with unknowns last and stable pages, on REST and MCP; rows and captain summaries carry HostName (UX1-23, UX1-T24)", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlg-sort-a", true).ConfigureAwait(false);
                using HttpClient a = admin.CreateClient(fx.BaseUrl);
                using DatabaseDriver db = await UsageTestData.OpenAsync(fx).ConfigureAwait(false);
                string tag = Guid.NewGuid().ToString("N").Substring(0, 6);
                DateTime now = DateTime.UtcNow;

                // Binding window used: heavy 80 (five-hour), weekly 55 (weekly wins over five-hour 10), light 20, idle none.
                RuntimeLogin heavy = await CreateAsync(a, new { Name = "sort-heavy-" + tag, Runtime = "ClaudeCode", ConfigDirectory = TestLoginPaths.For("sort-heavy-" + tag) }).ConfigureAwait(false);
                RuntimeLogin weekly = await CreateAsync(a, new { Name = "sort-weekly-" + tag, Runtime = "ClaudeCode", ConfigDirectory = TestLoginPaths.For("sort-weekly-" + tag) }).ConfigureAwait(false);
                RuntimeLogin light = await CreateAsync(a, new { Name = "sort-light-" + tag, Runtime = "ClaudeCode", ConfigDirectory = TestLoginPaths.For("sort-light-" + tag) }).ConfigureAwait(false);
                RuntimeLogin idle = await CreateAsync(a, new { Name = "sort-idle-" + tag, Runtime = "ClaudeCode", ConfigDirectory = TestLoginPaths.For("sort-idle-" + tag) }).ConfigureAwait(false);
                Dictionary<RuntimeLogin, List<UsageWindow>?> windows = new Dictionary<RuntimeLogin, List<UsageWindow>?>
                {
                    [heavy] = new List<UsageWindow> { new UsageWindow { Name = "five_hour", UsedPercent = 80 }, new UsageWindow { Name = "seven_day", UsedPercent = 30 } },
                    [weekly] = new List<UsageWindow> { new UsageWindow { Name = "five_hour", UsedPercent = 10 }, new UsageWindow { Name = "seven_day", UsedPercent = 55 } },
                    [light] = new List<UsageWindow> { new UsageWindow { Name = "five_hour", UsedPercent = 20 } },
                    [idle] = null
                };
                foreach (KeyValuePair<RuntimeLogin, List<UsageWindow>?> entry in windows)
                {
                    HttpResponseMessage bound = await a.PostAsync("/api/v1/captains", JsonHelper.ToJsonContent(new { Name = entry.Key.Name + "-captain", Runtime = "ClaudeCode", LoginId = entry.Key.Id })).ConfigureAwait(false);
                    string boundText = await bound.Content.ReadAsStringAsync().ConfigureAwait(false);
                    AssertTrue(bound.IsSuccessStatusCode, "bind a captain: " + boundText);
                    Captain captain = JsonHelper.Deserialize<Captain>(boundText);
                    AssertEqual("Admiral", (await GetAsync<Captain>(a, "/api/v1/captains/" + captain.Id).ConfigureAwait(false)).Login?.HostName, "captain Login summary names the Admiral host");
                    if (entry.Value == null) continue;
                    UsageSnapshot snapshot = new UsageSnapshot { TenantId = admin.TenantId, HostId = "admiral", AccountKey = "sort-" + entry.Key.Id, LoginId = entry.Key.Id, Provider = "anthropic", CapturedUtc = now, ReceivedUtc = now, Status = UsageSnapshotStatusEnum.Ok, WindowsJson = UsageWindowsJson.Serialize(entry.Value) };
                    UsageLatestState state = new UsageLatestState { TenantId = admin.TenantId, HostId = "admiral", Runtime = snapshot.Runtime, AccountKey = snapshot.AccountKey, Provider = "anthropic", LastGoodSnapshotId = snapshot.Id, LastGoodCapturedUtc = now, LastGoodWindowsJson = snapshot.WindowsJson };
                    await db.UsageSnapshots.CreateWithLatestStateAsync(snapshot, new List<string> { captain.Id }, state).ConfigureAwait(false);
                }

                EnumerationResult<RuntimeLogin> mostUsed = await GetAsync<EnumerationResult<RuntimeLogin>>(a, "/api/v1/runtime-logins?name=" + tag + "&sortBy=Usage&includeUsage=true").ConfigureAwait(false);
                AssertEqual(String.Join(",", heavy.Name, weekly.Name, light.Name, idle.Name), String.Join(",", mostUsed.Objects.Select(l => l.Name)), "descending: most used first, unknown usage last");
                AssertEqual(80.0, mostUsed.Objects[0].Usage?.FiveHourUsedPercent, "usage attached");
                EnumerationResult<RuntimeLogin> leastUsed = await GetAsync<EnumerationResult<RuntimeLogin>>(a, "/api/v1/runtime-logins?name=" + tag + "&sortBy=usage&order=CreatedAscending").ConfigureAwait(false);
                AssertEqual(String.Join(",", light.Name, weekly.Name, heavy.Name, idle.Name), String.Join(",", leastUsed.Objects.Select(l => l.Name)), "ascending: least used first, unknown usage still last");
                AssertTrue(leastUsed.Objects.All(l => l.Usage == null), "no Usage on rows unless includeUsage");
                AssertEqual(4L, leastUsed.TotalRecords, "total is the whole match");
                List<string> walked = new List<string>();
                for (int pageNumber = 1; pageNumber <= 4; pageNumber++)
                {
                    EnumerationResult<RuntimeLogin> page = await GetAsync<EnumerationResult<RuntimeLogin>>(a, "/api/v1/runtime-logins?name=" + tag + "&sortBy=Usage&order=CreatedAscending&maxResults=1&skip=" + (pageNumber - 1)).ConfigureAwait(false);
                    AssertEqual(4, PageCount.Of(page), "four one-row pages");
                    walked.AddRange(page.Objects.Select(l => l.Name));
                }
                AssertEqual(String.Join(",", leastUsed.Objects.Select(l => l.Name)), String.Join(",", walked), "pages walk the same order without overlap");
                HttpResponseMessage enumerated = await a.PostAsync("/api/v1/runtime-logins/enumerate", JsonHelper.ToJsonContent(new { Name = tag, SortBy = "Usage", MaxResults = 2 })).ConfigureAwait(false);
                EnumerationResult<RuntimeLogin> enumeratedBody = await JsonHelper.DeserializeAsync<EnumerationResult<RuntimeLogin>>(enumerated).ConfigureAwait(false);
                AssertEqual(String.Join(",", heavy.Name, weekly.Name), String.Join(",", enumeratedBody.Objects.Select(l => l.Name)), "enumerate body SortBy Usage");
                AssertStatusCode(HttpStatusCode.BadRequest, await a.GetAsync("/api/v1/runtime-logins?sortBy=Popularity").ConfigureAwait(false), "unknown sort key");

                RuntimeLogin soonRow = (await db.RuntimeLogins.ReadAsync(light.Id).ConfigureAwait(false))!;
                soonRow.LoginExpiresUtc = now.AddDays(2);
                await db.RuntimeLogins.UpdateAsync(soonRow).ConfigureAwait(false);
                RuntimeLogin laterRow = (await db.RuntimeLogins.ReadAsync(heavy.Id).ConfigureAwait(false))!;
                laterRow.LoginExpiresUtc = now.AddDays(20);
                await db.RuntimeLogins.UpdateAsync(laterRow).ConfigureAwait(false);
                EnumerationResult<RuntimeLogin> expirySoonest = await GetAsync<EnumerationResult<RuntimeLogin>>(a, "/api/v1/runtime-logins?name=" + tag + "&sortBy=LoginExpiresUtc&order=CreatedAscending").ConfigureAwait(false);
                AssertEqual(light.Name, expirySoonest.Objects[0].Name, "soonest expiry first");
                AssertEqual(heavy.Name, expirySoonest.Objects[1].Name, "then the later expiry");
                AssertTrue(expirySoonest.Objects.Skip(2).All(l => l.LoginExpiresUtc == null), "unknown expiry last ascending");
                EnumerationResult<RuntimeLogin> expiryLatest = await GetAsync<EnumerationResult<RuntimeLogin>>(a, "/api/v1/runtime-logins?name=" + tag + "&sortBy=LoginExpiresUtc").ConfigureAwait(false);
                AssertEqual(heavy.Name, expiryLatest.Objects[0].Name, "latest expiry first descending");
                AssertTrue(expiryLatest.Objects.Skip(2).All(l => l.LoginExpiresUtc == null), "unknown expiry last descending");

                Harbor harbor = await db.Harbors.CreateAsync(new Harbor { TenantId = admin.TenantId, Name = "studio-mac-" + tag }).ConfigureAwait(false);
                RuntimeLogin onHarbor = await db.RuntimeLogins.CreateAsync(new RuntimeLogin { TenantId = admin.TenantId, Name = "sort-harbor-" + tag, Runtime = AgentRuntimeEnum.Codex, HarborId = harbor.Id, ConfigDirectory = TestLoginPaths.For("sort-harbor-" + tag) }).ConfigureAwait(false);
                AssertEqual(harbor.Name, (await GetAsync<RuntimeLogin>(a, "/api/v1/runtime-logins/" + onHarbor.Id).ConfigureAwait(false)).HostName, "get names the Harbor");
                EnumerationResult<RuntimeLogin> named = await GetAsync<EnumerationResult<RuntimeLogin>>(a, "/api/v1/runtime-logins?name=" + tag + "&maxResults=100").ConfigureAwait(false);
                AssertEqual(harbor.Name, named.Objects.Single(l => l.Id == onHarbor.Id).HostName, "list names the Harbor");
                AssertTrue(named.Objects.Where(l => l.HarborId == null).All(l => l.HostName == "Admiral"), "Admiral-host rows say Admiral");
                AssertEqual("Admiral", (await GetAsync<RuntimeLogin>(a, "/api/v1/runtime-logins/" + idle.Id).ConfigureAwait(false)).HostName, "get on the Admiral host");

                using McpToolClient mcp = Mcp(fx, admin);
                await mcp.InitializeAsync().ConfigureAwait(false);
                McpToolCallResult byUsage = await mcp.CallToolResultAsync("enumerate", JsonHelper.Serialize(new { entityType = "runtime_logins", name = tag, runtime = "ClaudeCode", sortBy = "Usage", order = "CreatedAscending" })).ConfigureAwait(false);
                AssertFalse(byUsage.IsError, byUsage.Text);
                EnumerationResult<RuntimeLogin> mcpRows = JsonHelper.Deserialize<EnumerationResult<RuntimeLogin>>(byUsage.Text);
                AssertEqual(String.Join(",", light.Name, weekly.Name, heavy.Name, idle.Name), String.Join(",", mcpRows.Objects.Select(l => l.Name)), "MCP sortBy Usage");
                AssertTrue(mcpRows.Objects.All(l => l.HostName == "Admiral"), "MCP rows carry HostName");
                RuntimeLogin mcpHarbor = await OkAsync<RuntimeLogin>(mcp, "get_runtime_login", new { loginId = onHarbor.Id }).ConfigureAwait(false);
                AssertEqual(harbor.Name, mcpHarbor.HostName, "MCP get names the Harbor");
            }));

            cases.Add(CaseAsync("summary_route_aggregates_every_login", "GET runtime-logins/summary counts by status, runtime and host, lists attention most urgent first and the active login closest to each limit, filters like the list, stays tenant scoped, and matches MCP and the SDK (UX2-21)", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlg-summary-a", true).ConfigureAwait(false);
                E2ETenantUser viewer = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlg-summary-u", false, admin.TenantId).ConfigureAwait(false);
                E2ETenantUser other = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlg-summary-b", true).ConfigureAwait(false);
                using HttpClient a = admin.CreateClient(fx.BaseUrl);
                using HttpClient u = viewer.CreateClient(fx.BaseUrl);
                using HttpClient b = other.CreateClient(fx.BaseUrl);
                using DatabaseDriver db = await UsageTestData.OpenAsync(fx).ConfigureAwait(false);
                string tag = Guid.NewGuid().ToString("N").Substring(0, 6);
                DateTime now = DateTime.UtcNow;

                RuntimeLogin light = await CreateAsync(a, new { Name = "sum-light-" + tag, Runtime = "ClaudeCode", ConfigDirectory = TestLoginPaths.For("sum-light-" + tag) }).ConfigureAwait(false);
                RuntimeLogin heavy = await CreateAsync(a, new { Name = "sum-heavy-" + tag, Runtime = "ClaudeCode", ConfigDirectory = TestLoginPaths.For("sum-heavy-" + tag) }).ConfigureAwait(false);
                RuntimeLogin drained = await CreateAsync(a, new { Name = "sum-drained-" + tag, Runtime = "ClaudeCode", ConfigDirectory = TestLoginPaths.For("sum-drained-" + tag) }).ConfigureAwait(false);
                RuntimeLogin signedOut = await CreateAsync(a, new { Name = "sum-out-" + tag, Runtime = "Codex", ConfigDirectory = TestLoginPaths.For("sum-out-" + tag) }).ConfigureAwait(false);
                RuntimeLogin expiring = await CreateAsync(a, new { Name = "sum-soon-" + tag, Runtime = "Codex", ConfigDirectory = TestLoginPaths.For("sum-soon-" + tag) }).ConfigureAwait(false);
                await CreateAsync(b, new { Name = "sum-foreign-" + tag, Runtime = "ClaudeCode", ConfigDirectory = TestLoginPaths.For("sum-foreign-" + tag) }).ConfigureAwait(false);

                Dictionary<RuntimeLogin, List<UsageWindow>> windows = new Dictionary<RuntimeLogin, List<UsageWindow>>
                {
                    [light] = new List<UsageWindow> { new UsageWindow { Name = "five_hour", UsedPercent = 10 }, new UsageWindow { Name = "seven_day", UsedPercent = 70, ResetsUtc = now.AddDays(3) } },
                    [heavy] = new List<UsageWindow> { new UsageWindow { Name = "five_hour", UsedPercent = 85 }, new UsageWindow { Name = "seven_day", UsedPercent = 20 } },
                    [drained] = new List<UsageWindow> { new UsageWindow { Name = "five_hour", UsedPercent = 99 }, new UsageWindow { Name = "seven_day", UsedPercent = 99 } }
                };
                foreach (KeyValuePair<RuntimeLogin, List<UsageWindow>> entry in windows)
                {
                    HttpResponseMessage bound = await a.PostAsync("/api/v1/captains", JsonHelper.ToJsonContent(new { Name = entry.Key.Name + "-captain", Runtime = "ClaudeCode", LoginId = entry.Key.Id })).ConfigureAwait(false);
                    string boundText = await bound.Content.ReadAsStringAsync().ConfigureAwait(false);
                    AssertTrue(bound.IsSuccessStatusCode, "bind a captain: " + boundText);
                    Captain captain = JsonHelper.Deserialize<Captain>(boundText);
                    UsageSnapshot snapshot = new UsageSnapshot { TenantId = admin.TenantId, HostId = "admiral", AccountKey = "sum-" + entry.Key.Id, LoginId = entry.Key.Id, Provider = "anthropic", CapturedUtc = now, ReceivedUtc = now, Status = UsageSnapshotStatusEnum.Ok, WindowsJson = UsageWindowsJson.Serialize(entry.Value) };
                    UsageLatestState state = new UsageLatestState { TenantId = admin.TenantId, HostId = "admiral", Runtime = snapshot.Runtime, AccountKey = snapshot.AccountKey, Provider = "anthropic", LastGoodSnapshotId = snapshot.Id, LastGoodCapturedUtc = now, LastGoodWindowsJson = snapshot.WindowsJson };
                    await db.UsageSnapshots.CreateWithLatestStateAsync(snapshot, new List<string> { captain.Id }, state).ConfigureAwait(false);
                }

                foreach (RuntimeLogin signedIn in new[] { light, heavy, drained })
                {
                    RuntimeLogin row = (await db.RuntimeLogins.ReadAsync(signedIn.Id).ConfigureAwait(false))!;
                    row.Status = RuntimeLoginStatusEnum.SignedIn;
                    row.AccountEmail = row.Name + "@example.com";
                    await db.RuntimeLogins.UpdateAsync(row).ConfigureAwait(false);
                }
                RuntimeLogin outRow = (await db.RuntimeLogins.ReadAsync(signedOut.Id).ConfigureAwait(false))!;
                outRow.Status = RuntimeLoginStatusEnum.SignedOut;
                await db.RuntimeLogins.UpdateAsync(outRow).ConfigureAwait(false);
                RuntimeLogin soonRow = (await db.RuntimeLogins.ReadAsync(expiring.Id).ConfigureAwait(false))!;
                soonRow.Status = RuntimeLoginStatusEnum.SignedIn;
                soonRow.LoginExpiresUtc = now.AddDays(1);
                await db.RuntimeLogins.UpdateAsync(soonRow).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.OK, await a.PostAsync("/api/v1/runtime-logins/" + drained.Id + "/drain", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false), "drain");

                RuntimeLoginOverview summary = await GetAsync<RuntimeLoginOverview>(u, "/api/v1/runtime-logins/summary?name=" + tag).ConfigureAwait(false);
                AssertEqual(5, summary.Total, "every login of the tenant that matches, readable by a regular user; the other tenant's login is not counted");
                AssertEqual(4, summary.Active, "the drained login is inactive");
                AssertEqual(4, summary.SignedIn, "signed in");
                AssertEqual("SignedIn:4,SignedOut:1", String.Join(",", summary.ByStatus.Select(s => s.Status + ":" + s.Count)), "by status");
                AssertEqual("ClaudeCode:3,Codex:2", String.Join(",", summary.ByRuntime.Select(r => r.Runtime + ":" + r.Count)), "by runtime");
                AssertEqual("Admiral:5", String.Join(",", summary.ByHost.Select(h => h.HostName + ":" + h.Count)), "by host");
                AssertEqual(2, summary.AttentionCount, "signed out and expiring");
                AssertEqual(signedOut.Id + ":SignedOut," + expiring.Id + ":Expiring", String.Join(",", summary.Attention.Select(x => x.Login.Id + ":" + x.Reason)), "most urgent first");
                AssertEqual(light.Id, summary.ClosestWeekly?.Login.Id, "closest weekly (the drained login never counts)");
                AssertEqual(30.0, summary.ClosestWeekly?.LeftPercent, "weekly left");
                AssertEqual(light.Name + "@example.com", summary.ClosestWeekly?.Login.AccountEmail, "account email");
                AssertNotNull(summary.ClosestWeekly?.ResetsUtc, "weekly reset");
                AssertEqual(heavy.Id, summary.ClosestFiveHour?.Login.Id, "closest five-hour");
                AssertEqual(15.0, summary.ClosestFiveHour?.LeftPercent, "five-hour left");

                RuntimeLoginOverview codexOnly = await GetAsync<RuntimeLoginOverview>(a, "/api/v1/runtime-logins/summary?name=" + tag + "&runtime=Codex").ConfigureAwait(false);
                AssertEqual(2, codexOnly.Total, "runtime filter");
                AssertNull(codexOnly.ClosestWeekly, "no Codex usage");
                RuntimeLoginOverview foreign = await GetAsync<RuntimeLoginOverview>(b, "/api/v1/runtime-logins/summary?name=" + tag).ConfigureAwait(false);
                AssertEqual(1, foreign.Total, "the other tenant sees only its own login");
                AssertEqual(0, foreign.AttentionCount, "and none of tenant A's");
                AssertStatusCode(HttpStatusCode.BadRequest, await u.GetAsync("/api/v1/runtime-logins/summary?status=Sleeping").ConfigureAwait(false), "bad status");
                AssertStatusCode(HttpStatusCode.Unauthorized, await fx.UnauthClient.GetAsync("/api/v1/runtime-logins/summary").ConfigureAwait(false), "authentication required");

                using McpToolClient mcp = Mcp(fx, viewer);
                await mcp.InitializeAsync().ConfigureAwait(false);
                RuntimeLoginOverview viaMcp = await OkAsync<RuntimeLoginOverview>(mcp, "get_runtime_logins_summary", new { name = tag, runtime = "ClaudeCode" }).ConfigureAwait(false);
                AssertEqual(3, viaMcp.Total, "MCP filters");
                AssertEqual(light.Id, viaMcp.ClosestWeekly?.Login.Id, "MCP closest weekly");

                using Armada.Client.ArmadaClient sdk = new Armada.Client.ArmadaClient(new Armada.Client.ArmadaClientOptions(fx.BaseUrl) { BearerToken = admin.BearerToken });
                RuntimeLoginOverview? viaSdk = await sdk.RuntimeLogins.GetSummaryAsync(new Armada.Client.Models.RuntimeLoginQuery { Name = tag, Active = true }).ConfigureAwait(false);
                AssertEqual(4, viaSdk?.Total, "SDK with the active filter");
                AssertEqual(heavy.Id, viaSdk?.ClosestFiveHour?.Login.Id, "SDK closest five-hour");
            }));

            cases.Add(CaseAsync("employee_priority_matches_now", "The employee priority preview counts, per row, matching, eligible and free captains with the router's rules, for a saved or unsaved list, on REST, MCP and the SDK, and stays tenant scoped (UX1-24, UX1-M17)", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlg-prio-a", true).ConfigureAwait(false);
                E2ETenantUser other = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlg-prio-b", true).ConfigureAwait(false);
                using HttpClient a = admin.CreateClient(fx.BaseUrl);
                using HttpClient b = other.CreateClient(fx.BaseUrl);
                string tag = Guid.NewGuid().ToString("N").Substring(0, 6);
                RuntimeLogin work = await CreateAsync(a, new { Name = "prio-work-" + tag, Runtime = "ClaudeCode", ConfigDirectory = TestLoginPaths.For("prio-work-" + tag) }).ConfigureAwait(false);
                RuntimeLogin drained = await CreateAsync(a, new { Name = "prio-drained-" + tag, Runtime = "Codex", ConfigDirectory = TestLoginPaths.For("prio-drained-" + tag) }).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.OK, await a.PostAsync("/api/v1/runtime-logins/" + drained.Id + "/drain", null).ConfigureAwait(false), "drain");
                foreach (object captain in new object[]
                {
                    new { Name = "prio-claude-on-" + tag, Runtime = "ClaudeCode", LoginId = work.Id },
                    new { Name = "prio-claude-off-" + tag, Runtime = "ClaudeCode", LoginId = work.Id, Active = false },
                    new { Name = "prio-codex-drained-" + tag, Runtime = "Codex", LoginId = drained.Id },
                    new { Name = "prio-codex-free-" + tag, Runtime = "Codex" }
                })
                {
                    HttpResponseMessage created = await a.PostAsync("/api/v1/captains", JsonHelper.ToJsonContent(captain)).ConfigureAwait(false);
                    AssertTrue(created.IsSuccessStatusCode, "create captain: " + await created.Content.ReadAsStringAsync().ConfigureAwait(false));
                }

                const string route = "/api/v1/captain-selection/employee-priorities/preview";
                object unsaved = new { EmployeeName = "Worker", CaptainPriorities = new object[] { new { LoginId = work.Id }, new { Runtime = "Codex" }, new { Runtime = "Gemini" } } };
                EmployeePriorityPreview preview = await PostAsync<EmployeePriorityPreview>(a, route, unsaved).ConfigureAwait(false);
                AssertTrue(preview.Unsaved, "an unsaved list");
                AssertEqual(3, preview.Priorities.Count, "one row per matcher");
                AssertEqual(4, preview.CaptainCount, "only the tenant's captains are considered");
                EmployeePriorityMatch login = preview.Priorities[0];
                AssertEqual(2, login.MatchCount, "login row matches both captains on the login");
                AssertEqual(1, login.EligibleCount, "the inactive captain is not eligible");
                AssertEqual(1, login.FreeCount, "the active one is free");
                AssertNull(login.ReasonCode, "no reason when a captain is free");
                EmployeePriorityMatch codex = preview.Priorities[1];
                AssertEqual(2, codex.MatchCount, "runtime row matches both Codex captains");
                AssertEqual(1, codex.EligibleCount, "the captain on the drained login is not eligible");
                AssertEqual(1, codex.FreeCount, "the unbound Codex captain is free");
                EmployeePriorityMatch gemini = preview.Priorities[2];
                AssertEqual(0, gemini.MatchCount, "no Gemini captain");
                AssertEqual("NoMatchingCaptain", gemini.ReasonCode, "reason for an empty row");
                AssertEqual((int?)0, preview.SelectedIndex, "dispatch draws from the first row");

                EmployeePriorityPreview drainedOnly = await PostAsync<EmployeePriorityPreview>(a, route, new { CaptainPriorities = new object[] { new { LoginId = drained.Id } } }).ConfigureAwait(false);
                AssertEqual(1, drainedOnly.Priorities[0].MatchCount, "the drained login's captain matches");
                AssertEqual(0, drainedOnly.Priorities[0].EligibleCount, "but is not eligible");
                AssertEqual("LoginInactive", drainedOnly.Priorities[0].ReasonCode, "the router's reason");
                AssertNull(drainedOnly.SelectedIndex, "nothing to draw from");

                EmployeePriorityPreview waiting = await PostAsync<EmployeePriorityPreview>(a, route, new { CaptainPriorities = new object[] { new { LoginId = drained.Id }, new { Runtime = "Codex" } }, PriorityAvailability = "WaitForFirstPriority" }).ConfigureAwait(false);
                AssertFalse(waiting.Priorities[1].Considered, "a first-priority wait ignores later rows");
                AssertEqual(2, waiting.Priorities[1].MatchCount, "the row still reports its matches");
                AssertEqual(0, waiting.Priorities[1].FreeCount, "but none can take the work");
                AssertEqual("NotConsidered", waiting.Priorities[1].ReasonCode, "reason");
                AssertNull(waiting.SelectedIndex, "the employee waits");

                string employeeName = "prio-employee-" + tag;
                HttpResponseMessage employee = await a.PostAsync("/api/v1/employees", JsonHelper.ToJsonContent(new { Name = employeeName, PromptTemplateName = "employee.worker", CaptainPriorities = new object[] { new { Runtime = "Codex" } } })).ConfigureAwait(false);
                AssertTrue(employee.IsSuccessStatusCode, "create employee: " + await employee.Content.ReadAsStringAsync().ConfigureAwait(false));
                EmployeePriorityPreview saved = await PostAsync<EmployeePriorityPreview>(a, route, new { Employee = employeeName }).ConfigureAwait(false);
                AssertFalse(saved.Unsaved, "the saved list");
                AssertNotNull(saved.EmployeeId, "employee found");
                AssertEqual(1, saved.Priorities.Count, "saved rows");
                AssertEqual(2, saved.Priorities[0].MatchCount, "saved row matches");

                AssertStatusCode(HttpStatusCode.BadRequest, await a.PostAsync(route, JsonHelper.ToJsonContent(new { CaptainPriorities = new object[] { new { } } })).ConfigureAwait(false), "a matcher with no fields");
                AssertStatusCode(HttpStatusCode.NotFound, await a.PostAsync(route, JsonHelper.ToJsonContent(new { VesselId = "vsl_missing" })).ConfigureAwait(false), "unknown vessel");
                AssertStatusCode(HttpStatusCode.Unauthorized, await fx.UnauthClient.PostAsync(route, JsonHelper.ToJsonContent(unsaved)).ConfigureAwait(false), "anonymous");
                // A login of another tenant reads like one that does not exist.
                HttpResponseMessage hidden = await b.PostAsync(route, JsonHelper.ToJsonContent(unsaved)).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.NotFound, hidden, "tenant A's login is not found");
                AssertContains(work.Id + " was not found", await hidden.Content.ReadAsStringAsync().ConfigureAwait(false));
                EmployeePriorityPreview foreign = await PostAsync<EmployeePriorityPreview>(b, route, new { EmployeeName = "Worker", CaptainPriorities = new object[] { new { Runtime = "Codex" } } }).ConfigureAwait(false);
                AssertEqual(0, foreign.Priorities[0].MatchCount, "another tenant never counts tenant A's captains");
                AssertEqual(0, foreign.CaptainCount, "tenant B has no captains");

                using McpToolClient mcp = Mcp(fx, admin);
                await mcp.InitializeAsync().ConfigureAwait(false);
                EmployeePriorityPreview viaMcp = await OkAsync<EmployeePriorityPreview>(mcp, "preview_employee_priorities", new { captainPriorities = new object[] { new { loginId = work.Id }, new { runtime = "Codex" } } }).ConfigureAwait(false);
                AssertEqual(1, viaMcp.Priorities[0].FreeCount, "MCP login row");
                AssertEqual(1, viaMcp.Priorities[1].EligibleCount, "MCP runtime row");
                await ErrorAsync(mcp, "preview_employee_priorities", new { captainPriorities = new object[] { new { } } }, McpToolErrorCodeEnum.InvalidArgument).ConfigureAwait(false);

                using Armada.Client.ArmadaClient sdk = new Armada.Client.ArmadaClient(new Armada.Client.ArmadaClientOptions(fx.BaseUrl) { BearerToken = admin.BearerToken });
                EmployeePriorityPreview? viaSdk = await sdk.CaptainSelection.PreviewEmployeePrioritiesAsync(new EmployeePriorityPreviewRequest { CaptainPriorities = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Codex } } }).ConfigureAwait(false);
                AssertEqual(2, viaSdk?.Priorities[0].MatchCount, "SDK");
            }));

            return new TestSuiteDescriptor(SuiteId, "Runtime login REST and MCP surfaces", cases);
        }

        #endregion

        #region Private-Methods

        private static async Task<RuntimeLogin> CreateAsync(HttpClient client, object body)
        {
            HttpResponseMessage response = await client.PostAsync("/api/v1/runtime-logins", JsonHelper.ToJsonContent(body)).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.Created, response, "create runtime login: " + await response.Content.ReadAsStringAsync().ConfigureAwait(false));
            return await JsonHelper.DeserializeAsync<RuntimeLogin>(response).ConfigureAwait(false);
        }

        private static async Task<T> GetAsync<T>(HttpClient client, string path)
        {
            HttpResponseMessage response = await client.GetAsync(path).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.OK, response, path + ": " + await response.Content.ReadAsStringAsync().ConfigureAwait(false));
            return await JsonHelper.DeserializeAsync<T>(response).ConfigureAwait(false);
        }

        private static async Task<T> PostAsync<T>(HttpClient client, string path, object body)
        {
            HttpResponseMessage response = await client.PostAsync(path, JsonHelper.ToJsonContent(body)).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.OK, response, path + ": " + await response.Content.ReadAsStringAsync().ConfigureAwait(false));
            return await JsonHelper.DeserializeAsync<T>(response).ConfigureAwait(false);
        }

        private static async Task Expect503Async(Task<HttpResponseMessage> call, string label)
        {
            HttpResponseMessage response = await call.ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.ServiceUnavailable, response, label);
            AssertContains("RuntimeLoginOperationsUnavailable", await response.Content.ReadAsStringAsync().ConfigureAwait(false), label + " error code");
        }

        private static async Task AssertHistoryHasNoKeyAsync(E2EServerFixture fx, string route, string trace, string[] secrets)
        {
            RequestHistoryEntry? entry = null;
            for (int attempt = 0; attempt < 30 && entry == null; attempt++)
            {
                HttpResponseMessage page = await fx.AuthClient.GetAsync("/api/v1/request-history?route=" + Uri.EscapeDataString(route) + "&maxResults=250").ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.OK, page, "request history");
                EnumerationResult<RequestHistoryEntry> result = await JsonHelper.DeserializeAsync<EnumerationResult<RequestHistoryEntry>>(page).ConfigureAwait(false);
                entry = result.Objects.FirstOrDefault(e => e.QueryString != null && e.QueryString.Contains(trace, StringComparison.Ordinal));
                if (entry == null) await Task.Delay(100).ConfigureAwait(false);
            }
            AssertNotNull(entry, "request history captured " + route);
            HttpResponseMessage detail = await fx.AuthClient.GetAsync("/api/v1/request-history/" + entry!.Id).ConfigureAwait(false);
            string text = await detail.Content.ReadAsStringAsync().ConfigureAwait(false);
            foreach (string secret in secrets)
                AssertFalse(text.Contains(secret, StringComparison.Ordinal), "request history for " + route + " holds the API key");
        }

        private static McpToolClient Mcp(E2EServerFixture fx, E2ETenantUser user)
        {
            Dictionary<string, string> headers = new Dictionary<string, string> { ["Authorization"] = "Bearer " + user.BearerToken };
            return new McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", null, headers);
        }

        private static async Task<T> OkAsync<T>(McpToolClient client, string tool, object args)
        {
            McpToolCallResult result = await client.CallToolResultAsync(tool, JsonHelper.Serialize(args)).ConfigureAwait(false);
            AssertFalse(result.IsError, tool + ": " + result.Text);
            AssertFalse(result.Text.Contains("\"errorCode\"", StringComparison.OrdinalIgnoreCase), tool + " returned an error: " + result.Text);
            return JsonHelper.Deserialize<T>(result.Text);
        }

        private static async Task ErrorAsync(McpToolClient client, string tool, object args, McpToolErrorCodeEnum expected)
        {
            McpToolCallResult result = await client.CallToolResultAsync(tool, JsonHelper.Serialize(args)).ConfigureAwait(false);
            AssertTrue(result.Text.TrimStart().StartsWith("{", StringComparison.Ordinal), tool + " returned no McpToolError: " + result.Text);
            AssertTrue(result.IsError, tool + " returned a typed error without isError: " + result.Text);
            McpToolError error = JsonHelper.Deserialize<McpToolError>(result.Text);
            AssertEqual(expected, error.ErrorCode, tool + ": " + result.Text);
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { TestTags.EndToEnd });
        }

        #endregion
    }
}
