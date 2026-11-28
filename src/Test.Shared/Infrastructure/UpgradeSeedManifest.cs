namespace Test.Shared.Infrastructure
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What the upgrade suite seeded through the baseline Admiral's API, and what it expects to find after the
    /// current build migrates the same database.
    /// </summary>
    public sealed class UpgradeSeedManifest
    {
        /// <summary>
        /// Version the baseline reported from /api/v1/status/health.
        /// </summary>
        public string BaselineVersion { get; set; } = "";

        /// <summary>
        /// Schema version the baseline left in the database.
        /// </summary>
        public int BaselineSchemaVersion { get; set; } = 0;

        /// <summary>
        /// Seeded fleet (admin tenant).
        /// </summary>
        public string FleetId { get; set; } = "";

        /// <summary>
        /// Fleet name.
        /// </summary>
        public string FleetName { get; set; } = "";

        /// <summary>
        /// Fleet description after the edit made on the baseline.
        /// </summary>
        public string FleetDescription { get; set; } = "";

        /// <summary>
        /// Vessel in the seeded fleet.
        /// </summary>
        public string VesselId { get; set; } = "";

        /// <summary>
        /// Vessel name.
        /// </summary>
        public string VesselName { get; set; } = "";

        /// <summary>
        /// Vessel repository URL.
        /// </summary>
        public string VesselRepoUrl { get; set; } = "";

        /// <summary>
        /// Vessel project context.
        /// </summary>
        public string VesselProjectContext { get; set; } = "";

        /// <summary>
        /// Vessel without a fleet.
        /// </summary>
        public string LooseVesselId { get; set; } = "";

        /// <summary>
        /// Captain created on the baseline.
        /// </summary>
        public string CaptainId { get; set; } = "";

        /// <summary>
        /// Expected status of every seeded mission, keyed by mission ID.
        /// </summary>
        public Dictionary<string, MissionStatusEnum> MissionStatuses { get; set; } = new Dictionary<string, MissionStatusEnum>();

        /// <summary>
        /// Missions seeded with the pre-1.5.0 text markers that migration 133 backfills into typed columns, keyed by
        /// role: escalated, architect, slice0, slice1, slice2, judge.
        /// </summary>
        public Dictionary<string, string> MarkerMissionIds { get; set; } = new Dictionary<string, string>();

        /// <summary>Statuses the baseline refused to reach through manual transitions; their missions hold the last status reached.</summary>
        public List<MissionStatusEnum> UnreachableStatuses { get; set; } = new List<MissionStatusEnum>();

        /// <summary>
        /// Title of every seeded mission, keyed by mission ID.
        /// </summary>
        public Dictionary<string, string> MissionTitles { get; set; } = new Dictionary<string, string>();

        /// <summary>
        /// Voyage created with missions.
        /// </summary>
        public string VoyageId { get; set; } = "";

        /// <summary>
        /// Missions dispatched with <see cref="VoyageId"/>.
        /// </summary>
        public List<string> VoyageMissionIds { get; set; } = new List<string>();

        /// <summary>
        /// Voyage created without missions.
        /// </summary>
        public string BareVoyageId { get; set; } = "";

        /// <summary>
        /// Merge queue entries and their status as read back from the baseline, keyed by entry ID.
        /// </summary>
        public Dictionary<string, string> MergeEntryStatuses { get; set; } = new Dictionary<string, string>();

        /// <summary>
        /// Custom persona name.
        /// </summary>
        public string CustomPersonaName { get; set; } = "";

        /// <summary>
        /// Custom persona description after its edit.
        /// </summary>
        public string CustomPersonaDescription { get; set; } = "";

        /// <summary>Legacy default captain read back from the baseline, or null for a baseline without that field.</summary>
        public string? CustomPersonaDefaultCaptainId { get; set; } = null;

        /// <summary>
        /// Built-in persona whose description was edited.
        /// </summary>
        public string EditedBuiltInPersonaName { get; set; } = "";

        /// <summary>
        /// Edited built-in persona description.
        /// </summary>
        public string EditedBuiltInPersonaDescription { get; set; } = "";

        /// <summary>
        /// Custom pipeline name.
        /// </summary>
        public string CustomPipelineName { get; set; } = "";

        /// <summary>
        /// Custom pipeline description after its edit.
        /// </summary>
        public string CustomPipelineDescription { get; set; } = "";

        /// <summary>
        /// Persona names of the custom pipeline's stages, in order, after its edit.
        /// </summary>
        public List<string> CustomPipelineStagePersonas { get; set; } = new List<string>();

        /// <summary>
        /// Built-in pipeline whose description was edited.
        /// </summary>
        public string EditedBuiltInPipelineName { get; set; } = "";

        /// <summary>
        /// Edited built-in pipeline description.
        /// </summary>
        public string EditedBuiltInPipelineDescription { get; set; } = "";

        /// <summary>
        /// Built-in non-persona prompt template overridden on the baseline.
        /// </summary>
        public string OverriddenTemplateName { get; set; } = "";

        /// <summary>
        /// Override content.
        /// </summary>
        public string OverriddenTemplateContent { get; set; } = "";

        /// <summary>
        /// Built-in persona prompt template overridden on the baseline.
        /// </summary>
        public string OverriddenPersonaTemplateName { get; set; } = "";

        /// <summary>
        /// Persona override content.
        /// </summary>
        public string OverriddenPersonaTemplateContent { get; set; } = "";

        /// <summary>
        /// Built-in persona template left as shipped (built-in upgrades should apply to it).
        /// </summary>
        public string UntouchedPersonaTemplateName { get; set; } = "";

        /// <summary>
        /// Custom prompt template created on the baseline.
        /// </summary>
        public string CustomTemplateName { get; set; } = "";

        /// <summary>
        /// Custom template content.
        /// </summary>
        public string CustomTemplateContent { get; set; } = "";

        /// <summary>
        /// Prompt template names the baseline had.
        /// </summary>
        public List<string> BaselineTemplateNames { get; set; } = new List<string>();

        /// <summary>
        /// Seeded signals.
        /// </summary>
        public List<string> SignalIds { get; set; } = new List<string>();

        /// <summary>
        /// Seeded objective (backlog item).
        /// </summary>
        public string ObjectiveId { get; set; } = "";

        /// <summary>
        /// Objective title.
        /// </summary>
        public string ObjectiveTitle { get; set; } = "";

        /// <summary>
        /// Second tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// Tenant admin user in the second tenant.
        /// </summary>
        public string UserId { get; set; } = "";

        /// <summary>
        /// Credential of that user.
        /// </summary>
        public string CredentialId { get; set; } = "";

        /// <summary>
        /// Bearer token of that credential.
        /// </summary>
        public string BearerToken { get; set; } = "";

        /// <summary>
        /// Fleet created in the second tenant with the user's bearer token.
        /// </summary>
        public string TenantFleetId { get; set; } = "";

        /// <summary>
        /// Events recorded by the baseline.
        /// </summary>
        public long EventCount { get; set; } = 0;

        /// <summary>
        /// Captain selection decisions the baseline itself recorded for the first seeded mission (0 on a baseline older
        /// than migration 123, which has no selection tables).
        /// </summary>
        public long BaselineSelectionDecisionCount { get; set; } = 0;

        /// <summary>
        /// Request history rows recorded by the baseline.
        /// </summary>
        public long RequestHistoryCount { get; set; } = 0;

        /// <summary>
        /// True when the baseline (v1.5+) was seeded with the 1.6.0 upgrade inputs below.
        /// </summary>
        public bool SeedsLoginUpgradeInputs { get; set; } = false;

        /// <summary>
        /// Mux captains seeded with a config directory option (name to id), which migration 145 folds into runtime logins.
        /// </summary>
        public Dictionary<string, string> MuxCaptainIds { get; set; } = new Dictionary<string, string>();

        /// <summary>
        /// The config directory each seeded Mux captain names (captain id to directory; absent for a Mux captain with none).
        /// </summary>
        public Dictionary<string, string> MuxCaptainDirectories { get; set; } = new Dictionary<string, string>();

        /// <summary>
        /// Persona seeded with ordered captain priorities and non-default availability and exhaustion policies.
        /// </summary>
        public string PrioritizedPersonaName { get; set; } = "";

        /// <summary>
        /// The priorities the baseline stored for that persona, in order.
        /// </summary>
        public List<PersonaCaptainPriority> PrioritizedPersonaPriorities { get; set; } = new List<PersonaCaptainPriority>();

        /// <summary>
        /// The baseline's availability policy for that persona.
        /// </summary>
        public PersonaPriorityAvailabilityEnum PrioritizedPersonaAvailability { get; set; } = PersonaPriorityAvailabilityEnum.FallThrough;

        /// <summary>
        /// The baseline's exhaustion policy for that persona.
        /// </summary>
        public PersonaPriorityExhaustionEnum PrioritizedPersonaExhaustion { get; set; } = PersonaPriorityExhaustionEnum.Wait;

        /// <summary>
        /// Voyage seeded with per-persona captain assignments, stored by the baseline as captain_overrides_json.
        /// </summary>
        public string AssignedVoyageId { get; set; } = "";

        /// <summary>
        /// The JSON the baseline stored for that voyage's assignments.
        /// </summary>
        public string AssignedVoyageJson { get; set; } = "";

        /// <summary>
        /// The assignments sent to the baseline, in order.
        /// </summary>
        public List<CaptainAssignmentOverride> AssignedVoyageAssignments { get; set; } = new List<CaptainAssignmentOverride>();

        /// <summary>
        /// Usage snapshot written on the baseline schema, before migration 150 added usage_snapshots.login_id.
        /// </summary>
        public string UsageSnapshotId { get; set; } = "";

        /// <summary>
        /// Tenant of the seeded captain and usage snapshot.
        /// </summary>
        public string CaptainTenantId { get; set; } = "";
    }
}
