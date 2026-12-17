namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.E2E;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Armada.Client contract against a live server for runtime logins (ML-7.2): list with filters, enumerate, create,
    /// get, update, the captain Login summary and loginId filter, bound captains, usage, drain and delete with and
    /// without unbinding; the host operations wired on the Admiral host (API key set, verify of an API-key login, sign-in)
    /// against a temp managed root with no vendor CLI, and 503 for every host operation when none are registered; and the
    /// mission-less captain selection preview.
    /// </summary>
    public sealed class ClientContractRuntimeLoginSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string Suite = "Client.Contract.RuntimeLogins";

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("crud", "Runtime logins: create, get, list with filters, enumerate, update, delete", async (c, fx) =>
            {
                string name = "personal-" + ClientContract.Suffix();
                RuntimeLogin created = (await c.RuntimeLogins.CreateAsync(new RuntimeLoginRequest { Name = name, Runtime = AgentRuntimeEnum.ClaudeCode, ConfigDirectory = TestLoginPaths.For(name), Notes = "contract" }))!;
                AssertStartsWith("rlg_", created.Id, "id prefix");
                AssertEqual(RuntimeLoginStatusEnum.Unverified, created.Status, "starts unverified");
                AssertFalse(created.HasApiKey, "no key");
                AssertEqual(name, (await c.RuntimeLogins.GetAsync(created.Id))?.Name, "get");
                await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.GetAsync("rlg_missing"), "get unknown", 404, 404);
                await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.CreateAsync(new RuntimeLoginRequest { Name = name, Runtime = AgentRuntimeEnum.ClaudeCode }), "duplicate name", 409, 409);
                await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.CreateAsync(new RuntimeLoginRequest { Name = "endpoint-" + ClientContract.Suffix(), Runtime = AgentRuntimeEnum.ApiEndpoint }), "not a harness", 400, 400);

                EnumerationResult<RuntimeLogin> listed = (await c.RuntimeLogins.ListAsync(new RuntimeLoginQuery { Name = name, Runtime = AgentRuntimeEnum.ClaudeCode, MaxResults = 5 }))!;
                AssertEqual(1, (int)listed.TotalRecords, "list filtered by name and runtime");
                AssertEqual(5, listed.MaxResults, "page size sent");
                EnumerationResult<RuntimeLogin> codex = (await c.RuntimeLogins.ListAsync(new RuntimeLoginQuery { Name = name, Runtime = AgentRuntimeEnum.Codex }))!;
                AssertEqual(0, (int)codex.TotalRecords, "runtime filter sent");
                EnumerationResult<RuntimeLogin> enumerated = (await c.RuntimeLogins.EnumerateAsync(new RuntimeLoginQuery { Name = name, Active = true }))!;
                AssertEqual(created.Id, enumerated.Objects.Single().Id, "enumerate body filters");
                AssertEqual("Admiral", listed.Objects.Single().HostName, "list rows carry HostName");
                AssertEqual("Admiral", (await c.RuntimeLogins.GetAsync(created.Id))?.HostName, "get carries HostName");
                EnumerationResult<RuntimeLogin> byUsage = (await c.RuntimeLogins.ListAsync(new RuntimeLoginQuery { Name = name, SortBy = RuntimeLoginSortEnum.Usage, IncludeUsage = true }))!;
                AssertEqual(created.Id, byUsage.Objects.Single().Id, "sortBy Usage sent on the querystring");
                AssertNotNull(byUsage.Objects.Single().Usage, "usage attached");
                EnumerationResult<RuntimeLogin> byExpiry = (await c.RuntimeLogins.EnumerateAsync(new RuntimeLoginQuery { Name = name, SortBy = RuntimeLoginSortEnum.LoginExpiresUtc }))!;
                AssertEqual(created.Id, byExpiry.Objects.Single().Id, "SortBy LoginExpiresUtc sent in the body");
                RuntimeLoginOverview summary = (await c.RuntimeLogins.GetSummaryAsync(new RuntimeLoginQuery { Name = name, Runtime = AgentRuntimeEnum.ClaudeCode }))!;
                AssertEqual(1, summary.Total, "summary filtered by name and runtime");
                AssertEqual(RuntimeLoginStatusEnum.Unverified, summary.ByStatus.Single().Status, "summary counts by status");
                AssertEqual(0, (await c.RuntimeLogins.GetSummaryAsync(new RuntimeLoginQuery { Name = name, Runtime = AgentRuntimeEnum.Codex }))!.Total, "summary runtime filter sent");
                AssertNotNull(await c.RuntimeLogins.GetSummaryAsync(), "summary with no filters");
                await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.GetSummaryAsync(new RuntimeLoginQuery { Status = "Sleeping" }), "summary with a bad status", 400, 400);
                AssertNotNull(await c.RuntimeLogins.ListAsync(), "no query");
                AssertNotNull(await c.RuntimeLogins.EnumerateAsync(), "no body");

                RuntimeLogin updated = (await c.RuntimeLogins.UpdateAsync(created.Id, new RuntimeLoginRequest { MaxConcurrentMissions = 2, Notes = "" }))!;
                AssertEqual(2, updated.MaxConcurrentMissions ?? 0, "cap set");
                AssertNull(updated.Notes, "empty string clears notes");
                AssertEqual(name, updated.Name, "omitted name kept");
                await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.UpdateAsync(created.Id, new RuntimeLoginRequest { MaxConcurrentMissions = 99 }), "cap out of range", 400, 400);

                RuntimeLoginDeleteResult deleted = (await c.RuntimeLogins.DeleteAsync(created.Id))!;
                AssertEqual(created.Id, deleted.LoginId, "deleted");
                await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.GetAsync(created.Id), "gone", 404, 404);
            }));

            cases.Add(Case("captains", "Bound captains: Login summary, loginId filter, captains page, usage, drain, delete in use then unbind", async (c, fx) =>
            {
                string name = "work-" + ClientContract.Suffix();
                RuntimeLogin login = (await c.RuntimeLogins.CreateAsync(new RuntimeLoginRequest { Name = name, Runtime = AgentRuntimeEnum.ClaudeCode }))!;
                Captain captain;
                using (DatabaseDriver db = await UsageTestData.OpenAsync(fx).ConfigureAwait(false))
                {
                    captain = await db.Captains.CreateAsync(new Captain { Name = "login-contract-" + ClientContract.Suffix(), Runtime = AgentRuntimeEnum.ClaudeCode, TenantId = login.TenantId, LoginId = login.Id }).ConfigureAwait(false);
                }

                Captain read = (await c.Captains.GetAsync(captain.Id))!;
                AssertEqual(login.Id, read.LoginId, "captain carries LoginId");
                AssertNotNull(read.Login, "expanded login summary");
                AssertEqual(name, read.Login!.Name, "summary name");
                AssertEqual("Admiral", read.Login.HostName, "summary host");
                AssertTrue(read.LaunchesOnAdmiral, "the captain launches on the Admiral host");
                AssertNull(read.LaunchHarborId, "no launch Harbor");
                EnumerationResult<Captain> filtered = (await c.Captains.ListAsync(new ArmadaPageQuery { Filters = new Dictionary<string, string> { ["loginId"] = login.Id } }))!;
                AssertEqual(captain.Id, filtered.Objects.Single().Id, "captain list loginId filter");

                EnumerationResult<Captain> bound = (await c.RuntimeLogins.GetCaptainsAsync(login.Id, new PagedQuery { MaxResults = 10 }))!;
                AssertEqual(captain.Id, bound.Objects.Single().Id, "bound captains page");
                AssertEqual(10, bound.MaxResults, "page size sent");
                AssertEqual(1000, (await c.RuntimeLogins.GetCaptainsAsync(login.Id, new PagedQuery { MaxResults = 5000 }))!.MaxResults, "an oversized request gets the maximum");
                EnumerationResult<Captain> enumeratedBound = (await c.RuntimeLogins.EnumerateCaptainsAsync(login.Id, new EnumerationQuery { MaxResults = 5 }))!;
                AssertEqual(captain.Id, enumeratedBound.Objects.Single().Id, "bound captains enumerate");
                AssertEqual(5, enumeratedBound.MaxResults, "enumerate page size sent");

                RuntimeLoginUsage usage = (await c.RuntimeLogins.GetUsageAsync(login.Id))!;
                AssertEqual(login.Id, usage.LoginId, "usage login");
                AssertEqual(captain.Id, usage.CaptainIds.Single(), "usage captains");

                RuntimeLoginDrainResult drained = (await c.RuntimeLogins.DrainAsync(login.Id))!;
                AssertFalse(drained.Active, "drained");
                AssertTrue(drained.Idle, "nothing running");
                AssertFalse((await c.RuntimeLogins.GetAsync(login.Id))!.Active, "inactive after drain");

                ArmadaApiException inUse = await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.DeleteAsync(login.Id), "delete in use", 409, 409);
                AssertContains(captain.Id, inUse.Message + " " + inUse.ResponseBody, "names the bound captain");
                RuntimeLoginDeleteResult unbound = (await c.RuntimeLogins.DeleteAsync(login.Id, null, true))!;
                AssertEqual(captain.Id, unbound.CaptainIds.Single(), "unbound captain listed");
                AssertNull((await c.Captains.GetAsync(captain.Id))!.LoginId, "captain back on the host default login");
            }));

            cases.Add(Case("host_operations", "Host operations run on the Admiral host against a temp managed root with no vendor CLI: API key set returns only the preview, verify reads the stored key, sign-in creates the temp directory; the key is never echoed or kept in request history", async (c, fx) =>
            {
                string managedRoot = fx.Settings.RuntimeLogins.ManagedRoot;
                AssertStartsWith(Path.GetFullPath(Path.GetTempPath()), Path.GetFullPath(managedRoot), "the test server's managed root is a temp directory");
                string suffix = ClientContract.Suffix();
                string keyDirectory = Path.Combine(managedRoot, "key-" + suffix);
                const string secret = "sk-contract-example-1234";

                RuntimeLogin login = (await c.RuntimeLogins.CreateAsync(new RuntimeLoginRequest { Name = "key-" + suffix, Runtime = AgentRuntimeEnum.Codex, Mode = RuntimeLoginModeEnum.ApiKey, ConfigDirectory = keyDirectory }))!;
                AssertFalse(login.HasApiKey, "no key yet");
                RuntimeLoginApiKeyResult set = (await c.RuntimeLogins.SetApiKeyAsync(login.Id, secret))!;
                AssertTrue(set.HasApiKey, "key stored");
                AssertEqual("1234", set.ApiKeyPreview, "only the four-character preview comes back");
                AssertFalse(JsonHelper.Serialize(set).Contains(secret, StringComparison.Ordinal), "key never echoed");
                AssertTrue(Directory.Exists(keyDirectory), "the key write created the login's temp directory");
                RuntimeLogin stored = (await c.RuntimeLogins.GetAsync(login.Id))!;
                AssertTrue(stored.HasApiKey, "HasApiKey after the write");
                AssertFalse(JsonHelper.Serialize(stored).Contains(secret, StringComparison.Ordinal), "get never carries the key");

                RuntimeLogin verified = (await c.RuntimeLogins.VerifyAsync(login.Id))!;
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, verified.Status, "verify reads the stored key without a CLI: " + verified.StatusDetail);

                bool refused = false;
                try { await c.RuntimeLogins.SetApiKeyAsync(login.Id, "").ConfigureAwait(false); }
                catch (ArgumentException) { refused = true; }
                AssertTrue(refused, "the client refuses an empty key before sending it");
                await AssertHistoryHasNoSecretAsync(fx, login.Id, secret).ConfigureAwait(false);

                string signInDirectory = Path.Combine(managedRoot, "signin-" + suffix);
                RuntimeLogin subscription = (await c.RuntimeLogins.CreateAsync(new RuntimeLoginRequest { Name = "signin-" + suffix, Runtime = AgentRuntimeEnum.ClaudeCode, ConfigDirectory = signInDirectory }))!;
                RuntimeLoginSignIn signIn = (await c.RuntimeLogins.GetSignInAsync(subscription.Id))!;
                AssertEqual(subscription.Id, signIn.LoginId, "sign-in login");
                AssertTrue(signIn.Commands.Count > 0, "sign-in commands");
                AssertEqual(signIn.Notes.Count, signIn.NoteDetails.Count, "every note has a localizable detail");
                AssertTrue(signIn.NoteDetails.All(n => n.Key != null && n.Template != null), "notes carry keys and catalog templates");
                AssertTrue(signIn.NoteDetails.Any(n => n.Key == Armada.Core.Services.RuntimeLoginSignInNotes.ConfirmAccount), "the confirm-account note is keyed");
                AssertTrue(signIn.Commands.Any(command => command.Command.Contains(signInDirectory, StringComparison.Ordinal)), "the commands name the temp directory");
                AssertFalse(Directory.Exists(signInDirectory), "showing sign-in commands creates nothing (UX2-T20); the command creates the directory when it runs");

                await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.VerifyAsync("rlg_missing"), "verify unknown", 404, 404);
                await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.DiscoverAsync("hbr_missing"), "discover unknown harbor", 404, 404);
                await c.RuntimeLogins.DeleteAsync(login.Id);
                await c.RuntimeLogins.DeleteAsync(subscription.Id);
            }));

            cases.Add(Case("host_operations_unavailable", "With no host-side login operations registered every host operation answers 503 and the API key is never echoed", async (c, fx) =>
            {
                Armada.Server.RuntimeLoginAccessService access = fx.Server.RuntimeLoginAccess ?? throw new InvalidOperationException("runtime login access missing");
                RuntimeLogin login = (await c.RuntimeLogins.CreateAsync(new RuntimeLoginRequest { Name = "key-" + ClientContract.Suffix(), Runtime = AgentRuntimeEnum.Codex, Mode = RuntimeLoginModeEnum.ApiKey, ConfigDirectory = Path.Combine(fx.Settings.RuntimeLogins.ManagedRoot, "unavailable-" + ClientContract.Suffix()) }))!;
                RuntimeLoginOperationsSnapshot holder = new RuntimeLoginOperationsSnapshot(access);
                try
                {
                    access.Operations = null;
                    access.Logins.ApiKeyWriter = null;
                    await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.VerifyAsync(login.Id), "verify", 503, 503);
                    await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.GetSignInAsync(login.Id), "sign-in", 503, 503);
                    await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.DiscoverAsync(), "discover", 503, 503);
                    await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.AdoptAsync(new RuntimeLoginAdoptRequest { Name = "adopt-" + ClientContract.Suffix(), Runtime = AgentRuntimeEnum.ClaudeCode }), "adopt", 503, 503);
                    await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.ImportAsync(login.Id), "import", 503, 503);
                    ArmadaApiException key = await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.SetApiKeyAsync(login.Id, "sk-contract-example-5678"), "api key", 503, 503);
                    AssertFalse((key.Message + " " + key.ResponseBody).Contains("sk-contract-example-5678"), "key never echoed");
                    AssertFalse((await c.RuntimeLogins.GetAsync(login.Id))!.HasApiKey, "no key stored");
                }
                finally
                {
                    holder.Restore();
                }

                await c.RuntimeLogins.DeleteAsync(login.Id);
            }));

            cases.Add(Case("installed_runtimes", "The Admiral host reports every runtime it can run, Antigravity, OpenCode and Pi included, in the Harbor capability shape", async (c, fx) =>
            {
                Armada.Core.Harbor.HarborRuntimeDetector detector = fx.Server.AdmiralRuntimeDetector;
                Func<string, string?> previous = detector.Resolver;
                string fakeAgy = Path.Combine(Path.GetTempPath(), "armada-fake-bin", "agy");
                detector.Resolver = command => command == "agy" ? fakeAgy : null;
                try
                {
                    AdmiralRuntimeInventory inventory = (await c.Runtimes.GetInstalledAsync())!;
                    foreach (AgentRuntimeEnum runtime in new[] { AgentRuntimeEnum.ClaudeCode, AgentRuntimeEnum.Codex, AgentRuntimeEnum.Gemini, AgentRuntimeEnum.Cursor,
                        AgentRuntimeEnum.Mux, AgentRuntimeEnum.OpenCode, AgentRuntimeEnum.Pi, AgentRuntimeEnum.Antigravity, AgentRuntimeEnum.ApiEndpoint })
                        AssertTrue(inventory.Runtimes.Any(r => r.Name == runtime.ToString()), runtime + " is reported");
                    HarborCapability agy = inventory.Runtimes.Single(r => r.Name == "Antigravity");
                    AssertTrue(agy.Available, "agy on the PATH is available");
                    AssertEqual(fakeAgy, agy.Detail, "the detail is the resolved path");
                    HarborCapability openCode = inventory.Runtimes.Single(r => r.Name == "OpenCode");
                    AssertFalse(openCode.Available, "a missing CLI is not available");
                    AssertContains("opencode", openCode.Detail ?? "", "the detail names the missing command");
                    AssertFalse(inventory.Runtimes.Single(r => r.Name == "Pi").Available, "missing pi");
                    AssertTrue(inventory.Runtimes.Single(r => r.Name == "ApiEndpoint").Available, "ApiEndpoint needs no CLI");
                }
                finally
                {
                    detector.Resolver = previous;
                }
            }));

            cases.Add(Case("preview", "Captain selection preview for a target without a mission", async (c, fx) =>
            {
                CaptainSelectionPreview preview = (await c.CaptainSelection.PreviewAsync(new CaptainTargetPreviewRequest
                {
                    Target = new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.ClaudeCode, Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance },
                    Employee = "Worker",
                    MaxResults = 5
                }))!;
                AssertTrue(preview.IsPreview, "preview");
                AssertEqual("", preview.MissionId, "no mission");
                await ClientContract.ExpectErrorAsync(() => c.CaptainSelection.PreviewAsync(new CaptainTargetPreviewRequest { Target = new CaptainTarget { Kind = CaptainTargetKindEnum.Login } }), "login target without loginId", 400, 400);
                await ClientContract.ExpectErrorAsync(() => c.CaptainSelection.PreviewAsync(new CaptainTargetPreviewRequest { Target = new CaptainTarget { Kind = CaptainTargetKindEnum.Login, LoginId = "rlg_missing" } }), "unknown login", 404, 404);
            }));

            cases.Add(Case("employee_priority_preview", "Employee priority preview: per-row match, eligible and free counts for an unsaved list; invalid matchers are 400", async (c, fx) =>
            {
                EmployeePriorityPreview preview = (await c.CaptainSelection.PreviewEmployeePrioritiesAsync(new EmployeePriorityPreviewRequest
                {
                    Employee = "Worker",
                    CaptainPriorities = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.ClaudeCode }, new EmployeeCaptainPriority { LoginId = "rlg_missing" } }
                }))!;
                AssertTrue(preview.Unsaved, "an unsaved list");
                AssertEqual(2, preview.Priorities.Count, "one row per matcher");
                AssertEqual(0, preview.Priorities[1].MatchCount, "an unknown login matches nothing");
                AssertEqual("NoMatchingCaptain", preview.Priorities[1].ReasonCode, "reason");
                AssertTrue(preview.Priorities.All(r => r.FreeCount <= r.EligibleCount && r.EligibleCount <= r.MatchCount), "free within eligible within matching");
                await ClientContract.ExpectErrorAsync(() => c.CaptainSelection.PreviewEmployeePrioritiesAsync(new EmployeePriorityPreviewRequest { CaptainPriorities = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority() } }), "matcher with no fields", 400, 400);
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Armada.Client contract: runtime logins and target preview", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task AssertHistoryHasNoSecretAsync(E2EServerFixture fx, string loginId, string secret)
        {
            string route = "/api/v1/runtime-logins/" + loginId + "/api-key";
            RequestHistoryEntry? entry = null;
            for (int attempt = 0; attempt < 30 && entry == null; attempt++)
            {
                HttpResponseMessage page = await fx.AuthClient.GetAsync("/api/v1/request-history?route=" + Uri.EscapeDataString(route) + "&maxResults=250").ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.OK, page, "request history");
                EnumerationResult<RequestHistoryEntry> result = await JsonHelper.DeserializeAsync<EnumerationResult<RequestHistoryEntry>>(page).ConfigureAwait(false);
                entry = result.Objects.FirstOrDefault(e => e.Route.Contains(loginId, StringComparison.Ordinal));
                if (entry == null) await Task.Delay(100).ConfigureAwait(false);
            }

            AssertNotNull(entry, "request history captured " + route);
            HttpResponseMessage detail = await fx.AuthClient.GetAsync("/api/v1/request-history/" + entry!.Id).ConfigureAwait(false);
            string text = await detail.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertFalse(text.Contains(secret, StringComparison.Ordinal), "request history for " + route + " holds the API key");
        }

        private TestCaseDescriptor Case(string id, string name, Func<ArmadaClient, E2EServerFixture, Task> body)
        {
            return ClientContract.Case(Suite, this, id, name, body);
        }

        #endregion
    }
}
