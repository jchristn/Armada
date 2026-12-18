namespace Armada.Client.Socket
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// WebSocket event type names the dashboard handles (the plan's 29-event parity checklist), plus the
    /// <c>status.snapshot</c> the server sends after <c>subscribe</c>. Use with <see cref="ArmadaSocketMessage.Type"/>.
    /// </summary>
    public static class ArmadaEventTypes
    {
        #region Public-Members

        /// <summary>mission.changed: a mission's status changed (<see cref="EntityChangedEvent"/>).</summary>
        public const string MissionChanged = "mission.changed";

        /// <summary>
        /// A mission moved to another captain up its employee tier-up ladder (payload <see cref="Armada.Core.Models.MissionAttemptChange"/>).
        /// </summary>
        public const string MissionTieredUp = "mission.tiered_up";

        /// <summary>
        /// A mission attempt was repaired (contract or output repair; payload <see cref="Armada.Core.Models.MissionAttemptChange"/>).
        /// </summary>
        public const string MissionRepaired = "mission.repaired";

        /// <summary>
        /// A mission attempt started, ended or changed (payload <see cref="Armada.Core.Models.MissionAttemptChange"/>).
        /// </summary>
        public const string MissionAttemptChanged = "mission.attempt_changed";

        /// <summary>captain-selection.changed: a mission's selection state changed (<see cref="Armada.Core.Models.CaptainSelectionChange"/>); re-fetch detail.</summary>
        public const string CaptainSelectionChanged = "captain-selection.changed";

        /// <summary>voyage.changed: a voyage's status changed (<see cref="EntityChangedEvent"/>).</summary>
        public const string VoyageChanged = "voyage.changed";

        /// <summary>voyage.blockers_changed: a voyage's set of blockers changed (<see cref="Armada.Core.Models.VoyageBlockersChange"/>); re-read them with GetBlockersAsync.</summary>
        public const string VoyageBlockersChanged = "voyage.blockers_changed";

        /// <summary>captain.changed: a captain's state changed (<see cref="EntityChangedEvent"/>).</summary>
        public const string CaptainChanged = "captain.changed";

        /// <summary>login.changed: a runtime login was created, updated, verified, renewed, bound, unbound or deleted
        /// (loginId, name, runtime, harborId, kind, status, captainId, changedUtc); re-fetch the login.</summary>
        public const string LoginChanged = "login.changed";

        /// <summary>employee.changed: an employee was created, updated, rolled back or retired (employeeId, name, kind, status,
        /// parentEmployeeId, revisionId, changedUtc); read the employee again. Reports moved by a retirement raise none.</summary>
        public const string EmployeeChanged = "employee.changed";

        /// <summary>lineage.changed: a lineage opened, closed, froze or was let go (id, rootLineageId, state).</summary>
        public const string LineageChanged = "lineage.changed";

        /// <summary>task.changed: an agent task was made or changed state (id, kind, state, employeeId, callerEmployeeId, lineageId).</summary>
        public const string TaskChanged = "task.changed";

        /// <summary>freeze.changed: a freeze was placed or released (id, scope, scopeId, state). The missions it holds change
        /// with it. One of the server reaches only the global administrators.</summary>
        public const string FreezeChanged = "freeze.changed";

        /// <summary>login.renewal_failed: a runtime login's idle sign-in renewal failed twice in a row (an
        /// <see cref="Armada.Core.Models.ArmadaEvent"/>).</summary>
        public const string LoginRenewalFailed = "login.renewal_failed";

        /// <summary>login.deleted: a runtime login was deleted (1.6.0). Deletion is also reported as login.changed with kind Deleted.</summary>
        public const string LoginDeleted = "login.deleted";

        /// <summary>deployment.changed: a deployment changed (<see cref="EntityChangedEvent"/>).</summary>
        public const string DeploymentChanged = "deployment.changed";

        /// <summary>objective.changed: a backlog item changed (<see cref="EntityChangedEvent"/>).</summary>
        public const string ObjectiveChanged = "objective.changed";

        /// <summary>incident.changed: an incident changed (<see cref="EntityChangedEvent"/>).</summary>
        public const string IncidentChanged = "incident.changed";

        /// <summary>planning-session.changed (<see cref="PlanningSessionEvent"/>).</summary>
        public const string PlanningSessionChanged = "planning-session.changed";

        /// <summary>planning-session.message.created (<see cref="PlanningSessionEvent"/>).</summary>
        public const string PlanningSessionMessageCreated = "planning-session.message.created";

        /// <summary>planning-session.message.updated (<see cref="PlanningSessionEvent"/>).</summary>
        public const string PlanningSessionMessageUpdated = "planning-session.message.updated";

        /// <summary>planning-session.tool (<see cref="PlanningSessionEvent"/>).</summary>
        public const string PlanningSessionTool = "planning-session.tool";

        /// <summary>planning-session.thinking (<see cref="PlanningSessionEvent"/>).</summary>
        public const string PlanningSessionThinking = "planning-session.thinking";

        /// <summary>planning-session.summary.created (<see cref="PlanningSessionEvent"/>).</summary>
        public const string PlanningSessionSummaryCreated = "planning-session.summary.created";

        /// <summary>planning-session.dispatch.created (<see cref="PlanningSessionEvent"/>).</summary>
        public const string PlanningSessionDispatchCreated = "planning-session.dispatch.created";

        /// <summary>planning-session.deleted (<see cref="PlanningSessionEvent"/>).</summary>
        public const string PlanningSessionDeleted = "planning-session.deleted";

        /// <summary>objective-refinement-session.changed (<see cref="RefinementSessionEvent"/>).</summary>
        public const string RefinementSessionChanged = "objective-refinement-session.changed";

        /// <summary>objective-refinement-session.message.created (<see cref="RefinementSessionEvent"/>).</summary>
        public const string RefinementSessionMessageCreated = "objective-refinement-session.message.created";

        /// <summary>objective-refinement-session.message.updated (<see cref="RefinementSessionEvent"/>).</summary>
        public const string RefinementSessionMessageUpdated = "objective-refinement-session.message.updated";

        /// <summary>objective-refinement-session.summary.created (<see cref="RefinementSessionEvent"/>).</summary>
        public const string RefinementSessionSummaryCreated = "objective-refinement-session.summary.created";

        /// <summary>objective-refinement-session.applied (<see cref="RefinementSessionEvent"/>).</summary>
        public const string RefinementSessionApplied = "objective-refinement-session.applied";

        /// <summary>objective-refinement-session.deleted (<see cref="RefinementSessionEvent"/>).</summary>
        public const string RefinementSessionDeleted = "objective-refinement-session.deleted";

        /// <summary>conversation.chunk: reply tokens for a running turn (<see cref="ConversationDeltaEvent"/>).</summary>
        public const string ConversationChunk = "conversation.chunk";

        /// <summary>conversation.thinking: thinking tokens for a running turn (<see cref="ConversationDeltaEvent"/>).</summary>
        public const string ConversationThinking = "conversation.thinking";

        /// <summary>conversation.tool: a tool call started or completed (<see cref="ConversationToolEvent"/>).</summary>
        public const string ConversationTool = "conversation.tool";

        /// <summary>turn.changed: a turn started, completed, failed, or was cancelled (<see cref="TurnChangedEvent"/>).</summary>
        public const string TurnChanged = "turn.changed";

        /// <summary>employee.inbox.changed: what waits for an executive in a conversation changed (<see cref="EmployeeInboxEvent"/>).</summary>
        public const string EmployeeInboxChanged = "employee.inbox.changed";

        /// <summary>conversation.message: a message was persisted (<see cref="ConversationMessageEvent"/>).</summary>
        public const string ConversationMessage = "conversation.message";

        /// <summary>proposal.changed: a proposal was created or changed (<see cref="ProposalEvent"/>).</summary>
        public const string ProposalChanged = "proposal.changed";

        /// <summary>conversation.work: tracked work changed (<see cref="TrackedWorkEvent"/>).</summary>
        public const string ConversationWork = "conversation.work";

        /// <summary>conversation.changed: a conversation changed (<see cref="ConversationChangedEvent"/>).</summary>
        public const string ConversationChanged = "conversation.changed";

        /// <summary>mission.status_changed: a mission's status changed, with typed <c>status</c> and <c>previousStatus</c> (<see cref="MissionStatusChangedEvent"/>).</summary>
        public const string MissionStatusChanged = "mission.status_changed";

        /// <summary>command.error: a WebSocket command failed; fields are top level, read with <see cref="CommandErrorMessage.From"/>.</summary>
        public const string CommandError = "command.error";

        /// <summary>status.snapshot: the status the server sends right after subscribe (<see cref="Armada.Core.Models.ArmadaStatus"/>).</summary>
        public const string StatusSnapshot = "status.snapshot";

        /// <summary>cli_permission.requested: a captain's CLI permission prompt is waiting for an approver (<see cref="CliPermissionEvent"/>).</summary>
        public const string CliPermissionRequested = "cli_permission.requested";

        /// <summary>cli_permission.resolved: a CLI permission prompt was allowed, denied, expired, or cancelled (<see cref="CliPermissionEvent"/>).</summary>
        public const string CliPermissionResolved = "cli_permission.resolved";

        /// <summary>
        /// The 29 event types in the dashboard parity checklist, in plan order. Never null.
        /// </summary>
        public static IReadOnlyList<string> Parity { get; } = new List<string>
        {
            MissionChanged, VoyageChanged, CaptainChanged, DeploymentChanged, ObjectiveChanged, IncidentChanged,
            PlanningSessionChanged, PlanningSessionMessageCreated, PlanningSessionMessageUpdated, PlanningSessionTool,
            PlanningSessionThinking, PlanningSessionSummaryCreated, PlanningSessionDispatchCreated, PlanningSessionDeleted,
            RefinementSessionChanged, RefinementSessionMessageCreated, RefinementSessionMessageUpdated,
            RefinementSessionSummaryCreated, RefinementSessionApplied, RefinementSessionDeleted,
            ConversationChunk, ConversationThinking, ConversationTool, TurnChanged, ConversationMessage, ProposalChanged, ConversationWork, ConversationChanged, CaptainSelectionChanged
        }.AsReadOnly();

        /// <summary>
        /// Payload class for each event type (entity changes share <see cref="EntityChangedEvent"/>). Never null.
        /// </summary>
        public static IReadOnlyDictionary<string, Type> PayloadTypes { get; } = BuildPayloadTypes();

        #endregion

        #region Public-Methods

        /// <summary>
        /// The payload class for an event type, or null when the type is unknown.
        /// </summary>
        /// <param name="eventType">Event type.</param>
        /// <returns>The payload type, or null.</returns>
        public static Type? PayloadTypeFor(string? eventType)
        {
            if (String.IsNullOrEmpty(eventType)) return null;
            return PayloadTypes.TryGetValue(eventType!, out Type? type) ? type : null;
        }

        #endregion

        #region Private-Methods

        private static IReadOnlyDictionary<string, Type> BuildPayloadTypes()
        {
            Dictionary<string, Type> map = new Dictionary<string, Type>(StringComparer.Ordinal);
            foreach (string t in new[] { MissionChanged, VoyageChanged, CaptainChanged, DeploymentChanged, ObjectiveChanged, IncidentChanged })
                map[t] = typeof(EntityChangedEvent);
            map[CaptainSelectionChanged] = typeof(Armada.Core.Models.CaptainSelectionChange);
            map[VoyageBlockersChanged] = typeof(Armada.Core.Models.VoyageBlockersChange);
            foreach (string t in new[] { MissionTieredUp, MissionRepaired, MissionAttemptChanged })
                map[t] = typeof(Armada.Core.Models.MissionAttemptChange);
            foreach (string t in new[] { PlanningSessionChanged, PlanningSessionMessageCreated, PlanningSessionMessageUpdated, PlanningSessionTool, PlanningSessionThinking, PlanningSessionSummaryCreated, PlanningSessionDispatchCreated, PlanningSessionDeleted })
                map[t] = typeof(PlanningSessionEvent);
            foreach (string t in new[] { RefinementSessionChanged, RefinementSessionMessageCreated, RefinementSessionMessageUpdated, RefinementSessionSummaryCreated, RefinementSessionApplied, RefinementSessionDeleted })
                map[t] = typeof(RefinementSessionEvent);
            map[ConversationChunk] = typeof(ConversationDeltaEvent);
            map[ConversationThinking] = typeof(ConversationDeltaEvent);
            map[ConversationTool] = typeof(ConversationToolEvent);
            map[TurnChanged] = typeof(TurnChangedEvent);
            map[ConversationMessage] = typeof(ConversationMessageEvent);
            map[ProposalChanged] = typeof(ProposalEvent);
            map[ConversationWork] = typeof(TrackedWorkEvent);
            map[ConversationChanged] = typeof(ConversationChangedEvent);
            map[EmployeeInboxChanged] = typeof(EmployeeInboxEvent);
            map[StatusSnapshot] = typeof(Armada.Core.Models.ArmadaStatus);
            map[MissionStatusChanged] = typeof(MissionStatusChangedEvent);
            map[CliPermissionRequested] = typeof(CliPermissionEvent);
            map[CliPermissionResolved] = typeof(CliPermissionEvent);
            return map;
        }

        #endregion
    }
}
