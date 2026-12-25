namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;
    using Portal = Armada.Onboarding.Admiral;

    /// <summary>
    /// The hosted cases of <see cref="TokenRevealSuite"/>: an administrator's account that somebody outside its tenant
    /// created, reset or promoted waits, everybody it concerns is told, and the provisioning credential reaches the portal's
    /// own calls only.
    /// </summary>
    internal static class TokenRevealHostedCases
    {
        private const string Password = "Hosted-Pass-1234";

        /// <summary>
        /// The cases.
        /// </summary>
        /// <param name="suiteId">Suite they belong to.</param>
        /// <returns>Descriptors.</returns>
        internal static List<TestCaseDescriptor> Build(string suiteId)
        {
            return new List<TestCaseDescriptor>
            {
                Case(suiteId, "hosted_planted_admin_waits", "An admin account the operator plants in a tenant can neither reveal nor lend, nor pass its access on, and the tenant is told", PlantedAsync),
                Case(suiteId, "hosted_reset_and_promotion_wait", "A password reset and a promotion from outside wait too; what the tenant does itself does not", ResetAsync),
                Case(suiteId, "hosted_hold_is_fixed_when_made", "Lowering the setting does not shorten a hold, and a self-hosted Admiral holds nothing by default", SettingAsync),
                Case(suiteId, "hosted_provisioning_makes_the_portals_calls", "Every call of the portal's gateway works with a provisioning credential, and they are exactly the listed ones", PortalAsync),
                Case(suiteId, "hosted_provisioning_reaches_nothing_else", "The provisioning credential reads no list, touches no global admin and no account of the operator's tenant, and deletes only by purge", BeyondAsync)
            };
        }

        private static async Task PlantedAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            E2ETenantUser customer = await E2ETenantUser.CreateAsync(server.Client, "customer").ConfigureAwait(false);
            TestAdmin owner = await SignInAsync(server, customer.TenantId, customer.UserId).ConfigureAwait(false);
            string secret = await HarnessTokenAsync(client, owner).ConfigureAwait(false);
            using WebSocketTestClient socket = await WebSocketTestClient.ConnectAsync(server.Settings.AdmiralPort, customer.BearerToken).ConfigureAwait(false);
            await socket.SendAsync(new Dictionary<string, object> { ["Route"] = "subscribe" }).ConfigureAwait(false);
            AssertNotNull(await socket.WaitForAsync(m => E2eWebSocketFrame.IsType(m, "status.snapshot")).ConfigureAwait(false), "subscribed");

            server.Settings.HostedMode = true;
            UserMaster planted = await CreateAsync(client, server.Admin, customer.TenantId, "planted@x.test", true).ConfigureAwait(false);
            string? frame = await socket.WaitForAsync(m => E2eWebSocketFrame.IsType(m, AccountNotice.EventType)).ConfigureAwait(false);
            AssertNotNull(frame, "the tenant's administrator is told at once");
            AssertContains("planted@x.test", frame!, "about which account");

            TestAdmin intruder = await SignInAsync(server, customer.TenantId, planted.Id).ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.AccountHeld, 403, await RevealAsync(client, secret, intruder).ConfigureAwait(false), "a planted account reveals nothing").ConfigureAwait(false);
            string own = await HarnessTokenAsync(client, intruder).ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.AccountHeld, 403, await LendAsync(client, own, intruder, true).ConfigureAwait(false), "and lends nothing").ConfigureAwait(false);
            CredentialApi.AssertStatus(200, await LendAsync(client, own, intruder, false).ConfigureAwait(false), "taking every kind back is always possible");
            CredentialApi.AssertStatus(200, await RevealAsync(client, secret, owner).ConfigureAwait(false), "the tenant's own administrator does not wait");

            // Neither a second account nor somebody else's password gets around the wait.
            UserMaster second = await CreateAsync(client, intruder, customer.TenantId, "second@x.test", true).ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.AccountHeld, 403, await RevealAsync(client, secret, await SignInAsync(server, customer.TenantId, second.Id).ConfigureAwait(false)).ConfigureAwait(false), "an account it makes").ConfigureAwait(false);
            await ChangeAsync(server, client, intruder, customer.UserId, u => u.Password = Password).ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.AccountHeld, 403, await RevealAsync(client, secret, await SignInAsync(server, customer.TenantId, customer.UserId).ConfigureAwait(false)).ConfigureAwait(false), "an account it resets").ConfigureAwait(false);

            owner = await SignInAsync(server, customer.TenantId, customer.UserId).ConfigureAwait(false);
            EnumerationResult<AccountNotice> notices = await NoticesAsync(client, owner).ConfigureAwait(false);
            AssertEqual(3L, notices.TotalRecords, "one notice for each change");
            AccountNotice first = notices.Objects.Single(n => n.UserId == planted.Id);
            AssertEqual(AccountChangeEnum.Created, first.Change);
            AssertEqual(Constants.DefaultUserId, first.ChangedByUserId);
            AssertFalse(first.BySignUpService, "by the operator");
            AssertTrue(first.HeldUntilUtc > DateTime.UtcNow.AddHours(23) && first.HeldUntilUtc < DateTime.UtcNow.AddHours(25), "a day");
            UserMaster ownerUser = (await server.Server!.Database.Users.ReadByIdAsync(customer.UserId, ct).ConfigureAwait(false))!;
            AssertTrue(first.Recipients.Contains("planted@x.test") && first.Recipients.Contains(ownerUser.Email), "the account and the tenant's other administrators: " + String.Join(",", first.Recipients));

            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(server.Client, "stranger").ConfigureAwait(false);
            AssertFalse((await NoticesAsync(client, await SignInAsync(server, stranger.TenantId, stranger.UserId).ConfigureAwait(false)).ConfigureAwait(false)).Objects.Any(n => n.TenantId == customer.TenantId), "another tenant sees none of them");
            CredentialApi.AssertStatus(403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/account-notices/" + first.Id + "/sent", null, intruder.Session).ConfigureAwait(false), "a tenant cannot mark a notice as sent");
        }

        private static async Task ResetAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            E2ETenantUser customer = await E2ETenantUser.CreateAsync(server.Client, "customer").ConfigureAwait(false);
            E2ETenantUser member = await E2ETenantUser.CreateAsync(server.Client, "member", false, customer.TenantId).ConfigureAwait(false);
            TestAdmin owner = await SignInAsync(server, customer.TenantId, customer.UserId).ConfigureAwait(false);
            string secret = await HarnessTokenAsync(client, owner).ConfigureAwait(false);
            server.Settings.HostedMode = true;

            await ChangeAsync(server, client, server.Admin, member.UserId, u => u.Password = Password).ConfigureAwait(false);
            AssertEqual(0L, (await NoticesAsync(client, owner).ConfigureAwait(false)).TotalRecords, "an account without power needs no wait");
            UserMaster colleague = await CreateAsync(client, owner, customer.TenantId, "colleague@x.test", true).ConfigureAwait(false);
            TestAdmin second = await SignInAsync(server, customer.TenantId, colleague.Id).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, await RevealAsync(client, secret, second).ConfigureAwait(false), "an administrator the tenant made itself");
            await ChangeAsync(server, client, owner, colleague.Id, u => u.Password = Password).ConfigureAwait(false);
            AssertEqual(0L, (await NoticesAsync(client, owner).ConfigureAwait(false)).TotalRecords, "nor does a change from inside");

            await ChangeAsync(server, client, server.Admin, member.UserId, u => u.IsTenantAdmin = true).ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.AccountHeld, 403, await RevealAsync(client, secret, await SignInAsync(server, customer.TenantId, member.UserId).ConfigureAwait(false)).ConfigureAwait(false), "promoted from outside").ConfigureAwait(false);
            await ChangeAsync(server, client, server.Admin, colleague.Id, u => u.Password = Password + "5").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.AccountHeld, 403, await RevealAsync(client, secret, await SignInAsync(server, customer.TenantId, colleague.Id).ConfigureAwait(false)).ConfigureAwait(false), "reset from outside").ConfigureAwait(false);

            string before = (await server.Server!.Database.Users.ReadByIdAsync(customer.UserId, ct).ConfigureAwait(false))!.Email;
            await ChangeAsync(server, client, server.Admin, customer.UserId, u => u.Email = "moved@x.test").ConfigureAwait(false);
            AccountNotice moved = (await NoticesAsync(client, owner).ConfigureAwait(false)).Objects.Single(n => n.Change == AccountChangeEnum.EmailChanged);
            AssertTrue(moved.Recipients.Contains(before), "told at the old address");
            AssertNull(moved.HeldUntilUtc, "a new address alone holds nothing");
            CredentialApi.AssertStatus(200, await RevealAsync(client, secret, owner).ConfigureAwait(false), "so the owner still reveals");
        }

        private static async Task SettingAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            E2ETenantUser customer = await E2ETenantUser.CreateAsync(server.Client, "customer").ConfigureAwait(false);
            TestAdmin owner = await SignInAsync(server, customer.TenantId, customer.UserId).ConfigureAwait(false);
            string secret = await HarnessTokenAsync(client, owner).ConfigureAwait(false);
            AssertEqual(0L, (await NoticesAsync(client, owner).ConfigureAwait(false)).TotalRecords, "self-hosted: no notice");

            server.Settings.Access.OutsideChangeHoldHours = 2;
            await ChangeAsync(server, client, server.Admin, customer.UserId, u => u.Password = Password).ConfigureAwait(false);
            owner = await SignInAsync(server, customer.TenantId, customer.UserId).ConfigureAwait(false);
            server.Settings.Access.OutsideChangeHoldHours = 0;
            await CredentialApi.AssertRefusedAsync(ActRefusal.AccountHeld, 403, await RevealAsync(client, secret, owner).ConfigureAwait(false), "still held").ConfigureAwait(false);
            await ChangeAsync(server, client, server.Admin, customer.UserId, u => u.Password = Password + "5").ConfigureAwait(false);
            AssertEqual(1L, (await NoticesAsync(client, await SignInAsync(server, customer.TenantId, customer.UserId).ConfigureAwait(false)).ConfigureAwait(false)).TotalRecords, "nothing new at 0 hours on a self-hosted Admiral");
        }

        private static async Task PortalAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            server.Settings.HostedMode = true;
            string service = await ProvisioningAsync(client, server).ConfigureAwait(false);
            using Portal.AdmiralGateway gateway = new Portal.AdmiralGateway(new Armada.Onboarding.Settings.AdmiralEntry { BaseUrl = server.BaseUrl, SysadminToken = service });
            Portal.AdmiralTenantCreateResult tenant = await gateway.CreateTenantAsync(new Portal.AdmiralTenantCreateRequest
            {
                Name = "Customer",
                Owner = new Portal.AdmiralOwnerRequest { Email = "owner@x.test", Password = Password }
            }, "key-1", ct).ConfigureAwait(false);
            AssertEqual("Customer", (await gateway.GetTenantAsync(tenant.Id, ct).ConfigureAwait(false))!.Name);

            Portal.TenantEntitlements limits = await gateway.SetEntitlementsAsync(tenant.Id, new Portal.TenantEntitlements { PlanName = "Pro", MaxUsers = 5, MaxEmployees = 1, MaxExecutives = 2, RetentionDays = 30 }, ct).ConfigureAwait(false);
            AssertTrue(limits.PlanName == "Pro" && limits.MaxEmployees == 1 && limits.MaxExecutives == 2 && limits.RetentionDays == 30, "every limit arrives");
            TenantEntitlements stored = (await server.Server!.Database.Tenants.ReadEntitlementsAsync(tenant.Id, ct).ConfigureAwait(false))!;
            AssertTrue(stored.PlanName == "Pro" && stored.MaxEmployees == 1 && stored.MaxExecutives == 2 && stored.RetentionDays == 30, "and is stored");

            string person = (await gateway.AuthenticateAsync(tenant.Id, "owner@x.test", Password, ct).ConfigureAwait(false))!.Token;
            AssertTrue((await gateway.VerifyPasswordAsync(tenant.Id, "owner@x.test", Password, ct).ConfigureAwait(false)).Valid, "password check");
            Armada.Onboarding.Models.PortalExecutives executives = await gateway.GetExecutivesAsync(person, ct).ConfigureAwait(false);
            string? seeded = (await server.Server!.Database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(tenant.Id), new Armada.Core.Models.EmployeeCriteria { IsBuiltIn = true }, ct).ConfigureAwait(false)).Single(e => e.HasOffice).Name;
            AssertTrue(!String.IsNullOrEmpty(seeded) && executives.BuiltInName == seeded, "Getting started names the tenant's built-in executive");
            AssertEqual(0L, executives.Others, "and no other exists yet");
            using (HttpClient hire = Anonymous(server))
            {
                CredentialApi.AssertStatus(201, await CredentialApi.SendAsync(hire, HttpMethod.Post, "/api/v1/employees", new { Name = "First", Duties = new[] { "Build" } }, person).ConfigureAwait(false), "one employee");
                HttpResponseMessage over = await CredentialApi.SendAsync(hire, HttpMethod.Post, "/api/v1/employees", new { Name = "Second", Duties = new[] { "Build" } }, person).ConfigureAwait(false);
                CredentialApi.AssertStatus(409, over, "a second");
                AssertContains("TenantLimitExceeded", await over.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
            }

            Portal.TenantUsage usage = await gateway.GetUsageAsync(tenant.Id, null, ct).ConfigureAwait(false);
            AssertEqual(1L, usage.Employees, "the built-in employees are not counted");
            AssertEqual(0L, usage.Executives, "nor is the built-in executive");

            // A colleague accepts an invitation, and the portal changes accounts for the people signed in to it.
            Portal.AdmiralUser colleague = await gateway.CreateUserAsync(new Portal.AdmiralUserUpdate { TenantId = tenant.Id, Email = "colleague@x.test", Password = Password, IsTenantAdmin = false, Active = true }, ct).ConfigureAwait(false);
            AssertEqual("Colleague", (await gateway.UpdateUserAsync(colleague.Id, Update(colleague, u => u.FirstName = "Colleague"), person, ct).ConfigureAwait(false)).FirstName, "an administrator changes a user");
            string member = (await gateway.AuthenticateAsync(tenant.Id, "colleague@x.test", Password, ct).ConfigureAwait(false))!.Token;
            AssertEqual("Me", (await gateway.UpdateUserAsync(colleague.Id, Update(colleague, u => u.FirstName = "Me"), member, ct).ConfigureAwait(false)).FirstName, "a person changes the own name");
            await AssertThrowsAsync<Portal.AdmiralGatewayException>(() => gateway.UpdateUserAsync(colleague.Id, Update(colleague, u => u.IsTenantAdmin = true), member, ct), "and not the own power").ConfigureAwait(false);
            await AssertThrowsAsync<Portal.AdmiralGatewayException>(() => gateway.UpdateUserAsync(tenant.OwnerUserId!, Update(colleague, u => u.Email = "owner@x.test"), member, ct), "nor somebody else").ConfigureAwait(false);

            // The reset link of the portal.
            AssertEqual(0, (await gateway.ListUnsentAccountNoticesAsync(ct).ConfigureAwait(false)).Count, "signing up is no change from outside");
            Portal.AdmiralUser owner = (await gateway.GetUserAsync(tenant.OwnerUserId!, null, ct).ConfigureAwait(false))!;
            await gateway.UpdateUserAsync(owner.Id, Update(owner, u => u.Password = Password + "5"), null, ct).ConfigureAwait(false);
            Portal.AccountNotice notice = (await gateway.ListUnsentAccountNoticesAsync(ct).ConfigureAwait(false)).Single();
            AssertTrue(notice.BySignUpService && notice.Change == AccountChangeEnum.PasswordReset && notice.HeldUntilUtc.HasValue, "a reset is a change from outside");
            await gateway.MarkAccountNoticeSentAsync(notice.Id, ct).ConfigureAwait(false);
            AssertEqual(0, (await gateway.ListUnsentAccountNoticesAsync(ct).ConfigureAwait(false)).Count, "sent");

            person = (await gateway.AuthenticateAsync(tenant.Id, "owner@x.test", Password + "5", ct).ConfigureAwait(false))!.Token;
            AssertNotNull((await gateway.CreateCredentialAsync(person, tenant.Id, owner.Id, "laptop", ct).ConfigureAwait(false)).BearerToken, "a token for the person");
            Portal.TenantExport export = await gateway.StartExportAsync(tenant.Id, null, ct).ConfigureAwait(false);
            MonotonicDeadline deadline = MonotonicDeadline.After(TimeSpan.FromSeconds(60));
            while (true)
            {
                // A status file being replaced can be missing from one listing; a failed export ends the wait with its error.
                Portal.TenantExport? listed = (await gateway.ListExportsAsync(tenant.Id, null, ct).ConfigureAwait(false)).SingleOrDefault();
                string state = listed?.Status.ToString() ?? "";
                if (state == "Completed") break;
                AssertFalse(state == "Failed" || state == "Expired", "the export completes: " + state + " " + listed?.Error);
                AssertFalse(deadline.Passed, "the export completes, last seen " + state);
                await Task.Delay(50, ct).ConfigureAwait(false);
            }

            using (Portal.AdmiralDownload download = await gateway.DownloadExportAsync(tenant.Id, export.Id, null, ct).ConfigureAwait(false)) AssertTrue(download.Content.ReadByte() >= 0, "the export downloads");
            await gateway.SetTenantStateAsync(tenant.Id, new Portal.AdmiralTenantStateRequest { State = Armada.Onboarding.Enums.AdmiralTenantStateEnum.Suspended, Reason = "test" }, ct).ConfigureAwait(false);
            AssertEqual(tenant.Id, (await gateway.PurgeTenantAsync(tenant.Id, ct).ConfigureAwait(false)).TenantId, "purged");
        }

        private static async Task BeyondAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            server.Settings.HostedMode = true;
            E2ETenantUser customer = await E2ETenantUser.CreateAsync(server.Client, "customer").ConfigureAwait(false);
            string service = await ProvisioningAsync(client, server).ConfigureAwait(false);
            foreach (string call in new[]
            {
                "GET tenants", "POST tenants/enumerate", "PUT tenants/" + customer.TenantId, "GET tenants/" + customer.TenantId + "/entitlements", "GET users", "POST users/enumerate",
                "DELETE users/" + customer.UserId, "GET credentials", "POST credentials/enumerate", "DELETE credentials/crd_x", "POST credentials/crd_x/reveal", "PUT credentials/crd_x/approvals",
                "POST credentials/provisioning", "POST credentials/harness", "GET reveals", "GET whoami", "GET fleets", "POST employees", "GET settings", "POST account-notices/enumerate",
                "DELETE tenants/" + customer.TenantId, "GET tenants/default", "PUT tenants/default/state", "POST tenants/default/exports", "DELETE tenants/default"
            })
            {
                string[] parts = call.Split(' ');
                HttpResponseMessage refused = await CredentialApi.SendAsync(client, new HttpMethod(parts[0]), "/api/v1/" + parts[1], parts[0] == "GET" || parts[0] == "DELETE" ? null : new { }, service).ConfigureAwait(false);
                CredentialApi.AssertStatus(403, refused, call);
            }

            AssertNotNull(await server.Server!.Database.Tenants.ReadAsync(customer.TenantId, ct).ConfigureAwait(false), "the tenant is still there");
            CredentialApi.AssertStatus(403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/users", new { customer.TenantId, Email = "global@x.test", Password, IsAdmin = true }, service).ConfigureAwait(false), "no global admin");
            CredentialApi.AssertStatus(403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/users", new { Email = "inside@x.test", Password, IsTenantAdmin = true }, service).ConfigureAwait(false), "nobody in the operator's tenant");
            CredentialApi.AssertStatus(403, await CredentialApi.SendAsync(client, HttpMethod.Put, "/api/v1/users/" + Constants.DefaultUserId, new { Email = Constants.DefaultUserEmail, Password, Active = true }, service).ConfigureAwait(false), "no reset of the global admin");
            UserMaster customerUser = (await server.Server.Database.Users.ReadByIdAsync(customer.UserId, ct).ConfigureAwait(false))!;
            CredentialApi.AssertStatus(403, await CredentialApi.SendAsync(client, HttpMethod.Put, "/api/v1/users/" + customer.UserId, new { customerUser.Email, IsAdmin = true, Active = true }, service).ConfigureAwait(false), "no promotion to global admin");
            CredentialApi.AssertStatus(403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/credentials", new { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, Name = "stolen" }, service).ConfigureAwait(false), "no token of the operator");
            AssertFalse(CredentialSurface.ProvisioningCalls.Any(c => c.Contains("reveal", StringComparison.Ordinal) || c.Contains("approvals", StringComparison.Ordinal)), "nothing that reveals or lends");
        }

        private static Portal.AdmiralUserUpdate Update(Portal.AdmiralUser user, Action<Portal.AdmiralUserUpdate> change)
        {
            Portal.AdmiralUserUpdate update = new Portal.AdmiralUserUpdate { TenantId = user.TenantId, Email = user.Email, FirstName = user.FirstName, LastName = user.LastName, IsTenantAdmin = user.IsTenantAdmin, Active = user.Active };
            change(update);
            return update;
        }

        private static async Task<string> ProvisioningAsync(HttpClient client, InProcessArmadaServer server)
        {
            HttpResponseMessage made = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/credentials/provisioning", new { Name = "portal" }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, made, "provisioning credential");
            return (await JsonHelper.DeserializeAsync<Credential>(made).ConfigureAwait(false)).BearerToken!;
        }

        private static async Task<UserMaster> CreateAsync(HttpClient client, TestAdmin person, string tenantId, string email, bool admin)
        {
            HttpResponseMessage made = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/users", new { TenantId = tenantId, Email = email, Password, IsTenantAdmin = admin, Active = true }, person.Session, person.Elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, made, email);
            return await JsonHelper.DeserializeAsync<UserMaster>(made).ConfigureAwait(false);
        }

        private static async Task ChangeAsync(InProcessArmadaServer server, HttpClient client, TestAdmin person, string userId, Action<Armada.Server.UserUpsertRequest> change)
        {
            UserMaster user = (await server.Server!.Database.Users.ReadByIdAsync(userId).ConfigureAwait(false))!;
            Armada.Server.UserUpsertRequest body = new Armada.Server.UserUpsertRequest { TenantId = user.TenantId, Email = user.Email, IsTenantAdmin = user.IsTenantAdmin, Active = user.Active };
            change(body);
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Put, "/api/v1/users/" + userId, body, person.Session, person.Elevation).ConfigureAwait(false), "change " + userId);
        }

        private static async Task<string> HarnessTokenAsync(HttpClient client, TestAdmin person)
        {
            HttpResponseMessage made = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/credentials/harness", new { Name = "harness" }, person.Session, person.Elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, made, "harness token");
            return (await JsonHelper.DeserializeAsync<Credential>(made).ConfigureAwait(false)).Id;
        }

        private static Task<HttpResponseMessage> RevealAsync(HttpClient client, string id, TestAdmin person)
        {
            return CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/credentials/" + id + "/reveal", new { Reason = "test" }, person.Session, person.Elevation);
        }

        private static Task<HttpResponseMessage> LendAsync(HttpClient client, string id, TestAdmin person, bool lend)
        {
            LentApprovals body = new LentApprovals();
            if (lend) body.Approvals.Add(new LentApproval { Kind = LendableApprovalEnum.Deployment });
            return CredentialApi.SendAsync(client, HttpMethod.Put, "/api/v1/credentials/" + id + "/approvals", body, person.Session, person.Elevation);
        }

        private static async Task<EnumerationResult<AccountNotice>> NoticesAsync(HttpClient client, TestAdmin person)
        {
            HttpResponseMessage response = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/account-notices/enumerate", new { MaxResults = 50 }, person.Session).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, response, "notices");
            return await JsonHelper.DeserializeAsync<EnumerationResult<AccountNotice>>(response).ConfigureAwait(false);
        }

        private static Task<TestAdmin> SignInAsync(InProcessArmadaServer server, string tenantId, string userId)
        {
            return TestAdmin.SignInAsync(server.Server!, tenantId, userId);
        }

        private static HttpClient Anonymous(InProcessArmadaServer server)
        {
            return new HttpClient { BaseAddress = new Uri(server.BaseUrl), Timeout = TimeSpan.FromSeconds(30) };
        }

        private static async Task<InProcessArmadaServer> StartAsync()
        {
            string data = TestTemp.NewDirectory("reveal-hosted");
            DatabaseSettings database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(data, "armada.db") };
            TestDatabaseHelper.SeedDatabaseFile(database.Filename);
            return await InProcessArmadaServer.StartAsync(data, database, null).ConfigureAwait(false);
        }

        private static TestCaseDescriptor Case(string suiteId, string caseId, string displayName, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(suiteId, caseId, displayName, body, tags: new List<string> { TestTags.Negative, TestTags.EndToEnd });
        }
    }
}
