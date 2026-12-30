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

        /// <summary>wake.changed: a wake was claimed, started or ended, or a standing order changed (id is the wake or null,
        /// standingOrderId, employeeId, state, outcome, orderState).</summary>
        public const string WakeChanged = "wake.changed";
        /// <summary>trigger.fired: a trigger received a delivery, or what it started changed (id, triggerId, kind, outcome, result,
        /// startedKind, startedId, lineageId). Read the fire for its payload.</summary>
        public const string TriggerFired = "trigger.fired";
        /// <summary>chat.changed: a chat connection, link or linked account changed, or a post was not delivered (id, kind, which
        /// is Connection, Link, Person or Post, connectionId, state).</summary>
        public const string ChatChanged = "chat.changed";
        /// <summary>report.filed: an employee filed a report or a brief (id, employeeId, kind, health, audience).</summary>
        public const string ReportFiled = "report.filed";

        /// <summary>consult.changed: an employee asked another one, or the consult changed state (id, state, askerEmployeeId,
        /// employeeId, lineageId).</summary>
        public const string ConsultChanged = "consult.changed";

        /// <summary>message.sent: a message was sent to employees (id, messageThreadId, senderEmployeeId, urgency, lineageId).</summary>
        public const string MessageSent = "message.sent";

        /// <summary>escalation.changed: an escalation was raised, passed up, answered or cancelled (id, state, level, holderEmployeeId, lineageId, missionId).</summary>
        public const string EscalationChanged = "escalation.changed";

        /// <summary>dispute.changed: a dispute opened, moved up or was decided (id, state, level, holderEmployeeId, lineageId, missionId).</summary>
        public const string DisputeChanged = "dispute.changed";

        /// <summary>finding.changed: a finding was raised, answered or checked (id, state, subjectKind, severity, disposition,
        /// authorEmployeeId, addresseeEmployeeId, lineageId, voyageId, missionId).</summary>
        public const string FindingChanged = "finding.changed";

        /// <summary>freeze.changed: a freeze was placed or released (id, scope, scopeId, state). The missions it holds change
        /// with it. One of the server reaches only the global administrators.</summary>
        public const string FreezeChanged = "freeze.changed";

        /// <summary>guard.tripped: a guard tripped (id, guard, action, lineageId, employeeId, freezeId, limit, used). Read the
        /// guard events for the reason and the acts that led to it.</summary>
        public const string GuardTripped = "guard.tripped";

        /// <summary>login.renewal_failed: a runtime login's idle sign-in renewal failed twice in a row (an
        /// <see cref="Armada.Core.Models.ArmadaEvent"/>).</summary>
        public const string LoginRenewalFailed = "login.renewal_failed";

        /// <summary>deployment.changed: a deployment changed (<see cref="EntityChangedEvent"/>).</summary>
        public const string DeploymentChanged = "deployment.changed";

        /// <summary>objective.changed: a backlog item changed (<see cref="EntityChangedEvent"/>).</summary>
        public const string ObjectiveChanged = "objective.changed";

        /// <summary>incident.changed: an incident changed (<see cref="EntityChangedEvent"/>).</summary>
        public const string IncidentChanged = "incident.changed";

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

        /// <summary>conversation.folders.changed: the caller's folders for an executive changed (<see cref="ConversationFoldersChangedEvent"/>).</summary>
        public const string ConversationFoldersChanged = "conversation.folders.changed";

        /// <summary>question.asked: an employee asked the person in a conversation (<see cref="ConversationQuestionEvent"/>).</summary>
        public const string QuestionAsked = "question.asked";

        /// <summary>question.closed: questions were answered, dismissed or superseded by a message (<see cref="ConversationQuestionEvent"/>).</summary>
        public const string QuestionClosed = "question.closed";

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
            map[ConversationChunk] = typeof(ConversationDeltaEvent);
            map[ConversationThinking] = typeof(ConversationDeltaEvent);
            map[ConversationTool] = typeof(ConversationToolEvent);
            map[TurnChanged] = typeof(TurnChangedEvent);
            map[ConversationMessage] = typeof(ConversationMessageEvent);
            map[ProposalChanged] = typeof(ProposalEvent);
            map[ConversationWork] = typeof(TrackedWorkEvent);
            map[ConversationChanged] = typeof(ConversationChangedEvent);
            map[ConversationFoldersChanged] = typeof(ConversationFoldersChangedEvent);
            map[QuestionAsked] = typeof(ConversationQuestionEvent);
            map[QuestionClosed] = typeof(ConversationQuestionEvent);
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
