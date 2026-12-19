namespace Armada.Server
{
    using System;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Connects the findings of the mission services to the Admiral: the events it sends, and the managers it wakes.
    /// </summary>
    internal static class FindingWiring
    {
        /// <summary>
        /// Connect the service. Call after <see cref="AgentTaskWiring"/>, whose management turns it uses, and after
        /// <see cref="EscalationWiring"/>, whose disputes and escalations take over what two sides cannot settle; before the
        /// routes and tools.
        /// </summary>
        /// <param name="components">The Admiral's components.</param>
        /// <param name="missions">The mission services.</param>
        /// <param name="waiting">Parks missions.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        internal static void Apply(ArmadaServerComponents components, MissionService missions, IMissionWaiting waiting)
        {
            ArgumentNullException.ThrowIfNull(components);
            ArgumentNullException.ThrowIfNull(missions);
            ArgumentNullException.ThrowIfNull(waiting);
            FindingService findings = missions.Findings;
            components.Findings = findings;
            findings.AuthorWaits = new AmendmentWaits(components.Database, waiting, components.Logging);
            findings.Turns = components.AgentTasks.Turns;
            FindingMediation mediation = new FindingMediation(components.Database, findings, components.Disputes, components.Escalations, components.Logging) { Reviews = missions.ReviewResumption };
            findings.Escalations = mediation;
            components.Disputes.Outcomes = mediation;
            components.Escalations.Outcomes = mediation;
            missions.Lineages.Guard.Escalations = mediation;
            components.Mediation = mediation;
            components.Retrospectives.Feedback = new LineageFeedbackReader(components.Database);
            components.TenantRetained.Add(new RetainedFindings(components.Database));
            components.TenantRetained.Add(new RetainedMessages(components.Database));
            findings.OnChanged = change => components.WebSocketHub?.BroadcastToTenant(change.TenantId, FindingChange.EventType, new
            {
                id = change.Id, state = change.State.ToString(), subjectKind = change.SubjectKind.ToString(), severity = change.Severity.ToString(), disposition = change.Disposition?.ToString(),
                authorEmployeeId = change.AuthorEmployeeId, addresseeEmployeeId = change.AddresseeEmployeeId, lineageId = change.LineageId, voyageId = change.VoyageId, missionId = change.MissionId
            });
        }
    }
}
