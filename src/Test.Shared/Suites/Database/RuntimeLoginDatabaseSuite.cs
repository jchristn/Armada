namespace Test.Shared.Suites.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Descriptors for runtime login persistence (migration 144) on the configured provider, so the parity run covers
    /// SQLite, PostgreSQL, MySQL and SQL Server: every column round-trips, reads and deletes are tenant scoped, the unique
    /// (tenant, host, runtime, name) index holds for the Admiral host, paged enumeration filters and sorts, and
    /// captains.login_id is written, read, counted, reassigned and cleared.
    /// </summary>
    public sealed class RuntimeLoginDatabaseSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Database.RuntimeLogin";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the runtime login database suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("create_read_roundtrips_every_column", "CreateAsync and ReadAsync round-trip every stored column", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                DateTime at = new DateTime(2026, 11, 20, 10, 30, 15, DateTimeKind.Utc);
                RuntimeLogin login = NewLogin("ten_rl_a", "personal@example.com", AgentRuntimeEnum.ClaudeCode, "hbr_rl_1");
                login.UserId = "usr_rl_a";
                login.HostPlatform = HostPlatformEnum.MacOs;
                login.Mode = RuntimeLoginModeEnum.ApiKey;
                login.ConfigDirectory = TestLoginPaths.HostForm("personal");
                login.HasApiKey = true;
                login.ApiKeyPreview = "sk-example-9f2c";
                login.ApiKeyUpdatedUtc = at;
                login.AccountEmail = "personal@example.com";
                login.AccountOrganization = "Example Org";
                login.AccountPlan = "max";
                login.Status = RuntimeLoginStatusEnum.SignedIn;
                login.StatusDetail = "ok";
                login.LoginExpiresUtc = at.AddDays(30);
                login.LastVerifiedUtc = at;
                login.LastRenewedUtc = at.AddHours(1);
                login.LastRenewalAttemptUtc = at.AddHours(2);
                login.LastRenewalOutcome = RuntimeLoginRenewalOutcomeEnum.Rejected;
                login.RenewalFailureStreak = 2;
                login.MaxConcurrentMissions = 3;
                login.Notes = "primary";
                login.Active = false;
                login.CreatedUtc = at;
                login.LastUpdateUtc = at.AddMinutes(5);

                await db.RuntimeLogins.CreateAsync(login).ConfigureAwait(false);
                RuntimeLogin? read = await db.RuntimeLogins.ReadAsync(login.Id).ConfigureAwait(false);

                AssertNotNull(read, "login reloads");
                AssertStartsWith("rlg_", read!.Id);
                AssertEqual("ten_rl_a", read.TenantId);
                AssertEqual("usr_rl_a", read.UserId);
                AssertEqual("personal@example.com", read.Name);
                AssertEqual(AgentRuntimeEnum.ClaudeCode, read.Runtime);
                AssertEqual("hbr_rl_1", read.HarborId);
                AssertEqual(HostPlatformEnum.MacOs, read.HostPlatform);
                AssertEqual(RuntimeLoginModeEnum.ApiKey, read.Mode);
                AssertEqual(TestLoginPaths.HostForm("personal"), read.ConfigDirectory);
                AssertTrue(read.HasApiKey, "has api key");
                AssertEqual("9f2c", read.ApiKeyPreview);
                AssertClose(at, read.ApiKeyUpdatedUtc, "api key updated");
                AssertEqual("personal@example.com", read.AccountEmail);
                AssertEqual("Example Org", read.AccountOrganization);
                AssertEqual("max", read.AccountPlan);
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, read.Status);
                AssertEqual("ok", read.StatusDetail);
                AssertClose(at.AddDays(30), read.LoginExpiresUtc, "expires");
                AssertClose(at, read.LastVerifiedUtc, "verified");
                AssertClose(at.AddHours(1), read.LastRenewedUtc, "renewed");
                AssertClose(at.AddHours(2), read.LastRenewalAttemptUtc, "renewal attempted");
                AssertEqual(RuntimeLoginRenewalOutcomeEnum.Rejected, read.LastRenewalOutcome);
                AssertEqual(2, read.RenewalFailureStreak);
                AssertEqual(3, read.MaxConcurrentMissions);
                AssertEqual("primary", read.Notes);
                AssertFalse(read.Active, "active");
                AssertClose(at, read.CreatedUtc, "created");
                AssertClose(at.AddMinutes(5), read.LastUpdateUtc, "updated");
            }));

            cases.Add(CaseAsync("nullable_columns_roundtrip_as_null", "A login on the Admiral host with no observations reads back nulls", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RuntimeLogin login = NewLogin("ten_rl_n", "work@example.net", AgentRuntimeEnum.Codex, null);
                login.Mode = RuntimeLoginModeEnum.HostDefault;
                await testDb.Driver.RuntimeLogins.CreateAsync(login).ConfigureAwait(false);

                RuntimeLogin? read = await testDb.Driver.RuntimeLogins.ReadAsync(login.Id).ConfigureAwait(false);
                AssertNotNull(read, "login reloads");
                AssertNull(read!.HarborId, "Admiral host");
                AssertNull(read.ConfigDirectory, "config directory");
                AssertNull(read.ApiKeyPreview, "preview");
                AssertNull(read.ApiKeyUpdatedUtc, "api key updated");
                AssertNull(read.AccountEmail, "email");
                AssertNull(read.LastVerifiedUtc, "verified");
                AssertNull(read.MaxConcurrentMissions, "unlimited");
                AssertNull(read.LastRenewalAttemptUtc, "never renewed");
                AssertNull(read.LastRenewalOutcome, "no renewal outcome");
                AssertEqual(0, read.RenewalFailureStreak);
                AssertFalse(read.HasApiKey, "no key");
                AssertTrue(read.Active, "active by default");
                AssertEqual(RuntimeLoginStatusEnum.Unverified, read.Status);
            }));

            cases.Add(CaseAsync("update_roundtrips", "UpdateAsync writes every changed column", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RuntimeLogin login = NewLogin("ten_rl_u", "codex-a@example.com", AgentRuntimeEnum.Codex, null);
                await testDb.Driver.RuntimeLogins.CreateAsync(login).ConfigureAwait(false);

                login.Name = "codex-b@example.com";
                login.HarborId = "hbr_rl_u";
                login.Status = RuntimeLoginStatusEnum.Expired;
                login.AccountEmail = "codex-b@example.com";
                login.MaxConcurrentMissions = null;
                login.Notes = null;
                login.LastRenewalOutcome = RuntimeLoginRenewalOutcomeEnum.Renewed;
                login.RenewalFailureStreak = 0;
                await testDb.Driver.RuntimeLogins.UpdateAsync(login).ConfigureAwait(false);

                RuntimeLogin? read = await testDb.Driver.RuntimeLogins.ReadAsync(login.Id).ConfigureAwait(false);
                AssertNotNull(read, "login reloads");
                AssertEqual("codex-b@example.com", read!.Name);
                AssertEqual("hbr_rl_u", read.HarborId);
                AssertEqual(RuntimeLoginStatusEnum.Expired, read.Status);
                AssertEqual("codex-b@example.com", read.AccountEmail);
                AssertEqual(RuntimeLoginRenewalOutcomeEnum.Renewed, read.LastRenewalOutcome, "renewal outcome updates");
                RuntimeLogin? byName = await testDb.Driver.RuntimeLogins.ReadByNameAsync("ten_rl_u", "hbr_rl_u", AgentRuntimeEnum.Codex, "codex-b@example.com").ConfigureAwait(false);
                AssertNotNull(byName, "host key follows the Harbor on update");
            }));

            cases.Add(CaseAsync("read_and_delete_are_tenant_scoped", "Tenant-scoped ReadAsync and DeleteAsync never see another tenant's login", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                RuntimeLogin login = NewLogin("ten_rl_t1", "personal@example.com", AgentRuntimeEnum.ClaudeCode, null);
                await db.RuntimeLogins.CreateAsync(login).ConfigureAwait(false);

                AssertNull(await db.RuntimeLogins.ReadAsync("ten_rl_t2", login.Id).ConfigureAwait(false), "other tenant reads nothing");
                AssertNotNull(await db.RuntimeLogins.ReadAsync("ten_rl_t1", login.Id).ConfigureAwait(false), "own tenant reads it");

                await db.RuntimeLogins.DeleteAsync("ten_rl_t2", login.Id).ConfigureAwait(false);
                AssertTrue(await db.RuntimeLogins.ExistsAsync(login.Id).ConfigureAwait(false), "other tenant's delete changes nothing");

                await db.RuntimeLogins.DeleteAsync("ten_rl_t1", login.Id).ConfigureAwait(false);
                AssertFalse(await db.RuntimeLogins.ExistsAsync(login.Id).ConfigureAwait(false), "own tenant deletes it");
            }));

            cases.Add(CaseAsync("unique_name_per_tenant_host_runtime", "The unique index refuses a second login with the same tenant, host, runtime and name, including on the Admiral host", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                await db.RuntimeLogins.CreateAsync(NewLogin("ten_rl_q", "personal@example.com", AgentRuntimeEnum.ClaudeCode, null)).ConfigureAwait(false);
                await AssertThrowsAsync<DuplicateEntityException>(() => db.RuntimeLogins.CreateAsync(NewLogin("ten_rl_q", "personal@example.com", AgentRuntimeEnum.ClaudeCode, null)), "same name on the Admiral host").ConfigureAwait(false);

                await db.RuntimeLogins.CreateAsync(NewLogin("ten_rl_q", "personal@example.com", AgentRuntimeEnum.ClaudeCode, "hbr_rl_q")).ConfigureAwait(false);
                await db.RuntimeLogins.CreateAsync(NewLogin("ten_rl_q", "personal@example.com", AgentRuntimeEnum.Codex, null)).ConfigureAwait(false);
                await db.RuntimeLogins.CreateAsync(NewLogin("ten_rl_q2", "personal@example.com", AgentRuntimeEnum.ClaudeCode, null)).ConfigureAwait(false);
                await AssertThrowsAsync<DuplicateEntityException>(() => db.RuntimeLogins.CreateAsync(NewLogin("ten_rl_q", "personal@example.com", AgentRuntimeEnum.ClaudeCode, "hbr_rl_q")), "same name on the same Harbor").ConfigureAwait(false);

                List<RuntimeLogin> tenant = await db.RuntimeLogins.EnumerateAsync("ten_rl_q").ConfigureAwait(false);
                AssertEqual(3, tenant.Count, "logins in the tenant");
            }));

            cases.Add(CaseAsync("read_by_name_ignores_case_and_scopes_host", "ReadByNameAsync ignores case and matches only the named host and runtime", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                RuntimeLogin admiral = NewLogin("ten_rl_b", "Foundation@example.org", AgentRuntimeEnum.ClaudeCode, null);
                await db.RuntimeLogins.CreateAsync(admiral).ConfigureAwait(false);

                RuntimeLogin? found = await db.RuntimeLogins.ReadByNameAsync("ten_rl_b", null, AgentRuntimeEnum.ClaudeCode, "foundation@EXAMPLE.org").ConfigureAwait(false);
                AssertNotNull(found, "case-insensitive match");
                AssertEqual(admiral.Id, found!.Id);
                AssertNull(await db.RuntimeLogins.ReadByNameAsync("ten_rl_b", "hbr_other", AgentRuntimeEnum.ClaudeCode, "foundation@example.org").ConfigureAwait(false), "other host");
                AssertNull(await db.RuntimeLogins.ReadByNameAsync("ten_rl_b", null, AgentRuntimeEnum.Codex, "foundation@example.org").ConfigureAwait(false), "other runtime");
                AssertNull(await db.RuntimeLogins.ReadByNameAsync("ten_rl_other", null, AgentRuntimeEnum.ClaudeCode, "foundation@example.org").ConfigureAwait(false), "other tenant");
            }));

            cases.Add(CaseAsync("enumerate_page_filters_and_sorts", "EnumeratePageAsync filters by runtime, host, status, name, account email and active, sorts by name, and counts exactly", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                RuntimeLogin a = NewLogin("ten_rl_e", "personal@example.com", AgentRuntimeEnum.ClaudeCode, null);
                a.AccountEmail = "Personal@Example.com";
                a.Status = RuntimeLoginStatusEnum.SignedIn;
                RuntimeLogin b = NewLogin("ten_rl_e", "foundation@example.org", AgentRuntimeEnum.ClaudeCode, "hbr_rl_e");
                b.Status = RuntimeLoginStatusEnum.SignedOut;
                RuntimeLogin c = NewLogin("ten_rl_e", "codex_a 100%", AgentRuntimeEnum.Codex, null);
                c.Active = false;
                RuntimeLogin other = NewLogin("ten_rl_e2", "work@example.net", AgentRuntimeEnum.ClaudeCode, null);
                foreach (RuntimeLogin login in new[] { a, b, c, other }) await db.RuntimeLogins.CreateAsync(login).ConfigureAwait(false);

                ScopedEnumerationFilter tenant = ScopedEnumerationFilter.ForTenant("ten_rl_e");
                AssertIds(await Page(db, new RuntimeLoginFilter(), tenant).ConfigureAwait(false), "tenant scope", a.Id, b.Id, c.Id);
                AssertIds(await Page(db, new RuntimeLoginFilter(), new ScopedEnumerationFilter()).ConfigureAwait(false), "every tenant", a.Id, b.Id, c.Id, other.Id);
                AssertIds(await Page(db, new RuntimeLoginFilter { Runtime = AgentRuntimeEnum.ClaudeCode }, tenant).ConfigureAwait(false), "runtime", a.Id, b.Id);
                AssertIds(await Page(db, new RuntimeLoginFilter { HarborId = "hbr_rl_e" }, tenant).ConfigureAwait(false), "harbor", b.Id);
                AssertIds(await Page(db, new RuntimeLoginFilter { AdmiralHostOnly = true }, tenant).ConfigureAwait(false), "Admiral host", a.Id, c.Id);
                AssertIds(await Page(db, new RuntimeLoginFilter { Status = RuntimeLoginStatusEnum.SignedOut }, tenant).ConfigureAwait(false), "status", b.Id);
                AssertIds(await Page(db, new RuntimeLoginFilter { Name = "EXAMPLE" }, tenant).ConfigureAwait(false), "name contains", a.Id, b.Id);
                AssertIds(await Page(db, new RuntimeLoginFilter { Name = "a 100%" }, tenant).ConfigureAwait(false), "name with LIKE wildcards", c.Id);
                AssertIds(await Page(db, new RuntimeLoginFilter { Name = "l_e" }, tenant).ConfigureAwait(false), "underscore is literal");
                AssertIds(await Page(db, new RuntimeLoginFilter { AccountEmail = "personal@example.COM" }, tenant).ConfigureAwait(false), "account email", a.Id);
                AssertIds(await Page(db, new RuntimeLoginFilter { Active = false }, tenant).ConfigureAwait(false), "inactive", c.Id);

                EnumerationQuery byName = new EnumerationQuery { Order = EnumerationOrderEnum.CreatedAscending, PageSize = 2, PageNumber = 1 };
                EnumerationResult<RuntimeLogin> first = await db.RuntimeLogins.EnumeratePageAsync(byName, new RuntimeLoginFilter { SortBy = RuntimeLoginSortEnum.Name }, tenant).ConfigureAwait(false);
                AssertEqual(3L, first.TotalRecords, "total");
                AssertEqual(2, first.TotalPages, "pages");
                AssertEqual(2, first.Objects.Count, "page size");
                AssertEqual(c.Id, first.Objects[0].Id, "first by name");
                AssertEqual(b.Id, first.Objects[1].Id, "second by name");
                byName.PageNumber = 2;
                EnumerationResult<RuntimeLogin> second = await db.RuntimeLogins.EnumeratePageAsync(byName, new RuntimeLoginFilter { SortBy = RuntimeLoginSortEnum.Name }, tenant).ConfigureAwait(false);
                AssertEqual(1, second.Objects.Count, "last page");
                AssertEqual(a.Id, second.Objects[0].Id, "third by name");
            }));

            cases.Add(CaseAsync("enumerate_sorts_by_expiry_nulls_last", "SortBy LoginExpiresUtc orders by expiry in both directions with unknown expiry last, ties broken by id, and pages never overlap (UX1-23)", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                DateTime now = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
                RuntimeLogin soon = NewLogin("ten_rl_x", "soon@example.com", AgentRuntimeEnum.ClaudeCode, null);
                soon.LoginExpiresUtc = now.AddDays(1);
                RuntimeLogin later = NewLogin("ten_rl_x", "later@example.com", AgentRuntimeEnum.ClaudeCode, null);
                later.LoginExpiresUtc = now.AddDays(30);
                RuntimeLogin never = NewLogin("ten_rl_x", "never@example.com", AgentRuntimeEnum.ClaudeCode, null);
                RuntimeLogin unknown = NewLogin("ten_rl_x", "unknown@example.com", AgentRuntimeEnum.Codex, null);
                foreach (RuntimeLogin login in new[] { never, later, soon, unknown }) await db.RuntimeLogins.CreateAsync(login).ConfigureAwait(false);
                ScopedEnumerationFilter tenant = ScopedEnumerationFilter.ForTenant("ten_rl_x");
                RuntimeLoginFilter byExpiry = new RuntimeLoginFilter { SortBy = RuntimeLoginSortEnum.LoginExpiresUtc };
                List<string> unknownAscending = new[] { never.Id, unknown.Id }.OrderBy(id => id, StringComparer.Ordinal).ToList();

                EnumerationResult<RuntimeLogin> ascending = await db.RuntimeLogins.EnumeratePageAsync(new EnumerationQuery { Order = EnumerationOrderEnum.CreatedAscending, PageSize = 10 }, byExpiry, tenant).ConfigureAwait(false);
                AssertEqual(String.Join(",", new[] { soon.Id, later.Id }.Concat(unknownAscending)), String.Join(",", ascending.Objects.Select(l => l.Id)), "ascending: soonest first, unknown last by id");
                EnumerationResult<RuntimeLogin> descending = await db.RuntimeLogins.EnumeratePageAsync(new EnumerationQuery { Order = EnumerationOrderEnum.CreatedDescending, PageSize = 10 }, byExpiry, tenant).ConfigureAwait(false);
                List<string> unknownDescending = Enumerable.Reverse(unknownAscending).ToList();
                AssertEqual(String.Join(",", new[] { later.Id, soon.Id }.Concat(unknownDescending)), String.Join(",", descending.Objects.Select(l => l.Id)), "descending: latest first, unknown still last");

                List<string> paged = new List<string>();
                for (int pageNumber = 1; pageNumber <= 4; pageNumber++)
                {
                    EnumerationResult<RuntimeLogin> page = await db.RuntimeLogins.EnumeratePageAsync(new EnumerationQuery { Order = EnumerationOrderEnum.CreatedAscending, PageSize = 1, PageNumber = pageNumber }, byExpiry, tenant).ConfigureAwait(false);
                    AssertEqual(4L, page.TotalRecords, "total");
                    paged.AddRange(page.Objects.Select(l => l.Id));
                }
                AssertEqual(String.Join(",", ascending.Objects.Select(l => l.Id)), String.Join(",", paged), "one-row pages walk the same order without overlap");
            }));

            cases.Add(CaseAsync("captain_login_id_roundtrips", "Captain create, update, read and UpdateLoginAsync persist login_id", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                string tenantId = await NewTenantAsync(db, "rl-captain").ConfigureAwait(false);
                Captain captain = new Captain("rl-captain-1", AgentRuntimeEnum.ClaudeCode) { TenantId = tenantId, LoginId = "rlg_bound_1" };
                await db.Captains.CreateAsync(captain).ConfigureAwait(false);
                AssertEqual("rlg_bound_1", (await db.Captains.ReadAsync(captain.Id).ConfigureAwait(false))!.LoginId, "insert");

                captain.LoginId = "rlg_bound_2";
                await db.Captains.UpdateAsync(captain).ConfigureAwait(false);
                AssertEqual("rlg_bound_2", (await db.Captains.ReadAsync(tenantId, captain.Id).ConfigureAwait(false))!.LoginId, "update");

                AssertFalse(await db.Captains.UpdateLoginAsync("ten_other", captain.Id, null).ConfigureAwait(false), "other tenant changes nothing");
                AssertEqual("rlg_bound_2", (await db.Captains.ReadAsync(captain.Id).ConfigureAwait(false))!.LoginId, "still bound");
                AssertTrue(await db.Captains.UpdateLoginAsync(tenantId, captain.Id, null).ConfigureAwait(false), "own tenant clears it");
                AssertNull((await db.Captains.ReadAsync(captain.Id).ConfigureAwait(false))!.LoginId, "cleared");
                AssertTrue(await db.Captains.UpdateLoginAsync(null, captain.Id, "rlg_bound_3").ConfigureAwait(false), "any tenant sets it");
                AssertEqual("rlg_bound_3", (await db.Captains.ReadAsync(captain.Id).ConfigureAwait(false))!.LoginId, "set");

                List<Captain> enumerated = await db.Captains.EnumerateAsync(tenantId).ConfigureAwait(false);
                AssertEqual("rlg_bound_3", enumerated.Single(c => c.Id == captain.Id).LoginId, "enumerate reads it");
            }));

            cases.Add(CaseAsync("captains_by_login_count_and_reassign", "Bound captains are listed, counted, moved to a replacement and unbound, within the tenant", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                string tenantA = await NewTenantAsync(db, "rl-count-a").ConfigureAwait(false);
                string tenantB = await NewTenantAsync(db, "rl-count-b").ConfigureAwait(false);
                await db.Captains.CreateAsync(new Captain("rl-count-1", AgentRuntimeEnum.ClaudeCode) { TenantId = tenantA, LoginId = "rlg_x" }).ConfigureAwait(false);
                await db.Captains.CreateAsync(new Captain("rl-count-2", AgentRuntimeEnum.ClaudeCode) { TenantId = tenantA, LoginId = "rlg_x" }).ConfigureAwait(false);
                await db.Captains.CreateAsync(new Captain("rl-count-3", AgentRuntimeEnum.ClaudeCode) { TenantId = tenantA, LoginId = "rlg_y" }).ConfigureAwait(false);
                await db.Captains.CreateAsync(new Captain("rl-count-4", AgentRuntimeEnum.ClaudeCode) { TenantId = tenantA }).ConfigureAwait(false);
                await db.Captains.CreateAsync(new Captain("rl-count-5", AgentRuntimeEnum.ClaudeCode) { TenantId = tenantB, LoginId = "rlg_x" }).ConfigureAwait(false);

                AssertEqual(2, await db.RuntimeLogins.CountCaptainsAsync(tenantA, "rlg_x").ConfigureAwait(false), "tenant A on x");
                AssertEqual(3, await db.RuntimeLogins.CountCaptainsAsync(null, "rlg_x").ConfigureAwait(false), "every tenant on x");
                Dictionary<string, int> counts = await db.RuntimeLogins.CountCaptainsByLoginAsync(tenantA).ConfigureAwait(false);
                AssertEqual(2, counts.Count, "logins with captains");
                AssertEqual(2, counts["rlg_x"], "x");
                AssertEqual(1, counts["rlg_y"], "y");

                List<Captain> onX = await db.Captains.EnumerateByLoginAsync(tenantA, "rlg_x").ConfigureAwait(false);
                AssertEqual(2, onX.Count, "bound to x in tenant A");
                AssertTrue(onX.All(c => c.TenantId == tenantA), "no cross-tenant captains");

                AssertEqual(2, await db.RuntimeLogins.ReassignCaptainsAsync(tenantA, "rlg_x", "rlg_z").ConfigureAwait(false), "moved");
                AssertEqual(2, await db.RuntimeLogins.CountCaptainsAsync(tenantA, "rlg_z").ConfigureAwait(false), "on z");
                AssertEqual(1, await db.RuntimeLogins.CountCaptainsAsync(tenantB, "rlg_x").ConfigureAwait(false), "tenant B untouched");

                AssertEqual(2, await db.RuntimeLogins.ReassignCaptainsAsync(tenantA, "rlg_z", null).ConfigureAwait(false), "unbound");
                AssertEqual(0, await db.RuntimeLogins.CountCaptainsAsync(tenantA, "rlg_z").ConfigureAwait(false), "none on z");
                AssertEqual(0, (await db.Captains.EnumerateByLoginAsync(tenantA, "rlg_z").ConfigureAwait(false)).Count, "none listed");
            }));

            cases.Add(CaseAsync("mark_harbor_unreachable", "MarkHarborUnreachableAsync changes only that Harbor's logins and keeps them", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                RuntimeLogin onHarbor = NewLogin("ten_rl_h", "personal@example.com", AgentRuntimeEnum.ClaudeCode, "hbr_rl_gone");
                onHarbor.Status = RuntimeLoginStatusEnum.SignedIn;
                RuntimeLogin onAdmiral = NewLogin("ten_rl_h", "work@example.net", AgentRuntimeEnum.ClaudeCode, null);
                onAdmiral.Status = RuntimeLoginStatusEnum.SignedIn;
                await db.RuntimeLogins.CreateAsync(onHarbor).ConfigureAwait(false);
                await db.RuntimeLogins.CreateAsync(onAdmiral).ConfigureAwait(false);

                AssertEqual(1, await db.RuntimeLogins.MarkHarborUnreachableAsync("hbr_rl_gone", "Harbor deleted").ConfigureAwait(false), "changed");
                RuntimeLogin? gone = await db.RuntimeLogins.ReadAsync(onHarbor.Id).ConfigureAwait(false);
                AssertEqual(RuntimeLoginStatusEnum.Unreachable, gone!.Status, "Harbor login");
                AssertEqual("Harbor deleted", gone.StatusDetail, "detail");
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, (await db.RuntimeLogins.ReadAsync(onAdmiral.Id).ConfigureAwait(false))!.Status, "Admiral login untouched");
            }));

            cases.Add(CaseAsync("null_arguments_throw", "Guard clauses reject null ids and entities", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                await AssertThrowsAsync<ArgumentNullException>(() => db.RuntimeLogins.CreateAsync(null!), "create").ConfigureAwait(false);
                await AssertThrowsAsync<ArgumentNullException>(() => db.RuntimeLogins.ReadAsync(""), "read").ConfigureAwait(false);
                await AssertThrowsAsync<ArgumentNullException>(() => db.RuntimeLogins.UpdateAsync(null!), "update").ConfigureAwait(false);
                await AssertThrowsAsync<ArgumentNullException>(() => db.RuntimeLogins.CountCaptainsAsync(null, ""), "count").ConfigureAwait(false);
                await AssertThrowsAsync<ArgumentNullException>(() => db.Captains.EnumerateByLoginAsync(null, ""), "captains by login").ConfigureAwait(false);
                await AssertThrowsAsync<ArgumentNullException>(() => db.RuntimeLogins.EnumeratePageAsync(new EnumerationQuery(), null!, new ScopedEnumerationFilter()), "filter").ConfigureAwait(false);
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Runtime Login Database",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static RuntimeLogin NewLogin(string tenantId, string name, AgentRuntimeEnum runtime, string? harborId)
        {
            return new RuntimeLogin
            {
                TenantId = tenantId,
                Name = name,
                Runtime = runtime,
                HarborId = harborId
            };
        }

        private static async Task<string> NewTenantAsync(DatabaseDriver db, string name)
        {
            TenantMetadata tenant = await db.Tenants.CreateAsync(new TenantMetadata(name + "-" + Guid.NewGuid().ToString("N").Substring(0, 8))).ConfigureAwait(false);
            return tenant.Id;
        }

        private static async Task<EnumerationResult<RuntimeLogin>> Page(DatabaseDriver db, RuntimeLoginFilter filter, ScopedEnumerationFilter scope)
        {
            return await db.RuntimeLogins.EnumeratePageAsync(new EnumerationQuery { PageSize = 100 }, filter, scope).ConfigureAwait(false);
        }

        private static void AssertIds(EnumerationResult<RuntimeLogin> page, string label, params string[] expected)
        {
            List<string> actual = page.Objects.Select(l => l.Id).OrderBy(id => id, StringComparer.Ordinal).ToList();
            List<string> wanted = expected.OrderBy(id => id, StringComparer.Ordinal).ToList();
            AssertEqual(String.Join(",", wanted), String.Join(",", actual), label);
            AssertEqual((long)expected.Length, page.TotalRecords, label + " total");
        }

        private static void AssertClose(DateTime expected, DateTime? actual, string label)
        {
            AssertNotNull(actual, label);
            double delta = Math.Abs((actual!.Value.ToUniversalTime() - expected).TotalMilliseconds);
            AssertTrue(delta < 1.5, label + ": expected " + expected.ToString("o") + " but read " + actual.Value.ToString("o"));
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
