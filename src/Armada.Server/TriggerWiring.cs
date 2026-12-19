namespace Armada.Server
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Triggers;

    /// <summary>
    /// Composes triggers (AG-5.7, AG-5.8) into the Admiral: the receiver, the dispatcher that starts their work in batches,
    /// the watcher that hands Armada events to Event triggers, and the trigger.fired event.
    /// </summary>
    internal static class TriggerWiring
    {
        /// <summary>
        /// Time between two passes of the dispatcher and the event watcher.
        /// </summary>
        internal static readonly TimeSpan PassInterval = TimeSpan.FromSeconds(2);

        private const string _Header = "[TriggerWiring] ";

        /// <summary>
        /// Create the trigger services and start their loop. Call after the agent tasks are wired and before the routes and
        /// tools.
        /// </summary>
        /// <param name="components">The Admiral's components.</param>
        /// <param name="lineages">Lineages of the mission services.</param>
        /// <exception cref="ArgumentNullException">Thrown when a required argument is null.</exception>
        internal static void Apply(ArmadaServerComponents components, LineageContext lineages)
        {
            ArgumentNullException.ThrowIfNull(components);
            ArgumentNullException.ThrowIfNull(lineages);
            TimeProvider time = components.Time;
            TriggerRateLimiter rate = new TriggerRateLimiter(time);
            TriggerIntake intake = new TriggerIntake(components.Database, components.ObjectiveService);
            TriggerReceiver receiver = new TriggerReceiver(components.Database, components.SecretStore, components.Settings, rate, intake, time, components.Logging);
            TriggerDispatcher dispatcher = new TriggerDispatcher(components.Database, time, components.Logging)
            {
                Wakes = components.Wakes,
                Turns = components.AgentTasks?.Turns,
                Admiral = components.Admiral,
                Authority = components.Authority,
                Lineages = lineages
            };
            receiver.OnFire = fire => Broadcast(components, fire);
            dispatcher.OnFire = fire => Broadcast(components, fire);
            components.TriggerReceiver = receiver;
            components.TriggerDispatcher = dispatcher;
            components.Triggers = new TriggerService(components.Database, components.SecretStore, components.Settings, receiver, dispatcher, intake);
            components.Retention.Rules.Add(new TriggerFireRetention(components.Database));
            TriggerEventWatcher watcher = new TriggerEventWatcher(components.Database, receiver, time, components.Logging);

            CancellationToken stop = components.TokenSource.Token;
            _ = Task.Run(async () =>
            {
                while (!stop.IsCancellationRequested)
                {
                    try
                    {
                        await Task.Delay(PassInterval, stop).ConfigureAwait(false);
                        await watcher.PassAsync(stop).ConfigureAwait(false);
                        await dispatcher.FlushDueAsync(stop).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        components.Logging.Warn(_Header + "trigger pass failed: " + ex.Message);
                    }
                }
            });
        }

        private static void Broadcast(ArmadaServerComponents components, TriggerFire fire)
        {
            components.WebSocketHub?.BroadcastToTenant(fire.TenantId, "trigger.fired", new
            {
                id = fire.Id, triggerId = fire.TriggerId, kind = fire.Kind.ToString(), outcome = fire.Outcome.ToString(), result = fire.Result?.ToString(),
                startedKind = fire.StartedKind?.ToString(), startedId = fire.StartedId, lineageId = fire.LineageId
            });
        }
    }
}
