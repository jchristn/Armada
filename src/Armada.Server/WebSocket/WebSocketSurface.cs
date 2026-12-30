namespace Armada.Server.WebSocket
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// The declared public WebSocket contract of the Admiral: endpoints, client routes, the fields a client message may
    /// carry, the commands <see cref="WebSocketCommandDispatcher"/> sends on to their REST routes (it rejects any other
    /// action), and the server-pushed event types with their payload fields. docs/API_SURFACE_2.0.md is generated from this class and the
    /// API contract test compares it to docs/api-surface-2.0.json. When adding an event or command, add it here in the
    /// same change.
    /// </summary>
    public static class WebSocketSurface
    {
        #region Public-Members

        /// <summary>
        /// Payload fields of every generic event (entity events recorded in the event log and broadcast as they happen).
        /// </summary>
        public static readonly IReadOnlyList<string> GenericEventFields = new List<string>
        {
            "entityType", "entityId", "captainId", "missionId", "vesselId", "voyageId"
        };

        /// <summary>
        /// Envelope fields of every server-to-client event message (message is present only on events that carry one).
        /// </summary>
        public static readonly IReadOnlyList<string> EventEnvelopeFields = new List<string>
        {
            "type", "message", "data", "timestamp"
        };

        /// <summary>
        /// Envelope fields of command replies (command.result and command.error).
        /// </summary>
        public static readonly IReadOnlyList<string> CommandReplyFields = new List<string>
        {
            "type", "action", "requestId", "statusCode", "data", "error", "code"
        };

        /// <summary>
        /// WebSocket endpoints by surface name and path. The Harbor link path is configurable (Harbor.LinkPath).
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> Endpoints = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "dashboard", "/ws" },
            { "harbor-link", "Harbor.LinkPath (default /v1.0/harbor/connect)" }
        };

        /// <summary>
        /// Client-to-server routes (the Route field of a client message).
        /// </summary>
        public static readonly IReadOnlyList<string> Routes = new List<string> { "subscribe", "command" };

        /// <summary>
        /// Fields a client message may carry (matched case-insensitively). id and path fill the parameters of the command's
        /// route, query its query string (or the body of a list route) and data its body; requestId comes back in the reply.
        /// </summary>
        public static readonly IReadOnlyList<string> ClientMessageFields = new List<string>
        {
            "route", "allTenants", "action", "requestId", "id", "path", "status", "captainId", "query", "entityType", "lines", "offset", "filePath", "outputPath", "data"
        };

        /// <summary>
        /// Every command with the REST route it maps to, in the order of the reference. A command calls its route with the
        /// socket's credential, so the route authorizes, limits and records it like any other request.
        /// </summary>
        public static readonly IReadOnlyList<WebSocketCommandDescriptor> Commands = WebSocketCommandCatalog.BuildCommands();

        /// <summary>
        /// Names of <see cref="Commands"/>.
        /// </summary>
        public static readonly IReadOnlyList<string> CommandActions = Commands.Select(c => c.Name).ToList();

        /// <summary>
        /// Entity types of the enumerate command, the same as MCP's, with the list route each mirrors.
        /// </summary>
        public static readonly IReadOnlyList<WebSocketEnumerateType> EnumerateTypes = WebSocketCommandCatalog.BuildEnumerateTypes();

        /// <summary>
        /// REST routes that have no command, with the reason for each.
        /// </summary>
        public static readonly IReadOnlyList<WebSocketRouteException> RouteExceptions = WebSocketCommandCatalog.BuildRouteExceptions();

        /// <summary>
        /// Server-pushed event types.
        /// </summary>
        public static readonly IReadOnlyList<WebSocketEventDescriptor> Events = BuildEvents();

        #endregion

        #region Private-Members

        private static readonly Dictionary<string, WebSocketCommandDescriptor> _CommandsByName = Commands.ToDictionary(c => c.Name, StringComparer.Ordinal);
        private static readonly Dictionary<string, WebSocketEnumerateType> _EnumerateTypesByName = IndexEnumerateTypes();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a command action is part of the declared surface.
        /// </summary>
        /// <param name="action">Action.</param>
        /// <returns>True when declared.</returns>
        public static bool IsCommandAction(string? action)
        {
            if (String.IsNullOrEmpty(action)) return false;
            return _CommandsByName.ContainsKey(action);
        }

        /// <summary>
        /// Find a declared command.
        /// </summary>
        /// <param name="action">Action.</param>
        /// <returns>The command, or null when it is not declared.</returns>
        public static WebSocketCommandDescriptor? FindCommand(string? action)
        {
            if (String.IsNullOrEmpty(action)) return null;
            return _CommandsByName.TryGetValue(action, out WebSocketCommandDescriptor? command) ? command : null;
        }

        /// <summary>
        /// Find an entity type of the enumerate command by its name or another name of it, ignoring case and reading a
        /// hyphen as an underscore.
        /// </summary>
        /// <param name="entityType">Type name.</param>
        /// <returns>The type, or null when there is none.</returns>
        public static WebSocketEnumerateType? FindEnumerateType(string? entityType)
        {
            if (String.IsNullOrWhiteSpace(entityType)) return null;
            return _EnumerateTypesByName.TryGetValue(entityType.Trim().Replace('-', '_'), out WebSocketEnumerateType? type) ? type : null;
        }

        /// <summary>
        /// Whether an event type is declared.
        /// </summary>
        /// <param name="eventType">Event type.</param>
        /// <returns>True when declared.</returns>
        public static bool IsEvent(string? eventType)
        {
            if (String.IsNullOrEmpty(eventType)) return false;
            return Events.Any(e => String.Equals(e.Type, eventType, StringComparison.Ordinal));
        }

        #endregion

        #region Private-Methods

        private static Dictionary<string, WebSocketEnumerateType> IndexEnumerateTypes()
        {
            Dictionary<string, WebSocketEnumerateType> index = new Dictionary<string, WebSocketEnumerateType>(StringComparer.OrdinalIgnoreCase);
            foreach (WebSocketEnumerateType type in EnumerateTypes)
            {
                index.Add(type.Name, type);
                foreach (string alias in type.Aliases) index.Add(alias, type);
            }

            return index;
        }

        private static List<WebSocketEventDescriptor> BuildEvents()
        {
            List<WebSocketEventDescriptor> events = new List<WebSocketEventDescriptor>();

            // Connection
            events.Add(new WebSocketEventDescriptor("status.snapshot", "connection", false, "ArmadaStatus", new[] { "allTenants" }, false));

            // Entity change events with dedicated payloads
            events.Add(new WebSocketEventDescriptor("usage.snapshot", "tenant", false, null, new[] { "tenantId", "snapshotId", "hostId", "runtime", "provider", "captainIds", "capturedUtc", "status" }, false));
            events.Add(new WebSocketEventDescriptor("mission.changed", "tenant", false, null, new[] { "id", "title", "status", "voyageId", "activity", "employee", "mode", "captainId", "tier", "tierUpCount", "redispatchAttempts", "outputRepairAttempts" }, false));
            string[] attemptFields = new[] { "missionId", "voyageId", "status", "captainId", "employee", "tier", "tierUpCount", "tieredUpFromCaptainId", "tieredUpFromModel", "redispatchAttempts", "outputRepairAttempts", "noOpRedispatchAttempts", "stallRecoveryAttempts", "modelTimeoutRecoveries", "processExitRecoveries", "admiralRestartRecoveries", "hostLostRecoveries" };
            events.Add(new WebSocketEventDescriptor("mission.tiered_up", "tenant", false, "MissionAttemptChange", attemptFields, false));
            events.Add(new WebSocketEventDescriptor("mission.repaired", "tenant", false, "MissionAttemptChange", attemptFields, false));
            events.Add(new WebSocketEventDescriptor("mission.attempt_changed", "tenant", false, "MissionAttemptChange", attemptFields, false));
            events.Add(new WebSocketEventDescriptor("mission.activity", "tenant", false, null, new[] { "id", "voyageId", "activity" }, false));
            events.Add(new WebSocketEventDescriptor("mission.waiting_gate_changed", "tenant", false, "MissionWaitGateChange", null, false));
            events.Add(new WebSocketEventDescriptor("mission.starving", "tenant", false, "ArmadaEvent", null, false));
            events.Add(new WebSocketEventDescriptor("concurrency.limit_exceeded", "tenant", false, "ArmadaEvent", null, false));
            events.Add(new WebSocketEventDescriptor("captain-selection.changed", "tenant", false, null, new[] { "missionId", "voyageId", "decisionId", "outcome" }, false));
            events.Add(new WebSocketEventDescriptor("voyage.changed", "tenant", false, null, new[] { "id", "title", "status" }, false));
            events.Add(new WebSocketEventDescriptor("voyage.blockers_changed", "tenant", false, "VoyageBlockersChange", null, false));
            events.Add(new WebSocketEventDescriptor("captain.changed", "tenant", false, null, new[] { "id", "name", "state", "loginId" }, false));
            events.Add(new WebSocketEventDescriptor("login.changed", "tenant", false, null, new[] { "loginId", "name", "runtime", "harborId", "kind", "status", "captainId", "changedUtc" }, false));
            events.Add(new WebSocketEventDescriptor("employee.changed", "tenant", false, null, new[] { "employeeId", "name", "kind", "status", "parentEmployeeId", "revisionId", "changedUtc" }, false));
            events.Add(new WebSocketEventDescriptor("employee.hired", "tenant", true, "ArmadaEvent", null, false));
            events.Add(new WebSocketEventDescriptor("plan.fit", "tenant", true, "ArmadaEvent", null, false));
            events.Add(new WebSocketEventDescriptor("lineage.changed", "tenant", false, null, new[] { "id", "rootLineageId", "state" }, false));
            events.Add(new WebSocketEventDescriptor("task.changed", "tenant", false, null, new[] { "id", "kind", "state", "employeeId", "callerEmployeeId", "lineageId" }, false));
            events.Add(new WebSocketEventDescriptor("consult.changed", "tenant", false, null, new[] { "id", "state", "askerEmployeeId", "employeeId", "lineageId" }, false));
            events.Add(new WebSocketEventDescriptor("message.sent", "tenant", false, null, new[] { "id", "messageThreadId", "senderEmployeeId", "urgency", "lineageId" }, false));
            events.Add(new WebSocketEventDescriptor("escalation.changed", "tenant", false, null, new[] { "id", "state", "level", "holderEmployeeId", "lineageId", "missionId" }, false));
            events.Add(new WebSocketEventDescriptor("dispute.changed", "tenant", false, null, new[] { "id", "state", "level", "holderEmployeeId", "lineageId", "missionId" }, false));
            events.Add(new WebSocketEventDescriptor("finding.changed", "tenant", false, null, new[] { "id", "state", "subjectKind", "severity", "disposition", "authorEmployeeId", "addresseeEmployeeId", "lineageId", "voyageId", "missionId" }, false));
            events.Add(new WebSocketEventDescriptor("peer.changed", "tenant", false, null, new[] { "id", "change", "peerState", "agentState" }, false));
            events.Add(new WebSocketEventDescriptor("wake.changed", "tenant", false, null, new[] { "id", "standingOrderId", "employeeId", "state", "outcome", "orderState" }, false));
            events.Add(new WebSocketEventDescriptor("trigger.fired", "tenant", false, null, new[] { "id", "triggerId", "kind", "outcome", "result", "startedKind", "startedId", "lineageId" }, false));
            events.Add(new WebSocketEventDescriptor("chat.changed", "tenant", false, null, new[] { "id", "kind", "connectionId", "state" }, false));
            events.Add(new WebSocketEventDescriptor("freeze.changed", "tenant", false, null, new[] { "id", "scope", "scopeId", "state" }, false));
            events.Add(new WebSocketEventDescriptor("guard.tripped", "tenant", false, null, new[] { "id", "guard", "action", "lineageId", "employeeId", "freezeId", "limit", "used" }, false));
            foreach (string changed in new[] { RecordChange.PropagationChanged, RecordChange.OutwardChanged, RecordChange.BudgetChanged, RecordChange.AuthorityChanged, RecordChange.RegistryChanged })
                events.Add(new WebSocketEventDescriptor(changed, "tenant", false, null, new[] { "id", "employeeId" }, false));
            events.Add(new WebSocketEventDescriptor("employee.retuned", "tenant", false, null, new[] { "employeeId", "revisionId", "origin", "classes", "effect", "trialId", "changedUtc" }, false));
            events.Add(new WebSocketEventDescriptor("trial.changed", "tenant", false, null, new[] { "trialId", "employeeId", "revisionId", "state", "outcome", "changedUtc" }, false));
            events.Add(new WebSocketEventDescriptor("report.filed", "tenant", false, null, new[] { "id", "employeeId", "kind", "health", "audience" }, false));
            events.Add(new WebSocketEventDescriptor("credential.revealed", "tenant", false, null, new[] { "revealId", "credentialId", "ownerUserId", "revealedByUserId", "reason", "createdUtc" }, false));
            events.Add(new WebSocketEventDescriptor("artifact.created", "tenant", true, "ArmadaEvent", null, false));
            events.Add(new WebSocketEventDescriptor("release.approval", "tenant", true, null, new[] { "id", "entityType", "message", "vesselId", "employeeId", "missionId", "lineageId" }, false));
            events.Add(new WebSocketEventDescriptor("release.progress", "tenant", true, null, new[] { "id", "entityType", "message", "vesselId", "employeeId", "missionId", "lineageId" }, false));
            events.Add(new WebSocketEventDescriptor("release.intent", "tenant", true, null, new[] { "id", "entityType", "message", "vesselId", "employeeId", "missionId", "lineageId" }, false));
            events.Add(new WebSocketEventDescriptor("secret.revealed", "tenant", false, null, new[] { "revealId", "secretId", "revealedByUserId", "tokenId", "scopedByUserId", "reason", "createdUtc" }, false));
            events.Add(new WebSocketEventDescriptor("secret.granted", "tenant", false, null, new[] { "grantId", "secretId", "employeeId", "workflowProfileId", "toolServerId", "message", "createdUtc" }, false));
            events.Add(new WebSocketEventDescriptor("secret.grant_revoked", "tenant", false, null, new[] { "grantId", "secretId", "employeeId", "workflowProfileId", "toolServerId", "message", "createdUtc" }, false));
            events.Add(new WebSocketEventDescriptor("secret.withheld", "tenant", false, null, new[] { "grantId", "secretId", "missionId", "reason", "message", "createdUtc" }, false));
            events.Add(new WebSocketEventDescriptor("secret.expiring", "tenant", false, null, new[] { "secretId", "stage", "message", "createdUtc" }, false));
            events.Add(new WebSocketEventDescriptor("account.changed_from_outside", "tenant", false, "ArmadaEvent", null, false));
            events.Add(new WebSocketEventDescriptor("login.renewal_failed", "tenant", false, "ArmadaEvent", null, false));
            events.Add(new WebSocketEventDescriptor("check-run.changed", "tenant", false, "CheckRun", null, false));
            events.Add(new WebSocketEventDescriptor("objective.changed", "tenant", false, "Objective", null, false));
            events.Add(new WebSocketEventDescriptor("deployment.changed", "tenant", false, "Deployment", null, false));
            events.Add(new WebSocketEventDescriptor("deployment.progress", "tenant", false, null, new[] { "id", "title", "status", "verificationStatus", "environmentId", "environmentName", "startedUtc", "completedUtc", "lastUpdateUtc" }, false));
            events.Add(new WebSocketEventDescriptor("environment.health", "tenant", false, null, new[] { "environmentId", "environmentName", "id", "title", "status", "verificationStatus", "lastMonitoredUtc", "lastRegressionAlertUtc", "latestMonitoringSummary", "monitoringFailureCount" }, false));
            events.Add(new WebSocketEventDescriptor("incident.changed", "tenant", false, "Incident", null, false));
            events.Add(new WebSocketEventDescriptor("runbook-execution.changed", "tenant", false, "RunbookExecution", null, false));
            events.Add(new WebSocketEventDescriptor("approval-needed", "tenant", false, null, new[] { "entityType", "entityId", "missionId", "title", "status", "vesselId", "voyageId", "reviewRequestedUtc" }, false));



            // Conversations (the person who started one, and the readers of a shared one)
            events.Add(new WebSocketEventDescriptor("employee.inbox.changed", "user", false, null, new[] { "employeeId", "conversationId", "queuedMessageIds", "waitReason", "waitDetail" }, false));
            events.Add(new WebSocketEventDescriptor("turn.changed", "user", false, null, new[] { "conversationId", "turnId", "state", "messageId", "error" }, false));
            events.Add(new WebSocketEventDescriptor("conversation.chunk", "user", false, null, new[] { "conversationId", "turnId", "delta" }, false));
            events.Add(new WebSocketEventDescriptor("conversation.thinking", "user", false, null, new[] { "conversationId", "turnId", "delta" }, false));
            events.Add(new WebSocketEventDescriptor("conversation.tool", "user", false, null, new[] { "conversationId", "turnId", "phase", "id", "name", "arguments", "ok", "elapsedMs", "result", "permissionDenied" }, false));
            events.Add(new WebSocketEventDescriptor("conversation.message", "user", false, null, new[] { "conversationId", "message" }, false));
            events.Add(new WebSocketEventDescriptor("proposal.changed", "user", false, null, new[] { "conversationId", "proposal" }, false));
            events.Add(new WebSocketEventDescriptor("conversation.work", "user", false, null, new[] { "conversationId", "trackedWorkId", "snapshot", "trackedWork" }, false));
            events.Add(new WebSocketEventDescriptor("conversation.changed", "user", false, null, new[] { "conversationId", "conversation" }, false));
            events.Add(new WebSocketEventDescriptor("conversation.folders.changed", "user", false, null, new[] { "employeeId" }, false));

            // The questions employees ask in conversations: the owner of the conversation and the readers of a shared one
            events.Add(new WebSocketEventDescriptor("question.asked", "user", false, null, new[] { "questionSetId", "conversationId", "messageId", "state", "questionSet" }, false));
            events.Add(new WebSocketEventDescriptor("question.closed", "user", false, null, new[] { "questionSetId", "conversationId", "messageId", "state", "questionSet" }, false));

            // CLI tool permissions (approvers: global admins, the tenant's tenant admins, and the owner)
            events.Add(new WebSocketEventDescriptor("cli_permission.requested", "approvers", false, null, new[] { "requestId", "status", "request" }, false));
            events.Add(new WebSocketEventDescriptor("cli_permission.resolved", "approvers", false, null, new[] { "requestId", "status", "request" }, false));

            // Generic events: GenericEventFields payload plus a message.
            string[] generic = new string[]
            {
                "captain.batch_deleted", "captain.launched",
                "dock.batch_deleted", "dock.deleted", "dock.purged", "dock.repaired", "dock.unstuck",
                "event.batch_deleted", "event.deleted",
                "fleet.batch_deleted",
                "merge.batch_purged", "merge.purged",
                "mission.batch_deleted", "mission.completed", "mission.deleted", "mission.landing_failed", "mission.manual_complete_no_dock",
                "mission.pull_request_open", "mission.restarted", "mission.review_approved", "mission.review_denied",
                "mission.work_produced",
                "vessel.landing_mode_changed",
                "voyage.landing_mode_changed",
                "mission.stage_tiered_up_for_time", "mission.stage_over_budget", "mission.stage_rerouted", "mission.waiting_for_approval", "mission.awaiting_answer", "mission.awaiting_amendment", "mission.answer_received", "mission.amendment_received", "mission.waiting_long", "mission.approval_answered",
                "vessel.batch_deleted",
                "voyage.batch_deleted", "voyage.deleted"
            };

            foreach (string type in generic)
                events.Add(new WebSocketEventDescriptor(type, "tenant", true, null, GenericEventFields, true));

            // Mission and voyage black box (typed payloads in Armada.Core.Models; docs/BLACKBOX.md, "Events").
            events.Add(new WebSocketEventDescriptor("blackbox.captured", "tenant", true, "BlackBoxCapturedPayload", new[] { "entryId", "missionId", "voyageId", "vesselId", "phase", "step", "kind", "attempt", "captureMode" }, false));
            events.Add(new WebSocketEventDescriptor("blackbox.capture_failed", "tenant", true, "BlackBoxCaptureFailedPayload", new[] { "missionId", "voyageId", "step", "error" }, false));
            events.Add(new WebSocketEventDescriptor("blackbox.analyzed", "tenant", true, "BlackBoxAnalyzedPayload", new[] { "entryId", "missionId", "voyageId", "state", "triage", "rulesVersion" }, false));
            events.Add(new WebSocketEventDescriptor("blackbox.resolved", "tenant", true, "BlackBoxResolvedPayload", new[] { "entryId", "missionId", "voyageId", "resolution" }, false));
            events.Add(new WebSocketEventDescriptor("blackbox.deleted", "tenant", true, "BlackBoxDeletedPayload", new[] { "entryId", "missionId", "voyageId", "reason" }, false));
            events.Add(new WebSocketEventDescriptor("blackbox.storage_fallback", "tenant", true, "BlackBoxStorageFallbackPayload", new[] { "entryId", "from", "to", "error" }, false));
            events.Add(new WebSocketEventDescriptor("blackbox.gc_completed", "tenant", true, "BlackBoxGcReport", new[] { "dryRun", "startedUtc", "finishedUtc", "durationMs", "expired", "evicted", "cascaded", "retriedDeletes", "orphansRemoved", "objectsMissing", "bytesFreed", "failures", "candidateEntryIds", "errors" }, false));
            events.Add(new WebSocketEventDescriptor("blackbox.recovery_run", "tenant", true, "BlackBoxRecoveryRunPayload", new[] { "entryId", "pathId", "recommendationId", "dryRun", "succeeded", "stepsRun", "stepsFailed", "userId" }, false));

            // mission.status_changed is generic plus the new and previous status as fields.
            events.Add(new WebSocketEventDescriptor("mission.status_changed", "tenant", true, null, GenericEventFields.Concat(new[] { "status", "previousStatus" }), true));

            return events;
        }

        #endregion
    }
}
