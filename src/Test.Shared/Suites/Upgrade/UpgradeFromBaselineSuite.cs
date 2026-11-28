namespace Test.Shared.Suites.Upgrade
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Upgrade test (V1 readiness W3.1). Starts an older Armada (the baseline, by default v0.9.0) out of process against
    /// a throwaway database on the configured provider, seeds representative data through its REST API (fleets,
    /// vessels, a captain, missions in every status, voyages, merge queue entries, personas and pipelines with edits,
    /// prompt template overrides, signals, a backlog objective, a second tenant with a user and credential; events and
    /// request history accrue on their own), stops it, then lets the current build take over the same database: the
    /// pre-migration backup check runs and migrations apply, every seeded record is verified in the database, and the
    /// current Admiral is started on it to verify the data through its API, that edited templates, personas, and
    /// pipelines were preserved, and that built-in upgrades (new templates, persona memory recall, the FullPipeline
    /// Recorder stage, fleet action built-ins) were applied. For a 1.6.0 upgrade it also seeds Mux captains with a config
    /// directory option (migration 145 binds them to runtime logins), a voyage with JSON captain assignments (migration
    /// 149 backfills the rows), a persona with captain priorities, and a usage snapshot without a login (migration 150).
    /// Requires ARMADA_UPGRADE_BASELINE_HOST (see scripts/common/run-upgrade-test.sh); skipped otherwise. Cases share
    /// state and run in order.
    /// </summary>
    public sealed class UpgradeFromBaselineSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Upgrade.FromBaseline";

        // Statuses every supported baseline can reach by manual transitions. Statuses added later (for example Blocked and
        // Verifying in v1.3.0) cannot exist in a baseline database, so they are not seeded.
        private static readonly MissionStatusEnum[] _AllStatuses = new[]
        {
            MissionStatusEnum.Pending, MissionStatusEnum.Assigned, MissionStatusEnum.InProgress, MissionStatusEnum.WorkProduced,
            MissionStatusEnum.PullRequestOpen, MissionStatusEnum.Testing, MissionStatusEnum.Review, MissionStatusEnum.Complete,
            MissionStatusEnum.Failed, MissionStatusEnum.LandingFailed, MissionStatusEnum.Cancelled
        };

        private readonly UpgradeSeedManifest _Seed = new UpgradeSeedManifest();
        private string _WorkDir = "";
        private IsolatedTestDatabase? _Database;
        private BaselineArmadaProcess? _Baseline;
        private InProcessArmadaServer? _Current;
        private MigrationBackupResult? _BackupResult;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the upgrade suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            cases.Add(Case("baseline_starts", "Baseline Admiral starts on a throwaway database", BaselineStartsAsync));
            cases.Add(Case("baseline_seeded", "Representative data is seeded through the baseline API", SeedAsync));
            cases.Add(Case("baseline_stopped", "Baseline Admiral stops cleanly", BaselineStopsAsync));
            cases.Add(Case("current_backs_up_and_migrates", "Current build backs up (SQLite) or warns (server providers), then migrates to the latest schema", MigrateAsync));
            cases.Add(Case("data_preserved_in_database", "Every seeded record is intact after migration", VerifyDatabaseAsync));
            cases.Add(Case("current_admiral_serves_upgraded_data", "Current Admiral starts on the upgraded database and serves the data", VerifyCurrentServerAsync));
            cases.Add(Case("edits_preserved_and_builtins_upgraded", "Edited templates, personas, and pipelines are preserved and built-in upgrades are applied", VerifyTemplatesAndBuiltInsAsync));
            cases.Add(Case("cleanup", "Stop the current Admiral and drop the throwaway database", CleanupAsync));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Upgrade From Baseline (" + BaselineLabel() + ")",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static string? HostPath()
        {
            string? path = Environment.GetEnvironmentVariable(BaselineArmadaProcess.HostPathEnvVar);
            return String.IsNullOrWhiteSpace(path) ? null : path;
        }

        private static string BaselineLabel()
        {
            string? label = Environment.GetEnvironmentVariable(BaselineArmadaProcess.BaselineRefEnvVar);
            return String.IsNullOrWhiteSpace(label) ? "baseline" : label!;
        }

        private static LoggingModule QuietLogging()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        private async Task BaselineStartsAsync(CancellationToken ct)
        {
            _WorkDir = TestTemp.NewDirectory("upgrade");
            string dataDir = Path.Combine(_WorkDir, "data");
            Directory.CreateDirectory(dataDir);
            _Database = await IsolatedTestDatabase.CreateAsync("upgrade", dataDir, ct).ConfigureAwait(false);
            _Baseline = await BaselineArmadaProcess.StartAsync(HostPath()!, _WorkDir, _Database.Settings).ConfigureAwait(false);

            UpgradeHealthResponse health = await GetAsync<UpgradeHealthResponse>(_Baseline.Client, "/api/v1/status/health").ConfigureAwait(false);
            AssertNotNull(health.Version, "baseline reports a version");
            _Seed.BaselineVersion = health.Version!;
        }

        private async Task SeedAsync(CancellationToken ct)
        {
            HttpClient api = RequireBaseline().Client;

            // Fleet (edited), vessels.
            Fleet fleet = await SendAsync<Fleet>(api, HttpMethod.Post, "/api/v1/fleets", new { Name = "upgrade-fleet", Description = "seeded on the baseline" }).ConfigureAwait(false);
            _Seed.FleetId = fleet.Id;
            _Seed.FleetName = "upgrade-fleet";
            _Seed.FleetDescription = "edited on the baseline";
            await SendAsync<Fleet>(api, HttpMethod.Put, "/api/v1/fleets/" + fleet.Id, new { Name = _Seed.FleetName, Description = _Seed.FleetDescription }).ConfigureAwait(false);

            _Seed.VesselName = "upgrade-vessel";
            _Seed.VesselRepoUrl = "https://example.invalid/armada-upgrade.git";
            _Seed.VesselProjectContext = "Upgrade test project context.";

            // v1.3.0 replaced AllowConcurrentMissions with numeric limits and refuses the old flag, so a v1.3+ baseline gets
            // the limits the v1.2 flag migrates to (serial 1/1, concurrent 0/0) and the same assertions hold.
            bool numericLimits = Version.TryParse(_Seed.BaselineVersion.Split('-')[0], out Version? baselineVersion) && baselineVersion >= new Version(1, 3);
            object vesselBody = numericLimits
                ? new { Name = _Seed.VesselName, RepoUrl = _Seed.VesselRepoUrl, FleetId = fleet.Id, DefaultBranch = "main", ProjectContext = _Seed.VesselProjectContext, StyleGuide = "Upgrade test style guide.", MaxParallelVoyages = 1, MaxParallelMissionsPerVoyage = 1 }
                : (object)new { Name = _Seed.VesselName, RepoUrl = _Seed.VesselRepoUrl, FleetId = fleet.Id, DefaultBranch = "main", ProjectContext = _Seed.VesselProjectContext, StyleGuide = "Upgrade test style guide." };
            Vessel vessel = await SendAsync<Vessel>(api, HttpMethod.Post, "/api/v1/vessels", vesselBody).ConfigureAwait(false);
            _Seed.VesselId = vessel.Id;
            object looseBody = numericLimits
                ? new { Name = "upgrade-loose-vessel", RepoUrl = "https://example.invalid/loose.git", DefaultBranch = "main", MaxParallelVoyages = 0, MaxParallelMissionsPerVoyage = 0 }
                : (object)new { Name = "upgrade-loose-vessel", RepoUrl = "https://example.invalid/loose.git", DefaultBranch = "main", AllowConcurrentMissions = true };
            Vessel loose = await SendAsync<Vessel>(api, HttpMethod.Post, "/api/v1/vessels", looseBody).ConfigureAwait(false);
            _Seed.LooseVesselId = loose.Id;

            // One mission per status, reached through the baseline's status transitions.
            foreach (MissionStatusEnum status in _AllStatuses)
            {
                string title = "upgrade-mission-" + status;
                UpgradeMissionCreateResponse created = await SendAsync<UpgradeMissionCreateResponse>(api, HttpMethod.Post, "/api/v1/missions", new
                {
                    Title = title,
                    Description = "Mission seeded on the baseline in status " + status + ".",
                    VesselId = vessel.Id
                }).ConfigureAwait(false);
                string missionId = created.MissionId ?? throw new AssertionException("mission create returned no id");
                foreach (MissionStatusEnum step in PathTo(status))
                {
                    // Newer baselines (v1.1+) refuse manual transitions while an agent or its handoff owns the mission (409).
                    // Stop there and verify the status the baseline actually holds instead of a status it never allowed.
                    using StringContent body = new StringContent(System.Text.Json.JsonSerializer.Serialize(new { Status = step.ToString() }), System.Text.Encoding.UTF8, "application/json");
                    using HttpResponseMessage response = await api.PutAsync("/api/v1/missions/" + missionId + "/status", body).ConfigureAwait(false);
                    if (response.StatusCode == HttpStatusCode.Conflict) break;
                    if (!response.IsSuccessStatusCode)
                        throw new AssertionException("PUT /api/v1/missions/" + missionId + "/status returned " + (int)response.StatusCode + ": " + Truncate(await response.Content.ReadAsStringAsync().ConfigureAwait(false)));
                }

                Mission readBack = await GetAsync<Mission>(api, "/api/v1/missions/" + missionId).ConfigureAwait(false);
                if (readBack.Status != status) _Seed.UnreachableStatuses.Add(status);
                _Seed.MissionStatuses[missionId] = readBack.Status;
                _Seed.MissionTitles[missionId] = title;
            }

            // Voyages: one dispatched with missions, one bare.
            Voyage voyage = await SendAsync<Voyage>(api, HttpMethod.Post, "/api/v1/voyages", new
            {
                Title = "upgrade-voyage",
                Description = "Voyage seeded on the baseline.",
                VesselId = vessel.Id,
                Missions = new[]
                {
                    new { Title = "upgrade-voyage-mission-1", Description = "First voyage mission." },
                    new { Title = "upgrade-voyage-mission-2", Description = "Second voyage mission." }
                }
            }).ConfigureAwait(false);
            _Seed.VoyageId = voyage.Id;
            EnumerationResult<Mission> voyageMissions = await SendAsync<EnumerationResult<Mission>>(api, HttpMethod.Post, "/api/v1/missions/enumerate", new { VoyageId = voyage.Id, PageSize = 100 }).ConfigureAwait(false);
            _Seed.VoyageMissionIds = voyageMissions.Objects.Where(m => m.VoyageId == voyage.Id).Select(m => m.Id).ToList();
            AssertEqual(2, _Seed.VoyageMissionIds.Count, "voyage dispatched two missions");
            foreach (Mission m in voyageMissions.Objects.Where(m => m.VoyageId == voyage.Id))
            {
                _Seed.MissionStatuses[m.Id] = m.Status;
                _Seed.MissionTitles[m.Id] = m.Title;
            }

            Voyage bare = await SendAsync<Voyage>(api, HttpMethod.Post, "/api/v1/voyages", new { Title = "upgrade-bare-voyage", Description = "No missions." }).ConfigureAwait(false);
            _Seed.BareVoyageId = bare.Id;

            // Missions in every text-marker state migration 133 backfills: an escalation heading, a completed fan-out, and an
            // Architect's slices with the handoff marker (plus a Judge that carries the marker but is not a slice).
            string[][] markerMissions = new string[][]
            {
                new string[] { "escalated", "Do the work.\n\n## Escalated to opus\nqwen could not finish this mission." },
                new string[] { "architect", "Plan the work.\n<!-- armada:fanout-complete -->" },
                new string[] { "slice0", "<!-- ARMADA:ARCHITECT-HANDOFF -->\nFirst slice" },
                new string[] { "slice1", "<!-- ARMADA:ARCHITECT-HANDOFF -->\nSecond slice" },
                new string[] { "slice2", "<!-- ARMADA:ARCHITECT-HANDOFF -->\nThird slice" },
                new string[] { "judge", "<!-- ARMADA:ARCHITECT-HANDOFF -->\nReview the first slice" }
            };
            foreach (string[] marker in markerMissions)
            {
                UpgradeMissionCreateResponse markerCreated = await SendAsync<UpgradeMissionCreateResponse>(api, HttpMethod.Post, "/api/v1/missions", new
                {
                    Title = "upgrade-marker-" + marker[0],
                    Description = marker[1],
                    VesselId = loose.Id
                }).ConfigureAwait(false);
                _Seed.MarkerMissionIds[marker[0]] = markerCreated.MissionId ?? throw new AssertionException("mission create returned no id");
            }

            // Merge queue: one queued entry, one cancelled.
            // Prefer the natural statuses; a baseline that refused those transitions still gets two distinct entries.
            List<string> anyMissions = _Seed.MissionStatuses.Keys.ToList();
            string workProduced = _Seed.MissionStatuses.FirstOrDefault(kvp => kvp.Value == MissionStatusEnum.WorkProduced).Key ?? anyMissions[0];
            string landingFailed = _Seed.MissionStatuses.FirstOrDefault(kvp => kvp.Value == MissionStatusEnum.LandingFailed).Key ?? anyMissions.First(id => id != workProduced);
            MergeEntry queued = await SendAsync<MergeEntry>(api, HttpMethod.Post, "/api/v1/merge-queue", new { MissionId = workProduced, VesselId = vessel.Id, BranchName = "armada/upgrade-queued", TargetBranch = "main" }).ConfigureAwait(false);
            MergeEntry cancelled = await SendAsync<MergeEntry>(api, HttpMethod.Post, "/api/v1/merge-queue", new { MissionId = landingFailed, VesselId = vessel.Id, BranchName = "armada/upgrade-cancelled", TargetBranch = "main" }).ConfigureAwait(false);
            HttpResponseMessage cancel = await api.DeleteAsync("/api/v1/merge-queue/" + cancelled.Id).ConfigureAwait(false);
            AssertTrue(cancel.IsSuccessStatusCode, "cancel merge entry on the baseline");
            foreach (string entryId in new[] { queued.Id, cancelled.Id })
            {
                MergeEntry entry = await GetAsync<MergeEntry>(api, "/api/v1/merge-queue/" + entryId).ConfigureAwait(false);
                _Seed.MergeEntryStatuses[entryId] = entry.Status.ToString();
            }

            // Personas and pipelines, with edits to custom and built-in records.
            _Seed.CustomPersonaName = "UpgradeReviewer";
            await SendAsync<Persona>(api, HttpMethod.Post, "/api/v1/personas", new { Name = _Seed.CustomPersonaName, Description = "Custom persona seeded on the baseline.", PromptTemplateName = "persona.judge" }).ConfigureAwait(false);
            _Seed.CustomPersonaDescription = "Custom persona edited on the baseline.";
            await SendAsync<Persona>(api, HttpMethod.Put, "/api/v1/personas/" + _Seed.CustomPersonaName, new { Description = _Seed.CustomPersonaDescription }).ConfigureAwait(false);
            _Seed.EditedBuiltInPersonaName = "Architect";
            _Seed.EditedBuiltInPersonaDescription = "Architect description edited on the baseline.";
            await SendAsync<Persona>(api, HttpMethod.Put, "/api/v1/personas/" + _Seed.EditedBuiltInPersonaName, new { Description = _Seed.EditedBuiltInPersonaDescription }).ConfigureAwait(false);

            _Seed.CustomPipelineName = "UpgradePipeline";
            await SendAsync<Pipeline>(api, HttpMethod.Post, "/api/v1/pipelines", new
            {
                Name = _Seed.CustomPipelineName,
                Description = "Custom pipeline seeded on the baseline.",
                Stages = new[] { new { Order = 1, PersonaName = "Worker" } }
            }).ConfigureAwait(false);
            _Seed.CustomPipelineDescription = "Custom pipeline edited on the baseline.";
            _Seed.CustomPipelineStagePersonas = new List<string> { "Worker", _Seed.CustomPersonaName };
            await SendAsync<Pipeline>(api, HttpMethod.Put, "/api/v1/pipelines/" + _Seed.CustomPipelineName, new
            {
                Name = _Seed.CustomPipelineName,
                Description = _Seed.CustomPipelineDescription,
                Stages = new object[]
                {
                    new { Order = 1, PersonaName = "Worker", RequiresReview = true },
                    new { Order = 2, PersonaName = _Seed.CustomPersonaName }
                }
            }).ConfigureAwait(false);
            _Seed.EditedBuiltInPipelineName = "Reviewed";
            _Seed.EditedBuiltInPipelineDescription = "Reviewed pipeline description edited on the baseline.";
            Pipeline reviewed = await GetAsync<Pipeline>(api, "/api/v1/pipelines/" + _Seed.EditedBuiltInPipelineName).ConfigureAwait(false);
            await SendAsync<Pipeline>(api, HttpMethod.Put, "/api/v1/pipelines/" + _Seed.EditedBuiltInPipelineName, new
            {
                Name = reviewed.Name,
                Description = _Seed.EditedBuiltInPipelineDescription,
                Stages = reviewed.Stages.Select(s => new { s.Order, s.PersonaName, s.IsOptional, s.Description, s.RequiresReview, ReviewDenyAction = s.ReviewDenyAction.ToString() }).ToArray()
            }).ConfigureAwait(false);

            // Prompt templates: override a built-in instruction template and a built-in persona template, add a custom one.
            EnumerationResult<PromptTemplate> templates = await GetAsync<EnumerationResult<PromptTemplate>>(api, "/api/v1/prompt-templates?pageSize=1000").ConfigureAwait(false);
            _Seed.BaselineTemplateNames = templates.Objects.Select(t => t.Name).OrderBy(n => n, StringComparer.Ordinal).ToList();
            AssertTrue(_Seed.BaselineTemplateNames.Contains("mission.rules"), "baseline ships mission.rules");
            AssertTrue(_Seed.BaselineTemplateNames.Contains("persona.architect"), "baseline ships persona.architect");
            AssertTrue(_Seed.BaselineTemplateNames.Contains("persona.worker"), "baseline ships persona.worker");

            _Seed.OverriddenTemplateName = "mission.rules";
            _Seed.OverriddenTemplateContent = "## Rules (operator override from the baseline)\n- Keep changes small.\n- Never push to main.\n";
            await SendAsync<PromptTemplate>(api, HttpMethod.Put, "/api/v1/prompt-templates/" + _Seed.OverriddenTemplateName, new { Content = _Seed.OverriddenTemplateContent }).ConfigureAwait(false);
            _Seed.OverriddenPersonaTemplateName = "persona.architect";
            _Seed.OverriddenPersonaTemplateContent = "You are the architect (operator override from the baseline). Plan in small, independent missions.\n";
            await SendAsync<PromptTemplate>(api, HttpMethod.Put, "/api/v1/prompt-templates/" + _Seed.OverriddenPersonaTemplateName, new { Content = _Seed.OverriddenPersonaTemplateContent }).ConfigureAwait(false);
            _Seed.UntouchedPersonaTemplateName = "persona.worker";
            _Seed.CustomTemplateName = "upgrade.custom_notes";
            _Seed.CustomTemplateContent = "Custom template created on the baseline: {{MissionTitle}}";
            await SendAsync<PromptTemplate>(api, HttpMethod.Post, "/api/v1/prompt-templates", new { Name = _Seed.CustomTemplateName, Content = _Seed.CustomTemplateContent, Description = "Upgrade test custom template", Category = "custom" }).ConfigureAwait(false);

            // Captain last, so nothing could be assigned while seeding; signals to it.
            Captain captain = await SendAsync<Captain>(api, HttpMethod.Post, "/api/v1/captains", new { Name = "upgrade-captain", Runtime = "ClaudeCode" }).ConfigureAwait(false);
            _Seed.CaptainId = captain.Id;
            Persona preferred = await SendAsync<Persona>(api, HttpMethod.Put, "/api/v1/personas/" + _Seed.CustomPersonaName,
                new { DefaultCaptainId = captain.Id }).ConfigureAwait(false);
            _Seed.CustomPersonaDefaultCaptainId = preferred.DefaultCaptainId;
            Signal nudge = await SendAsync<Signal>(api, HttpMethod.Post, "/api/v1/signals", new { Type = "Nudge", Payload = "upgrade nudge", ToCaptainId = captain.Id }).ConfigureAwait(false);
            Signal mail = await SendAsync<Signal>(api, HttpMethod.Post, "/api/v1/signals", new { Type = "Mail", Payload = "upgrade mail" }).ConfigureAwait(false);
            _Seed.SignalIds = new List<string> { nudge.Id, mail.Id };

            // 1.6.0 upgrade inputs (MULTIPLE_HARNESS_LOGINS_PLAN.md ML-13.3, gate A9), seeded on a v1.5+ baseline, which has
            // persona priorities and voyage captain assignments.
            _Seed.SeedsLoginUpgradeInputs = baselineVersion != null && baselineVersion >= new Version(1, 5);
            if (_Seed.SeedsLoginUpgradeInputs) await SeedLoginUpgradeInputsAsync(api, captain).ConfigureAwait(false);

            // Backlog objective.
            _Seed.ObjectiveTitle = "Upgrade backlog objective";
            Objective objective = await SendAsync<Objective>(api, HttpMethod.Post, "/api/v1/objectives", new { Title = _Seed.ObjectiveTitle, Description = "Seeded on the baseline." }).ConfigureAwait(false);
            _Seed.ObjectiveId = objective.Id;

            // Second tenant with a tenant admin, a credential, and a fleet created with that credential.
            TenantMetadata tenant = await SendAsync<TenantMetadata>(api, HttpMethod.Post, "/api/v1/tenants", new { Name = "upgrade-tenant" }).ConfigureAwait(false);
            _Seed.TenantId = tenant.Id;
            UserMaster user = await SendAsync<UserMaster>(api, HttpMethod.Post, "/api/v1/users", new
            {
                TenantId = tenant.Id,
                Email = "upgrade-admin@example.invalid",
                Password = "Upgrade-Test-Password-1",
                IsTenantAdmin = true
            }).ConfigureAwait(false);
            _Seed.UserId = user.Id;
            Credential credential = await SendAsync<Credential>(api, HttpMethod.Post, "/api/v1/credentials", new { TenantId = tenant.Id, UserId = user.Id, Name = "upgrade-credential" }).ConfigureAwait(false);
            _Seed.CredentialId = credential.Id;
            _Seed.BearerToken = credential.BearerToken;
            using (HttpClient tenantApi = BearerClient(RequireBaseline().BaseUrl, credential.BearerToken))
            {
                Fleet tenantFleet = await SendAsync<Fleet>(tenantApi, HttpMethod.Post, "/api/v1/fleets", new { Name = "upgrade-tenant-fleet", Description = "Created with the tenant credential." }).ConfigureAwait(false);
                _Seed.TenantFleetId = tenantFleet.Id;
            }
        }

        private async Task SeedLoginUpgradeInputsAsync(HttpClient api, Captain captain)
        {
            // Mux captains: created here and turned into Mux captains with a configDirectory option on the baseline schema
            // once it stops (the baseline's Mux validation would need a Mux executable). Two share a directory, one has its
            // own, one names none.
            foreach (string muxName in new[] { "upgrade-mux-a1", "upgrade-mux-a2", "upgrade-mux-b", "upgrade-mux-none" })
            {
                Captain mux = await SendAsync<Captain>(api, HttpMethod.Post, "/api/v1/captains", new { Name = muxName, Runtime = "ClaudeCode" }).ConfigureAwait(false);
                _Seed.MuxCaptainIds[muxName] = mux.Id;
            }

            _Seed.MuxCaptainDirectories[_Seed.MuxCaptainIds["upgrade-mux-a1"]] = "/srv/upgrade-mux-a";
            _Seed.MuxCaptainDirectories[_Seed.MuxCaptainIds["upgrade-mux-a2"]] = "/srv/upgrade-mux-a";
            _Seed.MuxCaptainDirectories[_Seed.MuxCaptainIds["upgrade-mux-b"]] = "/srv/upgrade-mux-b";

            // A persona with ordered priorities and non-default policies.
            _Seed.PrioritizedPersonaName = "UpgradePrioritized";
            await SendAsync<Persona>(api, HttpMethod.Post, "/api/v1/personas", new { Name = _Seed.PrioritizedPersonaName, Description = "Persona with captain priorities seeded on the baseline.", PromptTemplateName = "persona.worker" }).ConfigureAwait(false);
            Persona prioritized = await SendAsync<Persona>(api, HttpMethod.Put, "/api/v1/personas/" + _Seed.PrioritizedPersonaName, new
            {
                CaptainPriorities = new object[]
                {
                    new { Runtime = "Mux", Model = "gpt-oss:120b", Endpoint = "upgrade-test" },
                    new { Runtime = "ClaudeCode", MinimumTier = "Premium" }
                },
                PriorityAvailability = "WaitForFirstPriority",
                PriorityExhaustion = "UseEligibleCaptain",
                DefaultCaptainId = captain.Id
            }).ConfigureAwait(false);
            AssertEqual(2, prioritized.CaptainPriorities.Count, "baseline stored the persona priorities");
            _Seed.PrioritizedPersonaPriorities = prioritized.CaptainPriorities;
            _Seed.PrioritizedPersonaAvailability = prioritized.PriorityAvailability;
            _Seed.PrioritizedPersonaExhaustion = prioritized.PriorityExhaustion;

            // A bare voyage with per-persona captain assignments, which the baseline stores as captain_overrides_json.
            _Seed.AssignedVoyageAssignments = new List<CaptainAssignmentOverride>
            {
                new CaptainAssignmentOverride("Worker", captain.Id, CaptainTierEnum.Premium) { PromptVariant = PromptVariantEnum.Lean },
                new CaptainAssignmentOverride("Judge", _Seed.MuxCaptainIds["upgrade-mux-b"], null) { StrictCaptain = true }
            };
            Voyage assigned = await SendAsync<Voyage>(api, HttpMethod.Post, "/api/v1/voyages", new
            {
                Title = "upgrade-assigned-voyage",
                Description = "Voyage with captain assignments.",
                CaptainAssignments = new object[]
                {
                    new { Persona = "Worker", CaptainId = captain.Id, FallbackTier = "Premium", PromptVariant = "Lean" },
                    new { Persona = "Judge", CaptainId = _Seed.MuxCaptainIds["upgrade-mux-b"], StrictCaptain = true }
                }
            }).ConfigureAwait(false);
            _Seed.AssignedVoyageId = assigned.Id;
        }

        private async Task BaselineStopsAsync(CancellationToken ct)
        {
            BaselineArmadaProcess baseline = RequireBaseline();
            bool clean = await baseline.StopAsync(TimeSpan.FromSeconds(60)).ConfigureAwait(false);
            string output = baseline.Output;
            baseline.Dispose();
            _Baseline = null;
            AssertTrue(clean, "baseline exited cleanly. Output:\n" + output);
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();

            IsolatedTestDatabase isolated = RequireDatabase();

            // The baseline's mission create takes no persona or dependency, so the marker missions get the persona,
            // Architect link and creation order an Architect fan-out writes, directly on the baseline schema.
            string early = isolated.Type == DatabaseTypeEnum.Mysql ? "'2026-11-01 00:00:00'" : "'2026-11-01T00:00:00Z'";
            string later = isolated.Type == DatabaseTypeEnum.Mysql ? "'2026-11-01 00:05:00'" : "'2026-11-01T00:05:00Z'";
            string latest = isolated.Type == DatabaseTypeEnum.Mysql ? "'2026-11-01 00:06:00'" : "'2026-11-01T00:06:00Z'";
            Dictionary<string, string> ids = _Seed.MarkerMissionIds;
            string architect = ids["architect"];
            await isolated.QueryStringsAsync("UPDATE missions SET persona = 'Worker' WHERE id = '" + ids["escalated"] + "'", ct).ConfigureAwait(false);
            await isolated.QueryStringsAsync("UPDATE missions SET persona = 'Architect', created_utc = " + early + " WHERE id = '" + architect + "'", ct).ConfigureAwait(false);
            string[] sliceTimes = new string[] { early, later, latest };
            for (int i = 0; i < 3; i++)
            {
                await isolated.QueryStringsAsync("UPDATE missions SET persona = 'Worker', depends_on_mission_id = '" + architect + "', created_utc = " + sliceTimes[i]
                    + " WHERE id = '" + ids["slice" + i] + "'", ct).ConfigureAwait(false);
            }

            await isolated.QueryStringsAsync("UPDATE missions SET persona = 'Judge', depends_on_mission_id = '" + ids["slice0"] + "' WHERE id = '" + ids["judge"] + "'", ct).ConfigureAwait(false);

            if (_Seed.SeedsLoginUpgradeInputs)
            {
                // Mux captains with a configDirectory option, the shape the 1.5.0 Mux captain dialog stores.
                foreach (string muxId in _Seed.MuxCaptainIds.Values)
                {
                    string options = _Seed.MuxCaptainDirectories.TryGetValue(muxId, out string? muxDirectory)
                        ? "{\"schemaVersion\":1,\"configDirectory\":\"" + muxDirectory + "\",\"endpoint\":\"upgrade-test\"}"
                        : "{\"schemaVersion\":1,\"endpoint\":\"upgrade-test\"}";
                    await isolated.QueryStringsAsync("UPDATE captains SET runtime = 'Mux', runtime_options_json = '" + options + "' WHERE id = '" + muxId + "'", ct).ConfigureAwait(false);
                }

                List<string> overridesJson = await isolated.QueryStringsAsync("SELECT captain_overrides_json FROM voyages WHERE id = '" + _Seed.AssignedVoyageId + "'", ct).ConfigureAwait(false);
                AssertEqual(1, overridesJson.Count, "assigned voyage stored");
                AssertTrue(overridesJson[0].Contains(_Seed.CaptainId, StringComparison.Ordinal), "baseline stored the assignments as JSON: " + overridesJson[0]);
                _Seed.AssignedVoyageJson = overridesJson[0];

                // A usage snapshot on the baseline schema, which has no usage_snapshots.login_id yet (migration 150).
                List<string> captainTenant = await isolated.QueryStringsAsync("SELECT tenant_id FROM captains WHERE id = '" + _Seed.CaptainId + "'", ct).ConfigureAwait(false);
                _Seed.CaptainTenantId = captainTenant.Count > 0 ? captainTenant[0] : "";
                AssertFalse(String.IsNullOrEmpty(_Seed.CaptainTenantId), "seeded captain has a tenant");
                _Seed.UsageSnapshotId = "usn_upgrade_seeded_snapshot";
                await isolated.QueryStringsAsync("INSERT INTO usage_snapshots (id, tenant_id, captain_id, harbor_id, host_id, runtime, provider, account_key, captured_utc, received_utc, status, source, windows_json, raw_excerpt, error_code) "
                    + "VALUES ('" + _Seed.UsageSnapshotId + "', '" + _Seed.CaptainTenantId + "', '" + _Seed.CaptainId + "', NULL, 'admiral', 'ClaudeCode', 'Anthropic', 'upgrade-account', "
                    + early + ", " + early + ", 'Ok', 'OAuthEndpoint', NULL, NULL, NULL)", ct).ConfigureAwait(false);
            }

            _Seed.EventCount = await isolated.CountAsync("events", ct).ConfigureAwait(false);
            List<string> baselineSchema = await isolated.QueryStringsAsync("SELECT MAX(version) FROM schema_migrations", ct).ConfigureAwait(false);
            if (baselineSchema.Count > 0 && Int32.TryParse(baselineSchema[0], out int baselineSchemaVersion) && baselineSchemaVersion >= 123)
            {
                List<string> decisions = await isolated.QueryStringsAsync("SELECT COUNT(*) FROM captain_selection_decisions WHERE mission_id = '" + _Seed.MissionStatuses.Keys.First() + "'", ct).ConfigureAwait(false);
                _Seed.BaselineSelectionDecisionCount = decisions.Count > 0 && Int64.TryParse(decisions[0], out long count) ? count : 0;
            }
            _Seed.RequestHistoryCount = await isolated.CountAsync("request_history", ct).ConfigureAwait(false);
            AssertTrue(_Seed.EventCount > 0, "baseline recorded events");
        }

        private async Task MigrateAsync(CancellationToken ct)
        {
            IsolatedTestDatabase isolated = RequireDatabase();
            ArmadaSettings settings = new ArmadaSettings();
            settings.DataDirectory = Path.Combine(_WorkDir, "data");
            settings.Database = isolated.Settings;

            using (DatabaseDriver driver = DatabaseDriverFactory.Create(isolated.Settings, QuietLogging()))
            {
                _Seed.BaselineSchemaVersion = await driver.GetSchemaVersionAsync(ct).ConfigureAwait(false);
                int latest = driver.GetLatestSchemaVersion();
                AssertTrue(_Seed.BaselineSchemaVersion > 0, "baseline left a migrated schema");
                AssertTrue(_Seed.BaselineSchemaVersion < latest, "baseline schema v" + _Seed.BaselineSchemaVersion + " is older than the current v" + latest);

                // The same steps the Admiral runs at startup, before its health loop can touch the data.
                _BackupResult = await new MigrationBackupService(settings, QuietLogging(), null, _ => null).PrepareAsync(driver, ct).ConfigureAwait(false);
                AssertTrue(_BackupResult.MigrationsPending, "migrations pending");
                if (isolated.Type == DatabaseTypeEnum.Sqlite)
                {
                    AssertNotNull(_BackupResult.BackupDirectory, "SQLite pre-migration backup taken");
                    string copy = Path.Combine(_BackupResult.BackupDirectory!, Path.GetFileName(isolated.SqlitePath!));
                    AssertTrue(File.Exists(copy), "backup holds the database file");
                }
                else
                {
                    AssertNotNull(_BackupResult.DumpCommand, "server provider gets a dump command");
                }

                await driver.InitializeAsync(ct).ConfigureAwait(false);
                AssertEqual(latest, await driver.GetSchemaVersionAsync(ct).ConfigureAwait(false), "migrated to the latest schema");
                AssertEqual(0, await driver.GetPendingMigrationCountAsync(ct).ConfigureAwait(false), "nothing pending");
            }
        }

        private async Task VerifyDatabaseAsync(CancellationToken ct)
        {
            IsolatedTestDatabase isolated = RequireDatabase();
            using (DatabaseDriver db = DatabaseDriverFactory.Create(isolated.Settings, QuietLogging()))
            {
                Fleet? fleet = await db.Fleets.ReadAsync(_Seed.FleetId, ct).ConfigureAwait(false);
                AssertNotNull(fleet, "fleet");
                AssertEqual(_Seed.FleetName, fleet!.Name, "fleet name");
                AssertEqual(_Seed.FleetDescription, fleet.Description, "fleet edit");

                Vessel? vessel = await db.Vessels.ReadAsync(_Seed.VesselId, ct).ConfigureAwait(false);
                AssertNotNull(vessel, "vessel");
                AssertEqual(_Seed.VesselName, vessel!.Name, "vessel name");
                AssertEqual(_Seed.VesselRepoUrl, vessel.RepoUrl, "vessel repo url");
                AssertEqual(_Seed.FleetId, vessel.FleetId, "vessel fleet");
                AssertEqual(_Seed.VesselProjectContext, vessel.ProjectContext, "vessel project context");
                AssertNotNull(await db.Vessels.ReadAsync(_Seed.LooseVesselId, ct).ConfigureAwait(false), "loose vessel");
                AssertNotNull(await db.Captains.ReadAsync(_Seed.CaptainId, ct).ConfigureAwait(false), "captain");

                foreach (KeyValuePair<string, MissionStatusEnum> expected in _Seed.MissionStatuses)
                {
                    Mission? mission = await db.Missions.ReadAsync(expected.Key, ct).ConfigureAwait(false);
                    AssertNotNull(mission, "mission " + expected.Key);
                    AssertEqual(expected.Value, mission!.Status, "mission " + _Seed.MissionTitles[expected.Key] + " status");
                    AssertEqual(_Seed.MissionTitles[expected.Key], mission.Title, "mission title");
                    AssertEqual(_Seed.VesselId, mission.VesselId, "mission vessel");
                }

                AssertEqual(_AllStatuses.Length + 2, _Seed.MissionStatuses.Count, "one mission per status plus two voyage missions");

                // Migration 133 moved the text markers into typed columns and left the descriptions as written. A baseline
                // at or past 133 (v1.5.0) writes the typed columns itself, so there the markers are only checked as text.
                Dictionary<string, string> marker = _Seed.MarkerMissionIds;
                if (_Seed.BaselineSchemaVersion < MissionTypedStateSchema.Version)
                {
                    Mission escalated = (await db.Missions.ReadAsync(marker["escalated"], ct).ConfigureAwait(false))!;
                    AssertEqual(1, escalated.EscalationCount, "escalation heading backfilled");
                    AssertTrue(escalated.Description!.Contains("## Escalated to opus", StringComparison.Ordinal), "escalated description kept");
                    Mission architectMission = (await db.Missions.ReadAsync(marker["architect"], ct).ConfigureAwait(false))!;
                    AssertTrue(architectMission.FanOutCompletedUtc.HasValue, "fan-out completion backfilled");
                    AssertEqual(0, architectMission.EscalationCount, "architect not escalated");
                    for (int i = 0; i < 3; i++)
                    {
                        Mission slice = (await db.Missions.ReadAsync(marker["slice" + i], ct).ConfigureAwait(false))!;
                        AssertEqual(marker["architect"], slice.ArchitectSourceMissionId, "slice " + i + " source backfilled");
                        AssertEqual((int?)i, slice.ArchitectPlanIndex, "slice " + i + " plan index backfilled");
                    }

                    Mission judgeMission = (await db.Missions.ReadAsync(marker["judge"], ct).ConfigureAwait(false))!;
                    AssertNull(judgeMission.ArchitectSourceMissionId, "a Judge with the marker is not a slice");
                    Mission plainMission = (await db.Missions.ReadAsync(_Seed.MissionStatuses.Keys.First(), ct).ConfigureAwait(false))!;
                    AssertEqual(0, plainMission.EscalationCount, "an unmarked mission is not escalated");
                    AssertNull(plainMission.ArchitectSourceMissionId, "an unmarked mission is not a slice");
                }
                else
                {
                    Mission escalatedText = (await db.Missions.ReadAsync(marker["escalated"], ct).ConfigureAwait(false))!;
                    AssertTrue(escalatedText.Description!.Contains("## Escalated to opus", StringComparison.Ordinal), "escalated description kept");
                }

                AssertNotNull(await db.Voyages.ReadAsync(_Seed.VoyageId, ct).ConfigureAwait(false), "voyage");
                AssertNotNull(await db.Voyages.ReadAsync(_Seed.BareVoyageId, ct).ConfigureAwait(false), "bare voyage");
                foreach (string missionId in _Seed.VoyageMissionIds)
                {
                    AssertEqual(_Seed.VoyageId, (await db.Missions.ReadAsync(missionId, ct).ConfigureAwait(false))!.VoyageId, "voyage mission link");
                }

                foreach (KeyValuePair<string, string> entry in _Seed.MergeEntryStatuses)
                {
                    MergeEntry? stored = await db.MergeEntries.ReadAsync(entry.Key, ct).ConfigureAwait(false);
                    AssertNotNull(stored, "merge entry " + entry.Key);
                    AssertEqual(entry.Value, stored!.Status.ToString(), "merge entry status");
                }

                Persona? custom = await db.Personas.ReadByNameAsync(_Seed.CustomPersonaName, ct).ConfigureAwait(false);
                AssertNotNull(custom, "custom persona");
                AssertEqual(_Seed.CustomPersonaDescription, custom!.Description, "custom persona edit");
                Persona? editedBuiltIn = await db.Personas.ReadByNameAsync(_Seed.EditedBuiltInPersonaName, ct).ConfigureAwait(false);
                AssertEqual(_Seed.EditedBuiltInPersonaDescription, editedBuiltIn!.Description, "built-in persona edit");

                Pipeline? pipeline = await db.Pipelines.ReadByNameAsync(_Seed.CustomPipelineName, ct).ConfigureAwait(false);
                AssertNotNull(pipeline, "custom pipeline");
                AssertEqual(_Seed.CustomPipelineDescription, pipeline!.Description, "custom pipeline edit");
                AssertEqual(String.Join(",", _Seed.CustomPipelineStagePersonas), String.Join(",", pipeline.Stages.OrderBy(s => s.Order).Select(s => s.PersonaName)), "custom pipeline stages");
                Pipeline? editedPipeline = await db.Pipelines.ReadByNameAsync(_Seed.EditedBuiltInPipelineName, ct).ConfigureAwait(false);
                AssertEqual(_Seed.EditedBuiltInPipelineDescription, editedPipeline!.Description, "built-in pipeline edit");

                AssertEqual(_Seed.OverriddenTemplateContent, (await db.PromptTemplates.ReadByNameAsync(_Seed.OverriddenTemplateName, ct).ConfigureAwait(false))!.Content, "template override");
                AssertEqual(_Seed.OverriddenPersonaTemplateContent, (await db.PromptTemplates.ReadByNameAsync(_Seed.OverriddenPersonaTemplateName, ct).ConfigureAwait(false))!.Content, "persona template override");
                AssertEqual(_Seed.CustomTemplateContent, (await db.PromptTemplates.ReadByNameAsync(_Seed.CustomTemplateName, ct).ConfigureAwait(false))!.Content, "custom template");

                foreach (string signalId in _Seed.SignalIds)
                {
                    AssertNotNull(await db.Signals.ReadAsync(signalId, ct).ConfigureAwait(false), "signal " + signalId);
                }

                Objective? objective = await db.Objectives.ReadAsync(_Seed.ObjectiveId, ct).ConfigureAwait(false);
                AssertNotNull(objective, "objective");
                AssertEqual(_Seed.ObjectiveTitle, objective!.Title, "objective title");

                AssertNotNull(await db.Tenants.ReadAsync(_Seed.TenantId, ct).ConfigureAwait(false), "second tenant");
                AssertNotNull(await db.Users.ReadByIdAsync(_Seed.UserId, ct).ConfigureAwait(false), "tenant user");
                Credential? credential = await db.Credentials.ReadByIdAsync(_Seed.CredentialId, ct).ConfigureAwait(false);
                AssertEqual(_Seed.BearerToken, credential!.BearerToken, "credential token");
                AssertEqual(_Seed.TenantId, (await db.Fleets.ReadAsync(_Seed.TenantFleetId, ct).ConfigureAwait(false))!.TenantId, "tenant fleet ownership");

                if (_Seed.SeedsLoginUpgradeInputs) await VerifyLoginUpgradeInDatabaseAsync(db, isolated, ct).ConfigureAwait(false);

                AssertTrue(await isolated.CountAsync("events", ct).ConfigureAwait(false) >= _Seed.EventCount, "events kept");
                AssertTrue(await isolated.CountAsync("request_history", ct).ConfigureAwait(false) >= _Seed.RequestHistoryCount, "request history kept");
            }
        }

        private async Task VerifyCurrentServerAsync(CancellationToken ct)
        {
            IsolatedTestDatabase isolated = RequireDatabase();
            _Current = await InProcessArmadaServer.StartAsync(Path.Combine(_WorkDir, "data"), isolated.Settings, settings =>
            {
                foreach (AgentSettings agent in settings.Agents) agent.Command = "armada-upgrade-test-no-such-agent";
            }).ConfigureAwait(false);
            HttpClient api = _Current.Client;

            UpgradeHealthResponse health = await GetAsync<UpgradeHealthResponse>(api, "/api/v1/status/health").ConfigureAwait(false);
            AssertEqual(Constants.ProductVersion, health.Version, "current build serves the database");

            FleetDetailResponse fleet = await GetAsync<FleetDetailResponse>(api, "/api/v1/fleets/" + _Seed.FleetId).ConfigureAwait(false);
            AssertEqual(_Seed.FleetDescription, fleet.Fleet?.Description, "fleet via API");
            AssertTrue(fleet.VesselCount >= 1, "fleet counts its vessel via API");
            EnumerationResult<Vessel> fleetVessels = await GetAsync<EnumerationResult<Vessel>>(api, "/api/v1/vessels?fleetId=" + _Seed.FleetId + "&pageSize=100").ConfigureAwait(false);
            AssertTrue(fleetVessels.Objects.Any(v => v.Id == _Seed.VesselId), "fleet's vessels page includes its vessel via API");
            Vessel vessel = await GetAsync<Vessel>(api, "/api/v1/vessels/" + _Seed.VesselId).ConfigureAwait(false);
            AssertEqual(_Seed.VesselName, vessel.Name, "vessel via API");
            // Migration 117: the v1.2 flag becomes numeric limits (false 1/1, true 0/0); migration 118: a CLI captain has one slot.
            AssertEqual(1, vessel.MaxParallelVoyages, "a serial v1.2 vessel keeps one voyage at a time");
            AssertEqual(1, vessel.MaxParallelMissionsPerVoyage, "a serial v1.2 vessel keeps one mission at a time");
            Vessel loose = await GetAsync<Vessel>(api, "/api/v1/vessels/" + _Seed.LooseVesselId).ConfigureAwait(false);
            AssertEqual(0, loose.MaxParallelVoyages, "a concurrent v1.2 vessel becomes unlimited");
            AssertEqual(0, loose.MaxParallelMissionsPerVoyage, "a concurrent v1.2 vessel becomes unlimited");
            foreach (string missionId in _Seed.MissionStatuses.Keys)
            {
                Mission mission = await GetAsync<Mission>(api, "/api/v1/missions/" + missionId).ConfigureAwait(false);
                AssertEqual(_Seed.MissionTitles[missionId], mission.Title, "mission via API");
            }

            await GetAsync<Voyage>(api, "/api/v1/voyages/" + _Seed.VoyageId).ConfigureAwait(false);
            foreach (string entryId in _Seed.MergeEntryStatuses.Keys) await GetAsync<MergeEntry>(api, "/api/v1/merge-queue/" + entryId).ConfigureAwait(false);
            Captain upgradedCaptain = await GetAsync<Captain>(api, "/api/v1/captains/" + _Seed.CaptainId).ConfigureAwait(false);
            AssertEqual(1, upgradedCaptain.MaxConcurrency, "a Claude Code captain runs one mission");
            await GetAsync<Objective>(api, "/api/v1/objectives/" + _Seed.ObjectiveId).ConfigureAwait(false);
            if (_Seed.SeedsLoginUpgradeInputs) await VerifyLoginUpgradeThroughApiAsync(api).ConfigureAwait(false);

            // Usage selection after upgrade: Observe/FirstAvailable defaults, a readable revision, and pre-upgrade missions
            // that answer selection reads with no fabricated history (migrations 123-128 never invent decisions).
            Armada.Client.Models.SettingsData upgradedSettings = await GetAsync<Armada.Client.Models.SettingsData>(api, "/api/v1/settings").ConfigureAwait(false);
            AssertEqual(UsageSelectionModeEnum.Observe, upgradedSettings.UsageSelection!.Mode, "usage selection stays Observe after upgrade");
            AssertEqual(CaptainSelectionStrategyEnum.FirstAvailable, upgradedSettings.UsageSelection.Strategy, "strategy stays FirstAvailable after upgrade");
            AssertTrue(upgradedSettings.UsageSelectionRevision >= 0, "selection revision readable");
            string upgradedMission = _Seed.MissionStatuses.Keys.First();
            CaptainSelectionSummary selection = await GetAsync<CaptainSelectionSummary>(api, "/api/v1/missions/" + upgradedMission + "/captain-selection").ConfigureAwait(false);
            // A v1.3+ baseline records its own decisions when it dispatches; the upgrade keeps exactly those and adds none.
            AssertEqual(_Seed.BaselineSelectionDecisionCount != 0, selection.HistoryAvailable, "a pre-upgrade mission has only the selection history its baseline recorded");
            EnumerationResult<CaptainSelectionDecisionView> selectionHistory = await GetAsync<EnumerationResult<CaptainSelectionDecisionView>>(api,
                "/api/v1/missions/" + upgradedMission + "/captain-selection/history").ConfigureAwait(false);
            AssertEqual(_Seed.BaselineSelectionDecisionCount, selectionHistory.TotalRecords, "no fabricated selection history after upgrade");

            // The seeded tenant's credential still authenticates, and stays scoped to its tenant.
            using (HttpClient tenantApi = BearerClient(_Current.BaseUrl, _Seed.BearerToken))
            {
                EnumerationResult<Fleet> fleets = await GetAsync<EnumerationResult<Fleet>>(tenantApi, "/api/v1/fleets?pageSize=100").ConfigureAwait(false);
                AssertTrue(fleets.Objects.Any(f => f.Id == _Seed.TenantFleetId), "tenant credential sees its fleet");
                AssertFalse(fleets.Objects.Any(f => f.Id == _Seed.FleetId), "tenant credential does not see the other tenant's fleet");
            }
        }

        private async Task VerifyTemplatesAndBuiltInsAsync(CancellationToken ct)
        {
            HttpClient api = RequireCurrent().Client;

            PromptTemplate overridden = await GetAsync<PromptTemplate>(api, "/api/v1/prompt-templates/" + _Seed.OverriddenTemplateName).ConfigureAwait(false);
            AssertEqual(_Seed.OverriddenTemplateContent, overridden.Content, "instruction template override preserved verbatim");
            PromptTemplate personaOverride = await GetAsync<PromptTemplate>(api, "/api/v1/prompt-templates/" + _Seed.OverriddenPersonaTemplateName).ConfigureAwait(false);
            AssertEqual(_Seed.OverriddenPersonaTemplateContent, personaOverride.Content, "persona template override preserved verbatim");
            PromptTemplate custom = await GetAsync<PromptTemplate>(api, "/api/v1/prompt-templates/" + _Seed.CustomTemplateName).ConfigureAwait(false);
            AssertEqual(_Seed.CustomTemplateContent, custom.Content, "custom template preserved");

            // Built-in upgrades: every template this build ships exists (new ones were seeded) and the untouched persona
            // template picked up the memory-recall guidance.
            using (DatabaseDriver db = DatabaseDriverFactory.Create(RequireDatabase().Settings, QuietLogging()))
            {
                PromptTemplateService templates = new PromptTemplateService(db, QuietLogging());
                List<string> shipped = templates.GetEmbeddedDefaultNames();
                foreach (string name in shipped)
                {
                    PromptTemplate? template = await db.PromptTemplates.ReadByNameAsync(name, ct).ConfigureAwait(false);
                    AssertNotNull(template, "built-in template " + name + " present after upgrade");
                }

                AssertTrue(shipped.Count > 0, "the current build declares built-in templates, whether or not this release adds any");
                PromptTemplate? untouched = await db.PromptTemplates.ReadByNameAsync(_Seed.UntouchedPersonaTemplateName, ct).ConfigureAwait(false);
                AssertContains("## Recall Existing Memory", untouched!.Content, "untouched built-in persona template upgraded with memory recall");
            }

            Pipeline full = await GetAsync<Pipeline>(api, "/api/v1/pipelines/FullPipeline").ConfigureAwait(false);
            AssertTrue(full.Stages.Any(s => s.PersonaName == "Recorder"), "built-in FullPipeline upgraded with the Recorder stage");
            Pipeline editedPipeline = await GetAsync<Pipeline>(api, "/api/v1/pipelines/" + _Seed.EditedBuiltInPipelineName).ConfigureAwait(false);
            AssertEqual(_Seed.EditedBuiltInPipelineDescription, editedPipeline.Description, "edited built-in pipeline kept after seeding");
            Persona editedPersona = await GetAsync<Persona>(api, "/api/v1/personas/" + _Seed.EditedBuiltInPersonaName).ConfigureAwait(false);
            AssertEqual(_Seed.EditedBuiltInPersonaDescription, editedPersona.Description, "edited built-in persona kept after seeding");
            Persona legacy = await GetAsync<Persona>(api, "/api/v1/personas/" + _Seed.CustomPersonaName).ConfigureAwait(false);
            AssertEqual(_Seed.CustomPersonaDefaultCaptainId, legacy.DefaultCaptainId, "legacy captain preference preserved");
            AssertEqual(0, legacy.CaptainPriorities.Count, "upgraded personas receive empty priorities");
            AssertEqual(PersonaPriorityAvailabilityEnum.FallThrough, legacy.PriorityAvailability);
            AssertEqual(PersonaPriorityExhaustionEnum.Wait, legacy.PriorityExhaustion);
            Persona configured = await SendAsync<Persona>(api, HttpMethod.Put, "/api/v1/personas/" + _Seed.CustomPersonaName, new
            {
                CaptainPriorities = new object[] { new { Runtime = "Mux", Model = "gpt-oss:120b", Endpoint = "upgrade-test" } },
                PriorityAvailability = "WaitForFirstPriority", PriorityExhaustion = "Wait", DefaultCaptainId = legacy.DefaultCaptainId
            }).ConfigureAwait(false);
            AssertEqual(1, configured.CaptainPriorities.Count);
            Persona persisted = await GetAsync<Persona>(api, "/api/v1/personas/" + _Seed.CustomPersonaName).ConfigureAwait(false);
            AssertEqual("upgrade-test", persisted.CaptainPriorities[0].Endpoint, "new relational hierarchy persists after legacy migration");
            AssertEqual(PersonaPriorityAvailabilityEnum.WaitForFirstPriority, persisted.PriorityAvailability);
            Persona recorder = await GetAsync<Persona>(api, "/api/v1/personas/Recorder").ConfigureAwait(false);
            AssertEqual("Recorder", recorder.Name, "new built-in persona seeded");

            EnumerationResult<FleetAction> actions = await SendAsync<EnumerationResult<FleetAction>>(api, HttpMethod.Post, "/api/v1/fleet-actions/enumerate", new { PageSize = 100 }).ConfigureAwait(false);
            AssertTrue(actions.Objects.Any(a => a.IsBuiltIn), "built-in fleet actions seeded for existing tenants");
        }

        private async Task VerifyLoginUpgradeInDatabaseAsync(DatabaseDriver db, IsolatedTestDatabase isolated, CancellationToken ct)
        {
            // Every captain that existed before 1.6.0 and is not a Mux captain with a directory keeps running with no login.
            Captain? plainCaptain = await db.Captains.ReadAsync(_Seed.CaptainId, ct).ConfigureAwait(false);
            AssertNull(plainCaptain!.LoginId, "a pre-1.6.0 Claude Code captain has no login");

            // Migration 145: one Mux login per distinct directory, captains bound, the option left in place.
            Dictionary<string, string> loginByDirectory = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> mux in _Seed.MuxCaptainIds)
            {
                Captain? muxCaptain = await db.Captains.ReadAsync(mux.Value, ct).ConfigureAwait(false);
                AssertNotNull(muxCaptain, "Mux captain " + mux.Key);
                AssertEqual(AgentRuntimeEnum.Mux, muxCaptain!.Runtime, mux.Key + " runtime");
                if (!_Seed.MuxCaptainDirectories.TryGetValue(mux.Value, out string? directory))
                {
                    AssertNull(muxCaptain.LoginId, mux.Key + " names no directory and stays on the host default login");
                    continue;
                }

                AssertNotNull(muxCaptain.LoginId, mux.Key + " bound to a login by the Mux backfill");
                AssertTrue(muxCaptain.RuntimeOptionsJson!.Contains(directory, StringComparison.Ordinal), mux.Key + " keeps its configDirectory option for one release");
                RuntimeLogin? login = await db.RuntimeLogins.ReadAsync(muxCaptain.LoginId!, ct).ConfigureAwait(false);
                AssertNotNull(login, mux.Key + " login exists");
                AssertEqual(AgentRuntimeEnum.Mux, login!.Runtime, mux.Key + " login runtime");
                AssertEqual(RuntimeLoginModeEnum.ConfigDirectory, login.Mode, mux.Key + " login mode");
                AssertEqual(directory, login.ConfigDirectory, mux.Key + " login directory");
                AssertNull(login.HarborId, mux.Key + " login is on the Admiral host");
                AssertEqual(muxCaptain.TenantId, login.TenantId, mux.Key + " login tenant");
                if (loginByDirectory.TryGetValue(directory, out string? existing))
                    AssertEqual(existing, login.Id, "captains sharing a directory share one login");
                else
                    loginByDirectory[directory] = login.Id;
            }

            AssertEqual(2, loginByDirectory.Count, "one login per distinct Mux directory");
            AssertEqual(2L, await isolated.CountAsync("runtime_logins", ct).ConfigureAwait(false), "the backfill created no other login");

            // Migration 149: the voyage's JSON assignments become ordered rows, field for field.
            List<CaptainAssignmentOverride> rows = await db.Voyages.ReadCaptainAssignmentsAsync(_Seed.AssignedVoyageId, ct).ConfigureAwait(false);
            AssertAssignmentsMatch(_Seed.AssignedVoyageAssignments, rows, "voyage assignment rows");
            List<CaptainAssignmentOverride> none = await db.Voyages.ReadCaptainAssignmentsAsync(_Seed.BareVoyageId, ct).ConfigureAwait(false);
            AssertEqual(0, none.Count, "a voyage without assignments gets no rows");

            // Persona priorities and policies survive unchanged; the new matchers are empty.
            Persona? prioritized = await db.Personas.ReadByNameAsync(_Seed.PrioritizedPersonaName, ct).ConfigureAwait(false);
            AssertPrioritiesMatch(prioritized, "database");

            // Migration 150: the earlier snapshot reads as captured under the host default login.
            List<string> nullLogin = await isolated.QueryStringsAsync("SELECT COUNT(*) FROM usage_snapshots WHERE id = '" + _Seed.UsageSnapshotId + "' AND login_id IS NULL", ct).ConfigureAwait(false);
            AssertEqual("1", nullLogin[0], "usage_snapshots.login_id exists and is null for a pre-1.6.0 snapshot");
            UsageSnapshot? snapshot = await db.UsageSnapshots.ReadAsync(_Seed.UsageSnapshotId, _Seed.CaptainTenantId, ct).ConfigureAwait(false);
            AssertNotNull(snapshot, "pre-1.6.0 usage snapshot");
            AssertNull(snapshot!.LoginId, "snapshot login");
            AssertEqual(_Seed.CaptainId, snapshot.CaptainId, "snapshot captain");
            AssertEqual(UsageSnapshotStatusEnum.Ok, snapshot.Status, "snapshot status");
        }

        private async Task VerifyLoginUpgradeThroughApiAsync(HttpClient api)
        {
            Captain plainCaptain = await GetAsync<Captain>(api, "/api/v1/captains/" + _Seed.CaptainId).ConfigureAwait(false);
            AssertNull(plainCaptain.LoginId, "API: a pre-1.6.0 captain has no login");
            foreach (KeyValuePair<string, string> mux in _Seed.MuxCaptainIds)
            {
                Captain muxCaptain = await GetAsync<Captain>(api, "/api/v1/captains/" + mux.Value).ConfigureAwait(false);
                if (!_Seed.MuxCaptainDirectories.TryGetValue(mux.Value, out string? directory))
                {
                    AssertNull(muxCaptain.LoginId, "API: " + mux.Key + " has no login");
                    continue;
                }

                AssertNotNull(muxCaptain.LoginId, "API: " + mux.Key + " login");
                RuntimeLogin login = await GetAsync<RuntimeLogin>(api, "/api/v1/runtime-logins/" + muxCaptain.LoginId).ConfigureAwait(false);
                AssertEqual(directory, login.ConfigDirectory, "API: " + mux.Key + " login directory");
            }

            VoyageProgress voyage = await GetAsync<VoyageProgress>(api, "/api/v1/voyages/" + _Seed.AssignedVoyageId).ConfigureAwait(false);
            AssertNotNull(voyage.Voyage, "API: assigned voyage");
            AssertAssignmentsMatch(_Seed.AssignedVoyageAssignments, voyage.Voyage.CaptainAssignments, "API voyage assignments");
            Persona prioritized = await GetAsync<Persona>(api, "/api/v1/personas/" + _Seed.PrioritizedPersonaName).ConfigureAwait(false);
            AssertPrioritiesMatch(prioritized, "API");
        }

        private void AssertPrioritiesMatch(Persona? persona, string where)
        {
            AssertNotNull(persona, where + ": prioritized persona");
            AssertEqual(_Seed.PrioritizedPersonaAvailability, persona!.PriorityAvailability, where + ": availability policy");
            AssertEqual(_Seed.PrioritizedPersonaExhaustion, persona.PriorityExhaustion, where + ": exhaustion policy");
            AssertEqual(_Seed.CaptainId, persona.DefaultCaptainId, where + ": default captain");
            AssertEqual(_Seed.PrioritizedPersonaPriorities.Count, persona.CaptainPriorities.Count, where + ": priority count");
            for (int i = 0; i < persona.CaptainPriorities.Count; i++)
            {
                PersonaCaptainPriority expected = _Seed.PrioritizedPersonaPriorities[i];
                PersonaCaptainPriority actual = persona.CaptainPriorities[i];
                AssertEqual(expected.Runtime, actual.Runtime, where + ": priority " + i + " runtime");
                AssertEqual(expected.Model, actual.Model, where + ": priority " + i + " model");
                AssertEqual(expected.Endpoint, actual.Endpoint, where + ": priority " + i + " endpoint");
                AssertEqual(expected.MinimumTier, actual.MinimumTier, where + ": priority " + i + " minimum tier");
                AssertNull(actual.CaptainId, where + ": priority " + i + " has no captain matcher");
                AssertNull(actual.LoginId, where + ": priority " + i + " has no login matcher");
            }
        }

        private static void AssertAssignmentsMatch(List<CaptainAssignmentOverride> expected, List<CaptainAssignmentOverride> actual, string where)
        {
            AssertEqual(expected.Count, actual.Count, where + ": count");
            for (int i = 0; i < expected.Count; i++)
            {
                AssertEqual(expected[i].Persona, actual[i].Persona, where + " " + i + ": persona");
                AssertEqual(expected[i].CaptainId, actual[i].CaptainId, where + " " + i + ": captain");
                AssertEqual(expected[i].FallbackTier, actual[i].FallbackTier, where + " " + i + ": fallback tier");
                AssertEqual(expected[i].StrictCaptain, actual[i].StrictCaptain, where + " " + i + ": strict");
                AssertEqual(expected[i].PromptVariant, actual[i].PromptVariant, where + " " + i + ": prompt variant");
                AssertNull(actual[i].LoginId, where + " " + i + ": no login");
                AssertNull(actual[i].Runtime, where + " " + i + ": no runtime");
            }
        }

        private Task CleanupAsync(CancellationToken ct)
        {
            try { _Current?.Dispose(); } catch { }
            _Current = null;
            try { _Baseline?.Dispose(); } catch { }
            _Baseline = null;
            try { _Database?.Dispose(); } catch { }
            _Database = null;
            return Task.CompletedTask;
        }

        private static IEnumerable<MissionStatusEnum> PathTo(MissionStatusEnum status)
        {
            switch (status)
            {
                case MissionStatusEnum.Pending: return new MissionStatusEnum[0];
                case MissionStatusEnum.Assigned: return new[] { MissionStatusEnum.Assigned };
                case MissionStatusEnum.InProgress: return new[] { MissionStatusEnum.Assigned, MissionStatusEnum.InProgress };
                case MissionStatusEnum.WorkProduced: return new[] { MissionStatusEnum.Assigned, MissionStatusEnum.InProgress, MissionStatusEnum.WorkProduced };
                case MissionStatusEnum.PullRequestOpen: return new[] { MissionStatusEnum.Assigned, MissionStatusEnum.InProgress, MissionStatusEnum.WorkProduced, MissionStatusEnum.PullRequestOpen };
                case MissionStatusEnum.Testing: return new[] { MissionStatusEnum.Assigned, MissionStatusEnum.InProgress, MissionStatusEnum.Testing };
                case MissionStatusEnum.Review: return new[] { MissionStatusEnum.Assigned, MissionStatusEnum.InProgress, MissionStatusEnum.Review };
                case MissionStatusEnum.Complete: return new[] { MissionStatusEnum.Assigned, MissionStatusEnum.InProgress, MissionStatusEnum.Complete };
                case MissionStatusEnum.Failed: return new[] { MissionStatusEnum.Assigned, MissionStatusEnum.InProgress, MissionStatusEnum.Failed };
                case MissionStatusEnum.LandingFailed: return new[] { MissionStatusEnum.Assigned, MissionStatusEnum.InProgress, MissionStatusEnum.WorkProduced, MissionStatusEnum.LandingFailed };
                case MissionStatusEnum.Cancelled: return new[] { MissionStatusEnum.Cancelled };
                default: throw new ArgumentOutOfRangeException(nameof(status), "No seeding path for mission status " + status);
            }
        }

        private static HttpClient BearerClient(string baseUrl, string token)
        {
            HttpClient client = new HttpClient();
            client.BaseAddress = new Uri(baseUrl);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            client.Timeout = TimeSpan.FromSeconds(60);
            return client;
        }

        private static async Task<T> GetAsync<T>(HttpClient client, string path)
        {
            HttpResponseMessage response = await client.GetAsync(path).ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) throw new AssertionException("GET " + path + " returned " + (int)response.StatusCode + ": " + Truncate(body));
            return JsonHelper.Deserialize<T>(body);
        }

        private static async Task<T> SendAsync<T>(HttpClient client, HttpMethod method, string path, object body)
        {
            using (HttpRequestMessage request = new HttpRequestMessage(method, path))
            {
                request.Content = JsonHelper.ToJsonContent(body);
                HttpResponseMessage response = await client.SendAsync(request).ConfigureAwait(false);
                string text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (!response.IsSuccessStatusCode) throw new AssertionException(method + " " + path + " returned " + (int)response.StatusCode + ": " + Truncate(text));
                return JsonHelper.Deserialize<T>(text);
            }
        }

        private static string Truncate(string text)
        {
            return text.Length > 600 ? text.Substring(0, 600) + "..." : text;
        }

        private BaselineArmadaProcess RequireBaseline()
        {
            return _Baseline ?? throw new AssertionException("baseline is not running (an earlier case failed)");
        }

        private IsolatedTestDatabase RequireDatabase()
        {
            return _Database ?? throw new AssertionException("no upgrade database (an earlier case failed)");
        }

        private InProcessArmadaServer RequireCurrent()
        {
            return _Current ?? throw new AssertionException("current Admiral is not running (an earlier case failed)");
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Func<CancellationToken, Task> body)
        {
            bool skip = HostPath() == null;
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: body,
                tags: new List<string> { TestTags.Positive, TestTags.EndToEnd, TestTags.Database },
                skip: skip,
                skipReason: skip ? "Set " + BaselineArmadaProcess.HostPathEnvVar + " (scripts/common/run-upgrade-test.sh builds the baseline and sets it)." : null);
        }

        #endregion
    }
}
