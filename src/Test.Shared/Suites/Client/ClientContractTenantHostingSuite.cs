namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Armada.Client contract against a live server for hosted tenancy (2.0.0): idempotent creation with an owner,
    /// state, entitlements, usage, exports, password verification and purge.
    /// </summary>
    public sealed class ClientContractTenantHostingSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string Suite = "Client.Contract.TenantHosting";

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("lifecycle", "Hosted tenancy: create with owner, state, entitlements, usage, exports, verify-password, purge", async (c, fx) =>
            {
                string suffix = ClientContract.Suffix();
                string email = "contract-" + suffix + "@example.com";
                TenantCreateRequest request = new TenantCreateRequest("Contract Hosting " + suffix)
                {
                    Owner = new TenantOwnerRequest { Email = email, FirstName = "Con", LastName = "Tract", Password = "Contract-Pass-1234" },
                    CreateCredential = true
                };
                using ArmadaClient bearer = new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = fx.AdminToken });
                ArmadaApiException refused = await ClientContract.ExpectErrorAsync(() => bearer.Tenants.CreateAsync(request, "contract-" + suffix), "a token makes no token", 403, 403);
                AssertEqual(Armada.Core.Models.ActRefusal.PersonOnly, refused.Code);
                using ArmadaClient person = new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { Token = fx.Admin.Session, Elevation = fx.Admin.Elevation });
                TenantCreateResult created = (await person.Tenants.CreateAsync(request, "contract-" + suffix))!;
                TenantCreateResult replay = (await person.Tenants.CreateAsync(request, "contract-" + suffix))!;
                AssertEqual(created.Id, replay.Id, "idempotent replay");
                AssertNotNull(created.Credential, "credential");

                TenantEntitlements set = (await c.Tenants.SetEntitlementsAsync(created.Id, new TenantEntitlements { PlanName = "Contract", MaxUsers = 5, MaxEmployees = 6, MaxExecutives = 7 }))!;
                AssertTrue(set.MaxUsers == 5 && set.MaxEmployees == 6 && set.MaxExecutives == 7, "limits");
                TenantEntitlements read = (await c.Tenants.GetEntitlementsAsync(created.Id))!;
                AssertEqual("Contract", read.PlanName);

                TenantUsageSummary usage = (await c.Tenants.GetUsageAsync(created.Id, DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddMinutes(1)))!;
                AssertEqual(1L, usage.Users, "owner counted");

                AccountNotice notice = await fx.Server.Database.AccountNotices.CreateAsync(new AccountNotice { TenantId = created.Id, UserId = created.OwnerUserId!, Email = email, Recipients = new List<string> { email } });
                AssertTrue((await c.Users.ListAccountNoticesAsync(true))!.Objects.Any(n => n.Id == notice.Id), "unsent");
                AssertNotNull((await c.Users.MarkAccountNoticeSentAsync(notice.Id))!.SentUtc, "marked");
                AssertFalse((await c.Users.ListAccountNoticesAsync(true))!.Objects.Any(n => n.Id == notice.Id), "no longer unsent");
                AssertTrue((await c.Users.EnumerateAccountNoticesAsync())!.Objects.Any(n => n.Id == notice.Id), "kept");

                TenantExport export = (await c.Tenants.StartExportAsync(created.Id))!;
                MonotonicDeadline deadline = MonotonicDeadline.After(TimeSpan.FromSeconds(30));
                while (export.Status != TenantExportStatusEnum.Completed && export.Status != TenantExportStatusEnum.Failed && !deadline.Passed)
                {
                    await Task.Delay(200);
                    export = (await c.Tenants.GetExportAsync(created.Id, export.Id))!;
                }
                AssertEqual(TenantExportStatusEnum.Completed, export.Status, export.Error ?? "");
                AssertEqual(1, (await c.Tenants.ListExportsAsync(created.Id))!.Objects.Count, "listed");
                AssertEqual(1, (await c.Tenants.EnumerateExportsAsync(created.Id))!.Objects.Count, "enumerated");
                using (HttpResponseMessage download = await c.Tenants.DownloadExportAsync(created.Id, export.Id))
                {
                    byte[] zip = await download.Content.ReadAsByteArrayAsync();
                    AssertTrue(zip.Length > 22 && zip[0] == (byte)'P' && zip[1] == (byte)'K', "a zip archive");
                }

                TenantMetadata suspended = (await c.Tenants.SetStateAsync(created.Id, new TenantStateRequest { State = TenantStateEnum.Suspended, Reason = "contract" }))!;
                AssertEqual(TenantStateEnum.Suspended, suspended.State);
                PasswordVerifyResult verified = (await c.Tenants.VerifyPasswordAsync(new PasswordVerifyRequest { TenantId = created.Id, Email = email, Password = "Contract-Pass-1234" }))!;
                AssertTrue(verified.Valid, "password verified while suspended");
                AssertEqual(TenantStateEnum.Suspended, verified.TenantState);

                TenantPurgeReceipt receipt = (await c.Tenants.PurgeAsync(created.Id))!;
                AssertEqual(created.Id, receipt.TenantId);
                await ClientContract.ExpectErrorAsync(() => c.Tenants.GetEntitlementsAsync(created.Id), "purged", 404, 404);
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Armada.Client contract: hosted tenancy", cases: cases);
        }

        #endregion

        #region Private-Methods

        private TestCaseDescriptor Case(string id, string name, Func<ArmadaClient, E2EServerFixture, Task> body)
        {
            return ClientContract.Case(Suite, this, id, name, body);
        }

        #endregion
    }
}
