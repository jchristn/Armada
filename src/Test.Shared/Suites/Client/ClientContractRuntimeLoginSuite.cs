namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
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
    /// without unbinding; the host operations (verify, sign-in, discover, adopt, import, API key) answer 503 on a server
    /// without host-side login operations; and the mission-less captain selection preview.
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
                RuntimeLogin created = (await c.RuntimeLogins.CreateAsync(new RuntimeLoginRequest { Name = name, Runtime = AgentRuntimeEnum.ClaudeCode, ConfigDirectory = "~/.armada/logins/" + name, Notes = "contract" }))!;
                AssertStartsWith("rlg_", created.Id, "id prefix");
                AssertEqual(RuntimeLoginStatusEnum.Unverified, created.Status, "starts unverified");
                AssertFalse(created.HasApiKey, "no key");
                AssertEqual(name, (await c.RuntimeLogins.GetAsync(created.Id))?.Name, "get");
                await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.GetAsync("rlg_missing"), "get unknown", 404, 404);
                await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.CreateAsync(new RuntimeLoginRequest { Name = name, Runtime = AgentRuntimeEnum.ClaudeCode }), "duplicate name", 409, 409);
                await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.CreateAsync(new RuntimeLoginRequest { Name = "endpoint-" + ClientContract.Suffix(), Runtime = AgentRuntimeEnum.ApiEndpoint }), "not a harness", 400, 400);

                EnumerationResult<RuntimeLogin> listed = (await c.RuntimeLogins.ListAsync(new RuntimeLoginQuery { Name = name, Runtime = AgentRuntimeEnum.ClaudeCode, PageSize = 5 }))!;
                AssertEqual(1, (int)listed.TotalRecords, "list filtered by name and runtime");
                AssertEqual(5, listed.PageSize, "page size sent");
                EnumerationResult<RuntimeLogin> codex = (await c.RuntimeLogins.ListAsync(new RuntimeLoginQuery { Name = name, Runtime = AgentRuntimeEnum.Codex }))!;
                AssertEqual(0, (int)codex.TotalRecords, "runtime filter sent");
                EnumerationResult<RuntimeLogin> enumerated = (await c.RuntimeLogins.EnumerateAsync(new RuntimeLoginQuery { Name = name, Active = true }))!;
                AssertEqual(created.Id, enumerated.Objects.Single().Id, "enumerate body filters");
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
                EnumerationResult<Captain> filtered = (await c.Captains.ListAsync(new ArmadaPageQuery { Filters = new Dictionary<string, string> { ["loginId"] = login.Id } }))!;
                AssertEqual(captain.Id, filtered.Objects.Single().Id, "captain list loginId filter");

                EnumerationResult<Captain> bound = (await c.RuntimeLogins.GetCaptainsAsync(login.Id, 1, 10))!;
                AssertEqual(captain.Id, bound.Objects.Single().Id, "bound captains page");
                AssertEqual(10, bound.PageSize, "page size sent");
                await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.GetCaptainsAsync(login.Id, 1, 5000), "page size out of range", 400, 400);
                EnumerationResult<Captain> enumeratedBound = (await c.RuntimeLogins.EnumerateCaptainsAsync(login.Id, new EnumerationQuery { PageNumber = 1, PageSize = 5 }))!;
                AssertEqual(captain.Id, enumeratedBound.Objects.Single().Id, "bound captains enumerate");
                AssertEqual(5, enumeratedBound.PageSize, "enumerate page size sent");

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

            cases.Add(Case("host_operations", "Host operations answer 503 without host-side login operations; the API key is never echoed", async (c, fx) =>
            {
                RuntimeLogin login = (await c.RuntimeLogins.CreateAsync(new RuntimeLoginRequest { Name = "key-" + ClientContract.Suffix(), Runtime = AgentRuntimeEnum.Codex, Mode = RuntimeLoginModeEnum.ApiKey }))!;
                await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.VerifyAsync(login.Id), "verify", 503, 503);
                await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.GetSignInAsync(login.Id), "sign-in", 503, 503);
                await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.DiscoverAsync(), "discover", 503, 503);
                await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.DiscoverAsync("hbr_missing"), "discover unknown harbor", 404, 404);
                await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.AdoptAsync(new RuntimeLoginAdoptRequest { Name = "adopt-" + ClientContract.Suffix(), Runtime = AgentRuntimeEnum.ClaudeCode }), "adopt", 503, 503);
                await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.ImportAsync(login.Id), "import", 503, 503);
                ArmadaApiException key = await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.SetApiKeyAsync(login.Id, "sk-contract-example-1234"), "api key", 503, 503);
                AssertFalse((key.Message + " " + key.ResponseBody).Contains("sk-contract-example-1234"), "key never echoed");
                AssertFalse((await c.RuntimeLogins.GetAsync(login.Id))!.HasApiKey, "no key stored");
                await ClientContract.ExpectErrorAsync(() => c.RuntimeLogins.VerifyAsync("rlg_missing"), "verify unknown", 404, 404);
                await c.RuntimeLogins.DeleteAsync(login.Id);
            }));

            cases.Add(Case("preview", "Captain selection preview for a target without a mission", async (c, fx) =>
            {
                CaptainSelectionPreview preview = (await c.CaptainSelection.PreviewAsync(new CaptainTargetPreviewRequest
                {
                    Target = new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.ClaudeCode, Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance },
                    Persona = "Worker",
                    PageSize = 5
                }))!;
                AssertTrue(preview.IsPreview, "preview");
                AssertEqual("", preview.MissionId, "no mission");
                await ClientContract.ExpectErrorAsync(() => c.CaptainSelection.PreviewAsync(new CaptainTargetPreviewRequest { Target = new CaptainTarget { Kind = CaptainTargetKindEnum.Login } }), "login target without loginId", 400, 400);
                await ClientContract.ExpectErrorAsync(() => c.CaptainSelection.PreviewAsync(new CaptainTargetPreviewRequest { Target = new CaptainTarget { Kind = CaptainTargetKindEnum.Login, LoginId = "rlg_missing" } }), "unknown login", 404, 404);
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Armada.Client contract: runtime logins and target preview", cases: cases);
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
