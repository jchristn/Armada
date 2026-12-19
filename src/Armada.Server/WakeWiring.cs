namespace Armada.Server
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Server.Ask;

    /// <summary>
    /// Composes standing orders (AG-5.5), the wake scheduler (AG-5.6) and wake turns (AG-5.9) into the Admiral: the services,
    /// the turns a wake files, the Dispatch action, the desk that tells people what a wake raised, the pinned notes, the wake.changed event, the end of a turn, and the scheduler's loop.
    /// </summary>
    internal static class WakeWiring
    {
        private const string _Header = "[WakeWiring] ";

        /// <summary>
        /// Create the services and start the scheduler. Call after <see cref="AgentTaskWiring"/>, whose end-of-turn handler
        /// this one chains, <see cref="ContactWiring"/>, whose urgent messages wake their
        /// recipients, and <see cref="ServerDeskWiring"/>, whose desk and notifications wakes use, and before the routes and
        /// tools.
        /// </summary>
        /// <param name="components">The Admiral's components.</param>
        /// <param name="lineages">Lineages of the mission services.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        internal static void Apply(ArmadaServerComponents components, LineageContext lineages)
        {
            ArgumentNullException.ThrowIfNull(components);
            ArgumentNullException.ThrowIfNull(lineages);
            WakeOutcomeService outcomes = new WakeOutcomeService(components.Database, components.Settings, components.Logging, components.Time);
            WakeScheduler scheduler = new WakeScheduler(components.Database, components.Settings, components.Logging, outcomes, lineages, components.Time);
            scheduler.Turns = new ManagementTurns(components.Database, components.AskTurns);
            scheduler.Dispatcher = new StandingOrderDispatcher(components.Database, components.Authority, components.Admiral);
            scheduler.Notes = new EmployeeWakeNotes(components.Database, components.Settings.Memory, components.Logging);
            WakeDesk desk = new WakeDesk(components.Database, components.Logging, components.Time) { Push = components.PushNotifications, Notifications = components.Notifications };
            outcomes.Desk = desk;
            StandingOrderService orders = new StandingOrderService(components.Database, components.Settings, components.Logging, scheduler, components.Time) { Desk = desk, Retunes = components.Retunes };
            components.WakeOutcomes = outcomes;
            components.Wakes = scheduler;
            components.AgentMessages.Wakes = scheduler;
            components.StandingOrders = orders;
            components.OrganizationManifests.StandingOrders = orders;

            outcomes.OnChanged = change =>
            {
                ServerDeskWiring.Stale(components, change.TenantId);
                components.WebSocketHub?.BroadcastToTenant(change.TenantId, WakeChange.EventType, new
                {
                    id = change.WakeId, standingOrderId = change.StandingOrderId, employeeId = change.EmployeeId, state = change.State?.ToString(), outcome = change.Outcome?.ToString(), orderState = change.OrderState.ToString()
                });
            };
            orders.OnChanged = order =>
            {
                outcomes.Changed(null, order);
                scheduler.Kick();
            };

            orders.Once.OnChanged = wake =>
            {
                outcomes.Changed(wake, null);
                scheduler.Kick();
            };

            Func<Turn, bool, string?, Task>? ended = components.AskTurns.OnTurnEnded;
            components.AskTurns.OnTurnEnded = async (turn, finished, text) =>
            {
                if (ended != null) await ended(turn, finished, text).ConfigureAwait(false);
                try
                {
                    await outcomes.OnTurnEndedAsync(turn, finished).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    components.Logging.Warn(_Header + "settling the wakes of turn " + turn.Id + " failed: " + ex.Message);
                }
            };

            CancellationToken stop = components.TokenSource.Token;
            _ = Task.Run(() => scheduler.RunAsync(stop));
        }
    }
}
