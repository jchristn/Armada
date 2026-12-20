namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Armada.Client contract against a live server for publishing (AG-8.27): registries, releases and what follows them.
    /// Nothing is published: the one registry is an empty folder.
    /// </summary>
    public sealed class ClientContractPublishingSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.ContractPublishing";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                ClientContract.Case(Suite, this, "registries", "A registry is added, changed, asked and removed", RegistriesAsync),
                ClientContract.Case(Suite, this, "settings", "Release settings and the versions of an objective are set and taken back", SettingsAsync),
                ClientContract.Case(Suite, this, "releases", "A preview starts nothing, and every act on an unknown release answers 404", ReleasesAsync),
                ClientContract.Case(Suite, this, "follow_up", "Dependencies, propagations, outward posts, toolchains and remote protection answer", FollowUpAsync)
            };
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Armada.Client contract: publishing", cases: cases);
        }

        private static async Task RegistriesAsync(ArmadaClient c, E2EServerFixture fx)
        {
            string feed = TestTemp.NewDirectory("contract-feed");
            Vessel vessel = await VesselAsync(c).ConfigureAwait(false);
            PackageRegistry registry = (await c.Registries.CreateAsync(new PackageRegistry
            {
                Name = "feed-" + ClientContract.Suffix(), Kind = RegistryKindEnum.NuGet, Url = feed,
                Packages = new List<RegistryPackage> { new RegistryPackage { VesselId = vessel.Id, Package = "Contract.Package", ArtifactPattern = "*.nupkg" } }
            }).ConfigureAwait(false))!;
            AssertStartsWith("reg_", registry.Id, "id prefix");
            AssertEqual(registry.Id, (await c.Registries.GetAsync(registry.Id).ConfigureAwait(false))!.Id);
            AssertTrue((await c.Registries.EnumerateAsync(new EnumerationQuery { MaxResults = 100 }).ConfigureAwait(false))!.Objects.Any(r => r.Id == registry.Id), "listed");
            registry.KeyReach = "this package only";
            AssertEqual("this package only", (await c.Registries.UpdateAsync(registry.Id, registry).ConfigureAwait(false))!.KeyReach);
            AssertEqual(RegistryVersionStateEnum.Absent, (await c.Registries.ProbeAsync(registry.Id, new RegistryProbeRequest { Package = "Contract.Package", Version = "1.0.0" }).ConfigureAwait(false))!.State);
            AssertEqual(0, (await c.Registries.ListIntentsAsync("rel_none").ConfigureAwait(false))!.Objects.Count);
            await UnknownAsync(() => c.Registries.GetIntentAsync("pin_none")).ConfigureAwait(false);
            await UnknownAsync(() => c.Registries.AbandonIntentAsync("pin_none", new PublishIntentAbandonRequest { Reason = "contract" })).ConfigureAwait(false);
            await c.Registries.DeleteAsync(registry.Id).ConfigureAwait(false);
            await UnknownAsync(() => c.Registries.GetAsync(registry.Id)).ConfigureAwait(false);
        }

        private static async Task SettingsAsync(ArmadaClient c, E2EServerFixture fx)
        {
            Vessel vessel = await VesselAsync(c).ConfigureAwait(false);
            VesselReleaseSettings settings = (await c.Releases.GetVesselSettingsAsync(vessel.Id).ConfigureAwait(false))!;
            AssertEqual("v{version}", settings.TagPattern);
            settings.TagPattern = "release-{version}";
            settings.Locations = new List<VersionLocation> { new VersionLocation { Path = "package.json", Pattern = "\"version\": \"([^\"]+)\"" } };
            AssertEqual("release-{version}", (await c.Releases.UpdateVesselSettingsAsync(vessel.Id, settings).ConfigureAwait(false))!.TagPattern);
            AssertEqual("package.json", (await c.Releases.GetVesselSettingsAsync(vessel.Id).ConfigureAwait(false))!.Locations.Single().Path);

            Objective objective = (await c.Objectives.CreateAsync(new ObjectiveUpsertRequest { Title = "Contract version " + ClientContract.Suffix() }).ConfigureAwait(false))!;
            AssertEqual("1.4.0", (await c.Releases.ApproveObjectiveVersionAsync(objective.Id, new ObjectiveVersionRequest { Version = "1.4.0" }).ConfigureAwait(false))!.Version);
            AssertEqual("1.4.0", (await c.Releases.ListObjectiveVersionsAsync(objective.Id).ConfigureAwait(false))!.Single().Version);
            await c.Releases.RevokeObjectiveVersionAsync(objective.Id, "1.4.0").ConfigureAwait(false);
            AssertEqual(0, (await c.Releases.ListObjectiveVersionsAsync(objective.Id).ConfigureAwait(false))!.Count);
            AssertEqual("1.4.1", (await c.Releases.ApproveObjectiveVersionAsync(objective.Id, new ObjectiveVersionRequest { Version = "v1.4.1" }).ConfigureAwait(false))!.Version);
            await c.Releases.RevokeObjectiveVersionAsync(objective.Id, "v1.4.1").ConfigureAwait(false);
            AssertEqual(0, (await c.Releases.ListObjectiveVersionsAsync(objective.Id).ConfigureAwait(false))!.Count, "a version is taken back as it was approved, with or without its v");
        }

        private static async Task ReleasesAsync(ArmadaClient c, E2EServerFixture fx)
        {
            ReleaseStartRequest none = new ReleaseStartRequest { VesselId = "vsl_none" };
            await UnknownAsync(() => c.Releases.PreviewAsync(none)).ConfigureAwait(false);
            await UnknownAsync(() => c.Releases.StartAsync(none)).ConfigureAwait(false);
            using ArmadaClient bearer = new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = fx.AdminToken });
            ArmadaApiException refused = await ClientContract.ExpectErrorAsync(() => bearer.Releases.StartAsync(none), "a token starts no release", 403, 403).ConfigureAwait(false);
            AssertEqual(ActRefusal.PersonOnly, refused.Code);
            await UnknownAsync(() => c.Releases.GetRunAsync("rel_none")).ConfigureAwait(false);
            await UnknownAsync(() => c.Releases.ProposeVersionAsync("rel_none", new ReleaseVersionProposalRequest { Version = "1.0.0", Reason = "contract" })).ConfigureAwait(false);
            await UnknownAsync(() => c.Releases.RetryAsync("rel_none")).ConfigureAwait(false);
            await UnknownAsync(() => c.Releases.CancelAsync("rel_none")).ConfigureAwait(false);
            await UnknownAsync(() => c.Releases.WithdrawAsync("rel_none", new ReleaseWithdrawRequest { Reason = "contract" })).ConfigureAwait(false);
            await UnknownAsync(() => c.Releases.GetAuditAsync("rel_none")).ConfigureAwait(false);
            await UnknownAsync(() => c.Releases.GetWorkflowAsync("rel_none")).ConfigureAwait(false);
            await UnknownAsync(() => c.Releases.StartWorkflowAsync("rel_none")).ConfigureAwait(false);
            AssertNotNull(await c.ReleaseApprovals.EnumerateAsync().ConfigureAwait(false));
            await UnknownAsync(() => c.ReleaseApprovals.GetAsync("rap_none")).ConfigureAwait(false);
            await UnknownAsync(() => c.ReleaseApprovals.ApproveAsync("rap_none")).ConfigureAwait(false);
            await UnknownAsync(() => c.ReleaseApprovals.RejectAsync("rap_none")).ConfigureAwait(false);
        }

        private static async Task FollowUpAsync(ArmadaClient c, E2EServerFixture fx)
        {
            Fleet fleet = (await c.Fleets.CreateAsync(new Fleet { Name = "contract-deps-" + ClientContract.Suffix() }).ConfigureAwait(false))!;
            AssertNotNull(await c.Fleets.ScanDependenciesAsync(fleet.Id).ConfigureAwait(false));
            AssertEqual(0, (await c.Fleets.ListDependenciesAsync(fleet.Id).ConfigureAwait(false))!.Objects.Count);
            AssertEqual(0, (await c.Releases.ListPropagationsAsync("rel_none").ConfigureAwait(false))!.Objects.Count);
            await UnknownAsync(() => c.Releases.GetPropagationAsync("pgn_none")).ConfigureAwait(false);
            await UnknownAsync(() => c.Releases.SettlePropagationAsync("pgn_none")).ConfigureAwait(false);
            await UnknownAsync(() => c.Releases.OpenDependentUpdatesAsync(new PropagationOpenRequest { ReleaseId = "rel_none" })).ConfigureAwait(false);
            AssertEqual(0, (await c.Releases.ListOutwardPostsAsync("rel_none").ConfigureAwait(false))!.Objects.Count);
            await UnknownAsync(() => c.Releases.GetOutwardPostAsync("owp_none")).ConfigureAwait(false);
            await ClientContract.ExpectErrorAsync(() => c.Releases.PostOutwardAsync(new OutwardPostRequest { Kind = OutwardPostKindEnum.IssueComment, VesselId = "vsl_none", Target = "1", Text = "contract" }), "an unknown vessel", 400, 404).ConfigureAwait(false);
            AssertNotNull(await c.Harbors.ListToolchainsAsync().ConfigureAwait(false));
            AssertNotNull(await c.Harbors.ProbeToolchainsAsync().ConfigureAwait(false));
            await UnknownAsync(() => c.Vessels.GetRemoteProtectionAsync("vsl_none")).ConfigureAwait(false);
        }

        private static async Task<Vessel> VesselAsync(ArmadaClient c)
        {
            return (await c.Vessels.CreateAsync(new Vessel { Name = "contract-publish-" + ClientContract.Suffix(), RepoUrl = Path.Combine(TestTemp.NewDirectory("contract-repo"), "none.git") }).ConfigureAwait(false))!;
        }

        private static Task UnknownAsync(Func<Task> call)
        {
            return ClientContract.ExpectErrorAsync(call, "unknown", 404, 404);
        }
    }
}
