namespace Armada.Server
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Push;

    /// <summary>
    /// Composes escalations (AG-7.7), the questions of conversations, disputes (AG-7.6) and waiting missions (AG-7.8) into the Admiral: the turns their notes are
    /// filed for, the events and pushes they send, and the sweep that moves what nobody answered.
    /// </summary>
    internal static class EscalationWiring
    {
        /// <summary>
        /// Time between two sweeps.
        /// </summary>
        internal static readonly TimeSpan SweepInterval = TimeSpan.FromSeconds(30);

        private const string _Header = "[EscalationWiring] ";

        /// <summary>
        /// Create the services and connect them. Call after the management turns and the push service, and before the routes and
        /// tools.
        /// </summary>
        /// <param name="components">The Admiral's components.</param>
        /// <param name="admiral">The Admiral service, which parks missions.</param>
        /// <param name="push">Push notifications.</param>
        /// <param name="guard">The guards, whose trips escalate.</param>
        /// <param name="lineageEvents">Receives the freezes.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        internal static void Apply(ArmadaServerComponents components, AdmiralService admiral, PushNotificationService push, LoopGuard guard, WebSocketLineageEvents? lineageEvents)
        {
            ArgumentNullException.ThrowIfNull(components);
            ArgumentNullException.ThrowIfNull(admiral);
            ArgumentNullException.ThrowIfNull(push);
            ArgumentNullException.ThrowIfNull(guard);
            IManagementTurns? turns = components.AgentTasks.Turns;
            ManagerEscalationService escalations = new ManagerEscalationService(components.Database, admiral.Waiting, guard, components.Logging) { Turns = turns };
            DisputeService disputes = new DisputeService(components.Database, guard, components.Logging) { Turns = turns };
            admiral.Waiting.Turns = turns;
            guard.Escalations = escalations;
            admiral.DependencyQuestions = escalations;
            components.Escalations = escalations;
            components.Disputes = disputes;

            escalations.OnChanged = change => components.WebSocketHub?.BroadcastToTenant(change.TenantId, EscalationChange.EventType, new
            {
                id = change.Id, state = change.State.ToString(), level = change.Level.ToString(), holderEmployeeId = change.HolderEmployeeId, lineageId = change.LineageId, missionId = change.MissionId
            });
            disputes.OnChanged = change => components.WebSocketHub?.BroadcastToTenant(change.TenantId, DisputeChange.EventType, new
            {
                id = change.Id, state = change.State.ToString(), level = change.Level.ToString(), holderEmployeeId = change.HolderEmployeeId, lineageId = change.LineageId, missionId = change.MissionId
            });
            escalations.OnReachedPerson = escalation => Run(components, async () => push.OnEscalation(escalation, await NameAsync(components, escalation.EmployeeId).ConfigureAwait(false)), "the push of " + escalation.Id);
            disputes.OnReachedPerson = dispute => Run(components, async () => push.OnDispute(dispute, await NameAsync(components, dispute.Author.EmployeeId).ConfigureAwait(false), await NameAsync(components, dispute.Addressee.EmployeeId).ConfigureAwait(false)),
                "the push of " + dispute.Id);
            components.Conversations.Questions.OnAsked = set => Run(components, async () => push.OnQuestions(set, await NameAsync(components, set.EmployeeId).ConfigureAwait(false)), "the push of " + set.Id);
            components.Conversations.Questions.OnClosed += set => Run(components, () => push.WithdrawAsync(set.Id), "the withdrawal of the push of " + set.Id);
            if (lineageEvents != null) lineageEvents.OnFreeze = change => Run(components, () => AnnounceAsync(components, push, change.Id), "the push of " + change.Id);

            CancellationToken stop = components.TokenSource.Token;
            _ = Task.Run(async () =>
            {
                while (!stop.IsCancellationRequested)
                {
                    try
                    {
                        await escalations.SweepAsync(stop).ConfigureAwait(false);
                        await disputes.SweepAsync(stop).ConfigureAwait(false);
                        if (components.Mediation != null) await components.Mediation.SweepAsync(stop).ConfigureAwait(false);
                        if (components.Findings?.AuthorWaits != null) await components.Findings.AuthorWaits.SweepAsync(stop).ConfigureAwait(false);
                        await admiral.Waiting.SweepAsync(stop).ConfigureAwait(false);
                        await Task.Delay(SweepInterval, stop).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (stop.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        components.Logging.Warn(_Header + "sweep failed: " + ex.Message);
                        try { await Task.Delay(SweepInterval, stop).ConfigureAwait(false); }
                        catch (OperationCanceledException) { break; }
                    }
                }
            });
        }

        private static async Task AnnounceAsync(ArmadaServerComponents components, PushNotificationService push, string freezeId)
        {
            Freeze? freeze = await components.Database.Freezes.ReadAsync(freezeId).ConfigureAwait(false);
            if (freeze == null || freeze.PlacedBy != FreezePlacerEnum.Guard) return;
            string? employeeId = freeze.Scope == FreezeScopeEnum.Lineage ? (await components.Database.Lineages.ReadAsync(freeze.ScopeId!).ConfigureAwait(false))?.RootEmployeeId : freeze.ScopeId;
            push.OnGuardFreeze(freeze, await new ManagerLine(components.Database).ExecutiveAsync(freeze.TenantId, employeeId, null).ConfigureAwait(false));
        }

        private static async Task<string> NameAsync(ArmadaServerComponents components, string? employeeId)
        {
            return (String.IsNullOrEmpty(employeeId) ? null : await components.Database.Employees.ReadAsync(employeeId).ConfigureAwait(false))?.Name ?? "Armada";
        }

        private static void Run(ArmadaServerComponents components, Func<Task> work, string what)
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    await work().ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    components.Logging.Warn(_Header + what + " failed: " + ex.Message);
                }
            });
        }
    }
}
