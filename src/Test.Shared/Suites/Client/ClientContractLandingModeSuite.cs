namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Hosting;
    using Armada.Runtimes.Mcp;
    using Armada.Core.Security;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>Live contracts for configuration-only landing changes and their previews.</summary>
    public sealed class ClientContractLandingModeSuite : IArmadaTestSuite
    {
        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            const string suite = "Client.Contract.LandingMode";
            return new TestSuiteDescriptor(suite, "Landing mode updates", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(suite, "updates_and_scope", "Set, inherit, preserve fields, reject invalid modes and scope callers", RunAsync)
            });
        }

        private static async Task CheckParkedUpdatesAsync(E2EServerFixture fx, DatabaseDriver db, LoggingModule logging,
            E2ETenantUser owner, ArmadaClient client, Vessel vessel, Voyage voyage, CancellationToken token)
        {
            using McpToolClient mcp = new McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", null,
                new Dictionary<string, string> { ["Authorization"] = "Bearer " + owner.BearerToken });
            await mcp.InitializeAsync().ConfigureAwait(false);
            foreach (string source in new[] { "voyage-route", "vessel-route", "full-vessel", "mcp", "server" })
            foreach (LandingModeEnum mode in new[] { LandingModeEnum.MergeAndPush, LandingModeEnum.MergeQueue })
            {
                await client.Voyages.SetLandingModeAsync(voyage.Id, null, token).ConfigureAwait(false);
                await client.Vessels.SetLandingModeAsync(vessel.Id, source == "server" ? null : LandingModeEnum.None, token).ConfigureAwait(false);
                ArmadaSettings settings = new ArmadaSettings { LandingMode = LandingModeEnum.None };
                Mission parked = await db.Missions.CreateAsync(new Mission("parked " + source + mode)
                {
                    TenantId = owner.TenantId, UserId = owner.UserId, VesselId = vessel.Id, VoyageId = voyage.Id,
                    Status = MissionStatusEnum.WorkProduced, BranchName = "feature/parked", LastUpdateUtc = DateTime.UtcNow.AddMinutes(-10)
                }, token).ConfigureAwait(false);
                await db.Events.CreateAsync(StageCheckEvents.Build(parked, new Captain(),
                    new StageCheckResult { Status = StageCheckStatusEnum.Passed }), token).ConfigureAwait(false);
                await ParkedWork.RecordAsync(db, parked.Id, LandingModeEnum.None, token).ConfigureAwait(false);
                if (source == "voyage-route") await client.Voyages.SetLandingModeAsync(voyage.Id, mode, token).ConfigureAwait(false);
                else if (source == "vessel-route") await client.Vessels.SetLandingModeAsync(vessel.Id, mode, token).ConfigureAwait(false);
                else if (source == "full-vessel")
                {
                    Vessel full = (await client.Vessels.GetAsync(vessel.Id, token).ConfigureAwait(false))!;
                    full.LandingMode = mode;
                    await client.Vessels.UpdateAsync(vessel.Id, full, token).ConfigureAwait(false);
                }
                else if (source == "mcp")
                {
                    Armada.Runtimes.Mcp.McpToolCallResult result = await mcp.CallToolResultAsync("update_vessel", JsonHelper.Serialize(new { vesselId = vessel.Id, landingMode = mode.ToString() })).ConfigureAwait(false);
                    AssertFalse(result.IsError, result.Text);
                }
                else settings.LandingMode = mode;
                AssertEqual(mode, EffectiveLanding.Configured(await db.Voyages.ReadAsync(voyage.Id, token).ConfigureAwait(false),
                    await db.Vessels.ReadAsync(vessel.Id, token).ConfigureAwait(false), settings), source + " changed the effective mode");
                int landingRuns = 0;
                TestLandingHost host = new TestLandingHost { ResumeLanding = (id, ct) => { landingRuns++; return Task.FromResult(true); } };
                for (int pass = 0; pass < 2; pass++)
                {
                    StubGitService git = new StubGitService();
                    DockService docks = new DockService(logging, db, settings, git);
                    CaptainService captains = new CaptainService(logging, db, settings, git, docks);
                    MissionService missions = new MissionService(logging, db, settings, docks, captains);
                    AdmiralService admiral = new AdmiralService(logging, db, settings, captains, missions,
                        new VoyageService(logging, db), docks, hosts: new AdmiralHosts { Landing = host });
                    await admiral.Recovery.FlagMissingLandingHandoffsAsync(DateTime.UtcNow.AddMinutes(10), token).ConfigureAwait(false);
                    AssertEqual(MissionStatusEnum.WorkProduced, (await db.Missions.ReadAsync(parked.Id, token).ConfigureAwait(false))!.Status, source);
                    AssertEqual(0, landingRuns, source + " never invokes landing");
                    AssertEqual(0, (await db.MergeEntries.EnumerateAsync(new EnumerationQuery { MissionId = parked.Id }, token).ConfigureAwait(false)).Objects.Count, source + " never queues");
                }
            }
        }

        private async Task RunAsync(CancellationToken token)
        {
            E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            using DatabaseDriver db = DatabaseDriverFactory.Create(new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(fx.TempDir, "armada.db") }, logging);
            await db.InitializeAsync().ConfigureAwait(false);
            db.Secrets = new SecretProtector(new MasterKeyProvider(null, "landing-mode-test", Path.Combine(fx.TempDir, "landing-mode-test.key")));
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "landing-owner").ConfigureAwait(false);
            E2ETenantUser foreign = await E2ETenantUser.CreateAsync(fx.AuthClient, "landing-foreign").ConfigureAwait(false);
            E2ETenantUser member = await E2ETenantUser.CreateAsync(fx.AuthClient, "landing-member", false, owner.TenantId).ConfigureAwait(false);
            using HttpClient ownerHttp = owner.CreateClient(fx.BaseUrl);
            using HttpClient foreignHttp = foreign.CreateClient(fx.BaseUrl);
            using HttpClient memberHttp = member.CreateClient(fx.BaseUrl);
            using ArmadaClient client = new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = owner.BearerToken });
            Vessel vessel = await db.Vessels.CreateAsync(new Vessel("landing-update", "https://example.invalid/repo.git")
            {
                TenantId = owner.TenantId, UserId = owner.UserId, LandingMode = LandingModeEnum.None,
                DefaultBranch = "feature/base", ProjectContext = "keep context", StyleGuide = "keep style", ModelContext = "keep model",
                WorkingDirectory = "/configured/checkout", LocalPath = "/configured/repository",
                GitHubTokenOverride = "test-secret-preserved", TestCommand = "test command", LintCommand = "lint command", AuditCommand = "audit command",
                ProtectedBranchPatterns = new List<string> { "main" }, RequirePullRequestForProtectedBranches = true,
                DefinitionOfDoneBuildCommand = "build command", DefinitionOfDoneTestCommand = "verify command"
            }, token).ConfigureAwait(false);
            Voyage voyage = await db.Voyages.CreateAsync(new Voyage("landing override") { TenantId = owner.TenantId, UserId = owner.UserId, LandingMode = LandingModeEnum.None }, token).ConfigureAwait(false);
            Mission mission = await db.Missions.CreateAsync(new Mission("finished work") { TenantId = owner.TenantId, UserId = owner.UserId, VesselId = vessel.Id, VoyageId = voyage.Id, Status = MissionStatusEnum.WorkProduced, BranchName = "feature/work" }, token).ConfigureAwait(false);
            await db.DispatchTerms.ApplyToMissionAsync(mission.Id, new DispatchTerms { LandingHeld = true }, token).ConfigureAwait(false);
            LandingPreviewResult before = (await client.Missions.GetLandingPreviewAsync(mission.Id, token).ConfigureAwait(false))!;
            AssertTrue(before.ManualLandingOnly);
            AssertEqual("Voyage", before.EffectiveLandingModeSource);
            AssertEqual(voyage.Id, before.VoyageId);

            LandingModeChangeRequest saved = (await client.Voyages.SetLandingModeAsync(voyage.Id, LandingModeEnum.PullRequest, token).ConfigureAwait(false))!;
            AssertEqual(LandingModeEnum.PullRequest, saved.LandingMode);
            LandingPreviewResult after = (await client.Missions.GetLandingPreviewAsync(mission.Id, token).ConfigureAwait(false))!;
            AssertFalse(after.ManualLandingOnly);
            AssertFalse(after.Issues.Any(i => i.Code == "manual_landing_only"));
            AssertTrue(after.Issues.Any(i => i.Code == "landing_held"));
            Mission unchanged = (await db.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false))!;
            AssertEqual(MissionStatusEnum.WorkProduced, unchanged.Status, "saving does not land finished work");
            AssertTrue(EffectiveLanding.IsHeld(unchanged), "saving never releases the hold");
            AssertNull(unchanged.LandingReleasedUtc);
            AssertNull(unchanged.PrUrl);
            AssertFalse((await db.MergeEntries.EnumerateAsync(token).ConfigureAwait(false)).Any(e => e.MissionId == mission.Id));

            await client.Voyages.SetLandingModeAsync(voyage.Id, null, token).ConfigureAwait(false);
            AssertNull((await db.Voyages.ReadAsync(voyage.Id, token).ConfigureAwait(false))!.LandingMode);
            after = (await client.Missions.GetLandingPreviewAsync(mission.Id, token).ConfigureAwait(false))!;
            AssertEqual("Vessel", after.EffectiveLandingModeSource);
            AssertEqual(voyage.Id, after.VoyageId, "inheriting voyage still identified");
            AssertTrue(after.ManualLandingOnly);

            Vessel original = (await db.Vessels.ReadAsync(vessel.Id, token).ConfigureAwait(false))!;
            await client.Vessels.SetLandingModeAsync(vessel.Id, LandingModeEnum.MergeAndPush, token).ConfigureAwait(false);
            Vessel updated = (await db.Vessels.ReadAsync(vessel.Id, token).ConfigureAwait(false))!;
            AssertEqual(LandingModeEnum.MergeAndPush, updated.LandingMode);
            AssertNotNull(original.GitHubTokenSecretId);
            AssertEqual(original.GitHubTokenSecretId, updated.GitHubTokenSecretId, "secret reference remains stored");
            AssertEqual("test-secret-preserved", await EntitySecrets.ReadTokenAsync(db, updated, token).ConfigureAwait(false), "secret value survives the narrow update");
            original.LandingMode = updated.LandingMode;
            original.LastUpdateUtc = updated.LastUpdateUtc;
            AssertEqual(JsonHelper.Serialize(original), JsonHelper.Serialize(updated), "all other vessel fields survive");
            await client.Vessels.SetLandingModeAsync(vessel.Id, null, token).ConfigureAwait(false);
            AssertNull((await db.Vessels.ReadAsync(vessel.Id, token).ConfigureAwait(false))!.LandingMode);

            foreach (string path in new[] { "/api/v1/voyages/" + voyage.Id + "/landing-mode", "/api/v1/vessels/" + vessel.Id + "/landing-mode" })
            {
                foreach (string body in new[] { "{\"LandingMode\":\"Unknown\"}", "{\"LandingMode\":999}", "{}", "null", "" })
                {
                    using HttpResponseMessage invalid = await ownerHttp.PutAsync(path, new StringContent(body, Encoding.UTF8, "application/json"), token).ConfigureAwait(false);
                    AssertEqual(HttpStatusCode.BadRequest, invalid.StatusCode, body);
                }
                using HttpResponseMessage tenantDenied = await foreignHttp.PutAsync(path, JsonHelper.ToJsonContent(new { LandingMode = "None" }), token).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.NotFound, tenantDenied.StatusCode, "other tenant");
                using HttpResponseMessage userDenied = await memberHttp.PutAsync(path, JsonHelper.ToJsonContent(new { LandingMode = "None" }), token).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.Forbidden, userDenied.StatusCode, "another user without management permission");
                using HttpResponseMessage unauthenticated = await fx.UnauthClient.PutAsync(path, JsonHelper.ToJsonContent(new { LandingMode = "None" }), token).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.Unauthorized, unauthenticated.StatusCode);
            }
            await CheckParkedUpdatesAsync(fx, db, logging, owner, client, vessel, voyage, token).ConfigureAwait(false);
            Mission stillHeld = (await db.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false))!;
            AssertEqual(MissionStatusEnum.WorkProduced, stillHeld.Status, "recovery passes preserve held work");
            AssertTrue(EffectiveLanding.IsHeld(stillHeld));
            AssertNull(stillHeld.LandingReleasedUtc);
            vessel.WorkingDirectory = null;
            await db.Vessels.UpdateAsync(vessel, token).ConfigureAwait(false);
            foreach (string path in new[] { "/api/v1/voyages/" + voyage.Id + "/landing-mode", "/api/v1/vessels/" + vessel.Id + "/landing-mode" })
            {
                using HttpResponseMessage invalid = await ownerHttp.PutAsync(path, JsonHelper.ToJsonContent(new { LandingMode = "LocalMerge" }), token).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.BadRequest, invalid.StatusCode, "LocalMerge needs configured paths");
            }
        }
    }
}
