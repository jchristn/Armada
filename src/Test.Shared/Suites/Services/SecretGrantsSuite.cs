namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Containment;
    using Armada.Core.Services.Localization;
    using Armada.Core.Services.Secrets;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Secret grants (AG-8.4, AG-8.8): who makes one, what it may name, how a manager passes one down, how it ends, what the preview
    /// says, and which containment level it states.
    /// </summary>
    public sealed class SecretGrantsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.SecretGrants";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Secret grants", new List<TestCaseDescriptor>
            {
                Case("only_a_person_grants", "A signed-in tenant admin makes a first grant; a token, a user and a run do not", TestTags.Negative, OnlyAPersonAsync),
                Case("what_a_grant_names", "A grant needs a vessel, a registry for a registry key, a safe variable, a local employee and a Harbor of the tenant", TestTags.Negative, WhatItNamesAsync),
                Case("pass_down_never_widens", "A manager passes a delegable grant down with the same reach or less, and never wider", TestTags.Negative, PassDownAsync),
                Case("ends", "Revoking a grant ends those passed down from it; a manager takes back only its own; retiring an employee ends what it held", TestTags.Positive, EndsAsync),
                Case("preview", "The preview lists the open missions that would receive the value and why the others would not, and stores nothing", TestTags.Positive, PreviewAsync),
                Case("separate_host", "Separate host takes a secret on a publishing Harbor of another computer that no other captain shares; the doctor names the rest", TestTags.Positive, SeparateHostAsync)
            });
        }

        private static async Task OnlyAPersonAsync()
        {
            using SecretGrantFixture fx = await SecretGrantFixture.CreateAsync().ConfigureAwait(false);
            await fx.SecretAsync("deploy").ConfigureAwait(false);
            SecretGrantRequest request = fx.Request("deploy", fx.Org.Builder);
            AuthContext personal = fx.Org.AsToken(fx.Org.Grantor);
            personal.CredentialKind = CredentialKindEnum.Personal;
            foreach (AuthContext token in new[] { fx.Org.AsToken(fx.Org.Grantor), personal })
                AssertEqual(AuthorityDecisionTable.PersonOnlyCode, (await fx.Grants.GrantAsync(token, request).ConfigureAwait(false)).Code, "a token");
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, (await fx.Grants.GrantAsync(AuthorityFixture.AsPerson(fx.Org.Employees.UserA), request).ConfigureAwait(false)).Status, "a user who is no admin");
            AuthorityResult<SecretGrant> run = await fx.Grants.GrantAsync(fx.Org.RunOf(fx.Org.Vp), request).ConfigureAwait(false);
            AssertEqual(AuthorityDecisionTable.AuthorityRequiredCode, run.Code, "a run without a grant of its own");
            AssertEqual(0L, (await fx.Grants.EnumerateAsync(SecretGrantFixture.Tenant, new SecretGrantQuery()).ConfigureAwait(false)).TotalRecords, "nothing was stored");

            SecretGrant grant = (await fx.Grants.GrantAsync(fx.Org.Grantor, request).ConfigureAwait(false)).Value!;
            AssertEqual(fx.Org.Grantor.UserId, grant.GrantedByUserId, "who granted it");
            AssertEqual("deploy", grant.SecretName);
            AssertEqual("Builder", grant.GranteeName);
            AssertEqual(SecretGrantStateEnum.Active, grant.State);
            EnumerationResult<ArmadaEvent> events = await fx.Org.Db.Events.EnumerateAsync(new EnumerationQuery(50) { EventType = SecretGrant.GrantedEventType }).ConfigureAwait(false);
            AssertEqual(grant.Id, events.Objects.Single().EntityId, "recorded");
            AssertEqual(EmployeeWriteStatusEnum.NotFound, (await fx.Grants.ReadAsync(AuthorityFixture.AsPerson(fx.Org.Employees.AdminB), grant.Id).ConfigureAwait(false)).Status, "another tenant finds nothing");
            AssertEqual(EmployeeWriteStatusEnum.NotFound, (await fx.Grants.RevokeAsync(AuthorityFixture.AsPerson(fx.Org.Employees.AdminB), grant.Id).ConfigureAwait(false)).Status);
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, (await fx.Grants.RevokeAsync(AuthorityFixture.AsPerson(fx.Org.Employees.UserA), grant.Id).ConfigureAwait(false)).Status, "a user revokes none");
        }

        private static async Task WhatItNamesAsync()
        {
            using SecretGrantFixture fx = await SecretGrantFixture.CreateAsync().ConfigureAwait(false);
            await fx.SecretAsync("deploy").ConfigureAwait(false);
            await fx.SecretAsync("registry", SecretKindEnum.RegistryKey).ConfigureAwait(false);
            await RefusedAsync(fx, "Vessel scope", "deploy", r => r.Scopes.Clear()).ConfigureAwait(false);
            await RefusedAsync(fx, "No vessel", "deploy", r => r.Scopes[0].Value = "vsl_none").ConfigureAwait(false);
            await RefusedAsync(fx, "No secret", "other", null).ConfigureAwait(false);
            await RefusedAsync(fx, "Registry scope", "registry", null).ConfigureAwait(false);
            await RefusedAsync(fx, "every registry", "registry", r => r.Scopes.Add(new SecretGrantScope(SecretGrantScopeKindEnum.Registry, "*"))).ConfigureAwait(false);
            await RefusedAsync(fx, "in the past", "deploy", r => r.ExpiresUtc = DateTime.UtcNow.AddMinutes(-1)).ConfigureAwait(false);
            await RefusedAsync(fx, "No Harbor", "deploy", r => r.HarborId = "hbr_none").ConfigureAwait(false);
            await RefusedAsync(fx, "No duty", "deploy", r => r.Scopes.Add(new SecretGrantScope(SecretGrantScopeKindEnum.Duty, "Paint"))).ConfigureAwait(false);
            await RefusedAsync(fx, "no tool server", "deploy", r => r.ToolServer = "docs").ConfigureAwait(false);
            await RefusedAsync(fx, "Name who receives it", "deploy", r => r.Employee = null).ConfigureAwait(false);
            await RefusedAsync(fx, "passes a grant down", "deploy", r => r.SourceGrantId = "sgr_x").ConfigureAwait(false);
            foreach (string name in new[] { "PATH", "LD_PRELOAD", "ARMADA_MCP_TOKEN", "has space", "" })
                AssertEqual(EmployeeWriteStatusEnum.Invalid, (await fx.Grants.GrantAsync(fx.Org.Grantor, fx.Request("deploy", fx.Org.Builder, r => r.VariableName = name)).ConfigureAwait(false)).Status, "variable " + name);

            fx.Org.Other.RuntimeKind = EmployeeRuntimeKindEnum.Remote;
            await fx.Org.Db.Employees.UpdateAsync(fx.Org.Other).ConfigureAwait(false);
            AuthorityResult<SecretGrant> remote = await fx.Grants.GrantAsync(fx.Org.Grantor, fx.Request("deploy", fx.Org.Other)).ConfigureAwait(false);
            AssertContains("remote employee never receives", remote.Message, "a remote employee");
            AssertEqual(0L, (await fx.Grants.EnumerateAsync(SecretGrantFixture.Tenant, new SecretGrantQuery()).ConfigureAwait(false)).TotalRecords, "nothing was stored");

            PackageRegistry registry = await fx.Org.Db.Registries.CreateAsync(new PackageRegistry { TenantId = SecretGrantFixture.Tenant, Name = "nuget", Url = "https://api.nuget.org/v3/index.json" }).ConfigureAwait(false);
            await RefusedAsync(fx, "No registry", "registry", r => r.Scopes.Add(new SecretGrantScope(SecretGrantScopeKindEnum.Registry, "nugget"))).ConfigureAwait(false);
            SecretGrant key = await fx.GrantAsync("registry", fx.Org.Builder, r => { r.Scopes.Add(new SecretGrantScope(SecretGrantScopeKindEnum.Registry, registry.Name)); r.KeyReach = "Pushes one package"; }).ConfigureAwait(false);
            AssertEqual("Pushes one package", (await fx.Grants.ReadAsync(fx.Org.Admin, key.Id).ConfigureAwait(false)).Value!.KeyReach, "the key's own reach, as the person wrote it");
            AssertEqual(registry.Id, key.Scopes.Single(s => s.Kind == SecretGrantScopeKindEnum.Registry).Value, "a name is stored as the id that a release is matched by");
        }

        private static async Task PassDownAsync()
        {
            using SecretGrantFixture fx = await SecretGrantFixture.CreateAsync().ConfigureAwait(false);
            await fx.SecretAsync("deploy").ConfigureAwait(false);
            DateTime ends = DateTime.UtcNow.AddDays(7);
            AuthContext director = fx.Org.RunOf(fx.Org.Director);
            SecretGrantScope duty = new SecretGrantScope(SecretGrantScopeKindEnum.Duty, "Build");
            SecretGrant locked = await fx.GrantAsync("deploy", fx.Org.Director).ConfigureAwait(false);
            AssertContains("did not let you pass it down", (await fx.Grants.GrantAsync(director, fx.Request("deploy", fx.Org.Builder)).ConfigureAwait(false)).Message);
            await fx.Grants.RevokeAsync(fx.Org.Grantor, locked.Id).ConfigureAwait(false);
            SecretGrant source = await fx.GrantAsync("deploy", fx.Org.Director, r => { r.Delegable = true; r.ExpiresUtc = ends; r.Scopes.Add(duty); }).ConfigureAwait(false);

            SecretGrantRequest fits = fx.Request("deploy", fx.Org.Builder, r => r.Scopes.Add(duty));
            await WiderAsync(fx, director, r => r.Scopes[0].Value = "*", "another vessel").ConfigureAwait(false);
            await WiderAsync(fx, director, r => r.Scopes.Add(new SecretGrantScope(SecretGrantScopeKindEnum.Vessel, fx.Org.Vessel2.Id)), "one vessel more").ConfigureAwait(false);
            await WiderAsync(fx, director, r => r.Scopes.RemoveAll(s => s.Kind == SecretGrantScopeKindEnum.Duty), "every duty").ConfigureAwait(false);
            await WiderAsync(fx, director, r => r.ExpiresUtc = ends.AddDays(1), "longer").ConfigureAwait(false);
            await WiderAsync(fx, director, r => r.VariableName = "OTHER_KEY", "another variable").ConfigureAwait(false);
            await WiderAsync(fx, director, r => r.DeliveryMode = SecretDeliveryModeEnum.File, "another way").ConfigureAwait(false);
            foreach (Employee beside in new[] { fx.Org.Director, fx.Org.Vp, fx.Org.Other })
                AssertContains("below you only", (await fx.Grants.GrantAsync(director, fx.Request("deploy", beside, r => r.Scopes.Add(duty))).ConfigureAwait(false)).Message, beside.Name);

            SecretGrant passed = (await fx.Grants.GrantAsync(director, fits).ConfigureAwait(false)).Value!;
            AssertEqual(source.Id, passed.SourceGrantId);
            AssertEqual(fx.Org.Director.Id, passed.GrantedByEmployeeId);
            AssertEqual(fx.Org.Grantor.UserId, passed.GrantedByUserId, "the person behind it");
            AssertTrue(passed.ExpiresUtc.HasValue && Math.Abs((passed.ExpiresUtc.Value - ends).TotalSeconds) < 1, "it ends with its source");
            AssertFalse(passed.Delegable);
            AssertNull(await fx.WithheldAsync(fx.Run(fx.Org.Builder)).ConfigureAwait(false), "the run receives it");

            fx.Org.Builder.RuntimeKind = EmployeeRuntimeKindEnum.Remote;
            await fx.Org.Db.Employees.UpdateAsync(fx.Org.Builder).ConfigureAwait(false);
            AssertContains("remote employee never receives", (await fx.Grants.GrantAsync(director, fits).ConfigureAwait(false)).Message);
        }

        private static async Task EndsAsync()
        {
            using SecretGrantFixture fx = await SecretGrantFixture.CreateAsync().ConfigureAwait(false);
            await fx.SecretAsync("deploy").ConfigureAwait(false);
            SecretGrant source = await fx.GrantAsync("deploy", fx.Org.Vp, r => r.Delegable = true).ConfigureAwait(false);
            SecretGrant passed = (await fx.Grants.GrantAsync(fx.Org.RunOf(fx.Org.Vp), fx.Request("deploy", fx.Org.Builder)).ConfigureAwait(false)).Value!;
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, (await fx.Grants.RevokeAsync(fx.Org.RunOf(fx.Org.Director), passed.Id).ConfigureAwait(false)).Status, "another manager");
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, (await fx.Grants.RevokeAsync(fx.Org.RunOf(fx.Org.Vp), source.Id).ConfigureAwait(false)).Status, "its own grant is the person's");
            await fx.Grants.RevokeAsync(fx.Org.Grantor, source.Id).ConfigureAwait(false);
            AssertEqual(SecretGrantStateEnum.Ended, (await fx.Grants.ReadAsync(fx.Org.Admin, passed.Id).ConfigureAwait(false)).Value!.State, "it ends with its source");
            AssertEqual(SecretWithheldEnum.GrantEnded, await fx.WithheldAsync(fx.Run(fx.Org.Builder)).ConfigureAwait(false));
            AssertEqual(SecretGrantStateEnum.Revoked, (await fx.Grants.RevokeAsync(fx.Org.RunOf(fx.Org.Vp), passed.Id).ConfigureAwait(false)).Value!.State, "a manager takes its own back");
            AssertEqual(0L, (await fx.Grants.EnumerateAsync(SecretGrantFixture.Tenant, new SecretGrantQuery()).ConfigureAwait(false)).TotalRecords, "revoked ones are left out");
            AssertEqual(2L, (await fx.Grants.EnumerateAsync(SecretGrantFixture.Tenant, new SecretGrantQuery { IncludeRevoked = true }).ConfigureAwait(false)).TotalRecords, "the record stays");
        }

        private static async Task PreviewAsync()
        {
            using SecretGrantFixture fx = await SecretGrantFixture.CreateAsync().ConfigureAwait(false);
            await fx.SecretAsync("deploy").ConfigureAwait(false);
            Mission receives = await MissionAsync(fx, fx.Org.Vessel1, MissionStatusEnum.Pending).ConfigureAwait(false);
            Mission elsewhere = await MissionAsync(fx, fx.Org.Vessel2, MissionStatusEnum.Pending).ConfigureAwait(false);
            await MissionAsync(fx, fx.Org.Vessel1, MissionStatusEnum.Complete).ConfigureAwait(false);
            SecretGrantPreview preview = (await fx.Grants.PreviewAsync(fx.Org.Grantor, fx.Request("deploy", fx.Org.Builder)).ConfigureAwait(false)).Value!;
            AssertEqual(1, preview.ReceivingRuns, preview.Summary);
            AssertNull(preview.Runs.Single(r => r.MissionId == receives.Id).Withheld);
            AssertEqual(SecretWithheldEnum.WrongVessel, preview.Runs.Single(r => r.MissionId == elsewhere.Id).Withheld);
            AssertEqual(2, preview.Runs.Count, "finished missions are left out");
            AssertContains("TEST_KEY", preview.Summary);
            AssertContains("Only a grant for every vessel (*) covers them", preview.Later, "a grant for one vessel does not reach conversations");
            Func<Action<SecretGrantRequest>, Task<string>> later = async change => (await fx.Grants.PreviewAsync(fx.Org.Grantor, fx.Request("deploy", fx.Org.Builder, change)).ConfigureAwait(false)).Value!.Later;
            Action<SecretGrantRequest> every = r => { r.Scopes.Clear(); r.Scopes.Add(new SecretGrantScope(SecretGrantScopeKindEnum.Vessel, SecretGrantScope.Any)); };
            AssertContains("when a person asks for it", await later(every).ConfigureAwait(false), "a grant for every vessel does");
            AssertContains("names other duties", await later(r => { every(r); r.Scopes.Add(new SecretGrantScope(SecretGrantScopeKindEnum.Duty, nameof(DutyEnum.Build))); }).ConfigureAwait(false));
            AssertContains("when a person asks for it", await later(r => { every(r); r.Scopes.Add(new SecretGrantScope(SecretGrantScopeKindEnum.Duty, nameof(DutyEnum.Converse))); }).ConfigureAwait(false));
            AssertContains("Conversations do not get it.", await later(r => { every(r); r.DeliveryMode = SecretDeliveryModeEnum.Brokered; r.VariableName = null; }).ConfigureAwait(false));
            AssertNull(preview.Refusal);
            SecretGrantPreview refused = (await fx.Grants.PreviewAsync(fx.Org.Grantor, fx.Request("deploy", fx.Org.Builder, r => r.Scopes.Clear())).ConfigureAwait(false)).Value!;
            AssertContains("Vessel scope", refused.Refusal ?? "", "it says why");
            AssertEqual(0L, (await fx.Grants.EnumerateAsync(SecretGrantFixture.Tenant, new SecretGrantQuery()).ConfigureAwait(false)).TotalRecords, "nothing was stored");
        }

        private static async Task SeparateHostAsync()
        {
            using SecretGrantFixture fx = await SecretGrantFixture.CreateAsync().ConfigureAwait(false);
            Harbor publisher = await fx.Org.Db.Harbors.CreateAsync(new Harbor { TenantId = SecretGrantFixture.Tenant, Name = "publisher", PublishingHost = true }).ConfigureAwait(false);
            ContainmentHarbor linked = new ContainmentHarbor { Id = publisher.Id, TenantId = SecretGrantFixture.Tenant, Name = "publisher", Host = new HostIdentity { MachineId = "other", Account = "runner" } };
            ArmadaSettings settings = new ArmadaSettings { DataDirectory = TestTemp.NewDirectory("secret_host"), RequireHarborForLaunch = true };
            settings.DatabasePath = System.IO.Path.Combine(settings.DataDirectory, "armada.db");
            settings.InitializeDirectories();
            ContainmentService containment = new ContainmentService(fx.Org.Db, settings, () => new List<ContainmentHarbor> { linked }) { Admiral = new HostIdentity { MachineId = "this", Account = "admiral" } };
            fx.Grants.Containment = containment;
            await fx.Vault.CreateAsync(new Secret { TenantId = SecretGrantFixture.Tenant, Name = "held", Kind = SecretKindEnum.Token, HarborId = publisher.Id }, null, fx.Org.Admin.UserId).ConfigureAwait(false);
            await fx.SecretAsync("kept").ConfigureAwait(false);

            SecretGrant held = await fx.GrantAsync("held", fx.Org.Builder).ConfigureAwait(false);
            AssertEqual(ContainmentLevelEnum.SeparateHost, held.Containment!.Level, held.Containment.Reason);
            AssertEqual(ServerMessages.ContainmentHostProtects, held.Containment.Protects);
            AssertNotEqual(ContainmentLevelEnum.SeparateHost, (await fx.GrantAsync("kept", fx.Org.Builder, r => r.VariableName = "KEPT_KEY").ConfigureAwait(false)).Containment!.Level, "the Admiral keeps it");
            AssertNotEqual(ContainmentLevelEnum.SeparateHost, (await containment.AssessAsync(SecretGrantFixture.Tenant).ConfigureAwait(false)).Level, "the level is of one secret, never of the installation");

            linked.Host!.MachineId = "this";
            AssertNotEqual(ContainmentLevelEnum.SeparateHost, (await fx.Grants.ReadAsync(fx.Org.Admin, held.Id).ConfigureAwait(false)).Value!.Containment!.Level, "the Admiral's own computer");
            linked.Host!.MachineId = "other";
            publisher.PublishingHost = false;
            await fx.Org.Db.Harbors.UpdateAsync(publisher).ConfigureAwait(false);
            await fx.Org.Db.Captains.CreateAsync(new Captain("roamer") { TenantId = SecretGrantFixture.Tenant, UserId = fx.Org.Admin.UserId, CliPermissionPolicy = CliPermissionPolicyEnum.Bypass }).ConfigureAwait(false);
            SecretGrant open = (await fx.Grants.ReadAsync(fx.Org.Admin, held.Id).ConfigureAwait(false)).Value!;
            AssertNotEqual(ContainmentLevelEnum.SeparateHost, open.Containment!.Level, "every captain may be sent there");
            AssertEqual(ServerMessages.ContainmentSecretRecommendation, open.Containment.Recommendation);
            SecretGrantPreview preview = (await fx.Grants.PreviewAsync(fx.Org.Grantor, fx.Request("held", fx.Org.Other)).ConfigureAwait(false)).Value!;
            AssertTrue(preview.Warnings.Any(w => w.Contains("roamer", StringComparison.Ordinal)), "the warning names the captain: " + String.Join("|", preview.Warnings));
            AssertEqual(preview.Warnings.Count, preview.WarningKeys.Count, "each has a key for translation");
            List<ContainmentFinding> findings = await containment.InspectAsync(SecretGrantFixture.Tenant).ConfigureAwait(false);
            ContainmentFinding shared = findings.Single(f => f.Name == ContainmentFinding.SecretHostCheck);
            AssertEqual(DoctorCheckStatusEnum.Warn, shared.Status);
            AssertContains("held on Harbor publisher beside roamer", shared.Message);
            AssertTrue(ContainmentFinding.Select(findings).Contains(shared), "armada doctor prints it");
        }

        private static Task<Mission> MissionAsync(SecretGrantFixture fx, Vessel vessel, MissionStatusEnum status)
        {
            return fx.Org.Db.Missions.CreateAsync(new Mission("grant preview") { TenantId = SecretGrantFixture.Tenant, UserId = fx.Org.Admin.UserId, EmployeeId = fx.Org.Builder.Id, Duty = DutyEnum.Build, VesselId = vessel.Id, Status = status });
        }

        private static async Task RefusedAsync(SecretGrantFixture fx, string expected, string secret, Action<SecretGrantRequest>? change)
        {
            AuthorityResult<SecretGrant> result = await fx.Grants.GrantAsync(fx.Org.Grantor, fx.Request(secret, fx.Org.Builder, change)).ConfigureAwait(false);
            AssertNull(result.Value, expected);
            AssertContains(expected, result.Message);
        }

        private static async Task WiderAsync(SecretGrantFixture fx, AuthContext run, Action<SecretGrantRequest> change, string what)
        {
            SecretGrantRequest request = fx.Request("deploy", fx.Org.Builder, r => r.Scopes.Add(new SecretGrantScope(SecretGrantScopeKindEnum.Duty, "Build")));
            change(request);
            AuthorityResult<SecretGrant> result = await fx.Grants.GrantAsync(run, request).ConfigureAwait(false);
            AssertNull(result.Value, what);
            AssertEqual(AuthorityDecisionTable.AuthorityRequiredCode, result.Code, what);
            AssertContains("more than you may pass down", result.Message, what);
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, token => body(), tags: new List<string> { tag });
        }
    }
}
