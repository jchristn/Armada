namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.E2E;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Armada.Client can unbind a captain from its runtime login (ML-7.2 gap): <c>CaptainsClient.ClearLoginAsync</c>
    /// sends an explicit <c>LoginId: null</c> and keeps every other field, while <c>UpdateAsync</c> with a null LoginId
    /// leaves the binding alone because the client omits null members.
    /// </summary>
    public sealed class ClientContractCaptainLoginSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string Suite = "Client.Contract.CaptainLogin";

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(ClientContract.Case(Suite, this, "clear_login", "ClearLoginAsync unbinds a captain and keeps its other fields; UpdateAsync with a null LoginId keeps the binding", async (c, fx) =>
            {
                string suffix = ClientContract.Suffix();
                Captain captain;
                RuntimeLogin login;
                using (DatabaseDriver db = await UsageTestData.OpenAsync(fx).ConfigureAwait(false))
                {
                    login = await db.RuntimeLogins.CreateAsync(new RuntimeLogin
                    {
                        Name = "clear-login-" + suffix,
                        Runtime = AgentRuntimeEnum.ClaudeCode,
                        TenantId = Armada.Core.Constants.DefaultTenantId,
                        ConfigDirectory = Path.Combine(Path.GetTempPath(), "armada-test-logins", "clear-login-" + suffix)
                    }).ConfigureAwait(false);
                    captain = await db.Captains.CreateAsync(new Captain
                    {
                        Name = "clear-login-captain-" + suffix,
                        Runtime = AgentRuntimeEnum.ClaudeCode,
                        TenantId = login.TenantId,
                        LoginId = login.Id,
                        SystemInstructions = "keep me"
                    }).ConfigureAwait(false);
                }

                Captain sent = (await c.Captains.GetAsync(captain.Id))!;
                sent.LoginId = null;
                Captain kept = (await c.Captains.UpdateAsync(captain.Id, sent))!;
                AssertEqual(login.Id, kept.LoginId, "UpdateAsync omits a null LoginId, so the binding stays");

                Captain cleared = (await c.Captains.ClearLoginAsync(captain.Id))!;
                AssertNull(cleared.LoginId, "ClearLoginAsync unbinds the captain");
                AssertEqual(captain.Name, cleared.Name, "name kept");
                AssertEqual(AgentRuntimeEnum.ClaudeCode, cleared.Runtime, "runtime kept");
                AssertEqual("keep me", cleared.SystemInstructions, "system instructions kept");
                AssertNull((await c.Captains.GetAsync(captain.Id))!.LoginId, "stored unbound");

                await ClientContract.ExpectErrorAsync(() => c.Captains.ClearLoginAsync("cpt_missing_" + suffix), "unknown captain", 404, 404).ConfigureAwait(false);
                AssertThrows<ArgumentNullException>(() => c.Captains.ClearLoginAsync(""), "empty id is refused before any request");
            }));

            return new TestSuiteDescriptor(Suite, "Client: unbind a captain from its runtime login", cases);
        }

        #endregion
    }
}
