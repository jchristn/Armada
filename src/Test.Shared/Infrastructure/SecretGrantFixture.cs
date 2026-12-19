namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Secrets;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The organization of <see cref="AuthorityFixture"/> with a vault, the delivery planner and secret grants. Its values open
    /// nothing.
    /// </summary>
    public sealed class SecretGrantFixture : IDisposable
    {
        /// <summary>Tenant of the fixture.</summary>
        public const string Tenant = EmployeeFixture.TenantA;

        /// <summary>The organization: VP above Director above Builder, and Other beside them.</summary>
        public AuthorityFixture Org { get; }

        /// <summary>The vault.</summary>
        public SecretStore Vault { get; }

        /// <summary>The planner.</summary>
        public SecretDeliveryPlanner Planner { get; }

        /// <summary>Secret grants.</summary>
        public SecretGrantService Grants { get; }

        /// <summary>Reads values and records their use.</summary>
        public SecretDeliveryService Delivery { get; }

        private SecretGrantFixture(AuthorityFixture org, IReleaseSecretGate? release)
        {
            Org = org;
            Vault = new SecretStore(org.Db, new SecretProtector(new MasterKeyProvider(null, "vault", Path.Combine(TestTemp.NewDirectory("vault"), "master.key"))));
            Planner = new SecretDeliveryPlanner(org.Db, release);
            Grants = new SecretGrantService(org.Db, org.Authority, Planner) { Release = release };
            Delivery = new SecretDeliveryService(org.Db, new SecretProviderSet(null, new ISecretProvider[] { new StoredSecretProvider(Vault) }));
        }

        /// <summary>
        /// Create the fixture in a new test database.
        /// </summary>
        /// <param name="release">Release gate, or null.</param>
        /// <returns>The fixture.</returns>
        public static async Task<SecretGrantFixture> CreateAsync(IReleaseSecretGate? release = null)
        {
            return new SecretGrantFixture(await AuthorityFixture.CreateAsync().ConfigureAwait(false), release);
        }

        /// <summary>
        /// A value that opens nothing and occurs nowhere else.
        /// </summary>
        /// <returns>The value.</returns>
        public static string Canary()
        {
            return "canary-" + Guid.NewGuid().ToString("N") + "/+=x";
        }

        /// <summary>
        /// Store a secret.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <param name="kind">Kind.</param>
        /// <param name="value">Value, or null for a canary.</param>
        /// <returns>The secret.</returns>
        public Task<Secret> SecretAsync(string name, SecretKindEnum kind = SecretKindEnum.Token, string? value = null)
        {
            return Vault.CreateAsync(Tenant, name, kind, value ?? Canary(), null, Org.Admin.UserId);
        }

        /// <summary>
        /// A request to give a secret to an employee on vessel 1 as the variable TEST_KEY.
        /// </summary>
        /// <param name="secret">Secret name.</param>
        /// <param name="employee">Employee.</param>
        /// <param name="change">Changes, or null.</param>
        /// <returns>The request.</returns>
        public SecretGrantRequest Request(string secret, Employee employee, Action<SecretGrantRequest>? change = null)
        {
            SecretGrantRequest request = new SecretGrantRequest { Secret = secret, Employee = employee.Id, VariableName = "TEST_KEY" };
            request.Scopes.Add(new SecretGrantScope(SecretGrantScopeKindEnum.Vessel, Org.Vessel1.Id));
            change?.Invoke(request);
            return request;
        }

        /// <summary>
        /// Grant as a tenant admin.
        /// </summary>
        /// <param name="secret">Secret name.</param>
        /// <param name="employee">Employee.</param>
        /// <param name="change">Changes to the request, or null.</param>
        /// <returns>The grant.</returns>
        public async Task<SecretGrant> GrantAsync(string secret, Employee employee, Action<SecretGrantRequest>? change = null)
        {
            AuthorityResult<SecretGrant> result = await Grants.GrantAsync(Org.Grantor, Request(secret, employee, change)).ConfigureAwait(false);
            AssertEqual(EmployeeWriteStatusEnum.Ok, result.Status, result.Message);
            return result.Value!;
        }

        /// <summary>
        /// A mission of an employee on vessel 1, as a run.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="change">Changes, or null.</param>
        /// <returns>The run.</returns>
        public SecretRun Run(Employee employee, Action<SecretRun>? change = null)
        {
            string id = "msn_" + Guid.NewGuid().ToString("N");
            SecretRun run = new SecretRun { TenantId = Tenant, Kind = SecretRunKindEnum.Mission, RunId = id, MissionId = id, EmployeeId = employee.Id, Duty = DutyEnum.Build, VesselId = Org.Vessel1.Id };
            change?.Invoke(run);
            return run;
        }

        /// <summary>
        /// Why a run does not receive its one granted secret.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <returns>The reason, or null when it receives it.</returns>
        public async Task<SecretWithheldEnum?> WithheldAsync(SecretRun run)
        {
            SecretDeliveryPlan plan = await Planner.PlanAsync(run).ConfigureAwait(false);
            AssertEqual(1, plan.Deliveries.Count + plan.Withheld.Count, "one grant was judged");
            return plan.Withheld.SingleOrDefault()?.Reason;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Org.Dispose();
        }
    }
}
