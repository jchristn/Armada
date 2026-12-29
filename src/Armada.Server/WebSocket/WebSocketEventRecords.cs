namespace Armada.Server.WebSocket
{
    using System;
    using System.Collections.Generic;
    using System.Reflection;

    /// <summary>
    /// Which events tell the whole current state of one record, so that the newest of several waiting for a socket says
    /// all that the older ones said. An event that tells what happened (a message sent, a guard tripped, a piece of a
    /// streamed answer) is not listed: each one counts. A listed record can be read again through REST.
    /// </summary>
    public static class WebSocketEventRecords
    {
        #region Public-Members

        /// <summary>
        /// Event type to the path of the record's identifier in the event's data.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> Paths = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "mission.changed", "id" },
            { "mission.activity", "id" },
            { "captain-selection.changed", "missionId" },
            { "voyage.changed", "id" },
            { "voyage.blockers_changed", "voyageId" },
            { "captain.changed", "id" },
            { "lineage.changed", "id" },
            { "task.changed", "id" },
            { "consult.changed", "id" },
            { "escalation.changed", "id" },
            { "dispute.changed", "id" },
            { "finding.changed", "id" },
            { "wake.changed", "id" },
            { "freeze.changed", "id" },
            { "trial.changed", "trialId" },
            { "check-run.changed", "id" },
            { "objective.changed", "id" },
            { "deployment.changed", "id" },
            { "deployment.progress", "id" },
            { "environment.health", "environmentId" },
            { "incident.changed", "id" },
            { "runbook-execution.changed", "id" },
            { "employee.inbox.changed", "conversationId" },
            { "turn.changed", "turnId" },
            { "conversation.changed", "conversationId" },
            { "conversation.folders.changed", "employeeId" },
            { "conversation.message", "message.id" },
            { "conversation.work", "trackedWorkId" },
            { "proposal.changed", "proposal.id" }
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// The key of the record an event tells the state of.
        /// </summary>
        /// <param name="eventType">Event type.</param>
        /// <param name="data">Event payload, before it is serialized.</param>
        /// <returns>The event type and the identifier, or null when every event of the type counts.</returns>
        public static string? KeyOf(string eventType, object? data)
        {
            if (data == null || String.IsNullOrEmpty(eventType) || !Paths.TryGetValue(eventType, out string? path)) return null;
            object? value = data;
            foreach (string name in path.Split('.'))
            {
                PropertyInfo? property = value?.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                value = property?.GetValue(value);
            }

            string? id = value as string;
            return String.IsNullOrEmpty(id) ? null : eventType + " " + id;
        }

        #endregion
    }
}
