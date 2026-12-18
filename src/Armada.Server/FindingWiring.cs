namespace Armada.Server
{
    using System;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Connects the findings of the mission services to the Admiral: the events it sends, and the managers it wakes.
    /// </summary>
    internal static class FindingWiring
    {
        /// <summary>
        /// Connect the service. Call after <see cref="AgentTaskWiring"/>, whose management turns it uses, and before the routes
        /// and tools.
        /// </summary>
        /// <param name="components">The Admiral's components.</param>
        /// <param name="findings">Findings of the mission services.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        internal static void Apply(ArmadaServerComponents components, FindingService findings)
        {
            ArgumentNullException.ThrowIfNull(components);
            ArgumentNullException.ThrowIfNull(findings);
            components.Findings = findings;
            findings.Turns = components.AgentTasks.Turns;
            findings.OnChanged = change => components.WebSocketHub?.BroadcastToTenant(change.TenantId, FindingChange.EventType, new
            {
                id = change.Id, state = change.State.ToString(), subjectKind = change.SubjectKind.ToString(), severity = change.Severity.ToString(), disposition = change.Disposition?.ToString(),
                authorEmployeeId = change.AuthorEmployeeId, addresseeEmployeeId = change.AddresseeEmployeeId, lineageId = change.LineageId, voyageId = change.VoyageId, missionId = change.MissionId
            });
        }
    }
}
