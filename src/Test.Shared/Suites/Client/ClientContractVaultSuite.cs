namespace Test.Shared.Suites.Client
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Armada.Client contract against a live server for the vault (AG-4.1 to AG-4.3): secrets, the reveal, reveal scopes
    /// and allowed outbound networks.
    /// </summary>
    public sealed class ClientContractVaultSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.ContractVault";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                ClientContract.Case(Suite, this, "secrets_and_reveal", "A person writes, lists, reveals and deletes a secret; a scoped token reveals it", SecretsAsync),
                ClientContract.Case(Suite, this, "secret_grants", "A person previews, makes, lists and takes back a secret grant; a token makes none", GrantsAsync),
                ClientContract.Case(Suite, this, "allowed_networks", "The tenant's allowed outbound networks are set and read", NetworksAsync)
            };
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Armada.Client contract: vault", cases: cases);
        }

        private static async Task SecretsAsync(ArmadaClient c, E2EServerFixture fx)
        {
            string suffix = ClientContract.Suffix();
            string value = "contract-value-" + suffix + "-0123";
            using ArmadaClient bearer = new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = fx.AdminToken });
            ArmadaApiException refused = await ClientContract.ExpectErrorAsync(() => bearer.Secrets.CreateAsync("by-token-" + suffix, value), "a token writes no secret", 403, 403);
            AssertEqual(ActRefusal.PersonOnly, refused.Code);

            Secret secret = (await c.Secrets.CreateAsync("contract-" + suffix, value, SecretKindEnum.Password, "contract"))!;
            AssertStartsWith("sec_", secret.Id, "id prefix");
            AssertTrue(secret.HasValue);
            AssertEqual(secret.Id, (await bearer.Secrets.GetAsync(secret.Name))!.Id, "by name");
            AssertTrue((await c.Secrets.ListAsync())!.Objects.Any(s => s.Id == secret.Id), "listed");
            AssertTrue((await c.Secrets.EnumerateAsync(new EnumerationQuery { MaxResults = 100 }))!.Objects.Any(s => s.Id == secret.Id), "enumerated");
            Secret described = (await c.Secrets.UpdateAsync(secret.Id, new SecretWriteRequest { Description = "changed" }))!;
            AssertEqual("changed", described.Description);

            RevealedSecret shown = (await c.Secrets.RevealAsync(secret.Id, "contract"))!;
            AssertEqual(value, shown.Value);
            ArmadaApiException outside = await ClientContract.ExpectErrorAsync(() => bearer.Secrets.RevealAsync(secret.Id), "an unscoped token", 403, 403);
            AssertEqual(ActRefusal.OutsideRevealScope, outside.Code);

            string credentialId = (await fx.Server.Database.Credentials.ReadByBearerTokenAsync(fx.AdminToken))!.Id;
            RevealScope scope = (await c.Secrets.SetRevealScopeAsync(credentialId, new List<string> { secret.Name }))!;
            AssertEqual(secret.Id, scope.Secrets.Single().SecretId);
            AssertEqual(secret.Id, (await bearer.Secrets.GetRevealScopeAsync(credentialId))!.Secrets.Single().SecretId);
            AssertEqual(value, (await bearer.Secrets.RevealAsync(secret.Name))!.Value, "the scoped token");
            await c.Secrets.SetRevealScopeAsync(credentialId, new List<string>());
            MasterKeyChange change = (await c.Secrets.RotateMasterKeyAsync())!;
            AssertTrue(change.Secrets >= 1, "encrypted again");
            AssertEqual(value, (await c.Secrets.RevealAsync(secret.Id, "after the key change"))!.Value);
            await c.Secrets.DeleteAsync(secret.Id);
            await ClientContract.ExpectErrorAsync(() => c.Secrets.GetAsync(secret.Id), "deleted", 404, 404);
        }

        private static async Task GrantsAsync(ArmadaClient c, E2EServerFixture fx)
        {
            string suffix = ClientContract.Suffix();
            Secret secret = (await c.Secrets.CreateAsync("granted-" + suffix, "contract-value-" + suffix + "-0123"))!;
            Employee employee = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Granted " + suffix, Duties = new List<DutyEnum> { DutyEnum.Build } }))!;
            SecretGrantRequest request = new SecretGrantRequest { Secret = secret.Name, Employee = employee.Id, VariableName = "CONTRACT_KEY" };
            request.Scopes.Add(new SecretGrantScope(SecretGrantScopeKindEnum.Vessel, "*"));
            using ArmadaClient bearer = new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = fx.AdminToken });
            ArmadaApiException refused = await ClientContract.ExpectErrorAsync(() => bearer.SecretGrants.GrantAsync(request), "a token makes no grant", 403, 403);
            AssertEqual(ActRefusal.PersonOnly, refused.Code);
            AssertNull((await c.SecretGrants.PreviewAsync(request))!.Refusal);
            SecretGrant grant = (await c.SecretGrants.GrantAsync(request))!;
            AssertStartsWith("sgr_", grant.Id, "id prefix");
            AssertEqual(secret.Id, (await bearer.SecretGrants.GetAsync(grant.Id))!.SecretId);
            AssertTrue((await c.SecretGrants.ListAsync())!.Objects.Any(g => g.Id == grant.Id), "listed");
            AssertEqual(grant.Id, (await c.SecretGrants.EnumerateAsync(new SecretGrantQuery { EmployeeId = employee.Id }))!.Objects.Single().Id, "of one employee");
            AssertEqual(0, (await c.SecretGrants.EnumerateUsesAsync(new SecretUseQuery { GrantId = grant.Id }))!.Objects.Count, "no run had it");
            AssertNotNull(await c.SecretGrants.ListUsesAsync());
            await c.SecretGrants.RevokeAsync(grant.Id);
            AssertEqual(SecretGrantStateEnum.Revoked, (await c.SecretGrants.GetAsync(grant.Id))!.State);
            await ClientContract.ExpectErrorAsync(() => c.SecretGrants.GetAsync("sgr_none"), "unknown", 404, 404);
        }

        private static async Task NetworksAsync(ArmadaClient c, E2EServerFixture fx)
        {
            OutboundAllowedNetworksRequest request = new OutboundAllowedNetworksRequest
            {
                Networks = new List<OutboundAllowedNetworkEntry> { new OutboundAllowedNetworkEntry { Network = "10.40.0.0/16", Reason = "contract" } }
            };
            OutboundAllowedNetworks set = (await c.Secrets.SetAllowedNetworksAsync(request))!;
            AssertEqual("10.40.0.0/16", set.Networks.Single().Network);
            AssertEqual("contract", (await c.Secrets.GetAllowedNetworksAsync())!.Networks.Single().Reason);
            await c.Secrets.SetAllowedNetworksAsync(new OutboundAllowedNetworksRequest { Networks = new List<OutboundAllowedNetworkEntry>() });
            AssertEqual(0, (await c.Secrets.GetAllowedNetworksAsync())!.Networks.Count, "emptied");
        }
    }
}
