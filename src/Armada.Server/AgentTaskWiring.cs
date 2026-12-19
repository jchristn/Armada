namespace Armada.Server
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Server.Ask;

    /// <summary>
    /// Composes assigning work (AG-3.4) and management turns (AG-3.5) into the Admiral: the task service, the turns it files
    /// for, the events it sends, and what settles a task: the end of a turn, a change of a voyage or a mission, and a sweep.
    /// </summary>
    internal static class AgentTaskWiring
    {
        /// <summary>
        /// Time between two sweeps of the unfinished tasks.
        /// </summary>
        internal static readonly TimeSpan SweepInterval = TimeSpan.FromSeconds(60);

        private const string _Header = "[AgentTaskWiring] ";

        /// <summary>
        /// Create the task service and connect it. Call after the conversation turns and before the routes and tools.
        /// </summary>
        /// <param name="components">The Admiral's components.</param>
        /// <param name="lineages">Lineages of the mission services.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        internal static void Apply(ArmadaServerComponents components, LineageContext lineages)
        {
            ArgumentNullException.ThrowIfNull(components);
            ArgumentNullException.ThrowIfNull(lineages);
            AgentTaskService tasks = new AgentTaskService(components.Database, components.Authority, lineages, components.Admiral, components.Logging);
            components.AgentTasks = tasks;
            tasks.Turns = new ManagementTurns(components.Database, components.AskTurns);
            tasks.OnChanged = change => components.WebSocketHub?.BroadcastToTenant(change.TenantId, AgentTaskChange.EventType, new
            {
                id = change.Id, kind = change.Kind.ToString(), state = change.State.ToString(), employeeId = change.EmployeeId, callerEmployeeId = change.CallerEmployeeId, lineageId = change.LineageId
            });
            components.AskTurns.OnTurnEnded = (turn, finished, text) => tasks.OnTurnEndedAsync(turn, finished, text);

            Action<Proposal>? created = components.Conversations.OnProposalCreated;
            components.Conversations.OnProposalCreated = proposal =>
            {
                created?.Invoke(proposal);
                Run(components, () => tasks.OnProposalCreatedAsync(proposal), "team request " + proposal.Id);
            };

            if (components.WebSocketHub != null)
            {
                components.WebSocketHub.EntityChanged += (entityType, entityId) =>
                {
                    if (entityType == "voyage") Run(components, () => tasks.SettleWorkAsync(entityId, null), "voyage " + entityId);
                    else if (entityType == "mission") Run(components, () => tasks.SettleWorkAsync(null, entityId), "mission " + entityId);
                };
            }

            CancellationToken stop = components.TokenSource.Token;
            _ = Task.Run(async () =>
            {
                while (!stop.IsCancellationRequested)
                {
                    try
                    {
                        await tasks.SweepAsync(stop).ConfigureAwait(false);
                        await Task.Delay(SweepInterval, stop).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (stop.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        components.Logging.Warn(_Header + "task sweep failed: " + ex.Message);
                        try { await Task.Delay(SweepInterval, stop).ConfigureAwait(false); }
                        catch (OperationCanceledException) { break; }
                    }
                }
            });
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
                    components.Logging.Warn(_Header + "settling the tasks of " + what + " failed: " + ex.Message);
                }
            });
        }
    }
}
