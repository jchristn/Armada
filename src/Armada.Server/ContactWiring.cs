namespace Armada.Server
{
    using System;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.Ask;

    /// <summary>
    /// Composes consults (AG-7.4) and messages (AG-7.5) into the Admiral: the services, the turns that answer and read, the
    /// events they send, and what a restart left behind.
    /// </summary>
    internal static class ContactWiring
    {
        private const string _Header = "[ContactWiring] ";

        /// <summary>
        /// Create the services and connect them. Call after <see cref="AgentTaskWiring"/> and before the routes and tools.
        /// </summary>
        /// <param name="components">The Admiral's components.</param>
        /// <param name="lineages">Lineages of the mission services.</param>
        /// <param name="dispatcher">Gives a turn its captain.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        internal static void Apply(ArmadaServerComponents components, LineageContext lineages, ITurnDispatcher dispatcher)
        {
            ArgumentNullException.ThrowIfNull(components);
            ArgumentNullException.ThrowIfNull(lineages);
            ArgumentNullException.ThrowIfNull(dispatcher);
            ConsultTurns answerers = new ConsultTurns(components.Database, components.CaptainChat, dispatcher, components.RunTokens, components.PromptTemplateService, lineages, components.Settings, components.Logging);
            components.AskTurns.Consults = answerers;
            components.Consults = new ConsultService(components.Database, lineages, components.AgentTasks, components.Logging)
            {
                Answerers = answerers,
                Turns = components.AgentTasks.Turns,
                OnChanged = change => components.WebSocketHub?.BroadcastToTenant(change.TenantId, ConsultChange.EventType, new
                {
                    id = change.Id, state = change.State.ToString(), askerEmployeeId = change.AskerEmployeeId, employeeId = change.EmployeeId, lineageId = change.LineageId
                })
            };
            components.AgentTasks.StopConsult = components.Consults.StopAsync;
            components.AgentMessages = new AgentMessageService(components.Database, lineages, components.Logging)
            {
                Turns = components.AgentTasks.Turns,
                OnSent = change => components.WebSocketHub?.BroadcastToTenant(change.TenantId, AgentMessageChange.EventType, new
                {
                    id = change.Id, messageThreadId = change.MessageThreadId, senderEmployeeId = change.SenderEmployeeId, urgency = change.Urgency.ToString(), lineageId = change.LineageId
                })
            };

            lineages.Guard.Threads = components.AgentMessages;

            Func<Turn, bool, string?, Task>? ended = components.AskTurns.OnTurnEnded;
            components.AskTurns.OnTurnEnded = async (turn, finished, text) =>
            {
                if (ended != null) await ended(turn, finished, text).ConfigureAwait(false);
                await components.AgentMessages.OnTurnEndedAsync(turn).ConfigureAwait(false);
            };
        }

        /// <summary>
        /// Close the consults and file the messages that the last stop left behind. Call once the turns have started.
        /// </summary>
        /// <param name="components">The Admiral's components.</param>
        /// <returns>Task.</returns>
        internal static async Task RecoverAsync(ArmadaServerComponents components)
        {
            try
            {
                int consults = await components.Consults.RecoverAsync(components.TokenSource.Token).ConfigureAwait(false);
                int messages = await components.AgentMessages.RecoverAsync(components.TokenSource.Token).ConfigureAwait(false);
                if (consults + messages > 0) components.Logging.Info(_Header + consults + " consult(s) were cut off by the last stop, and " + messages + " message(s) were filed late");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                components.Logging.Warn(_Header + "recovery failed: " + ex.ToString());
            }
        }
    }
}
