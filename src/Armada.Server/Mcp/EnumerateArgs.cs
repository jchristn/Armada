namespace Armada.Server.Mcp
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// MCP tool arguments for the unified enumeration tool.
    /// </summary>
    public class EnumerateArgs : PagingArgs
    {
        /// <summary>
        /// Entity type to enumerate: fleets, vessels, captains, missions, voyages, docks, events.
        /// </summary>
        public string EntityType { get; set; } = "";

        /// <summary>
        /// Sort order: CreatedAscending, CreatedDescending.
        /// </summary>
        public string? Order { get; set; }

        /// <summary>
        /// ISO 8601 timestamp: only return entities created after this time.
        /// </summary>
        public string? CreatedAfter { get; set; }

        /// <summary>
        /// ISO 8601 timestamp: only return entities created before this time.
        /// </summary>
        public string? CreatedBefore { get; set; }

        /// <summary>
        /// Filter by status.
        /// </summary>
        public string? Status { get; set; }

        /// <summary>
        /// Optional free-text search filter for entities that support it.
        /// </summary>
        public string? Search { get; set; }

        /// <summary>
        /// Filter by fleet ID.
        /// </summary>
        public string? FleetId { get; set; }

        /// <summary>
        /// Filter by vessel ID.
        /// </summary>
        public string? VesselId { get; set; }

        /// <summary>
        /// Filter by captain ID.
        /// </summary>
        public string? CaptainId { get; set; }

        /// <summary>
        /// Filter by the employee that does the work, an employee id or a name (missions only).
        /// </summary>
        public string? Employee { get; set; }

        /// <summary>
        /// Filter by voyage ID.
        /// </summary>
        public string? VoyageId { get; set; }

        /// <summary>
        /// Filter by mission ID.
        /// </summary>
        public string? MissionId { get; set; }

        /// <summary>Selection decision ID required for candidate enumeration.</summary>
        public string? DecisionId { get; set; }

        /// <summary>
        /// Only the publish intents, propagations or outward posts of one release.
        /// </summary>
        public string? ReleaseId { get; set; }

        /// <summary>
        /// Scope of the freeze or the budget (freezes and budgets only).
        /// </summary>
        public Armada.Core.Enums.FreezeScopeEnum? Scope { get; set; }

        /// <summary>
        /// Employee or lineage that the freeze or the budget is set on (freezes and budgets only).
        /// </summary>
        public string? ScopeId { get; set; }

        /// <summary>
        /// Who placed the freeze (freezes only).
        /// </summary>
        public Armada.Core.Enums.FreezePlacerEnum? PlacedBy { get; set; }

        /// <summary>
        /// The guard that tripped (guard_events only).
        /// </summary>
        public Armada.Core.Enums.GuardEnum? Guard { get; set; }

        /// <summary>
        /// The lineage it tripped in (guard_events), or the lineage of a wake (wakes).
        /// </summary>
        public string? LineageId { get; set; }

        /// <summary>
        /// What started the work (lineages only).
        /// </summary>
        public Armada.Core.Enums.LineageRootKindEnum? RootKind { get; set; }

        /// <summary>
        /// Executive that the work runs under (lineages only).
        /// </summary>
        public string? RootEmployeeId { get; set; }

        /// <summary>
        /// Only the lineages under this root (lineages), or the trips in them (guard_events).
        /// </summary>
        public string? RootLineageId { get; set; }

        /// <summary>
        /// Only the wakes of this standing order (wakes only).
        /// </summary>
        public string? StandingOrderId { get; set; }

        /// <summary>
        /// Only the wakes with this outcome (wakes only).
        /// </summary>
        public Armada.Core.Enums.WakeOutcomeEnum? Outcome { get; set; }

        /// <summary>
        /// Where the entity came from: a WakeSourceEnum name for wakes, an EmployeeTemplateSourceEnum name for employee templates.
        /// </summary>
        public string? Source { get; set; }

        /// <summary>
        /// Only the standing orders with this action (standing_orders only).
        /// </summary>
        public Armada.Core.Enums.StandingOrderActionEnum? Action { get; set; }

        /// <summary>
        /// Only the messages of this thread (messages only).
        /// </summary>
        public string? MessageThreadId { get; set; }

        /// <summary>
        /// What a finding is about (findings only).
        /// </summary>
        public FindingSubjectKindEnum? SubjectKind { get; set; }

        /// <summary>
        /// Severity of a finding (findings only).
        /// </summary>
        public HandoffFindingSeverityEnum? Severity { get; set; }

        /// <summary>
        /// Employee whose revisions to list (employee_revisions), or whose team connections (team_connections).
        /// </summary>
        public string? EmployeeId { get; set; }

        /// <summary>
        /// The trigger whose fires to list (trigger_fires).
        /// </summary>
        public string? TriggerId { get; set; }

        /// <summary>
        /// Only the direct reports of this employee (employees only).
        /// </summary>
        public string? ParentEmployeeId { get; set; }

        /// <summary>
        /// Only employees with this duty (employees only).
        /// </summary>
        public DutyEnum? Duty { get; set; }

        /// <summary>Explicit tenant for standalone selection inspection; global administrators only.</summary>
        public string? TenantId { get; set; }

        /// <summary>
        /// Filter by event type string.
        /// </summary>
        public string? EventType { get; set; }

        /// <summary>
        /// Return the direct children of this logical mission (missions only).
        /// </summary>
        public string? ParentMissionId { get; set; }

        /// <summary>
        /// Return only top-level logical missions (missions only).
        /// </summary>
        public bool? RootsOnly { get; set; }

        /// <summary>
        /// Return only captains with exactly this many mission slots (captains only).
        /// </summary>
        public int? MaxConcurrency { get; set; }

        /// <summary>
        /// Return only Pending missions waiting on this gate (missions only).
        /// </summary>
        public string? WaitingGate { get; set; }

        /// <summary>
        /// Include Description field on missions and voyages (default false). When false, a DescriptionLength hint is returned instead.
        /// </summary>
        public bool? IncludeDescription { get; set; }

        /// <summary>
        /// Include ProjectContext and StyleGuide fields on vessels (default false). When false, length hints are returned instead.
        /// </summary>
        public bool? IncludeContext { get; set; }

        /// <summary>
        /// Include TestOutput field on merge queue entries (default false). When false, a TestOutputLength hint is returned instead.
        /// </summary>
        public bool? IncludeTestOutput { get; set; }

        /// <summary>
        /// Include full Payload on event entities (default false). When false, a PayloadLength hint is returned instead.
        /// </summary>
        public bool? IncludePayload { get; set; }

        /// <summary>
        /// Fleet action run ID (far_ prefix). Required for entityType fleet_action_run_target.
        /// </summary>
        public string? RunId { get; set; }

        /// <summary>
        /// Conversation ID filter (ath_ prefix); used by cli_permission_requests.
        /// </summary>
        public string? ConversationId { get; set; }

        /// <summary>
        /// Message whose tool calls to return.
        /// </summary>
        public string? MessageId { get; set; }

        /// <summary>
        /// Running turn whose tool calls to return.
        /// </summary>
        public string? TurnId { get; set; }

        /// <summary>
        /// Return messages before this sequence.
        /// </summary>
        public int? BeforeSequence { get; set; }

        /// <summary>
        /// Objective of the conversations.
        /// </summary>
        public string? ObjectiveId { get; set; }

        /// <summary>
        /// Folder of the conversations.
        /// </summary>
        public string? FolderId { get; set; }

        /// <summary>
        /// True for the conversations outside folders.
        /// </summary>
        public bool? Unfiled { get; set; }

        /// <summary>
        /// True for the conversations shared in the caller's offices.
        /// </summary>
        public bool? SharedWithMe { get; set; }

        /// <summary>
        /// Include archived conversations.
        /// </summary>
        public bool? IncludeArchived { get; set; }

        /// <summary>
        /// Include RenderedText, OutputText and ErrorText on fleet action run targets (default false). When false,
        /// OutputLength, ErrorLength and RenderedLength hints are returned instead.
        /// </summary>
        public bool? IncludeOutput { get; set; }

        /// <summary>
        /// Include inactive (soft-deleted built-in) fleet actions (default false).
        /// </summary>
        public bool? IncludeInactive { get; set; }

        /// <summary>
        /// Filter by runtime login (captains only).
        /// </summary>
        public string? LoginId { get; set; }

        /// <summary>
        /// Filter by runtime (runtime_logins only).
        /// </summary>
        public Armada.Core.Enums.AgentRuntimeEnum? Runtime { get; set; }

        /// <summary>
        /// Filter by Harbor (runtime_logins only).
        /// </summary>
        public string? HarborId { get; set; }

        /// <summary>
        /// Filter by name, contains (runtime_logins only).
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// Filter by active flag (runtime_logins only).
        /// </summary>
        public bool? Active { get; set; }

        /// <summary>
        /// Include Notes on runtime_logins rows (default false).
        /// </summary>
        public bool? IncludeNotes { get; set; }

        /// <summary>
        /// For runtime_logins: include each row's compact usage summary (default false).
        /// </summary>
        public bool? IncludeUsage { get; set; }

        /// <summary>
        /// For runtime_logins: field the page is ordered by (CreatedUtc, Name, LastVerifiedUtc, LoginExpiresUtc or Usage);
        /// null for CreatedUtc. Order sets the direction.
        /// </summary>
        public Armada.Core.Enums.RuntimeLoginSortEnum? SortBy { get; set; }

        /// <summary>
        /// Convert to an EnumerationQuery for database operations.
        /// </summary>
        /// <returns>Populated EnumerationQuery.</returns>
        public EnumerationQuery ToEnumerationQuery()
        {
            EnumerationQuery query = new EnumerationQuery();

            ApplyTo(query);

            if (!String.IsNullOrEmpty(Order) && Enum.TryParse<EnumerationOrderEnum>(Order, true, out EnumerationOrderEnum ord))
                query.Order = ord;

            if (!String.IsNullOrEmpty(CreatedAfter) && DateTime.TryParse(CreatedAfter, out DateTime ca))
                query.CreatedAfter = ca;

            if (!String.IsNullOrEmpty(CreatedBefore) && DateTime.TryParse(CreatedBefore, out DateTime cb))
                query.CreatedBefore = cb;

            query.Status = Status;
            query.Search = Search;
            query.FleetId = FleetId;
            query.VesselId = VesselId;
            query.CaptainId = CaptainId;
            query.VoyageId = VoyageId;
            query.MissionId = MissionId;
            query.EventType = EventType;
            query.ParentMissionId = ParentMissionId;
            query.Employee = Employee;
            query.RootsOnly = RootsOnly;
            query.MaxConcurrency = MaxConcurrency;
            query.LoginId = LoginId;
            if (!String.IsNullOrEmpty(WaitingGate) && Enum.TryParse<MissionWaitGateEnum>(WaitingGate, true, out MissionWaitGateEnum gate) && Enum.IsDefined(typeof(MissionWaitGateEnum), gate))
                query.WaitingGate = gate;

            return query;
        }
    }
}
