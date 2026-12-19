namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Secrets;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The one place that decides what a process is handed (AG-8.5, AG-8.6): every rule that withholds a secret, how it is handed
    /// over, and what is left when the run ends.
    /// </summary>
    public sealed class SecretDeliveryPlannerSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.SecretDeliveryPlanner";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Secret delivery planner", new List<TestCaseDescriptor>
            {
                Case("who_receives", "A mission of the granted employee, vessel and duty receives the secret; a turn, a shadow run and every other run do not", TestTags.Negative, WhoAsync),
                Case("ended_or_inactive", "An expired grant, an expired secret, a deleted secret and an employee that is not active receive nothing", TestTags.Negative, EndedAsync),
                Case("hosts", "A value that a Harbor holds is used there only, and one the Admiral keeps goes to a Harbor only when the grant names it", TestTags.Negative, HostsAsync),
                Case("registry", "A registry key needs the run's registry and the release pipeline's consent", TestTags.Negative, RegistryAsync),
                Case("publish_receives_its_key_only", "A Publish stage receives the key of its registry, and no other grant its employee holds", TestTags.Negative, PublishOnlyAsync),
                Case("checks", "A check receives what it declares when a person starts it with the profile's own command or its employee holds the grant", TestTags.Negative, ChecksAsync),
                Case("variable_and_file", "A value is a variable or an owner-only file outside the workspace, which is gone when the run ends; the use is recorded without it", TestTags.Positive, MaterialAsync),
                Case("hosted", "A hosted Admiral hands out no value that it keeps itself", TestTags.Negative, HostedAsync)
            });
        }

        private static async Task WhoAsync()
        {
            using SecretGrantFixture fx = await SecretGrantFixture.CreateAsync().ConfigureAwait(false);
            await fx.SecretAsync("deploy").ConfigureAwait(false);
            await fx.GrantAsync("deploy", fx.Org.Builder, r => r.Scopes.Add(new SecretGrantScope(SecretGrantScopeKindEnum.Duty, "Build"))).ConfigureAwait(false);
            AssertNull(await fx.WithheldAsync(fx.Run(fx.Org.Builder)).ConfigureAwait(false), "the mission it is for");
            AssertEqual(SecretWithheldEnum.Turn, await fx.WithheldAsync(fx.Run(fx.Org.Builder, r => r.Kind = SecretRunKindEnum.Turn)).ConfigureAwait(false));
            AssertEqual(SecretWithheldEnum.ShadowRun, await fx.WithheldAsync(fx.Run(fx.Org.Builder, r => r.Shadow = true)).ConfigureAwait(false));
            AssertEqual(SecretWithheldEnum.WrongVessel, await fx.WithheldAsync(fx.Run(fx.Org.Builder, r => r.VesselId = fx.Org.Vessel2.Id)).ConfigureAwait(false));
            AssertEqual(SecretWithheldEnum.WrongVessel, await fx.WithheldAsync(fx.Run(fx.Org.Builder, r => r.VesselId = null)).ConfigureAwait(false));
            AssertEqual(SecretWithheldEnum.WrongDuty, await fx.WithheldAsync(fx.Run(fx.Org.Builder, r => r.Duty = DutyEnum.Judge)).ConfigureAwait(false));
            AssertEqual(SecretWithheldEnum.WrongDuty, await fx.WithheldAsync(fx.Run(fx.Org.Builder, r => r.Duty = null)).ConfigureAwait(false));
            foreach (SecretRun run in new[] { fx.Run(fx.Org.Other), fx.Run(fx.Org.Builder, r => r.EmployeeId = null), fx.Run(fx.Org.Builder, r => r.TenantId = EmployeeFixture.TenantB) })
            {
                SecretDeliveryPlan plan = await fx.Planner.PlanAsync(run).ConfigureAwait(false);
                AssertEqual(0, plan.Deliveries.Count + plan.Brokered.Count, "another employee, none, or another tenant");
            }
        }

        private static async Task EndedAsync()
        {
            using SecretGrantFixture fx = await SecretGrantFixture.CreateAsync().ConfigureAwait(false);
            Secret secret = await fx.SecretAsync("deploy").ConfigureAwait(false);
            await fx.Org.Db.SecretGrants.CreateAsync(new SecretGrant
            {
                TenantId = SecretGrantFixture.Tenant, SecretId = secret.Id, EmployeeId = fx.Org.Other.Id, VariableName = "TEST_KEY", ExpiresUtc = DateTime.UtcNow.AddMinutes(-1), GrantedByUserId = fx.Org.Grantor.UserId,
                Scopes = new List<SecretGrantScope> { new SecretGrantScope(SecretGrantScopeKindEnum.Vessel, "*") }
            }).ConfigureAwait(false);
            AssertEqual(SecretWithheldEnum.GrantEnded, await fx.WithheldAsync(fx.Run(fx.Org.Other)).ConfigureAwait(false), "an expired grant");

            await fx.GrantAsync("deploy", fx.Org.Builder).ConfigureAwait(false);
            foreach (EmployeeStatusEnum status in new[] { EmployeeStatusEnum.Frozen, EmployeeStatusEnum.Retired })
            {
                fx.Org.Builder.Status = status;
                await fx.Org.Db.Employees.UpdateAsync(fx.Org.Builder).ConfigureAwait(false);
                AssertEqual(SecretWithheldEnum.EmployeeInactive, await fx.WithheldAsync(fx.Run(fx.Org.Builder)).ConfigureAwait(false), status.ToString());
            }

            fx.Org.Builder.Status = EmployeeStatusEnum.Active;
            fx.Org.Builder.RuntimeKind = EmployeeRuntimeKindEnum.Remote;
            await fx.Org.Db.Employees.UpdateAsync(fx.Org.Builder).ConfigureAwait(false);
            AssertEqual(SecretWithheldEnum.RemoteEmployee, await fx.WithheldAsync(fx.Run(fx.Org.Builder)).ConfigureAwait(false), "an employee that became remote after the grant");
            fx.Org.Builder.RuntimeKind = EmployeeRuntimeKindEnum.Local;
            await fx.Org.Db.Employees.UpdateAsync(fx.Org.Builder).ConfigureAwait(false);

            secret = (await fx.Vault.ReadAsync(SecretGrantFixture.Tenant, secret.Id).ConfigureAwait(false))!;
            secret.ExpiresUtc = DateTime.UtcNow.AddMinutes(-1);
            await fx.Org.Db.VaultSecrets.UpdateAsync(secret, null).ConfigureAwait(false);
            AssertEqual(SecretWithheldEnum.SecretExpired, await fx.WithheldAsync(fx.Run(fx.Org.Builder)).ConfigureAwait(false));
            await fx.Vault.DeleteAsync(SecretGrantFixture.Tenant, secret.Id).ConfigureAwait(false);
            AssertEqual(0, (await fx.Planner.PlanAsync(fx.Run(fx.Org.Builder)).ConfigureAwait(false)).Deliveries.Count, "a deleted secret");
        }

        private static async Task HostsAsync()
        {
            using SecretGrantFixture fx = await SecretGrantFixture.CreateAsync().ConfigureAwait(false);
            Harbor near = await fx.Org.Db.Harbors.CreateAsync(new Harbor { TenantId = SecretGrantFixture.Tenant, Name = "near" }).ConfigureAwait(false);
            Harbor far = await fx.Org.Db.Harbors.CreateAsync(new Harbor { TenantId = SecretGrantFixture.Tenant, Name = "far" }).ConfigureAwait(false);
            await fx.SecretAsync("kept").ConfigureAwait(false);
            await fx.GrantAsync("kept", fx.Org.Builder).ConfigureAwait(false);
            AssertNull(await fx.WithheldAsync(fx.Run(fx.Org.Builder)).ConfigureAwait(false), "on the Admiral's host");
            AssertEqual(SecretWithheldEnum.WrongHost, await fx.WithheldAsync(fx.Run(fx.Org.Builder, r => r.HarborId = near.Id)).ConfigureAwait(false), "no Harbor is named");
            AssertNull((await fx.Planner.PlaceAsync(fx.Run(fx.Org.Builder)).ConfigureAwait(false)).HarborId, "it may run anywhere");

            await fx.GrantAsync("kept", fx.Org.Other, r => r.HarborId = near.Id).ConfigureAwait(false);
            AssertNull(await fx.WithheldAsync(fx.Run(fx.Org.Other, r => r.HarborId = near.Id)).ConfigureAwait(false), "the named Harbor");
            AssertEqual(SecretWithheldEnum.WrongHost, await fx.WithheldAsync(fx.Run(fx.Org.Other, r => r.HarborId = far.Id)).ConfigureAwait(false), "another Harbor");
            AssertEqual(near.Id, (await fx.Planner.PlaceAsync(fx.Run(fx.Org.Other)).ConfigureAwait(false)).HarborId, "the mission is sent there");

            await fx.Vault.CreateAsync(new Secret { TenantId = SecretGrantFixture.Tenant, Name = "held", Kind = SecretKindEnum.Token, HarborId = far.Id }, null, fx.Org.Admin.UserId).ConfigureAwait(false);
            await fx.GrantAsync("held", fx.Org.Director).ConfigureAwait(false);
            AssertEqual(SecretWithheldEnum.WrongHost, await fx.WithheldAsync(fx.Run(fx.Org.Director)).ConfigureAwait(false), "the Admiral does not have it");
            AssertNull(await fx.WithheldAsync(fx.Run(fx.Org.Director, r => r.HarborId = far.Id)).ConfigureAwait(false), "where it lives");
            AssertEqual(far.Id, (await fx.Planner.PlaceAsync(fx.Run(fx.Org.Director)).ConfigureAwait(false)).HarborId, "only there");
            SecretDeliveryPlan plan = await fx.Planner.PlanAsync(fx.Run(fx.Org.Director, r => r.HarborId = far.Id)).ConfigureAwait(false);
            await using SecretRunMaterial sent = await fx.Delivery.PrepareAsync(plan).ConfigureAwait(false);
            AssertNull(sent.ForHarbor.Single().Value, "the Admiral sends its name and no value");
            AssertNotNull(sent.ForHarbor.Single().Reference);
        }

        private static async Task RegistryAsync()
        {
            StubReleaseSecretGate gate = new StubReleaseSecretGate();
            using SecretGrantFixture fx = await SecretGrantFixture.CreateAsync(gate).ConfigureAwait(false);
            await fx.SecretAsync("registry", SecretKindEnum.RegistryKey).ConfigureAwait(false);
            await fx.Org.Db.Registries.CreateAsync(new PackageRegistry { Id = "reg_test", TenantId = SecretGrantFixture.Tenant, Name = "nuget", Url = "https://api.nuget.org/v3/index.json" }).ConfigureAwait(false);
            await fx.GrantAsync("registry", fx.Org.Builder, r => r.Scopes.Add(new SecretGrantScope(SecretGrantScopeKindEnum.Registry, "reg_test"))).ConfigureAwait(false);
            AssertEqual(SecretWithheldEnum.WrongRegistry, await fx.WithheldAsync(fx.Run(fx.Org.Builder)).ConfigureAwait(false), "a run that publishes nowhere");
            AssertEqual(SecretWithheldEnum.WrongRegistry, await fx.WithheldAsync(fx.Run(fx.Org.Builder, r => r.RegistryId = "reg_other")).ConfigureAwait(false));
            AssertNull(await fx.WithheldAsync(fx.Run(fx.Org.Builder, r => r.RegistryId = "reg_test")).ConfigureAwait(false));
            gate.Refusal = "Nobody approved this release.";
            AssertEqual(SecretWithheldEnum.ReleaseBlocked, await fx.WithheldAsync(fx.Run(fx.Org.Builder, r => r.RegistryId = "reg_test")).ConfigureAwait(false));
            SecretDeliveryPlanner without = new SecretDeliveryPlanner(fx.Org.Db);
            AssertEqual(SecretWithheldEnum.ReleaseBlocked, (await without.PlanAsync(fx.Run(fx.Org.Builder, r => r.RegistryId = "reg_test")).ConfigureAwait(false)).Withheld.Single().Reason, "no pipeline, no key");
        }

        private static async Task PublishOnlyAsync()
        {
            using SecretGrantFixture fixture = await SecretGrantFixture.CreateAsync().ConfigureAwait(false);
            Employee employee = fixture.Org.Builder;
            await fixture.SecretAsync("deploy").ConfigureAwait(false);
            SecretGrant grant = await fixture.GrantAsync("deploy", employee).ConfigureAwait(false);
            AssertNull(await fixture.WithheldAsync(fixture.Run(employee)).ConfigureAwait(false), "a build receives it");
            SecretRun publish = fixture.Run(employee, r => r.RegistryId = "reg_one");
            SecretDeliveryPlan plan = await fixture.Planner.PlanAsync(publish).ConfigureAwait(false);
            AssertEqual(0, plan.Deliveries.Count, "a Publish stage does not");
            AssertEqual(SecretWithheldEnum.WrongRegistry, plan.Withheld.Single(w => w.GrantId == grant.Id).Reason);
        }

        private static async Task ChecksAsync()
        {
            using SecretGrantFixture fx = await SecretGrantFixture.CreateAsync().ConfigureAwait(false);
            Secret secret = await fx.SecretAsync("deploy").ConfigureAwait(false);
            WorkflowProfile profile = new WorkflowProfile { TenantId = SecretGrantFixture.Tenant, UserId = fx.Org.Admin.UserId, Name = "checks", BuildCommand = "true" };
            profile.RequiredInputs.Add(new WorkflowInputReference { Provider = WorkflowInputReferenceProviderEnum.VaultSecret, Key = "deploy" });
            await fx.Org.Db.WorkflowProfiles.CreateAsync(profile).ConfigureAwait(false);
            await fx.GrantAsync("deploy", fx.Org.Builder, r => { r.Employee = null; r.WorkflowProfileId = profile.Id; }).ConfigureAwait(false);
            Action<SecretRun> person = r =>
            {
                r.Kind = SecretRunKindEnum.CheckRun; r.EmployeeId = null; r.Duty = null; r.StartedByPerson = true; r.WorkflowProfileId = profile.Id;
                r.Declared = CheckRunSecrets.Declared(profile, null);
            };
            AssertNull(await fx.WithheldAsync(fx.Run(fx.Org.Builder, person)).ConfigureAwait(false), "a person starts the profile's check");
            AssertEqual(SecretWithheldEnum.CommandOverride, await fx.WithheldAsync(fx.Run(fx.Org.Builder, r => { person(r); r.CommandOverridden = true; })).ConfigureAwait(false));
            AssertEqual(SecretWithheldEnum.NotDeclared, await fx.WithheldAsync(fx.Run(fx.Org.Builder, r => { person(r); r.Declared.Clear(); })).ConfigureAwait(false));
            AssertEqual(0, (await fx.Planner.PlanAsync(fx.Run(fx.Org.Builder, r => { person(r); r.StartedByPerson = false; })).ConfigureAwait(false)).Deliveries.Count, "nobody started it, and no employee holds a grant");

            await fx.GrantAsync("deploy", fx.Org.Other).ConfigureAwait(false);
            AssertNull(await fx.WithheldAsync(fx.Run(fx.Org.Other, r => { r.Kind = SecretRunKindEnum.CheckRun; r.Declared = CheckRunSecrets.Declared(profile, null); })).ConfigureAwait(false), "the stage's employee holds it");
            AssertEqual(secret.Name, CheckRunSecrets.Declared(profile, null).Single().Name ?? CheckRunSecrets.Declared(profile, null).Single().SecretId);
        }

        private static async Task MaterialAsync()
        {
            using SecretGrantFixture fx = await SecretGrantFixture.CreateAsync().ConfigureAwait(false);
            string value = SecretGrantFixture.Canary();
            string key = "-----BEGIN TEST KEY-----\n" + SecretGrantFixture.Canary() + "\n-----END TEST KEY-----\n";
            Secret variable = await fx.SecretAsync("variable", SecretKindEnum.Token, value).ConfigureAwait(false);
            await fx.SecretAsync("file", SecretKindEnum.File, key).ConfigureAwait(false);
            await fx.SecretAsync("broker").ConfigureAwait(false);
            await fx.GrantAsync("variable", fx.Org.Builder).ConfigureAwait(false);
            await fx.GrantAsync("file", fx.Org.Builder, r => { r.DeliveryMode = SecretDeliveryModeEnum.File; r.VariableName = "TEST_KEY_FILE"; r.FileName = "key.pem"; }).ConfigureAwait(false);
            await fx.GrantAsync("broker", fx.Org.Builder, r => { r.DeliveryMode = SecretDeliveryModeEnum.Brokered; r.VariableName = null; }).ConfigureAwait(false);
            await fx.GrantAsync("variable", fx.Org.Builder, r => r.VariableName = "test_key").ConfigureAwait(false);

            SecretRun run = fx.Run(fx.Org.Builder);
            SecretDeliveryPlan plan = await fx.Planner.PlanAsync(run).ConfigureAwait(false);
            AssertEqual(2, plan.Deliveries.Count);
            AssertEqual(1, plan.Brokered.Count, "Armada keeps the brokered one");
            AssertTrue(plan.Withheld.Any(w => w.Reason == SecretWithheldEnum.VariableTaken), "one variable holds one secret");
            string directory;
            await using (SecretRunMaterial material = await fx.Delivery.PrepareAsync(plan).ConfigureAwait(false))
            {
                AssertEqual(value, material.Environment["TEST_KEY"]);
                string path = material.Environment["TEST_KEY_FILE"];
                AssertEqual("key.pem", Path.GetFileName(path));
                AssertEqual(key, File.ReadAllText(path));
                directory = Path.GetDirectoryName(path)!;
                if (!OperatingSystem.IsWindows())
                {
                    AssertEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(path) & ~UnixFileMode.UserExecute, "its owner's only");
                    AssertEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(directory));
                }

                AssertFalse(material.Environment.Values.Any(v => v.Contains("broker", StringComparison.Ordinal)));
                List<SecretUse> uses = await fx.Delivery.RecordAsync(plan, material.Delivered).ConfigureAwait(false);
                AssertEqual(2, uses.Count);
            }

            AssertFalse(Directory.Exists(directory), "the file is gone with the run");
            EnumerationResult<SecretUse> stored = await fx.Grants.EnumerateUsesAsync(SecretGrantFixture.Tenant, new SecretUseQuery { RunId = run.RunId }).ConfigureAwait(false);
            AssertEqual(2L, stored.TotalRecords);
            AssertFalse(JsonHelper.Serialize(stored).Contains(value, StringComparison.Ordinal), "a name and never a value");
            AssertEqual(variable.Id, stored.Objects.Single(u => u.VariableName == "TEST_KEY").SecretId);
            await fx.Delivery.EndRunAsync(run.RunId).ConfigureAwait(false);
            AssertTrue((await fx.Grants.EnumerateUsesAsync(SecretGrantFixture.Tenant, new SecretUseQuery { RunId = run.RunId }).ConfigureAwait(false)).Objects.All(u => u.EndedUtc.HasValue), "when it ended");
        }

        private static async Task HostedAsync()
        {
            using SecretGrantFixture fx = await SecretGrantFixture.CreateAsync().ConfigureAwait(false);
            await fx.SecretAsync("deploy").ConfigureAwait(false);
            await fx.GrantAsync("deploy", fx.Org.Builder).ConfigureAwait(false);
            fx.Planner.Hosted = true;
            AssertEqual(SecretWithheldEnum.Unavailable, await fx.WithheldAsync(fx.Run(fx.Org.Builder)).ConfigureAwait(false));
            AssertContains("hosted", (await fx.Grants.GrantAsync(fx.Org.Grantor, fx.Request("deploy", fx.Org.Other)).ConfigureAwait(false)).Message);
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, token => body(), tags: new List<string> { tag });
        }
    }
}
