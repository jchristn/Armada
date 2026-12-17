namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Descriptors for <see cref="RuntimeLoginService"/> and <see cref="RuntimeLoginBindingValidator"/>: create
    /// validation and observed-field reset, the write-only API key, the captain binding rules (tenant, runtime, host),
    /// edits that would strand bound captains, delete semantics (refuse, unbind, replace), probe observations, the
    /// Harbor delete cascade to Unreachable, login.changed events, and tenant isolation on every path.
    /// </summary>
    public sealed class RuntimeLoginServiceSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.RuntimeLoginService";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the runtime login service suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("create_resets_observed_fields_and_raises_event", "CreateAsync starts Unverified with no observations, audits login.changed and calls OnLoginChanged", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RuntimeLoginService service = NewService(testDb.Driver);
                List<RuntimeLoginChange> changes = new List<RuntimeLoginChange>();
                service.OnLoginChanged = change => { changes.Add(change); return Task.CompletedTask; };

                string tenant = await NewTenantAsync(testDb.Driver, "svc-create").ConfigureAwait(false);
                RuntimeLogin login = NewLogin(tenant, "personal@example.com", AgentRuntimeEnum.ClaudeCode, null);
                login.Status = RuntimeLoginStatusEnum.SignedIn;
                login.AccountEmail = "spoofed@example.com";
                login.HasApiKey = true;
                login.ApiKeyPreview = "abcd";
                login.LastVerifiedUtc = DateTime.UtcNow;
                RuntimeLogin created = await service.CreateAsync(login).ConfigureAwait(false);

                RuntimeLogin? read = await service.ReadAsync(tenant, created.Id).ConfigureAwait(false);
                AssertNotNull(read, "created");
                AssertEqual(RuntimeLoginStatusEnum.Unverified, read!.Status);
                AssertNull(read.AccountEmail, "account email is observed, not supplied");
                AssertFalse(read.HasApiKey, "no key without a key input");
                AssertNull(read.ApiKeyPreview, "no preview");
                AssertNull(read.LastVerifiedUtc, "not verified");

                AssertEqual(1, changes.Count, "one live change");
                AssertEqual(RuntimeLoginChangeKindEnum.Created, changes[0].Kind);
                AssertEqual(created.Id, changes[0].LoginId);
                List<ArmadaEvent> events = await LoginEventsAsync(testDb.Driver, created.Id).ConfigureAwait(false);
                AssertEqual(1, events.Count, "one audited event");
                AssertEqual("runtime_login", events[0].EntityType);
                AssertEqual(tenant, events[0].TenantId);
            }));

            cases.Add(CaseAsync("create_validates_configuration", "CreateAsync refuses non-harness runtimes, a HostDefault directory, an unknown or foreign Harbor, and a duplicate name in any case", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RuntimeLoginService service = NewService(testDb.Driver);
                await AssertThrowsAsync<ArgumentException>(() => service.CreateAsync(NewLogin("ten_svc_v", "endpoint", AgentRuntimeEnum.ApiEndpoint, null)), "ApiEndpoint").ConfigureAwait(false);
                await AssertThrowsAsync<ArgumentException>(() => service.CreateAsync(NewLogin("ten_svc_v", "custom", AgentRuntimeEnum.Custom, null)), "Custom").ConfigureAwait(false);

                RuntimeLogin hostDefault = NewLogin("ten_svc_v", "default", AgentRuntimeEnum.Codex, null);
                hostDefault.Mode = RuntimeLoginModeEnum.HostDefault;
                hostDefault.ConfigDirectory = TestLoginPaths.For("codex-default");
                await AssertThrowsAsync<ArgumentException>(() => service.CreateAsync(hostDefault), "HostDefault with a directory").ConfigureAwait(false);

                await AssertThrowsAsync<ArgumentException>(() => service.CreateAsync(NewLogin("ten_svc_v", "missing harbor", AgentRuntimeEnum.ClaudeCode, "hbr_missing")), "unknown Harbor").ConfigureAwait(false);
                Harbor foreign = await testDb.Driver.Harbors.CreateAsync(new Harbor { TenantId = "ten_svc_other", Name = "Foreign" }).ConfigureAwait(false);
                await AssertThrowsAsync<ArgumentException>(() => service.CreateAsync(NewLogin("ten_svc_v", "foreign harbor", AgentRuntimeEnum.ClaudeCode, foreign.Id)), "Harbor of another tenant").ConfigureAwait(false);

                await service.CreateAsync(NewLogin("ten_svc_v", "personal@example.com", AgentRuntimeEnum.ClaudeCode, null)).ConfigureAwait(false);
                await AssertThrowsAsync<DuplicateEntityException>(() => service.CreateAsync(NewLogin("ten_svc_v", "PERSONAL@example.com", AgentRuntimeEnum.ClaudeCode, null)), "duplicate name ignoring case").ConfigureAwait(false);
                await service.CreateAsync(NewLogin("ten_svc_v", "personal@example.com", AgentRuntimeEnum.Gemini, null)).ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("admiral_host_directory_not_shared_across_tenants", "ML-13.7: on the shared Admiral host a login directory that is, contains or sits inside another tenant's login directory is refused at create and update; the same tenant and Harbor logins are unaffected", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RuntimeLoginService service = NewService(testDb.Driver);
                string directory = TestLoginPaths.For("shared-host-a");
                RuntimeLogin mine = NewLogin("ten_svc_dir_a", "a", AgentRuntimeEnum.ClaudeCode, null);
                mine.ConfigDirectory = directory;
                await service.CreateAsync(mine).ConfigureAwait(false);

                foreach (string taken in new[] { directory, directory + "/", directory.ToUpperInvariant(), Path.Combine(directory, "nested"), Path.GetDirectoryName(directory)! })
                {
                    RuntimeLogin theirs = NewLogin("ten_svc_dir_b", "b " + Guid.NewGuid().ToString("N").Substring(0, 8), AgentRuntimeEnum.ClaudeCode, null);
                    theirs.ConfigDirectory = taken;
                    await AssertThrowsAsync<ArgumentException>(() => service.CreateAsync(theirs), "another tenant cannot use " + taken).ConfigureAwait(false);
                }

                RuntimeLogin sibling = NewLogin("ten_svc_dir_b", "sibling", AgentRuntimeEnum.ClaudeCode, null);
                sibling.ConfigDirectory = directory + "-other";
                RuntimeLogin created = await service.CreateAsync(sibling).ConfigureAwait(false);
                created.ConfigDirectory = directory;
                await AssertThrowsAsync<ArgumentException>(() => service.UpdateAsync("ten_svc_dir_b", created), "an update cannot move onto another tenant's directory").ConfigureAwait(false);

                RuntimeLogin sameTenant = NewLogin("ten_svc_dir_a", "a codex", AgentRuntimeEnum.Codex, null);
                sameTenant.ConfigDirectory = Path.Combine(directory, "codex");
                await service.CreateAsync(sameTenant).ConfigureAwait(false);

                Harbor harbor = await testDb.Driver.Harbors.CreateAsync(new Harbor { TenantId = "ten_svc_dir_b", Name = "Laptop" }).ConfigureAwait(false);
                RuntimeLogin onHarbor = NewLogin("ten_svc_dir_b", "laptop", AgentRuntimeEnum.ClaudeCode, harbor.Id);
                onHarbor.ConfigDirectory = directory;
                await service.CreateAsync(onHarbor).ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("api_key_login_needs_key_variable", "An API-key login for a harness with no key variable (OpenCode, Pi, Mux by default) is refused at create and update, naming RuntimeLogins ApiKeyVariables; a configured variable is accepted", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RuntimeLoginService service = NewService(testDb.Driver);
                RuntimeLoginLaunchSettings launch = new RuntimeLoginLaunchSettings();
                service.LaunchSettings = () => launch;
                string tenant = await NewTenantAsync(testDb.Driver, "svc-keyvar").ConfigureAwait(false);

                foreach (AgentRuntimeEnum runtime in new[] { AgentRuntimeEnum.OpenCode, AgentRuntimeEnum.Pi, AgentRuntimeEnum.Mux })
                {
                    RuntimeLogin keyed = NewLogin(tenant, "key-" + runtime, runtime, null);
                    keyed.Mode = RuntimeLoginModeEnum.ApiKey;
                    string? message = null;
                    try
                    {
                        await service.CreateAsync(keyed).ConfigureAwait(false);
                    }
                    catch (ArgumentException ex)
                    {
                        message = ex.Message;
                    }

                    AssertNotNull(message, runtime + " API-key login refused");
                    AssertContains("ApiKeyVariables", message!, "names the setting");
                    AssertContains(runtime.ToString(), message!, "names the runtime");
                }

                RuntimeLogin directory = await service.CreateAsync(NewLogin(tenant, "dir-opencode", AgentRuntimeEnum.OpenCode, null)).ConfigureAwait(false);
                directory.Notes = "still editable";
                await service.UpdateAsync(tenant, directory).ConfigureAwait(false);
                directory.Mode = RuntimeLoginModeEnum.ApiKey;
                directory.ConfigDirectory = null;
                await AssertThrowsAsync<ArgumentException>(() => service.UpdateAsync(tenant, directory), "switching OpenCode to API key").ConfigureAwait(false);

                launch.ApiKeyVariables[AgentRuntimeEnum.OpenCode] = "ANTHROPIC_API_KEY";
                RuntimeLogin configured = NewLogin(tenant, "key-opencode", AgentRuntimeEnum.OpenCode, null);
                configured.Mode = RuntimeLoginModeEnum.ApiKey;
                RuntimeLogin created = await service.CreateAsync(configured).ConfigureAwait(false);
                AssertEqual(RuntimeLoginModeEnum.ApiKey, created.Mode, "accepted once a variable is configured");

                RuntimeLogin claude = NewLogin(tenant, "key-claude", AgentRuntimeEnum.ClaudeCode, null);
                claude.Mode = RuntimeLoginModeEnum.ApiKey;
                await service.CreateAsync(claude).ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("api_key_is_forwarded_never_stored", "A supplied API key is refused without a host writer; with one it is forwarded and only its preview is kept", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RuntimeLoginService service = NewService(testDb.Driver);
                RuntimeLogin first = NewLogin("ten_svc_k", "work@example.net", AgentRuntimeEnum.Codex, null);
                first.Mode = RuntimeLoginModeEnum.ApiKey;
                first.ApiKeyInput = "sk-example-key-0001";
                await AssertThrowsAsync<InvalidOperationException>(() => service.CreateAsync(first), "no writer").ConfigureAwait(false);

                List<string> forwarded = new List<string>();
                service.ApiKeyWriter = (login, key, token) => { forwarded.Add(login.Id + "=" + key); return Task.CompletedTask; };
                RuntimeLogin second = NewLogin("ten_svc_k", "work@example.net", AgentRuntimeEnum.Codex, null);
                second.Mode = RuntimeLoginModeEnum.ApiKey;
                second.ApiKeyInput = "sk-example-key-0002";
                RuntimeLogin created = await service.CreateAsync(second).ConfigureAwait(false);

                AssertEqual(1, forwarded.Count, "forwarded once");
                AssertEqual(created.Id + "=sk-example-key-0002", forwarded[0]);
                RuntimeLogin? read = await service.ReadAsync("ten_svc_k", created.Id).ConfigureAwait(false);
                AssertTrue(read!.HasApiKey, "has key");
                AssertEqual("0002", read.ApiKeyPreview);
                AssertNotNull(read.ApiKeyUpdatedUtc, "key time");
                AssertNull(read.TakeApiKeyInput(), "the stored row has no key");
            }));

            cases.Add(CaseAsync("leaving_api_key_mode_removes_the_key", "ML-13.7: an update that leaves API-key mode clears HasApiKey and the preview and asks the host to remove the old key; a key kept in place is not removed, and deleting an API-key login removes its key", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RuntimeLoginService service = NewService(testDb.Driver);
                List<string> removed = new List<string>();
                service.ApiKeyWriter = (login, key, token) => Task.CompletedTask;
                service.HostCredentialRemover = (login, token) => { removed.Add(login.Mode + ":" + login.ConfigDirectory); return Task.CompletedTask; };
                string directory = TestLoginPaths.For("leave-key");
                RuntimeLogin keyed = NewLogin("ten_svc_leave", "keyed", AgentRuntimeEnum.Codex, null);
                keyed.Mode = RuntimeLoginModeEnum.ApiKey;
                keyed.ConfigDirectory = directory;
                keyed.ApiKeyInput = "sk-example-leave-0001";
                RuntimeLogin created = await service.CreateAsync(keyed).ConfigureAwait(false);

                created.Notes = "renamed only";
                RuntimeLogin same = await service.UpdateAsync("ten_svc_leave", created).ConfigureAwait(false);
                AssertTrue(same.HasApiKey, "an unrelated edit keeps the key");
                AssertEqual(0, removed.Count, "nothing removed");

                same.Mode = RuntimeLoginModeEnum.ConfigDirectory;
                RuntimeLogin moved = await service.UpdateAsync("ten_svc_leave", same).ConfigureAwait(false);
                AssertFalse(moved.HasApiKey, "no key any more");
                AssertNull(moved.ApiKeyPreview, "no preview");
                AssertNull(moved.ApiKeyUpdatedUtc, "no key time");
                AssertEqual("ApiKey:" + directory, String.Join(",", removed), "the host was asked to remove the old key");

                RuntimeLogin second = NewLogin("ten_svc_leave", "keyed two", AgentRuntimeEnum.Codex, null);
                second.Mode = RuntimeLoginModeEnum.ApiKey;
                second.ConfigDirectory = TestLoginPaths.For("leave-key-two");
                second.ApiKeyInput = "sk-example-leave-0002";
                RuntimeLogin secondCreated = await service.CreateAsync(second).ConfigureAwait(false);
                removed.Clear();
                await service.DeleteAsync("ten_svc_leave", secondCreated.Id, null).ConfigureAwait(false);
                AssertEqual("ApiKey:" + second.ConfigDirectory, String.Join(",", removed), "a deleted API-key login has its key removed");
            }));

            cases.Add(CaseAsync("captain_binding_rules", "A captain must use a login of its own tenant, runtime and launch host", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                RuntimeLoginService service = NewService(db);
                string tenant = await NewTenantAsync(db, "svc-bind").ConfigureAwait(false);
                Harbor harbor = await db.Harbors.CreateAsync(new Harbor { TenantId = tenant, Name = "Laptop" }).ConfigureAwait(false);
                RuntimeLogin admiralClaude = await service.CreateAsync(NewLogin(tenant, "personal@example.com", AgentRuntimeEnum.ClaudeCode, null)).ConfigureAwait(false);
                RuntimeLogin harborClaude = await service.CreateAsync(NewLogin(tenant, "foundation@example.org", AgentRuntimeEnum.ClaudeCode, harbor.Id)).ConfigureAwait(false);
                RuntimeLogin otherTenant = await service.CreateAsync(NewLogin("ten_svc_elsewhere", "work@example.net", AgentRuntimeEnum.ClaudeCode, null)).ConfigureAwait(false);

                Captain captain = new Captain("svc-bind-1", AgentRuntimeEnum.ClaudeCode) { TenantId = tenant };
                AssertNull(await service.ValidateCaptainLoginAsync(captain).ConfigureAwait(false), "no login passes");

                captain.LoginId = admiralClaude.Id;
                AssertEqual(admiralClaude.Id, (await service.ValidateCaptainLoginAsync(captain).ConfigureAwait(false))!.Id, "same runtime and host");

                RuntimeLoginMismatchException runtime = await ExpectMismatchAsync(service, new Captain("svc-bind-2", AgentRuntimeEnum.Codex) { TenantId = tenant, LoginId = admiralClaude.Id }).ConfigureAwait(false);
                AssertEqual(RuntimeLoginMismatchReasonEnum.Runtime, runtime.Reason);

                RuntimeLoginMismatchException host = await ExpectMismatchAsync(service, new Captain("svc-bind-3", AgentRuntimeEnum.ClaudeCode) { TenantId = tenant, LoginId = harborClaude.Id }).ConfigureAwait(false);
                AssertEqual(RuntimeLoginMismatchReasonEnum.Host, host.Reason);
                Captain onHarbor = new Captain("svc-bind-4", AgentRuntimeEnum.ClaudeCode) { TenantId = tenant, LoginId = harborClaude.Id, UsageCaptureHarborId = harbor.Id };
                AssertNotNull(await service.ValidateCaptainLoginAsync(onHarbor).ConfigureAwait(false), "captain on the login's Harbor");
                RuntimeLoginMismatchException wrongHost = await ExpectMismatchAsync(service, new Captain("svc-bind-5", AgentRuntimeEnum.ClaudeCode) { TenantId = tenant, LoginId = admiralClaude.Id, UsageCaptureHarborId = harbor.Id }).ConfigureAwait(false);
                AssertEqual(RuntimeLoginMismatchReasonEnum.Host, wrongHost.Reason);

                // Creating or editing a captain (adoptLoginHost) that is not pinned moves it onto its Harbor login's host;
                // one pinned to another Harbor is still refused, and the launch-time check never moves a captain.
                Harbor other = await db.Harbors.CreateAsync(new Harbor { TenantId = tenant, Name = "Desk" }).ConfigureAwait(false);
                Captain adopting = new Captain("svc-bind-8", AgentRuntimeEnum.ClaudeCode) { TenantId = tenant, LoginId = harborClaude.Id };
                AssertNotNull(await RuntimeLoginBindingValidator.ValidateAsync(db, adopting, default, true).ConfigureAwait(false), "an unpinned captain takes its Harbor login");
                AssertEqual(harbor.Id, adopting.UsageCaptureHarborId, "the captain now launches on the login's Harbor");
                Captain pinnedElsewhere = new Captain("svc-bind-9", AgentRuntimeEnum.ClaudeCode) { TenantId = tenant, LoginId = harborClaude.Id, UsageCaptureHarborId = other.Id };
                try
                {
                    await RuntimeLoginBindingValidator.ValidateAsync(db, pinnedElsewhere, default, true).ConfigureAwait(false);
                    throw new AssertionException("a captain pinned to another Harbor must be refused");
                }
                catch (RuntimeLoginMismatchException ex)
                {
                    AssertEqual(RuntimeLoginMismatchReasonEnum.Host, ex.Reason);
                    AssertEqual(other.Id, pinnedElsewhere.UsageCaptureHarborId, "a pinned captain is not moved");
                }

                RuntimeLoginMismatchException foreign = await ExpectMismatchAsync(service, new Captain("svc-bind-6", AgentRuntimeEnum.ClaudeCode) { TenantId = tenant, LoginId = otherTenant.Id }).ConfigureAwait(false);
                AssertEqual(RuntimeLoginMismatchReasonEnum.LoginNotFound, foreign.Reason);
                RuntimeLoginMismatchException missing = await ExpectMismatchAsync(service, new Captain("svc-bind-7", AgentRuntimeEnum.ClaudeCode) { TenantId = tenant, LoginId = "rlg_missing" }).ConfigureAwait(false);
                AssertEqual(RuntimeLoginMismatchReasonEnum.LoginNotFound, missing.Reason);
                AssertEqual("rlg_missing", missing.LoginId);
            }));

            cases.Add(CaseAsync("bind_and_unbind_captain", "BindCaptainAsync validates and stores the login; UnbindCaptainAsync clears it; both raise events", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                RuntimeLoginService service = NewService(db);
                List<RuntimeLoginChange> changes = new List<RuntimeLoginChange>();
                service.OnLoginChanged = change => { changes.Add(change); return Task.CompletedTask; };
                string tenant = await NewTenantAsync(db, "svc-bindop").ConfigureAwait(false);
                RuntimeLogin codex = await service.CreateAsync(NewLogin(tenant, "codex-a@example.com", AgentRuntimeEnum.Codex, null)).ConfigureAwait(false);
                RuntimeLogin claude = await service.CreateAsync(NewLogin(tenant, "personal@example.com", AgentRuntimeEnum.ClaudeCode, null)).ConfigureAwait(false);
                Captain captain = await db.Captains.CreateAsync(new Captain("svc-bindop-1", AgentRuntimeEnum.Codex) { TenantId = tenant }).ConfigureAwait(false);

                await AssertThrowsAsync<RuntimeLoginMismatchException>(() => service.BindCaptainAsync(tenant, captain.Id, claude.Id), "wrong runtime").ConfigureAwait(false);
                AssertNull((await db.Captains.ReadAsync(captain.Id).ConfigureAwait(false))!.LoginId, "nothing stored on mismatch");

                await service.BindCaptainAsync(tenant, captain.Id, codex.Id).ConfigureAwait(false);
                AssertEqual(codex.Id, (await db.Captains.ReadAsync(captain.Id).ConfigureAwait(false))!.LoginId, "bound");
                AssertEqual(1, (await service.EnumerateCaptainsAsync(tenant, codex.Id).ConfigureAwait(false)).Count, "listed");
                AssertTrue(changes.Any(c => c.Kind == RuntimeLoginChangeKindEnum.CaptainBound && c.CaptainId == captain.Id), "bound event");

                await service.UnbindCaptainAsync(tenant, captain.Id).ConfigureAwait(false);
                AssertNull((await db.Captains.ReadAsync(captain.Id).ConfigureAwait(false))!.LoginId, "unbound");
                AssertTrue(changes.Any(c => c.Kind == RuntimeLoginChangeKindEnum.CaptainUnbound && c.LoginId == codex.Id), "unbound event");
            }));

            cases.Add(CaseAsync("update_refuses_to_strand_bound_captains", "Changing runtime or host is refused while captains are bound; config edits reset the status", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                RuntimeLoginService service = NewService(db);
                string tenant = await NewTenantAsync(db, "svc-upd").ConfigureAwait(false);
                Harbor harbor = await db.Harbors.CreateAsync(new Harbor { TenantId = tenant, Name = "Desk" }).ConfigureAwait(false);
                RuntimeLogin login = await service.CreateAsync(NewLogin(tenant, "personal@example.com", AgentRuntimeEnum.ClaudeCode, null)).ConfigureAwait(false);
                await service.RecordObservationAsync(tenant, login.Id, new RuntimeLoginObservation { Status = RuntimeLoginStatusEnum.SignedIn, AccountEmail = "personal@example.com" }).ConfigureAwait(false);
                Captain captain = await db.Captains.CreateAsync(new Captain("svc-upd-1", AgentRuntimeEnum.ClaudeCode) { TenantId = tenant, LoginId = login.Id }).ConfigureAwait(false);

                RuntimeLogin toCodex = (await service.ReadAsync(tenant, login.Id).ConfigureAwait(false))!;
                toCodex.Runtime = AgentRuntimeEnum.Codex;
                await AssertThrowsAsync<RuntimeLoginMismatchException>(() => service.UpdateAsync(tenant, toCodex), "runtime change").ConfigureAwait(false);
                RuntimeLogin toHarbor = (await service.ReadAsync(tenant, login.Id).ConfigureAwait(false))!;
                toHarbor.HarborId = harbor.Id;
                await AssertThrowsAsync<RuntimeLoginMismatchException>(() => service.UpdateAsync(tenant, toHarbor), "host change").ConfigureAwait(false);
                AssertEqual(AgentRuntimeEnum.ClaudeCode, (await service.ReadAsync(tenant, login.Id).ConfigureAwait(false))!.Runtime, "nothing stored");

                RuntimeLogin rename = (await service.ReadAsync(tenant, login.Id).ConfigureAwait(false))!;
                rename.Name = "personal-renamed@example.com";
                rename.Notes = "renamed";
                RuntimeLogin renamed = await service.UpdateAsync(tenant, rename).ConfigureAwait(false);
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, renamed.Status, "a rename keeps the status");
                AssertEqual("personal@example.com", renamed.AccountEmail, "observed fields are kept");

                RuntimeLogin redirect = (await service.ReadAsync(tenant, login.Id).ConfigureAwait(false))!;
                redirect.ConfigDirectory = TestLoginPaths.For("personal-2");
                RuntimeLogin redirected = await service.UpdateAsync(tenant, redirect).ConfigureAwait(false);
                AssertEqual(RuntimeLoginStatusEnum.Unverified, redirected.Status, "a new directory needs verifying again");

                await db.Captains.UpdateLoginAsync(tenant, captain.Id, null).ConfigureAwait(false);
                RuntimeLogin free = (await service.ReadAsync(tenant, login.Id).ConfigureAwait(false))!;
                free.Runtime = AgentRuntimeEnum.Codex;
                AssertEqual(AgentRuntimeEnum.Codex, (await service.UpdateAsync(tenant, free).ConfigureAwait(false)).Runtime, "allowed with no bound captains");
            }));

            cases.Add(CaseAsync("delete_refuses_while_bound", "DeleteAsync refuses with RuntimeLoginInUseException while captains are bound and no option is given", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                RuntimeLoginService service = NewService(db);
                string tenant = await NewTenantAsync(db, "svc-del").ConfigureAwait(false);
                RuntimeLogin login = await service.CreateAsync(NewLogin(tenant, "personal@example.com", AgentRuntimeEnum.ClaudeCode, null)).ConfigureAwait(false);
                Captain captain = await db.Captains.CreateAsync(new Captain("svc-del-1", AgentRuntimeEnum.ClaudeCode) { TenantId = tenant, LoginId = login.Id }).ConfigureAwait(false);

                RuntimeLoginInUseException? inUse = null;
                try
                {
                    await service.DeleteAsync(tenant, login.Id).ConfigureAwait(false);
                }
                catch (RuntimeLoginInUseException ex)
                {
                    inUse = ex;
                }

                AssertNotNull(inUse, "refused");
                AssertEqual(login.Id, inUse!.LoginId);
                AssertEqual(captain.Id, inUse.CaptainIds.Single());
                AssertNotNull(await service.ReadAsync(tenant, login.Id).ConfigureAwait(false), "kept");
                await AssertThrowsAsync<ArgumentException>(() => service.DeleteAsync(tenant, login.Id, new RuntimeLoginDeleteOptions { Unbind = true, ReplacementLoginId = "rlg_other" }), "both options").ConfigureAwait(false);
                await AssertThrowsAsync<ArgumentException>(() => service.DeleteAsync(tenant, login.Id, new RuntimeLoginDeleteOptions { ReplacementLoginId = login.Id }), "itself as replacement").ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("delete_with_unbind", "DeleteAsync with unbind returns the captains to the host default login", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                RuntimeLoginService service = NewService(db);
                string tenant = await NewTenantAsync(db, "svc-unb").ConfigureAwait(false);
                RuntimeLogin login = await service.CreateAsync(NewLogin(tenant, "personal@example.com", AgentRuntimeEnum.ClaudeCode, null)).ConfigureAwait(false);
                Captain captain = await db.Captains.CreateAsync(new Captain("svc-unb-1", AgentRuntimeEnum.ClaudeCode) { TenantId = tenant, LoginId = login.Id }).ConfigureAwait(false);

                RuntimeLoginDeleteResult result = await service.DeleteAsync(tenant, login.Id, new RuntimeLoginDeleteOptions { Unbind = true }).ConfigureAwait(false);
                AssertEqual(captain.Id, result.CaptainIds.Single());
                AssertNull(result.ReplacementLoginId, "no replacement");
                AssertNull(await service.ReadAsync(tenant, login.Id).ConfigureAwait(false), "deleted");
                AssertNull((await db.Captains.ReadAsync(captain.Id).ConfigureAwait(false))!.LoginId, "unbound");
                List<ArmadaEvent> events = await LoginEventsAsync(db, login.Id).ConfigureAwait(false);
                AssertTrue(events.Count >= 3, "created, unbound and deleted are audited");
            }));

            cases.Add(CaseAsync("delete_with_replacement", "DeleteAsync with a matching replacement moves the captains; a mismatched one is refused and nothing changes", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                RuntimeLoginService service = NewService(db);
                string tenant = await NewTenantAsync(db, "svc-rep").ConfigureAwait(false);
                RuntimeLogin login = await service.CreateAsync(NewLogin(tenant, "personal@example.com", AgentRuntimeEnum.ClaudeCode, null)).ConfigureAwait(false);
                RuntimeLogin sameRuntime = await service.CreateAsync(NewLogin(tenant, "foundation@example.org", AgentRuntimeEnum.ClaudeCode, null)).ConfigureAwait(false);
                RuntimeLogin otherRuntime = await service.CreateAsync(NewLogin(tenant, "codex-a@example.com", AgentRuntimeEnum.Codex, null)).ConfigureAwait(false);
                RuntimeLogin foreign = await service.CreateAsync(NewLogin("ten_svc_rep_other", "work@example.net", AgentRuntimeEnum.ClaudeCode, null)).ConfigureAwait(false);
                Captain one = await db.Captains.CreateAsync(new Captain("svc-rep-1", AgentRuntimeEnum.ClaudeCode) { TenantId = tenant, LoginId = login.Id }).ConfigureAwait(false);
                Captain two = await db.Captains.CreateAsync(new Captain("svc-rep-2", AgentRuntimeEnum.ClaudeCode) { TenantId = tenant, LoginId = login.Id }).ConfigureAwait(false);

                RuntimeLoginMismatchException? mismatch = null;
                try
                {
                    await service.DeleteAsync(tenant, login.Id, new RuntimeLoginDeleteOptions { ReplacementLoginId = otherRuntime.Id }).ConfigureAwait(false);
                }
                catch (RuntimeLoginMismatchException ex)
                {
                    mismatch = ex;
                }

                AssertNotNull(mismatch, "other runtime refused");
                AssertEqual(RuntimeLoginMismatchReasonEnum.Runtime, mismatch!.Reason);
                await AssertThrowsAsync<RuntimeLoginMismatchException>(() => service.DeleteAsync(tenant, login.Id, new RuntimeLoginDeleteOptions { ReplacementLoginId = foreign.Id }), "replacement in another tenant").ConfigureAwait(false);
                AssertNotNull(await service.ReadAsync(tenant, login.Id).ConfigureAwait(false), "kept after refusals");
                AssertEqual(2, await db.RuntimeLogins.CountCaptainsAsync(tenant, login.Id).ConfigureAwait(false), "captains untouched");

                RuntimeLoginDeleteResult result = await service.DeleteAsync(tenant, login.Id, new RuntimeLoginDeleteOptions { ReplacementLoginId = sameRuntime.Id }).ConfigureAwait(false);
                AssertEqual(sameRuntime.Id, result.ReplacementLoginId);
                AssertEqual(2, result.CaptainIds.Count, "moved captains");
                AssertEqual(sameRuntime.Id, (await db.Captains.ReadAsync(one.Id).ConfigureAwait(false))!.LoginId, "first moved");
                AssertEqual(sameRuntime.Id, (await db.Captains.ReadAsync(two.Id).ConfigureAwait(false))!.LoginId, "second moved");
                AssertNull(await service.ReadAsync(tenant, login.Id).ConfigureAwait(false), "deleted");
            }));

            cases.Add(CaseAsync("delete_without_captains", "DeleteAsync of an unused login needs no option", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RuntimeLoginService service = NewService(testDb.Driver);
                RuntimeLogin login = await service.CreateAsync(NewLogin("ten_svc_free", "personal@example.com", AgentRuntimeEnum.ClaudeCode, null)).ConfigureAwait(false);
                RuntimeLoginDeleteResult result = await service.DeleteAsync("ten_svc_free", login.Id).ConfigureAwait(false);
                AssertEqual(0, result.CaptainIds.Count, "no captains");
                AssertNull(await service.ReadAsync(null, login.Id).ConfigureAwait(false), "deleted");
            }));

            cases.Add(CaseAsync("tenant_isolation", "Another tenant cannot read, list, edit, observe, delete, or bind a login or captain it does not own", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                RuntimeLoginService service = NewService(db);
                string tenantA = await NewTenantAsync(db, "svc-iso-a").ConfigureAwait(false);
                string tenantB = await NewTenantAsync(db, "svc-iso-b").ConfigureAwait(false);
                RuntimeLogin loginA = await service.CreateAsync(NewLogin(tenantA, "personal@example.com", AgentRuntimeEnum.ClaudeCode, null)).ConfigureAwait(false);
                RuntimeLogin loginB = await service.CreateAsync(NewLogin(tenantB, "personal@example.com", AgentRuntimeEnum.ClaudeCode, null)).ConfigureAwait(false);
                Captain captainA = await db.Captains.CreateAsync(new Captain("svc-iso-1", AgentRuntimeEnum.ClaudeCode) { TenantId = tenantA }).ConfigureAwait(false);

                AssertNull(await service.ReadAsync(tenantB, loginA.Id).ConfigureAwait(false), "read");
                EnumerationResult<RuntimeLogin> pageB = await service.EnumerateAsync(tenantB, new EnumerationQuery()).ConfigureAwait(false);
                AssertEqual(loginB.Id, pageB.Objects.Single().Id, "list");
                EnumerationResult<RuntimeLogin> all = await service.EnumerateAsync(null, new EnumerationQuery { MaxResults = 100 }).ConfigureAwait(false);
                AssertTrue(all.Objects.Any(l => l.Id == loginA.Id) && all.Objects.Any(l => l.Id == loginB.Id), "an administrator sees both");

                RuntimeLogin edit = (await service.ReadAsync(tenantA, loginA.Id).ConfigureAwait(false))!;
                edit.Notes = "hijacked";
                await AssertThrowsAsync<KeyNotFoundException>(() => service.UpdateAsync(tenantB, edit), "update").ConfigureAwait(false);
                await AssertThrowsAsync<KeyNotFoundException>(() => service.RecordObservationAsync(tenantB, loginA.Id, new RuntimeLoginObservation { Status = RuntimeLoginStatusEnum.SignedOut }), "observe").ConfigureAwait(false);
                await AssertThrowsAsync<KeyNotFoundException>(() => service.DeleteAsync(tenantB, loginA.Id), "delete").ConfigureAwait(false);
                await AssertThrowsAsync<KeyNotFoundException>(() => service.BindCaptainAsync(tenantB, captainA.Id, loginB.Id), "bind another tenant's captain").ConfigureAwait(false);
                await AssertThrowsAsync<RuntimeLoginMismatchException>(() => service.BindCaptainAsync(tenantA, captainA.Id, loginB.Id), "bind another tenant's login").ConfigureAwait(false);

                RuntimeLogin? unchanged = await service.ReadAsync(tenantA, loginA.Id).ConfigureAwait(false);
                AssertNotNull(unchanged, "still there");
                AssertNull(unchanged!.Notes, "not edited");
                AssertEqual(RuntimeLoginStatusEnum.Unverified, unchanged.Status, "not observed");
            }));

            cases.Add(CaseAsync("record_observation", "RecordObservationAsync stores status, account details and the time of every completed check, keeping fields it does not report", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RuntimeLoginService service = NewService(testDb.Driver);
                RuntimeLogin login = await service.CreateAsync(NewLogin("ten_svc_obs", "personal@example.com", AgentRuntimeEnum.ClaudeCode, null)).ConfigureAwait(false);
                DateTime seen = new DateTime(2026, 11, 26, 8, 0, 0, DateTimeKind.Utc);

                RuntimeLogin signedIn = await service.RecordObservationAsync("ten_svc_obs", login.Id, new RuntimeLoginObservation
                {
                    Status = RuntimeLoginStatusEnum.SignedIn,
                    AccountEmail = "personal@example.com",
                    AccountPlan = "pro",
                    HostPlatform = HostPlatformEnum.Windows,
                    LoginExpiresUtc = seen.AddDays(30),
                    ObservedUtc = seen
                }).ConfigureAwait(false);
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, signedIn.Status);
                AssertEqual("personal@example.com", signedIn.AccountEmail);
                AssertEqual(HostPlatformEnum.Windows, signedIn.HostPlatform);

                DateTime checkedOut = seen.AddMinutes(9);
                RuntimeLogin signedOut = await service.RecordObservationAsync("ten_svc_obs", login.Id, new RuntimeLoginObservation { Status = RuntimeLoginStatusEnum.SignedOut, StatusDetail = "Run the sign-in command again.", ObservedUtc = checkedOut }).ConfigureAwait(false);
                RuntimeLogin? read = await service.ReadAsync("ten_svc_obs", login.Id).ConfigureAwait(false);
                AssertEqual(RuntimeLoginStatusEnum.SignedOut, read!.Status);
                AssertEqual("Run the sign-in command again.", read.StatusDetail);
                AssertEqual("personal@example.com", read.AccountEmail, "kept");
                AssertEqual("pro", read.AccountPlan, "kept");
                AssertEqual(HostPlatformEnum.Windows, read.HostPlatform, "kept");
                AssertNotNull(read.LastVerifiedUtc, "a signed-out check is a completed check");
                AssertTrue(Math.Abs((read.LastVerifiedUtc!.Value - checkedOut).TotalSeconds) < 1, "last verified is the time of the signed-out check, not the earlier sign-in (UT-10)");
                AssertNull(read.LoginExpiresUtc, "the expiry of a sign-in that no longer exists is dropped (UT-10)");

                await service.RecordObservationAsync("ten_svc_obs", login.Id, new RuntimeLoginObservation { Status = RuntimeLoginStatusEnum.Unreachable, ObservedUtc = checkedOut.AddMinutes(5) }).ConfigureAwait(false);
                RuntimeLogin? unreachable = await service.ReadAsync("ten_svc_obs", login.Id).ConfigureAwait(false);
                AssertTrue(Math.Abs((unreachable!.LastVerifiedUtc!.Value - checkedOut).TotalSeconds) < 1, "a probe that could not reach the host did not check the login");
            }));

            cases.Add(CaseAsync("signed_in_check_replaces_stale_expiry", "A signed-in check states the expiry outright: a stale value (an access token's, hours away) is replaced, and cleared when the check reports none; other checks keep it", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RuntimeLoginService service = NewService(testDb.Driver);
                RuntimeLogin login = await service.CreateAsync(NewLogin("ten_svc_exp", "personal@example.com", AgentRuntimeEnum.ClaudeCode, null)).ConfigureAwait(false);
                DateTime seen = new DateTime(2026, 11, 30, 8, 0, 0, DateTimeKind.Utc);
                await service.RecordObservationAsync("ten_svc_exp", login.Id, new RuntimeLoginObservation { Status = RuntimeLoginStatusEnum.SignedIn, LoginExpiresUtc = seen.AddHours(8), ObservedUtc = seen }).ConfigureAwait(false);

                await service.RecordObservationAsync("ten_svc_exp", login.Id, new RuntimeLoginObservation { Status = RuntimeLoginStatusEnum.SignedIn, LoginExpiresUtc = seen.AddDays(28), ObservedUtc = seen.AddMinutes(5) }).ConfigureAwait(false);
                AssertEqual(seen.AddDays(28), (await service.ReadAsync("ten_svc_exp", login.Id).ConfigureAwait(false))!.LoginExpiresUtc, "the reported sign-in end replaces the stale value");

                await service.RecordObservationAsync("ten_svc_exp", login.Id, new RuntimeLoginObservation { Status = RuntimeLoginStatusEnum.Unreachable, ObservedUtc = seen.AddMinutes(10) }).ConfigureAwait(false);
                AssertEqual(seen.AddDays(28), (await service.ReadAsync("ten_svc_exp", login.Id).ConfigureAwait(false))!.LoginExpiresUtc, "a check that did not reach the host keeps it");

                await service.RecordObservationAsync("ten_svc_exp", login.Id, new RuntimeLoginObservation { Status = RuntimeLoginStatusEnum.SignedIn, ObservedUtc = seen.AddMinutes(15) }).ConfigureAwait(false);
                AssertNull((await service.ReadAsync("ten_svc_exp", login.Id).ConfigureAwait(false))!.LoginExpiresUtc, "a signed-in check that reports no expiry clears it");
            }));

            cases.Add(CaseAsync("harbor_delete_marks_logins_unreachable", "Deleting a Harbor keeps its logins and marks them Unreachable", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                RuntimeLoginService service = NewService(db);
                Harbor harbor = await db.Harbors.CreateAsync(new Harbor { TenantId = "ten_svc_hbr", Name = "Retired" }).ConfigureAwait(false);
                RuntimeLogin login = await service.CreateAsync(NewLogin("ten_svc_hbr", "personal@example.com", AgentRuntimeEnum.ClaudeCode, harbor.Id)).ConfigureAwait(false);
                await service.RecordObservationAsync("ten_svc_hbr", login.Id, new RuntimeLoginObservation { Status = RuntimeLoginStatusEnum.SignedIn }).ConfigureAwait(false);

                HarborService harbors = new HarborService(db, Logging());
                await harbors.DeleteAsync(AuthContext.Authenticated("ten_svc_hbr", "usr_svc_hbr", true, true, "test"), harbor.Id).ConfigureAwait(false);

                RuntimeLogin? read = await service.ReadAsync("ten_svc_hbr", login.Id).ConfigureAwait(false);
                AssertNotNull(read, "kept");
                AssertEqual(RuntimeLoginStatusEnum.Unreachable, read!.Status);

                RuntimeLogin second = await service.CreateAsync(NewLogin("ten_svc_hbr", "work@example.net", AgentRuntimeEnum.ClaudeCode, null)).ConfigureAwait(false);
                AssertEqual(0, await service.MarkHarborLoginsUnreachableAsync("hbr_none", null).ConfigureAwait(false), "no logins on an unknown Harbor");
                AssertEqual(RuntimeLoginStatusEnum.Unverified, (await service.ReadAsync(null, second.Id).ConfigureAwait(false))!.Status, "Admiral login untouched");
            }));

            cases.Add(CaseAsync("handler_failures_do_not_fail_mutations", "A throwing OnLoginChanged handler is logged and the mutation still succeeds", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RuntimeLoginService service = NewService(testDb.Driver);
                service.OnLoginChanged = change => throw new InvalidOperationException("listener down");
                RuntimeLogin created = await service.CreateAsync(NewLogin("ten_svc_h", "personal@example.com", AgentRuntimeEnum.ClaudeCode, null)).ConfigureAwait(false);
                AssertNotNull(await service.ReadAsync("ten_svc_h", created.Id).ConfigureAwait(false), "created anyway");
            }));

            cases.Add(Case("harness_runtimes", "Every runtime except ApiEndpoint and Custom is a harness", TestTags.Positive, () =>
            {
                foreach (AgentRuntimeEnum runtime in Enum.GetValues<AgentRuntimeEnum>())
                {
                    bool expected = runtime != AgentRuntimeEnum.ApiEndpoint && runtime != AgentRuntimeEnum.Custom;
                    AssertEqual(expected, RuntimeLoginService.IsHarnessRuntime(runtime), runtime.ToString());
                }
            }));

            cases.Add(Case("launch_host_is_credential_harbor", "A captain's launch host for logins is its credential Harbor, or the Admiral host", TestTags.Positive, () =>
            {
                AssertNull(RuntimeLoginBindingValidator.LaunchHostOf(new Captain()), "Admiral host");
                AssertEqual("hbr_one", RuntimeLoginBindingValidator.LaunchHostOf(new Captain { UsageCaptureHarborId = "hbr_one" }));
                AssertThrows<ArgumentNullException>(() => RuntimeLoginBindingValidator.LaunchHostOf(null!), "null captain");
                Captain onHarbor = new Captain { UsageCaptureHarborId = "hbr_one" };
                AssertEqual("hbr_one", onHarbor.LaunchHarborId, "the captain reports its launch Harbor");
                AssertFalse(onHarbor.LaunchesOnAdmiral);
                AssertTrue(new Captain().LaunchesOnAdmiral, "no Harbor means the Admiral host");
                string json = System.Text.Json.JsonSerializer.Serialize(onHarbor);
                AssertContains("\"LaunchHarborId\":\"hbr_one\"", json, "serialized on captain responses");
                AssertContains("\"LaunchesOnAdmiral\":false", json);
                Captain parsed = System.Text.Json.JsonSerializer.Deserialize<Captain>("{\"LaunchHarborId\":\"hbr_other\",\"LaunchesOnAdmiral\":false}")!;
                AssertTrue(parsed.LaunchesOnAdmiral, "input cannot set the launch host");
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Runtime Login Service", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static RuntimeLoginService NewService(DatabaseDriver db)
        {
            return new RuntimeLoginService(db, Logging());
        }

        private static LoggingModule Logging()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        private static RuntimeLogin NewLogin(string tenantId, string name, AgentRuntimeEnum runtime, string? harborId)
        {
            return new RuntimeLogin { TenantId = tenantId, Name = name, Runtime = runtime, HarborId = harborId };
        }

        private static async Task<string> NewTenantAsync(DatabaseDriver db, string name)
        {
            TenantMetadata tenant = await db.Tenants.CreateAsync(new TenantMetadata(name + "-" + Guid.NewGuid().ToString("N").Substring(0, 8))).ConfigureAwait(false);
            return tenant.Id;
        }

        private static async Task<RuntimeLoginMismatchException> ExpectMismatchAsync(RuntimeLoginService service, Captain captain)
        {
            try
            {
                await service.ValidateCaptainLoginAsync(captain).ConfigureAwait(false);
            }
            catch (RuntimeLoginMismatchException ex)
            {
                AssertEqual(captain.Id, ex.CaptainId, "mismatch names the captain");
                return ex;
            }

            throw new AssertionException("expected RuntimeLoginMismatchException for captain " + captain.Name);
        }

        private static async Task<List<ArmadaEvent>> LoginEventsAsync(DatabaseDriver db, string loginId)
        {
            EnumerationQuery query = new EnumerationQuery { EventType = RuntimeLoginChange.EventType, MaxResults = 100 };
            EnumerationResult<ArmadaEvent> page = await db.Events.EnumerateAsync(query).ConfigureAwait(false);
            return page.Objects.Where(e => e.EntityId == loginId).ToList();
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

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Action body)
        {
            return CaseAsync(caseId, displayName, tag, () =>
            {
                body();
                return Task.CompletedTask;
            });
        }

        #endregion
    }
}
