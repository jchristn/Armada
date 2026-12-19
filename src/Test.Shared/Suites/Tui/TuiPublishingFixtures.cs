namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;

    /// <summary>
    /// An Admiral with secrets and their grants, registries, a release that waits for its version, and one that shipped.
    /// </summary>
    internal static class TuiPublishingFixtures
    {
        internal const string WaitingId = "rel_01k9x2m4n6p8q0r2s4t6v8w0";
        internal const string ShippedId = "rel_01k9x2m4n6p8q0r2s4t6v8w1";
        internal const string ApprovalId = "rap_01k9x2m4n6p8q0r2s4t6v8w2";
        internal const string PropagationId = "pgn_01k9x2m4n6p8q0r2s4t6v8w3";
        internal const string Hash = "9f86d081884c7d659a2feaa0c55ad015a3bf4f1b2b0b822cd15d6c15b0f00a08";
        internal static readonly DateTime When = DateTime.UtcNow.AddHours(-3);

        internal static StubHttpHandler Server(bool regular = false)
        {
            StubHttpHandler stub = TuiOutsideFixtures.Server(regular);
            stub.Json("GET", "/api/v1/vessels", TuiEntityFixtures.Page(ArmadaJson.Serialize(Library()), "{\"Id\":\"vsl_web\",\"Name\":\"Billing.Web\",\"RepoUrl\":\"https://git.example.com/web.git\"}"));
            stub.Json("GET", "/api/v1/vessels/vsl_lib", ArmadaJson.Serialize(Library()));
            stub.Page("/api/v1/harbors/enumerate", "[{\"Id\":\"hbr_1\",\"Name\":\"Build host\"}]");
            stub.Page("/api/v1/tool-servers/enumerate", "[]");
            stub.Page("/api/v1/secrets/enumerate", Pages(Secrets()));
            foreach (Secret secret in Secrets()) stub.Json("GET", "/api/v1/secrets/" + secret.Id, ArmadaJson.Serialize(secret));
            stub.Json("PUT", "/api/v1/secrets/sec_key", ArmadaJson.Serialize(Secrets()[0]));
            stub.Page("/api/v1/secret-grants/enumerate", Pages(Grants()));
            stub.Page("/api/v1/secret-uses/enumerate", Pages(new[] { Use() }));
            stub.Json("POST", "/api/v1/secret-grants", ArmadaJson.Serialize(Grants()[0]));
            stub.Json("POST", "/api/v1/secret-grants/preview", ArmadaJson.Serialize(GrantPreview()));
            stub.Json("DELETE", "/api/v1/secret-grants/grt_1", "{}");
            stub.Page("/api/v1/registries/enumerate", Pages(Registries()));
            foreach (PackageRegistry registry in Registries())
            {
                string path = "/api/v1/registries/" + registry.Id;
                stub.Json("GET", path, ArmadaJson.Serialize(registry));
                stub.Json("PUT", path, ArmadaJson.Serialize(registry));
                stub.Json("DELETE", path, "{}");
                stub.Json("POST", path + "/probe", ArmadaJson.Serialize(new RegistryProbeResult { RegistryId = registry.Id, Package = "Billing.Core", Version = "2.3.0", State = RegistryVersionStateEnum.Present, Digest = "sha512-" + Hash, PackageExists = true, UsedCredential = true, Message = "nuget.org has Billing.Core 2.3.0.", Files = new List<RegistryFile> { new RegistryFile { Name = "billing.core.2.3.0.nupkg", Digest = Hash } } }));
            }

            stub.Json("POST", "/api/v1/registries", ArmadaJson.Serialize(Registries()[0]));
            Release waiting = new Release { Id = WaitingId, TenantId = "ten_default", VesselId = "vsl_lib", Title = "Billing.Core 2.4.0", Status = ReleaseStatusEnum.Draft };
            Release shipped = new Release { Id = ShippedId, TenantId = "ten_default", VesselId = "vsl_lib", Title = "Billing.Core 2.3.0", Version = "2.3.0", TagName = "v2.3.0", Status = ReleaseStatusEnum.Shipped };
            stub.Json("GET", "/api/v1/releases", TuiEntityFixtures.Page(ArmadaJson.Serialize(waiting), ArmadaJson.Serialize(shipped)));
            stub.Page("/api/v1/releases/enumerate", Pages(new[] { waiting, shipped }));
            stub.Json("GET", "/api/v1/releases/" + WaitingId, ArmadaJson.Serialize(waiting));
            stub.Json("GET", "/api/v1/releases/" + ShippedId, ArmadaJson.Serialize(shipped));
            SetRun(stub, Waiting());
            SetRun(stub, Shipped());
            stub.Json("GET", "/api/v1/releases/" + WaitingId + "/workflow", "{\"Error\":\"NotFound\"}", HttpStatusCode.NotFound);
            stub.Json("GET", "/api/v1/releases/" + ShippedId + "/workflow", ArmadaJson.Serialize(new ReleaseWorkflow { ReleaseId = ShippedId, VesselId = "vsl_lib", Workflow = "release.yml", Version = "2.3.0", TagName = "v2.3.0", State = ReleaseWorkflowStateEnum.Succeeded, RunUrl = "https://git.example.com/billing/runs/77" }));
            stub.Page("/api/v1/publish-intents/enumerate", Pages(new[] { Intent() }));
            stub.Page("/api/v1/propagations/enumerate", Pages(new[] { Dependents() }));
            stub.Json("GET", "/api/v1/propagations/" + PropagationId, ArmadaJson.Serialize(Dependents()));
            stub.Json("POST", "/api/v1/propagations/" + PropagationId + "/settle", ArmadaJson.Serialize(Dependents()));
            foreach (string id in new[] { WaitingId, ShippedId })
            {
                foreach (string act in new[] { "retry", "cancel" }) stub.Json("POST", "/api/v1/releases/" + id + "/" + act, ArmadaJson.Serialize(Waiting()));
                stub.Json("POST", "/api/v1/releases/" + id + "/withdraw", ArmadaJson.Serialize(Approval()));
                stub.Json("GET", "/api/v1/releases/" + id + "/audit", ArmadaJson.Serialize(Audit(id)));
            }

            stub.Page("/api/v1/outward-posts/enumerate", Pages(new[] { new OutwardPost { Id = "owp_1", Channel = "GitHub", Target = "billing/core release v2.3.0", Text = "Version 2.3.0 is out.", State = OutwardPostStateEnum.Posted, Url = "https://git.example.com/billing/releases/v2.3.0", EmployeeName = "Reviewer", CreatedUtc = When } }));
            stub.Json("POST", "/api/v1/releases/preview", ArmadaJson.Serialize(Preview()));
            stub.Json("POST", "/api/v1/releases/start", ArmadaJson.Serialize(Waiting()));
            stub.Json("GET", "/api/v1/release-approvals/" + ApprovalId, ArmadaJson.Serialize(Approval()));
            stub.Json("POST", "/api/v1/release-approvals/" + ApprovalId + "/approve", ArmadaJson.Serialize(Approval()));
            stub.Json("POST", "/api/v1/release-approvals/" + ApprovalId + "/reject", ArmadaJson.Serialize(Approval()));
            stub.Page("/api/v1/inbox/enumerate", Pages(Inbox()));
            VesselReleaseSettings settings = new VesselReleaseSettings { VesselId = "vsl_lib", TenantId = "ten_default", TagPattern = "v{version}", ChangelogPath = "CHANGELOG.md", GuardVersions = true, Locations = new List<VersionLocation> { new VersionLocation { VesselId = "vsl_lib", Path = "src/Billing.Core.csproj", Pattern = "<Version>(.*)</Version>" } } };
            stub.Json("GET", "/api/v1/vessels/vsl_lib/release-settings", ArmadaJson.Serialize(settings));
            stub.Json("PUT", "/api/v1/vessels/vsl_lib/release-settings", ArmadaJson.Serialize(settings));
            string tools = Pages(new[] { new HostToolchain { HostId = "admiral", HostName = "Admiral", Tool = "dotnet", Available = true, Version = "10.0.100", ProbedUtc = When }, new HostToolchain { HostId = "hbr_1", HostName = "Build host", Tool = "twine", Available = false, ProbedUtc = When } });
            stub.Page("/api/v1/toolchains/enumerate", tools);
            stub.Page("/api/v1/toolchains/probe", tools);
            Fleet fleet = new Fleet { Id = "flt_1", TenantId = "ten_default", Name = "Billing" };
            stub.Json("GET", "/api/v1/fleets/flt_1", "{\"Fleet\":" + ArmadaJson.Serialize(fleet) + ",\"Vessels\":[" + ArmadaJson.Serialize(Library()) + "]}");
            stub.Page("/api/v1/fleets/flt_1/dependencies/enumerate", Pages(new[] { new FleetDependency { VesselId = "vsl_web", VesselName = "Billing.Web", PackageName = "Billing.Core", VersionSpec = "2.3.0", ManifestPath = "src/Web.csproj", PublisherVesselId = "vsl_lib", PublisherVesselName = "Billing.Core" } }));
            stub.Json("POST", "/api/v1/fleets/flt_1/dependencies/scan", ArmadaJson.Serialize(new FleetDependencyScanResult { Scanned = 2 }));
            return stub;
        }

        internal static void SetRun(StubHttpHandler stub, ReleaseRun run)
        {
            stub.Json("GET", "/api/v1/releases/" + run.ReleaseId + "/run", ArmadaJson.Serialize(run));
        }

        internal static void Empty(StubHttpHandler stub)
        {
            foreach (string path in new[] { "secrets", "secret-grants", "secret-uses", "registries", "releases", "toolchains", "inbox", "fleets/flt_1/dependencies" }) stub.Page("/api/v1/" + path + "/enumerate", "[]");
            stub.Json("GET", "/api/v1/releases", TuiEntityFixtures.Page());
        }

        internal static Vessel Library()
        {
            return new Vessel { Id = "vsl_lib", TenantId = "ten_default", FleetId = "flt_1", Name = "Billing.Core", RepoUrl = "https://git.example.com/core.git" };
        }

        internal static List<Secret> Secrets()
        {
            Secret stored = new Secret { Id = "sec_key", TenantId = "ten_default", Name = "nuget-push-key", Kind = SecretKindEnum.RegistryKey, Description = "Pushes Billing packages", HasValue = true, ValuePreview = "****9f2c", ExpiresUtc = DateTime.UtcNow.AddDays(6), ExpiryStage = SecretExpiryStageEnum.Urgent, CreatedByUserId = "usr_admin", ValueSetByUserId = "usr_admin", ValueSetUtc = When, RevealScopes = new List<SecretRevealScope>() };
            Secret elsewhere = new Secret { Id = "sec_far", TenantId = "ten_default", Name = "npm-publish-token-of-the-billing-organization", Kind = SecretKindEnum.Token, Provider = SecretProviderEnum.HashiCorpVault, HarborId = "hbr_1", ReferenceKey = "kv/billing/npm", ReferenceField = "token", CreatedByUserId = "usr_admin" };
            return new List<Secret> { stored, elsewhere };
        }

        internal static List<SecretGrant> Grants()
        {
            ContainmentStatement containment = new ContainmentStatement { Level = ContainmentLevelEnum.SharedAccount, Protects = "The run gets this value and no other secret of Armada.", Reason = "The run uses the same account as Armada, so a program it starts can read the value." };
            return new List<SecretGrant>
            {
                new SecretGrant { Id = "grt_1", TenantId = "ten_default", SecretId = "sec_key", SecretName = "nuget-push-key", GranteeKind = SecretGranteeKindEnum.Employee, EmployeeId = "emp_open", GranteeName = "Researcher", DeliveryMode = SecretDeliveryModeEnum.Brokered, State = SecretGrantStateEnum.Active, ExpiresUtc = DateTime.UtcNow.AddDays(20), GrantedByUserId = "usr_admin", LastUsedUtc = When, CreatedUtc = When, KeyReach = "Push Billing.Core only", Containment = containment, Scopes = new List<SecretGrantScope> { new SecretGrantScope { Kind = SecretGrantScopeKindEnum.Vessel, Value = "vsl_lib" }, new SecretGrantScope { Kind = SecretGrantScopeKindEnum.Registry, Value = "reg_nuget" } } },
                new SecretGrant { Id = "grt_2", TenantId = "ten_default", SecretId = "sec_far", SecretName = "npm-publish-token-of-the-billing-organization", GranteeKind = SecretGranteeKindEnum.Employee, EmployeeId = "emp_closed", GranteeName = "Reviewer", DeliveryMode = SecretDeliveryModeEnum.EnvironmentVariable, VariableName = "NPM_TOKEN", HarborId = "hbr_1", State = SecretGrantStateEnum.Revoked, GrantedByUserId = "usr_admin", CreatedUtc = When, Containment = containment, Scopes = new List<SecretGrantScope> { new SecretGrantScope { Kind = SecretGrantScopeKindEnum.Vessel, Value = SecretGrantScope.Any } } }
            };
        }

        internal static SecretUse Use()
        {
            return new SecretUse { Id = "sus_1", TenantId = "ten_default", GrantId = "grt_1", SecretId = "sec_key", SecretName = "nuget-push-key", RunKind = SecretRunKindEnum.Mission, RunId = "msn_01k9x2m4n6p8q0r2s4t6v8w9", MissionId = "msn_01k9x2m4n6p8q0r2s4t6v8w9", EmployeeId = "emp_open", VesselId = "vsl_lib", RegistryId = "reg_nuget", DeliveryMode = SecretDeliveryModeEnum.Brokered, EndedUtc = When, CreatedUtc = When };
        }

        internal static SecretGrantPreview GrantPreview()
        {
            return new SecretGrantPreview { Grant = Grants()[0], Summary = "Researcher gets nuget-push-key on Billing.Core.", ReceivingRuns = 1, Later = "Every later run on Billing.Core gets it too.", Containment = Grants()[0].Containment, Warnings = new List<string> { "The run can read the value and send it anywhere it can reach." } };
        }

        internal static List<PackageRegistry> Registries()
        {
            RegistryPackage core = new RegistryPackage { RegistryId = "reg_nuget", VesselId = "vsl_lib", TenantId = "ten_default", Package = "Billing.Core", ArtifactPattern = "artifacts/*.nupkg" };
            return new List<PackageRegistry>
            {
                new PackageRegistry { Id = "reg_nuget", TenantId = "ten_default", Name = "nuget.org", Kind = RegistryKindEnum.NuGet, Url = "https://api.nuget.org/v3/index.json", KeyPageUrl = "https://www.nuget.org/account/apikeys", SecretId = "sec_key", KeyReach = "Push Billing.Core only", KeyExpiresUtc = DateTime.UtcNow.AddDays(6), Brokered = true, Enabled = true, Packages = new List<RegistryPackage> { core }, Key = Key() },
                new PackageRegistry { Id = "reg_npm", TenantId = "ten_default", Name = "npm", Kind = RegistryKindEnum.Npm, Url = "https://registry.npmjs.org", Enabled = true }
            };
        }

        internal static RegistryKeyStatus Key()
        {
            return new RegistryKeyStatus { SecretId = "sec_key", SecretName = "nuget-push-key", ExpiresUtc = DateTime.UtcNow.AddDays(6), IssuedUtc = When, Window = RegistryKeyWindowEnum.Decision, KeyPageUrl = "https://www.nuget.org/account/apikeys", RegistryIds = new List<string> { "reg_nuget" } };
        }

        internal static ReleaseRun Waiting()
        {
            return new ReleaseRun { ReleaseId = WaitingId, TenantId = "ten_default", VesselId = "vsl_lib", EmployeeId = "emp_open", VerifierEmployeeId = "emp_closed", Stage = ReleaseStageEnum.ApproveVersion, State = ReleaseRunStateEnum.WaitingForPerson, PreviousVersion = "2.3.0", ProposedVersion = "2.4.0", ApprovalId = ApprovalId, PrepareMissionId = "msn_prepare", StageEnteredUtc = When, CreatedUtc = When, Message = "Waits for a person to approve 2.4.0." };
        }

        internal static ReleaseRun Building()
        {
            ReleaseRun run = Waiting();
            run.Stage = ReleaseStageEnum.BuildAndTest;
            run.State = ReleaseRunStateEnum.Running;
            run.ApprovedVersion = "2.4.0";
            run.ApprovedByUserId = "usr_admin";
            run.Message = "Builds and tests 2.4.0.";
            return run;
        }

        internal static ReleaseRun Stopped()
        {
            ReleaseRun run = Building();
            run.Stage = ReleaseStageEnum.Publish;
            run.State = ReleaseRunStateEnum.WaitingForPerson;
            run.BlockedCondition = ReleaseConditionEnum.RegistryUsable;
            run.Message = "nuget.org has Billing.Core 2.4.0 already, and its file is not the one this release built.";
            run.Packages = Shipped().Packages;
            return run;
        }

        internal static ReleaseRun Shipped()
        {
            return new ReleaseRun
            {
                ReleaseId = ShippedId, TenantId = "ten_default", VesselId = "vsl_lib", EmployeeId = "emp_open", VerifierEmployeeId = "emp_closed", Stage = ReleaseStageEnum.Finished, State = ReleaseRunStateEnum.Completed, PreviousVersion = "2.2.1", ProposedVersion = "2.3.0", ApprovedVersion = "2.3.0", ApprovedByUserId = "usr_admin", ApprovalId = ApprovalId,
                PrepareMissionId = "msn_prepare", VerifyMissionId = "msn_verify", PublishMissionId = "msn_publish", ReleaseCommit = "4b825dc642cb6eb9a060e54bf8d69288fbee4904", CreatedUtc = When, CompletedUtc = When.AddHours(1),
                Packages = new List<ReleasePackage> { new ReleasePackage { ReleaseId = ShippedId, RegistryId = "reg_nuget", Package = "Billing.Core", FileName = "Billing.Core.2.3.0.nupkg", Sha256 = Hash, SizeBytes = 48123, Verified = true } }
            };
        }

        internal static PublishIntent Intent()
        {
            return new PublishIntent { Id = "pbi_1", TenantId = "ten_default", RegistryId = "reg_nuget", VesselId = "vsl_lib", Package = "Billing.Core", Version = "2.3.0", ReleaseId = ShippedId, State = PublishIntentStateEnum.Confirmed, PushStartedUtc = When, ConfirmedUtc = When };
        }

        internal static Propagation Dependents()
        {
            return new Propagation
            {
                Id = PropagationId, TenantId = "ten_default", ReleaseId = ShippedId, SourceVesselId = "vsl_lib", SourceVesselName = "Billing.Core", Version = "2.3.0", State = PropagationStateEnum.Open, TargetCount = 2, LeftForPersonCount = 1,
                Targets = new List<PropagationTarget>
                {
                    new PropagationTarget { PropagationId = PropagationId, VesselId = "vsl_web", VesselName = "Billing.Web", Position = 1, State = PropagationTargetStateEnum.Updated, VoyageId = "vyg_1" },
                    new PropagationTarget { PropagationId = PropagationId, VesselId = "vsl_tools", VesselName = "Billing.Tools", Position = 2, State = PropagationTargetStateEnum.LeftForPerson, HoldReason = PropagationHoldReasonEnum.Cycle }
                }
            };
        }

        internal static ReleaseAudit Audit(string id)
        {
            return new ReleaseAudit { ReleaseId = id, Version = "2.3.0", Acts = new List<ReleaseAuditAct> { new ReleaseAuditAct { Kind = ReleaseAuditActKindEnum.Approval, Summary = "Approved 2.3.0", PersonName = "admin@armada", OccurredUtc = When }, new ReleaseAuditAct { Kind = ReleaseAuditActKindEnum.RegistryPush, Summary = "Published Billing.Core 2.3.0", EmployeeName = "Researcher", SecretName = "nuget-push-key", Hash = Hash, OccurredUtc = When } }, Missing = new List<string> { "No record of the release notes." } };
        }

        internal static ReleaseApproval Approval(bool withdrawal = false)
        {
            ReleaseApproval card = new ReleaseApproval
            {
                Id = ApprovalId, TenantId = "ten_default", ReleaseId = WaitingId, VesselId = "vsl_lib", CurrentVersion = "2.3.0", ProposedVersion = "2.4.0", ProposedBump = VersionBumpEnum.Minor, Reason = "Two features and one fix landed since 2.3.0.", CommitHash = "4b825dc642cb6eb9a060e54bf8d69288fbee4904", RequestedByUserId = "usr_admin",
                PermanenceNote = "NuGet: A version of this package can never be replaced or published a second time, even after it is deleted."
            };
            if (withdrawal)
            {
                card.Kind = ReleaseApprovalKindEnum.Withdrawal;
                card.ProposedVersion = null;
                card.Reason = "It loses invoices.";
                card.PermanenceNote = "Withdrawing hides the version from new installs. Whoever has it keeps it, and the number cannot be used again at most registries.";
            }

            Line(card, ReleaseApprovalLineKindEnum.Package, "Billing.Core", "NuGet, nuget.org", null);
            Line(card, ReleaseApprovalLineKindEnum.Feature, "Export invoices as a table", "Objective obj_1", "1111111aaaaaaa");
            Line(card, ReleaseApprovalLineKindEnum.Feature, "Read the currency from the account", null, "2222222aaaaaaa");
            Line(card, ReleaseApprovalLineKindEnum.Fix, "Round the total once", null, "3333333aaaaaaa");
            Line(card, ReleaseApprovalLineKindEnum.Alternative, "2.3.1", "Fits when nothing new can be used.", "Patch");
            Line(card, ReleaseApprovalLineKindEnum.Alternative, "3.0.0", "Fits when something that worked stops working.", "Major");
            Line(card, ReleaseApprovalLineKindEnum.File, "src/Billing.Core.csproj", null, null);
            return card;
        }

        internal static ReleasePreview Preview()
        {
            return new ReleasePreview
            {
                VesselId = "vsl_lib", EmployeeId = "emp_open", VerifierEmployeeId = "emp_closed", TagName = "v2.4.0", PermanenceNote = Approval().PermanenceNote!, Ready = false,
                Proposal = new ReleaseProposal { CurrentVersion = "2.3.0", Version = "2.4.0", Bump = VersionBumpEnum.Minor, Reason = "Two features and one fix landed since 2.3.0.", TotalChanges = 3 },
                Packages = Approval().Lines.Where(l => l.Kind == ReleaseApprovalLineKindEnum.Package).ToList(), Files = Approval().Lines.Where(l => l.Kind == ReleaseApprovalLineKindEnum.File).ToList(),
                Secrets = new List<ReleaseSecretPreview> { new ReleaseSecretPreview { RegistryId = "reg_nuget", SecretName = "nuget-push-key", KeyReach = "Push Billing.Core only", Granted = false } },
                Commands = new List<ReleaseCommandPreview> { new ReleaseCommandPreview { Stage = ReleaseStageEnum.BuildAndTest, Label = "Build", Command = "dotnet pack -c Release" } },
                Conditions = new List<ReleaseConditionResult> { new ReleaseConditionResult { Condition = ReleaseConditionEnum.SeparateEmployees, Holds = true, Message = "Two employees." }, new ReleaseConditionResult { Condition = ReleaseConditionEnum.RegistryGrant, RegistryId = "reg_nuget", Holds = false, Message = "Researcher may not use nuget-push-key." } },
                Dependents = new List<ReleaseDependent> { new ReleaseDependent { VesselId = "vsl_web", Name = "Billing.Web", Detail = "src/Web.csproj" } }
            };
        }

        internal static List<InboxItem> Inbox()
        {
            return new List<InboxItem>
            {
                new InboxItem { Kind = InboxItemKinds.ReleaseApproval, Id = "release_approval:" + ApprovalId, Severity = InboxSeverityEnum.Warning, Title = "Approve Billing.Core 2.4.0", Detail = "Nothing is published until you answer.", EntityName = "Billing.Core", EntityType = "release_approval", EntityId = ApprovalId, Href = "/releases/" + WaitingId + "?approval=" + ApprovalId },
                new InboxItem { Kind = InboxItemKinds.KeyExpiry, Id = "key_expiry:sec_key", Severity = InboxSeverityEnum.Warning, Title = "The key nuget-push-key ends in 6 days", Detail = "Make a new one and replace it.", EntityName = "nuget-push-key", EntityType = "secret", EntityId = "sec_key", Href = "/vault?secret=sec_key", RegistryKey = Key() },
                new InboxItem { Kind = InboxItemKinds.PropagationLeft, Id = "propagation_left:" + PropagationId, Severity = InboxSeverityEnum.Warning, Title = "Billing.Core 2.3.0: update by hand", Detail = "1 vessel is left: Billing.Tools.", EntityName = "Billing.Core", EntityType = "propagation", EntityId = PropagationId, Href = "/releases/" + ShippedId + "?propagation=" + PropagationId }
            };
        }

        private static void Line(ReleaseApproval card, ReleaseApprovalLineKindEnum kind, string label, string? detail, string? reference)
        {
            card.Lines.Add(new ReleaseApprovalLine { ApprovalId = card.Id, Ordinal = card.Lines.Count, Kind = kind, Label = label, Detail = detail, Reference = reference });
        }

        private static string Pages<T>(IEnumerable<T> items)
        {
            return "[" + String.Join(",", items.Select(i => ArmadaJson.Serialize(i))) + "]";
        }
    }
}
