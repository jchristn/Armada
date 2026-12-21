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
    using Armada.Core.Security;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Upgrade test (V1 readiness W3.1). Starts an older Armada (the baseline, by default v1.7.0) out of process against
    /// a throwaway database on the configured provider, seeds representative data through its REST API (fleets,
    /// vessels, a captain, missions in every status, voyages, merge queue entries, personas and pipelines with edits,
    /// prompt template overrides, signals, a backlog objective, a second tenant with a user and credential; events and
    /// request history accrue on their own), stops it, then lets the current build take over the same database: the
    /// pre-migration backup check runs and migrations apply, every seeded record is verified in the database, and the
    /// current Admiral is started on it to verify the data through its API, that edited templates, personas, and
    /// pipelines were preserved, and that built-in upgrades (new templates, persona memory recall, the FullPipeline
    /// Recorder stage, fleet action built-ins) were applied. It also seeds Mux captains with a
    /// configDirectory option and no login (the option is kept until the 2.0.0 data step converts it), a voyage with captain
    /// assignments, a persona with captain priorities, and a usage snapshot without a login.
    /// Requires ARMADA_UPGRADE_BASELINE_HOST (see scripts/common/run-upgrade-test.sh); skipped otherwise. Cases share
    /// state and run in order.
    /// </summary>
    public sealed class UpgradeFromBaselineSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string _VesselToken = "canary-upgrade-vessel-token-91";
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
            cases.Add(Case("personas_moved_to_employees", "Every persona of the baseline has its employee, every reference is filled, and one report says so", VerifyMoveAsync));
            cases.Add(Case("system_tenant_moved_to_default", "What the 1.x API key created in ten_system is in default; a name default has already is renamed or an unused built-in copy removed, and the report says so", VerifySystenAsync));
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

            object vesselBody = new { Name = _Seed.VesselName, RepoUrl = _Seed.VesselRepoUrl, FleetId = fleet.Id, DefaultBranch = "main", ProjectContext = _Seed.VesselProjectContext, StyleGuide = "Upgrade test style guide.", MaxParallelVoyages = 1, MaxParallelMissionsPerVoyage = 1 };
            Vessel vessel = await SendAsync<Vessel>(api, HttpMethod.Post, "/api/v1/vessels", vesselBody).ConfigureAwait(false);
            _Seed.VesselId = vessel.Id;
            object looseBody = new { Name = "upgrade-loose-vessel", RepoUrl = "https://example.invalid/loose.git", DefaultBranch = "main", MaxParallelVoyages = 0, MaxParallelMissionsPerVoyage = 0 };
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
            // A 1.x baseline sizes a page with PageSize and ignores MaxResults.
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
            await SendAsync<BaselinePersona>(api, HttpMethod.Post, "/api/v1/personas", new { Name = _Seed.CustomPersonaName, Description = "Custom persona seeded on the baseline.", PromptTemplateName = "persona.judge" }).ConfigureAwait(false);
            _Seed.CustomPersonaDescription = "Custom persona edited on the baseline.";
            await SendAsync<BaselinePersona>(api, HttpMethod.Put, "/api/v1/personas/" + _Seed.CustomPersonaName, new { Description = _Seed.CustomPersonaDescription }).ConfigureAwait(false);
            _Seed.EditedBuiltInPersonaName = "Architect";
            _Seed.EditedBuiltInPersonaDescription = "Architect description edited on the baseline.";
            await SendAsync<BaselinePersona>(api, HttpMethod.Put, "/api/v1/personas/" + _Seed.EditedBuiltInPersonaName, new { Description = _Seed.EditedBuiltInPersonaDescription }).ConfigureAwait(false);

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
                Stages = reviewed.Stages.Select(s => new { s.Order, PersonaName = s.EmployeeName, s.IsOptional, s.Description, s.RequiresReview, ReviewDenyAction = s.ReviewDenyAction.ToString() }).ToArray()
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
            // The names after the upgrade: it renames persona.* templates to employee.* (AG-1.13).
            _Seed.OverriddenPersonaTemplateName = "employee.architect";
            _Seed.OverriddenPersonaTemplateContent = "You are the architect (operator override from the baseline). Plan in small, independent missions.\n";
            await SendAsync<PromptTemplate>(api, HttpMethod.Put, "/api/v1/prompt-templates/persona.architect", new { Content = _Seed.OverriddenPersonaTemplateContent }).ConfigureAwait(false);
            _Seed.UntouchedPersonaTemplateName = "employee.worker";
            _Seed.CustomTemplateName = "upgrade.custom_notes";
            _Seed.CustomTemplateContent = "Custom template created on the baseline: {{MissionTitle}}";
            await SendAsync<PromptTemplate>(api, HttpMethod.Post, "/api/v1/prompt-templates", new { Name = _Seed.CustomTemplateName, Content = _Seed.CustomTemplateContent, Description = "Upgrade test custom template", Category = "custom" }).ConfigureAwait(false);

            // Captain last, so nothing could be assigned while seeding; signals to it.
            Captain captain = await SendAsync<Captain>(api, HttpMethod.Post, "/api/v1/captains", new { Name = "upgrade-captain", Runtime = "ClaudeCode" }).ConfigureAwait(false);
            _Seed.CaptainId = captain.Id;
            BaselinePersona preferred = await SendAsync<BaselinePersona>(api, HttpMethod.Put, "/api/v1/personas/" + _Seed.CustomPersonaName,
                new { DefaultCaptainId = captain.Id }).ConfigureAwait(false);
            _Seed.CustomPersonaDefaultCaptainId = preferred.DefaultCaptainId;
            BaselineSignal nudge = await SendAsync<BaselineSignal>(api, HttpMethod.Post, "/api/v1/signals", new { Type = "Nudge", Payload = "upgrade nudge", ToCaptainId = captain.Id }).ConfigureAwait(false);
            BaselineSignal mail = await SendAsync<BaselineSignal>(api, HttpMethod.Post, "/api/v1/signals", new { Type = "Mail", Payload = "upgrade mail" }).ConfigureAwait(false);
            _Seed.SignalIds = new List<string> { nudge.Id, mail.Id };

            // Inputs of the runtime login and routing features.
            await SeedLoginUpgradeInputsAsync(api, captain).ConfigureAwait(false);

            // Backlog objective.
            _Seed.ObjectiveTitle = "Upgrade backlog objective";
            Objective objective = await SendAsync<Objective>(api, HttpMethod.Post, "/api/v1/objectives", new { Title = _Seed.ObjectiveTitle, Description = "Seeded on the baseline." }).ConfigureAwait(false);
            _Seed.ObjectiveId = objective.Id;

            // A persona and a pipeline of the same name in ten_system (the API key) and in default (its seeded token): the upgrade
            // moves ten_system to default and must keep both.
            _Seed.TwinPersonaName = "UpgradeTwin";
            _Seed.TwinPipelineName = "UpgradeTwinPipeline";
            using (HttpClient defaultApi = BearerClient(RequireBaseline().BaseUrl, Constants.DefaultBearerToken))
            {
                foreach (HttpClient client in new[] { api, defaultApi })
                {
                    await SendAsync<BaselinePersona>(client, HttpMethod.Post, "/api/v1/personas", new { Name = _Seed.TwinPersonaName, Description = client == api ? "of the API key" : "of default", PromptTemplateName = "persona.worker" }).ConfigureAwait(false);
                    await SendAsync<Pipeline>(client, HttpMethod.Post, "/api/v1/pipelines", new { Name = _Seed.TwinPipelineName, Description = client == api ? "of the API key" : "of default", Stages = new[] { new { Order = 1, PersonaName = "Worker" } } }).ConfigureAwait(false);
                }
            }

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
            _Seed.BearerToken = credential.BearerToken!;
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
            await SendAsync<BaselinePersona>(api, HttpMethod.Post, "/api/v1/personas", new { Name = _Seed.PrioritizedPersonaName, Description = "Persona with captain priorities seeded on the baseline.", PromptTemplateName = "persona.worker" }).ConfigureAwait(false);
            BaselinePersona prioritized = await SendAsync<BaselinePersona>(api, HttpMethod.Put, "/api/v1/personas/" + _Seed.PrioritizedPersonaName, new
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

            // A bare voyage with per-persona captain assignments, stored as ordered rows.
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
            string early = "'2026-11-01T00:00:00Z'";
            string later = "'2026-11-01T00:05:00Z'";
            string latest = "'2026-11-01T00:06:00Z'";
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

                // Mux captains with a configDirectory option, the shape the 1.x Mux captain dialog stored.
                foreach (string muxId in _Seed.MuxCaptainIds.Values)
                {
                    string options = _Seed.MuxCaptainDirectories.TryGetValue(muxId, out string? muxDirectory)
                        ? "{\"schemaVersion\":1,\"configDirectory\":\"" + muxDirectory + "\",\"endpoint\":\"upgrade-test\"}"
                        : "{\"schemaVersion\":1,\"endpoint\":\"upgrade-test\"}";
                    await isolated.QueryStringsAsync("UPDATE captains SET runtime = 'Mux', runtime_options_json = '" + options + "' WHERE id = '" + muxId + "'", ct).ConfigureAwait(false);
                }

                // A ladder, a captain restriction with a preference, and an outcome, as 1.7.0 stores them.
                await isolated.QueryStringsAsync("INSERT INTO persona_escalation_rungs (persona_id, rung_order, runtime, minimum_tier) SELECT id, 0, 'ClaudeCode', 'Premium' FROM personas WHERE name = '" + _Seed.PrioritizedPersonaName + "'", ct).ConfigureAwait(false);
                await isolated.QueryStringsAsync("UPDATE vessels SET github_token_override = '" + _VesselToken + "' WHERE id = '" + _Seed.LooseVesselId + "'", ct).ConfigureAwait(false);
                await isolated.QueryStringsAsync("UPDATE vessels SET auto_approve = false WHERE id = '" + _Seed.LooseVesselId + "'", ct).ConfigureAwait(false);
                await isolated.QueryStringsAsync("UPDATE captains SET runtime_options_json = '{\"autoApprove\":false}' WHERE id = '" + _Seed.CaptainId + "'", ct).ConfigureAwait(false);
                await isolated.QueryStringsAsync("UPDATE captains SET allowed_personas = '[\"Worker\",\"" + _Seed.CustomPersonaName + "\"]', preferred_persona = 'Worker' WHERE id = '" + _Seed.CaptainId + "'", ct).ConfigureAwait(false);
                await isolated.QueryStringsAsync("INSERT INTO stage_outcomes (id, tenant_id, mission_id, persona, attempt, rework_round, disposition, suspected_cause, cause_source, is_evaluation, ended_utc, created_utc, last_update_utc) SELECT 'sto_upgrade_seeded', tenant_id, id, persona, 1, 0, 'Completed', 'None', 'Rule', " + (isolated.Type == DatabaseTypeEnum.Postgresql ? "FALSE" : "0") + ", created_utc, created_utc, created_utc FROM missions WHERE id = '" + ids["judge"] + "'", ct).ConfigureAwait(false);

                // A usage snapshot with no login.
                List<string> captainTenant = await isolated.QueryStringsAsync("SELECT tenant_id FROM captains WHERE id = '" + _Seed.CaptainId + "'", ct).ConfigureAwait(false);
                _Seed.CaptainTenantId = captainTenant.Count > 0 ? captainTenant[0] : "";
                AssertFalse(String.IsNullOrEmpty(_Seed.CaptainTenantId), "seeded captain has a tenant");
                _Seed.UsageSnapshotId = "usn_upgrade_seeded_snapshot";
                await isolated.QueryStringsAsync("INSERT INTO usage_snapshots (id, tenant_id, captain_id, harbor_id, host_id, runtime, provider, account_key, captured_utc, received_utc, status, source, windows_json, raw_excerpt, error_code) "
                    + "VALUES ('" + _Seed.UsageSnapshotId + "', '" + _Seed.CaptainTenantId + "', '" + _Seed.CaptainId + "', NULL, 'admiral', 'ClaudeCode', 'Anthropic', 'upgrade-account', "
                    + early + ", " + early + ", 'Ok', 'OAuthEndpoint', NULL, NULL, NULL)", ct).ConfigureAwait(false);

                // Two conversations, one with the auto-approve switch on.
                string on = isolated.Type == DatabaseTypeEnum.Postgresql ? "TRUE" : "1";
                string off = isolated.Type == DatabaseTypeEnum.Postgresql ? "FALSE" : "0";
                foreach (string[] thread in new[] { new[] { "ath_upgrade_auto", on }, new[] { "ath_upgrade_asks", off } })
                    await isolated.QueryStringsAsync("INSERT INTO ask_threads (id, tenant_id, user_id, title, auto_approve, created_utc, last_update_utc) SELECT '" + thread[0] + "', tenant_id, user_id, 'Upgrade " + thread[0] + "', "
                        + thread[1] + ", " + early + ", " + early + " FROM captains WHERE id = '" + _Seed.CaptainId + "'", ct).ConfigureAwait(false);

            _Seed.EventCount = await isolated.CountAsync("events", ct).ConfigureAwait(false);
                List<string> decisions = await isolated.QueryStringsAsync("SELECT COUNT(*) FROM captain_selection_decisions WHERE mission_id = '" + _Seed.MissionStatuses.Keys.First() + "'", ct).ConfigureAwait(false);
                _Seed.BaselineSelectionDecisionCount = decisions.Count > 0 && Int64.TryParse(decisions[0], out long count) ? count : 0;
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
                // The key the server of this data directory uses: plain-text tokens are encrypted under it (AG-8.3).
                driver.Secrets = new SecretProtector(MasterKeyProvider.ForSettings(settings));
                _Seed.BaselineSchemaVersion = await driver.GetSchemaVersionAsync(ct).ConfigureAwait(false);
                int latest = driver.GetLatestSchemaVersion();
                AssertTrue(_Seed.BaselineSchemaVersion > 0, "baseline left a migrated schema");
                await MinimumUpgradeSource.RequireAsync(driver, isolated.Settings, ct).ConfigureAwait(false);
                AssertTrue(_Seed.BaselineSchemaVersion < latest, "baseline schema v" + _Seed.BaselineSchemaVersion + " is older than the current v" + latest);

                // The same steps the Admiral runs at startup, before its health loop can touch the data.
                MigrationBackupService backups = new MigrationBackupService(settings, QuietLogging(), null, _ => null);
                bool upgradeTo20 = latest > MigrationBackupService.LastSchemaVersionBefore20 && _Seed.BaselineSchemaVersion <= MigrationBackupService.LastSchemaVersionBefore20;
                if (upgradeTo20 && isolated.Type == DatabaseTypeEnum.Postgresql)
                {
                    await AssertThrowsAsync<MigrationBackupRequiredException>(() => backups.PrepareAsync(driver, ct), "the upgrade to 2.0 needs a confirmed backup").ConfigureAwait(false);
                    settings.Database.ConfirmedBackupForSchemaVersion = latest;
                }

                _BackupResult = await backups.MigrateAsync(driver, ct).ConfigureAwait(false);
                AssertEqual(upgradeTo20, _BackupResult.IsUpgradeTo20, "upgrade to 2.0 recognized");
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

                    Mission escalatedText = (await db.Missions.ReadAsync(_Seed.MarkerMissionIds["escalated"], ct).ConfigureAwait(false))!;
                    AssertTrue(escalatedText.Description!.Contains("## Escalated to opus", StringComparison.Ordinal), "escalated description kept");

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

                AssertEqual(Constants.SystemTenantId, _Seed.CaptainTenantId, "the API key of the baseline acted in ten_system");
                Employee? custom = await db.Employees.ReadByNameAsync(Constants.DefaultTenantId, _Seed.CustomPersonaName, ct).ConfigureAwait(false);
                AssertNotNull(custom, "custom persona");
                AssertEqual(_Seed.CustomPersonaDescription, custom!.Description, "custom persona edit");
                Employee? editedBuiltIn = await db.Employees.ReadByNameAsync(Constants.DefaultTenantId, _Seed.EditedBuiltInPersonaName, ct).ConfigureAwait(false);
                AssertEqual(_Seed.EditedBuiltInPersonaDescription, editedBuiltIn!.Description, "built-in persona edit");

                Pipeline? pipeline = await db.Pipelines.ReadByNameAsync(_Seed.CustomPipelineName, ct).ConfigureAwait(false);
                AssertNotNull(pipeline, "custom pipeline");
                AssertEqual(_Seed.CustomPipelineDescription, pipeline!.Description, "custom pipeline edit");
                AssertEqual(String.Join(",", _Seed.CustomPipelineStagePersonas.Select(OfKey)), String.Join(",", pipeline.Stages.OrderBy(s => s.Order).Select(s => s.EmployeeName)), "custom pipeline stages");
                Pipeline? editedPipeline = await db.Pipelines.ReadByNameAsync(_Seed.EditedBuiltInPipelineName, ct).ConfigureAwait(false);
                AssertEqual(_Seed.EditedBuiltInPipelineDescription, editedPipeline!.Description, "built-in pipeline edit");

                AssertEqual(_Seed.OverriddenTemplateContent, (await db.PromptTemplates.ReadByNameAsync(_Seed.OverriddenTemplateName, ct).ConfigureAwait(false))!.Content, "template override");
                AssertEqual(_Seed.OverriddenPersonaTemplateContent, (await db.PromptTemplates.ReadByNameAsync(_Seed.OverriddenPersonaTemplateName, ct).ConfigureAwait(false))!.Content, "persona template override");
                AssertEqual(_Seed.CustomTemplateContent, (await db.PromptTemplates.ReadByNameAsync(_Seed.CustomTemplateName, ct).ConfigureAwait(false))!.Content, "custom template");

                foreach (string signalId in _Seed.SignalIds)
                {
                    ArmadaEvent? carried = await db.Events.ReadAsync("evt_" + signalId, ct).ConfigureAwait(false);
                    AssertEqual("signal.sent", carried?.EventType, "signal " + signalId + " became an event");
                }

                Objective? objective = await db.Objectives.ReadAsync(_Seed.ObjectiveId, ct).ConfigureAwait(false);
                AssertNotNull(objective, "objective");
                AssertEqual(_Seed.ObjectiveTitle, objective!.Title, "objective title");

                AssertNotNull(await db.Tenants.ReadAsync(_Seed.TenantId, ct).ConfigureAwait(false), "second tenant");
                AssertNotNull(await db.Users.ReadByIdAsync(_Seed.UserId, ct).ConfigureAwait(false), "tenant user");
                Credential? credential = await db.Credentials.ReadByIdAsync(_Seed.CredentialId, ct).ConfigureAwait(false);
                AssertNull(credential!.BearerToken, "no token is stored in the clear");
                AssertEqual(Armada.Core.Services.CredentialTokens.Hash(_Seed.BearerToken), credential.TokenHash, "the token's hash");
                AssertTrue(credential.IssuedBeforeUpgrade, "marked for replacement");
                AssertEqual(_Seed.TenantId, (await db.Fleets.ReadAsync(_Seed.TenantFleetId, ct).ConfigureAwait(false))!.TenantId, "tenant fleet ownership");

                await VerifyLoginUpgradeInDatabaseAsync(db, isolated, ct).ConfigureAwait(false);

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
            EnumerationResult<Vessel> fleetVessels = await GetAsync<EnumerationResult<Vessel>>(api, "/api/v1/vessels?fleetId=" + _Seed.FleetId + "&maxResults=100").ConfigureAwait(false);
            AssertTrue(fleetVessels.Objects.Any(v => v.Id == _Seed.VesselId), "fleet's vessels page includes its vessel via API");
            Vessel vessel = await GetAsync<Vessel>(api, "/api/v1/vessels/" + _Seed.VesselId).ConfigureAwait(false);
            AssertEqual(_Seed.VesselName, vessel.Name, "vessel via API");
            AssertEqual(1, vessel.MaxParallelVoyages, "a serial vessel keeps one voyage at a time");
            AssertEqual(1, vessel.MaxParallelMissionsPerVoyage, "a serial vessel keeps one mission at a time");
            Vessel loose = await GetAsync<Vessel>(api, "/api/v1/vessels/" + _Seed.LooseVesselId).ConfigureAwait(false);
            AssertEqual(0, loose.MaxParallelVoyages, "an unlimited vessel stays unlimited");
            Vessel token = (await _Current.Server!.Database.Vessels.ReadAsync(_Seed.LooseVesselId, ct).ConfigureAwait(false))!;
            AssertEqual(_VesselToken, await EntitySecrets.ReadTokenAsync(_Current.Server.Database, token, ct).ConfigureAwait(false), "its GitHub token works, now from the vault");
            AssertEqual(1, (await isolated.QueryStringsAsync("SELECT id FROM secrets WHERE encrypted_value IS NOT NULL AND encrypted_value NOT LIKE '%" + _VesselToken + "%'", ct).ConfigureAwait(false)).Count, "stored encrypted");
            AssertEqual(0, loose.MaxParallelMissionsPerVoyage, "an unlimited vessel stays unlimited");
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
            await VerifyLoginUpgradeThroughApiAsync(api).ConfigureAwait(false);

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
                EnumerationResult<Fleet> fleets = await GetAsync<EnumerationResult<Fleet>>(tenantApi, "/api/v1/fleets?maxResults=100").ConfigureAwait(false);
                AssertTrue(fleets.Objects.Any(f => f.Id == _Seed.TenantFleetId), "tenant credential sees its fleet");
                AssertFalse(fleets.Objects.Any(f => f.Id == _Seed.FleetId), "tenant credential does not see the other tenant's fleet");
            }
        }

        private async Task VerifyTemplatesAndBuiltInsAsync(CancellationToken ct)
        {
            using HttpClient api = await BaselineOwnerAsync(ct).ConfigureAwait(false);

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
            AssertTrue(full.Stages.Any(s => DutyResolver.Of(s) == DutyEnum.Record), "built-in FullPipeline upgraded with the Recorder stage: " + String.Join(", ", full.Stages.Select(s => s.EmployeeName + " " + s.Duty)));
            Pipeline editedPipeline = await GetAsync<Pipeline>(api, "/api/v1/pipelines/" + _Seed.EditedBuiltInPipelineName).ConfigureAwait(false);
            AssertEqual(_Seed.EditedBuiltInPipelineDescription, editedPipeline.Description, "edited built-in pipeline kept after seeding");
            Employee editedPersona = await GetAsync<Employee>(api, "/api/v1/employees/by-name/" + _Seed.EditedBuiltInPersonaName).ConfigureAwait(false);
            AssertEqual(_Seed.EditedBuiltInPersonaDescription, editedPersona.Description, "edited built-in persona kept after seeding");
            Employee legacy = await GetAsync<Employee>(api, "/api/v1/employees/by-name/" + _Seed.CustomPersonaName).ConfigureAwait(false);
            AssertEqual(_Seed.CustomPersonaDefaultCaptainId, legacy.DefaultCaptainId, "legacy captain preference preserved");
            AssertEqual("employee.judge", legacy.PromptTemplateName, "the persona follows its renamed template");
            AssertEqual(0, legacy.CaptainPriorities.Count, "upgraded personas receive empty priorities");
            AssertEqual(EmployeePriorityAvailabilityEnum.FallThrough, legacy.PriorityAvailability);
            AssertEqual(EmployeePriorityExhaustionEnum.Wait, legacy.PriorityExhaustion);
            Employee configured = await SendAsync<Employee>(api, HttpMethod.Put, "/api/v1/employees/" + legacy.Id, new
            {
                CaptainPriorities = new object[] { new { Runtime = "Mux", Model = "gpt-oss:120b", Endpoint = "upgrade-test" } },
                PriorityAvailability = "WaitForFirstPriority", PriorityExhaustion = "Wait", DefaultCaptainId = legacy.DefaultCaptainId
            }).ConfigureAwait(false);
            AssertEqual(1, configured.CaptainPriorities.Count);
            Employee persisted = await GetAsync<Employee>(api, "/api/v1/employees/by-name/" + _Seed.CustomPersonaName).ConfigureAwait(false);
            AssertEqual("upgrade-test", persisted.CaptainPriorities[0].Endpoint, "new relational hierarchy persists after legacy migration");
            AssertEqual(EmployeePriorityAvailabilityEnum.WaitForFirstPriority, persisted.PriorityAvailability);
            Employee recorder = await GetAsync<Employee>(api, "/api/v1/employees/by-name/Recorder").ConfigureAwait(false);
            AssertEqual("Technical Writer", recorder.Name, "the old name finds the built-in persona under its new name");

            // The upgrade gives the company structure, and asks nobody about it.
            Armada.Core.Models.CompanyReorganizationPlan company = await GetAsync<Armada.Core.Models.CompanyReorganizationPlan>(api, "/api/v1/organization/company-structure").ConfigureAwait(false);
            AssertTrue(company.InPlace, "every built-in employee has its place: " + company.Describe());
            AssertNull(company.ProposalId, "and there is no Needs You item");
            Employee ceo = await GetAsync<Employee>(api, "/api/v1/employees/by-name/CEO").ConfigureAwait(false);
            AssertEqual(ceo.Id, legacy.ParentEmployeeId, "a custom persona reports to the CEO");
            AssertEqual("Principal Architect", editedPersona.Name, "the edited built-in persona has its new name");

            EnumerationResult<FleetAction> actions = await SendAsync<EnumerationResult<FleetAction>>(api, HttpMethod.Post, "/api/v1/fleet-actions/enumerate", new { MaxResults = 100 }).ConfigureAwait(false);
            AssertTrue(actions.Objects.Any(a => a.IsBuiltIn), "built-in fleet actions seeded for existing tenants");
        }

        private async Task VerifyLoginUpgradeInDatabaseAsync(DatabaseDriver db, IsolatedTestDatabase isolated, CancellationToken ct)
        {
            // Every captain that existed before 1.6.0 and is not a Mux captain with a directory keeps running with no login.
            Captain? plainCaptain = await db.Captains.ReadAsync(_Seed.CaptainId, ct).ConfigureAwait(false);
            AssertNull(plainCaptain!.LoginId, "a pre-1.6.0 Claude Code captain has no login");

            // Nothing binds a captain that got its configDirectory option after migration 145 ran: it keeps the option, so the
            // directory is not lost, and it cannot launch until it has a login.
            foreach (KeyValuePair<string, string> mux in _Seed.MuxCaptainIds)
            {
                Captain? muxCaptain = await db.Captains.ReadAsync(mux.Value, ct).ConfigureAwait(false);
                AssertNotNull(muxCaptain, "Mux captain " + mux.Key);
                AssertEqual(AgentRuntimeEnum.Mux, muxCaptain!.Runtime, mux.Key + " runtime");
                _Seed.MuxCaptainDirectories.TryGetValue(mux.Value, out string? directory);
                AssertNull(RemovedMuxConfigDirectory.Read(muxCaptain), mux.Key + " option is gone");
                AssertContains("upgrade-test", muxCaptain.RuntimeOptionsJson!, mux.Key + " keeps its other options");
                RuntimeLogin? login = muxCaptain.LoginId == null ? null : await db.RuntimeLogins.ReadAsync(muxCaptain.LoginId, ct).ConfigureAwait(false);
                AssertEqual(directory, login?.ConfigDirectory, mux.Key + " has a login for its directory");
            }

            // The voyage's assignments stay ordered rows, field for field.
            List<CaptainAssignmentOverride> rows = await db.Voyages.ReadCaptainAssignmentsAsync(_Seed.AssignedVoyageId, ct).ConfigureAwait(false);
            AssertAssignmentsMatch(_Seed.AssignedVoyageAssignments, rows, "voyage assignment rows");
            List<CaptainAssignmentOverride> none = await db.Voyages.ReadCaptainAssignmentsAsync(_Seed.BareVoyageId, ct).ConfigureAwait(false);
            AssertEqual(0, none.Count, "a voyage without assignments gets no rows");

            // Persona priorities and policies survive unchanged; the new matchers are empty.
            Employee? prioritized = await db.Employees.ReadByNameAsync(Constants.DefaultTenantId, _Seed.PrioritizedPersonaName, ct).ConfigureAwait(false);
            AssertPrioritiesMatch(prioritized, "database");

            // Migration 150: the earlier snapshot reads as captured under the host default login.
            List<string> nullLogin = await isolated.QueryStringsAsync("SELECT COUNT(*) FROM usage_snapshots WHERE id = '" + _Seed.UsageSnapshotId + "' AND login_id IS NULL", ct).ConfigureAwait(false);
            AssertEqual("1", nullLogin[0], "usage_snapshots.login_id exists and is null for a pre-1.6.0 snapshot");
            UsageSnapshot? snapshot = await db.UsageSnapshots.ReadAsync(_Seed.UsageSnapshotId, Constants.DefaultTenantId, ct).ConfigureAwait(false);
            AssertNotNull(snapshot, "pre-1.6.0 usage snapshot");
            AssertNull(snapshot!.LoginId, "snapshot login");
            AssertEqual(_Seed.CaptainId, snapshot.CaptainId, "snapshot captain");
            AssertEqual(UsageSnapshotStatusEnum.Ok, snapshot.Status, "snapshot status");
        }

        private async Task VerifyMoveAsync(CancellationToken ct)
        {
            IsolatedTestDatabase isolated = RequireDatabase();
            using DatabaseDriver db = DatabaseDriverFactory.Create(isolated.Settings, QuietLogging());

            // One employee per persona, with the same definition; the persona tables are gone.
            UpgradeReport? report = await db.UpgradeReports.ReadLatestAsync(ct).ConfigureAwait(false);
            AssertNotNull(report, "the upgrade left a report");
            AssertEqual(UpgradeReportStatusEnum.Completed, report!.Status, "report status");
            AssertEqual(_Seed.BaselineSchemaVersion, report.FromSchemaVersion, "report names the schema it came from");
            AssertNotNull(report.FromProductVersion, "and the release");
            AssertTrue(report.Detail.Employees.Count >= 10, "the built-in and the seeded personas moved");
            HashSet<string> stored = new HashSet<string>(await isolated.QueryStringsAsync("SELECT id FROM employees", ct).ConfigureAwait(false), StringComparer.Ordinal);
            AssertEqual(report.Detail.Employees.Count, report.Detail.Employees.Select(e => e.EmployeeId).Distinct(StringComparer.Ordinal).Count(), "one employee per persona");
            AssertTrue(report.Detail.Employees.All(e => stored.Contains(e.EmployeeId)), "and each of them is stored");
            AssertEqual(await isolated.CountAsync("employees", ct).ConfigureAwait(false), await isolated.CountAsync("employee_revisions", ct).ConfigureAwait(false), "one revision each");
            AssertNotNull(_BackupResult?.UpgradeCheck, "the check ran on the baseline's schema");
            AssertEqual((long)report.Detail.Employees.Count, _BackupResult!.UpgradeCheck!.Moves.Single(m => m.Name == "personas to become employees").Count, "and said how many would move");

            Employee? custom = await db.Employees.ReadByNameAsync(Constants.DefaultTenantId, _Seed.CustomPersonaName, ct).ConfigureAwait(false);
            AssertNotNull(custom, _Seed.CustomPersonaName + " in tenant " + Constants.DefaultTenantId + "; moved: " + string.Join(", ", report.Detail.Employees.Select(e => e.TenantId + "/" + e.EmployeeName)));
            AssertEqual(_Seed.CustomPersonaDescription, custom.Description, "custom description");
            AssertEqual(_Seed.CustomPersonaDefaultCaptainId, custom.DefaultCaptainId, "custom default captain");
            AssertEqual(DutyEnum.Judge, custom.Duties.Single(), "custom duty");
            Employee architect = (await db.Employees.ReadByNameAsync(Constants.DefaultTenantId, _Seed.EditedBuiltInPersonaName, ct).ConfigureAwait(false))!;
            AssertEqual(_Seed.EditedBuiltInPersonaDescription, architect.Description, "edited built-in description");
            AssertEqual(DutyEnum.Plan, architect.Duties.Single(), "Architect plans");
            AssertTrue(architect.IsBuiltIn, "and stays built in");

            // The API key worked in the system tenant, which got copies of the built-in personas; work used this one, so it
            // keeps that work in default under another name.
            Employee own = (await db.Employees.ReadByNameAsync(Constants.DefaultTenantId, _Seed.EditedBuiltInPersonaName + " (system)", ct).ConfigureAwait(false))!;
            AssertNotEqual(architect.Id, own.Id, "each tenant had its own");
            AssertEqual(_Seed.EditedBuiltInPersonaDescription, own.Description, "with the same text");
            AssertFalse(own.IsBuiltIn, "default has one built-in Architect");
            Employee prioritized = (await db.Employees.ReadByNameAsync(Constants.DefaultTenantId, _Seed.PrioritizedPersonaName, ct).ConfigureAwait(false))!;
            AssertEqual(_Seed.PrioritizedPersonaPriorities.Count, prioritized.CaptainPriorities.Count, "priorities");
            AssertEqual("gpt-oss:120b", prioritized.CaptainPriorities[0].Model, "first priority");
            AssertEqual(_Seed.PrioritizedPersonaAvailability, prioritized.PriorityAvailability, "availability policy");
            AssertEqual(_Seed.PrioritizedPersonaExhaustion, prioritized.PriorityExhaustion, "exhaustion policy");
            AssertEqual(CaptainTierEnum.Premium, prioritized.Ladder.Single().MinimumTier, "ladder");

            // Every reference of the seeded rows.
            string named = "SELECT COUNT(*) FROM ";
            foreach (string query in new[]
            {
                named + "missions WHERE employee_name IS NOT NULL AND employee_name <> '' AND employee_id IS NULL",
                named + "pipeline_stages WHERE employee_id IS NULL OR duty IS NULL",
                named + "stage_outcomes WHERE employee_id IS NULL",
                named + "voyage_captain_assignments WHERE employee_id IS NULL AND employee_name <> '*'"
            })
                AssertEqual("0", (await isolated.QueryStringsAsync(query, ct).ConfigureAwait(false))[0], query);
            List<string> judge = await isolated.QueryStringsAsync("SELECT e.name FROM missions m JOIN employees e ON e.id = m.employee_id WHERE m.id = '" + _Seed.MarkerMissionIds["judge"] + "'", ct).ConfigureAwait(false);
            AssertEqual(OfKey("Judge"), judge.Single(), "the Judge mission has the Judge");
            AssertEqual(OfKey("Judge"), (await isolated.QueryStringsAsync("SELECT e.name FROM stage_outcomes o JOIN employees e ON e.id = o.employee_id WHERE o.id = 'sto_upgrade_seeded'", ct).ConfigureAwait(false)).Single(), "and so has its outcome");
            AssertEqual("Build,Judge", string.Join(",", await isolated.QueryStringsAsync("SELECT duty FROM captain_allowed_duties WHERE captain_id = '" + _Seed.CaptainId + "' ORDER BY duty", ct).ConfigureAwait(false)), "allowed duties");
            AssertTrue(report.Detail.Findings.Any(f => f.Kind == UpgradeFindingKindEnum.CaptainPreference), "the preference is reported");

            // The auto-approve switches are a captain's policy and a vessel's rule.
            AssertEqual("Refuse", (await isolated.QueryStringsAsync("SELECT cli_permission_policy FROM captains WHERE id = '" + _Seed.CaptainId + "'", ct).ConfigureAwait(false)).Single(), "the captain's switch is its policy");
            AssertEqual("Deny", (await isolated.QueryStringsAsync("SELECT action FROM cli_permission_rules WHERE scope = 'Vessel' AND pattern = '*' AND vessel_id = '" + _Seed.LooseVesselId + "'", ct).ConfigureAwait(false)).Single(), "the vessel's switch is a rule");
            AssertEqual(3, report.Detail.Findings.Count(f => f.Kind == UpgradeFindingKindEnum.AutoApprove), "both switches and the conversation are reported");

            // A conversation's switch becomes a notice to its owner, and no authority.
            AssertEqual("ath_upgrade_auto", string.Join(",", await isolated.QueryStringsAsync("SELECT entity_id FROM events WHERE event_type = 'conversation.auto_approve_removed'", ct).ConfigureAwait(false)), "one notice, about the conversation that had it on");
            AssertEqual(2, (await isolated.QueryStringsAsync("SELECT id FROM conversations WHERE id LIKE 'ath_upgrade_%'", ct).ConfigureAwait(false)).Count, "both conversations are kept");

            // The columns nothing reads are gone.
            List<string> schema = await isolated.SnapshotSchemaAsync(ct).ConfigureAwait(false);
            foreach (string column in new[] { "voyages.captain_overrides_json:", "voyages.auto_push:", "voyages.auto_create_pull_requests:", "vessels.auto_approve:", "conversations.auto_approve:", "personas.", "persona_captain_priorities.", "persona_escalation_rungs.", "captains.allowed_personas:", "captains.preferred_persona:" })
                AssertFalse(schema.Any(line => line.StartsWith(column, StringComparison.Ordinal)), column + " is dropped");
            // AG-3.17 drops the planning and refinement tables and columns the baseline has (1.7.0 kept planning sessions in
            // SQLite only, so PostgreSQL reports fewer); the other drops are those of the 2.0 move, named here, with the signals table of AG-7.18.
            string[] planningDrops = new[] { "table planning_session_messages", "table planning_sessions", "table objective_refinement_messages", "table objective_refinement_sessions", "column voyages.source_planning_session_id", "column voyages.source_planning_message_id", "column objectives.planning_session_ids_json", "column objectives.refinement_session_ids_json" };
            string[] vaultDrops = new[] { "column model_endpoints.api_key", "column vessels.github_token_override", "column workflow_profiles.required_secrets_json" };
            foreach (string drop in vaultDrops) AssertTrue(report.Detail.Dropped.Contains(drop), drop);
            // AG-2.27 drops tenant_create_requests, which only a 1.8.0 baseline has.
            const string createRequestsDrop = "table tenant_create_requests";
            string[] moveDrops = new[] { "column conversations.auto_approve", "column voyages.captain_overrides_json", "column voyages.auto_push", "column voyages.auto_create_pull_requests", "table persona_captain_priorities", "table persona_escalation_rungs", "table personas", "column captains.allowed_personas", "column captains.preferred_persona", "column credentials.bearer_token", "column vessels.auto_approve", "table signals" };
            AssertEqual(string.Join(", ", moveDrops.OrderBy(d => d, StringComparer.Ordinal)),
                string.Join(", ", report.Detail.Dropped.Where(d => !planningDrops.Contains(d) && !vaultDrops.Contains(d) && d != createRequestsDrop).OrderBy(d => d, StringComparer.Ordinal)), "the drops of the 2.0 move, by name");
            AssertFalse(schema.Any(line => line.StartsWith("tenant_create_requests.", StringComparison.Ordinal)), "tenant_create_requests is dropped");
            foreach (string required in new[] { "table objective_refinement_messages", "table objective_refinement_sessions", "column objectives.planning_session_ids_json", "column objectives.refinement_session_ids_json", "table signals" })
                AssertTrue(report.Detail.Dropped.Contains(required), required + " is reported dropped");
            foreach (string table in new[] { "planning_sessions.", "planning_session_messages.", "objective_refinement_sessions.", "objective_refinement_messages." })
                AssertFalse(schema.Any(line => line.StartsWith(table, StringComparison.Ordinal)), table + " is dropped");
        }

        private async Task VerifySystenAsync(CancellationToken ct)
        {
            IsolatedTestDatabase isolated = RequireDatabase();
            using DatabaseDriver db = DatabaseDriverFactory.Create(isolated.Settings, QuietLogging());

            // Nothing that the API key created is left in ten_system: only the system identity itself.
            foreach (string table in new[] { "fleets", "vessels", "captains", "missions", "voyages", "merge_entries", "events", "request_history", "employees", "employee_revisions", "pipelines", "prompt_templates", "conversations", "runtime_logins", "usage_snapshots", "stage_outcomes" })
                AssertEqual("0", (await isolated.QueryStringsAsync("SELECT COUNT(*) FROM " + table + " WHERE tenant_id = '" + Constants.SystemTenantId + "'", ct).ConfigureAwait(false))[0], table + " left in ten_system");
            AssertEqual(Constants.SystemUserId, string.Join(",", await isolated.QueryStringsAsync("SELECT id FROM users WHERE tenant_id = '" + Constants.SystemTenantId + "'", ct).ConfigureAwait(false)), "system@armada stays");
            AssertNotNull(await db.Tenants.ReadAsync(Constants.SystemTenantId, ct).ConfigureAwait(false), "and so does its tenant");
            AssertEqual(Constants.DefaultTenantId, (await db.Fleets.ReadAsync(_Seed.FleetId, ct).ConfigureAwait(false))!.TenantId, "the fleet of the API key");
            AssertEqual(Constants.DefaultTenantId, (await db.Missions.ReadAsync(_Seed.MissionStatuses.Keys.First(), ct).ConfigureAwait(false))!.TenantId, "its missions");
            AssertEqual(Constants.SystemUserId, (await db.Fleets.ReadAsync(_Seed.FleetId, ct).ConfigureAwait(false))!.UserId, "with system@armada as owner");
            AssertEqual(_Seed.TenantId, (await db.Fleets.ReadAsync(_Seed.TenantFleetId, ct).ConfigureAwait(false))!.TenantId, "another tenant keeps its own");

            // A name default has already: both are kept, and the one of the API key is renamed.
            Employee twin = (await db.Employees.ReadByNameAsync(Constants.DefaultTenantId, _Seed.TwinPersonaName, ct).ConfigureAwait(false))!;
            Employee twinOfKey = (await db.Employees.ReadByNameAsync(Constants.DefaultTenantId, _Seed.TwinPersonaName + " (system)", ct).ConfigureAwait(false))!;
            AssertEqual("of default", twin.Description, "default keeps its name");
            AssertEqual("of the API key", twinOfKey.Description, "the API key's employee is renamed");
            AssertEqual("of the API key", (await db.Pipelines.ReadByNameAsync(Constants.DefaultTenantId, _Seed.TwinPipelineName + " (system)", ct).ConfigureAwait(false))!.Description, "and so is its pipeline");
            AssertEqual("of default", (await db.Pipelines.ReadByNameAsync(Constants.DefaultTenantId, _Seed.TwinPipelineName, ct).ConfigureAwait(false))!.Description, "default keeps its pipeline");

            // A built-in copy that work used keeps it under another name; one that nothing used is gone, default has its own.
            List<string> worker = await isolated.QueryStringsAsync("SELECT e.name FROM missions m JOIN employees e ON e.id = m.employee_id WHERE m.id = '" + _Seed.MarkerMissionIds["slice0"] + "'", ct).ConfigureAwait(false);
            AssertEqual("Worker (system)", worker.Single(), "a slice keeps the Worker it ran as");
            AssertEqual("Worker (system)", (await isolated.QueryStringsAsync("SELECT employee_name FROM missions WHERE id = '" + _Seed.MarkerMissionIds["slice0"] + "'", ct).ConfigureAwait(false)).Single(), "and says so");
            AssertEqual("0", (await isolated.QueryStringsAsync("SELECT COUNT(*) FROM employees WHERE name = 'Linter (system)'", ct).ConfigureAwait(false))[0], "an unused copy is removed");
            AssertEqual("1", (await isolated.QueryStringsAsync("SELECT COUNT(*) FROM employees WHERE name = 'Linter' AND tenant_id = '" + Constants.DefaultTenantId + "'", ct).ConfigureAwait(false))[0], "default keeps its Linter");

            UpgradeReport report = (await db.UpgradeReports.ReadLatestAsync(ct).ConfigureAwait(false))!;
            List<UpgradeFinding> moved = report.Detail.Findings.Where(f => f.Kind == UpgradeFindingKindEnum.SystemTenantMoved).ToList();
            foreach (string subject in new[] { "employee " + _Seed.TwinPersonaName, "pipeline " + _Seed.TwinPipelineName, "employee Worker", "built-in employees" })
                AssertTrue(moved.Any(f => f.Subject == subject), "the report names " + subject + "; it has: " + string.Join("; ", moved.Select(f => f.Subject)));
            AssertEqual(UpgradeFindingSeverityEnum.Info, moved.Single(f => f.Subject == "built-in employees").Severity, "a removed copy needs nothing");
            AssertContains("UpgradeTwin (system)", moved.Single(f => f.Subject == "employee " + _Seed.TwinPersonaName).Message, "the finding gives the new name");
            AssertTrue(report.Detail.Counts.Single(c => c.Name == "records moved from ten_system to default").Count > 0, "the report counts the move");
            AssertFalse(report.Detail.Employees.Any(e => e.TenantId == Constants.SystemTenantId), "the report says where each employee is now");
            AssertTrue(report.Detail.Employees.Any(e => e.EmployeeName == _Seed.TwinPersonaName + " (system)"), "and under which name");
        }

        private async Task VerifyLoginUpgradeThroughApiAsync(HttpClient api)
        {
            Captain plainCaptain = await GetAsync<Captain>(api, "/api/v1/captains/" + _Seed.CaptainId).ConfigureAwait(false);
            AssertNull(plainCaptain.LoginId, "API: a pre-1.6.0 captain has no login");
            VoyageProgress voyage = await GetAsync<VoyageProgress>(api, "/api/v1/voyages/" + _Seed.AssignedVoyageId).ConfigureAwait(false);
            AssertNotNull(voyage.Voyage, "API: assigned voyage");
            AssertAssignmentsMatch(_Seed.AssignedVoyageAssignments, voyage.Voyage.CaptainAssignments, "API voyage assignments");
            using HttpClient owner = await BaselineOwnerAsync(CancellationToken.None).ConfigureAwait(false);
            Employee prioritized = await GetAsync<Employee>(owner, "/api/v1/employees/by-name/" + _Seed.PrioritizedPersonaName).ConfigureAwait(false);
            AssertPrioritiesMatch(prioritized, "API");
        }

        private void AssertPrioritiesMatch(Employee? persona, string where)
        {
            AssertNotNull(persona, where + ": prioritized persona");
            AssertEqual(_Seed.PrioritizedPersonaAvailability, persona!.PriorityAvailability, where + ": availability policy");
            AssertEqual(_Seed.PrioritizedPersonaExhaustion, persona.PriorityExhaustion, where + ": exhaustion policy");
            AssertEqual(_Seed.CaptainId, persona.DefaultCaptainId, where + ": default captain");
            AssertEqual(_Seed.PrioritizedPersonaPriorities.Count, persona.CaptainPriorities.Count, where + ": priority count");
            for (int i = 0; i < persona.CaptainPriorities.Count; i++)
            {
                EmployeeCaptainPriority expected = _Seed.PrioritizedPersonaPriorities[i];
                EmployeeCaptainPriority actual = persona.CaptainPriorities[i];
                AssertEqual(expected.Runtime, actual.Runtime, where + ": priority " + i + " runtime");
                AssertEqual(expected.Model, actual.Model, where + ": priority " + i + " model");
                AssertEqual(expected.Endpoint, actual.Endpoint, where + ": priority " + i + " endpoint");
                AssertEqual(expected.MinimumTier, actual.MinimumTier, where + ": priority " + i + " minimum tier");
                AssertNull(actual.CaptainId, where + ": priority " + i + " has no captain matcher");
                AssertNull(actual.LoginId, where + ": priority " + i + " has no login matcher");
            }
        }

        /// <summary>
        /// The name after the upgrade of an employee that the API key's records use. The API key worked in ten_system with
        /// copies of the built-in personas; the upgrade keeps a copy that work used under the name with " (system)", since
        /// default has the built-in employee of that name.
        /// </summary>
        private static string OfKey(string name)
        {
            return name.StartsWith("Upgrade", StringComparison.Ordinal) ? name : name + " (system)";
        }

        private static void AssertAssignmentsMatch(List<CaptainAssignmentOverride> expected, List<CaptainAssignmentOverride> actual, string where)
        {
            AssertEqual(expected.Count, actual.Count, where + ": count");
            for (int i = 0; i < expected.Count; i++)
            {
                AssertEqual(OfKey(expected[i].EmployeeName), actual[i].EmployeeName, where + " " + i + ": employee");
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

        /// <summary>
        /// A client signed in as the administrator of the tenant default. The API key of 1.x acted as the system user in a
        /// tenant of its own; the upgrade moved what it created to default, where names are looked up for this person.
        /// </summary>
        private async Task<HttpClient> BaselineOwnerAsync(CancellationToken ct)
        {
            InProcessArmadaServer current = RequireCurrent();
            TestAdmin owner = await TestAdmin.SignInAsync(current.Server!, Constants.DefaultTenantId, Constants.DefaultUserId, ct).ConfigureAwait(false);
            HttpClient client = new HttpClient { BaseAddress = new Uri(current.BaseUrl), Timeout = TimeSpan.FromSeconds(60) };
            owner.SignIn(client);
            return client;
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
