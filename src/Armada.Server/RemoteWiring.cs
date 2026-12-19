namespace Armada.Server
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Peers;
    using Armada.Core.Services.Remote;
    using Armada.Server.Remote;

    /// <summary>
    /// Builds peers, remote employees and employees as MCP tools (AG-4.12 to AG-4.15), and runs their sweep: cards that are
    /// due are fetched, announcements that lapsed expire, and stages a restart left with an agent start again.
    /// </summary>
    internal static class RemoteWiring
    {
        private const string _Header = "[RemoteWiring] ";

        internal static void Apply(ArmadaServerComponents components, MissionService missions)
        {
            ArgumentNullException.ThrowIfNull(components);
            ArgumentNullException.ThrowIfNull(missions);
            components.RemoteOutbound = new VaultRemoteOutboundHandlers(components.OutboundPolicy);
            IRemoteAgentClient client = new VoltaicRemoteAgentClient(components.RemoteOutbound, components.Settings.RemoteEmployees);
            ISecretStore secrets = components.SecretStore;

            components.Peers = new PeerService(components.Database, components.SecretStore, missions.Lineages, components.Logging);
            components.RemoteEmployees = new RemoteEmployeeService(components.Database, client, components.Hiring, secrets, components.Settings, components.Logging);
            components.EmployeeTools = new EmployeeToolService(components.Database, components.AgentTasks, components.Settings);

            RemoteConsultCheck consult = new RemoteConsultCheck(components.Authority);
            RemoteWorkSender sender = new RemoteWorkSender(components.Database, client, secrets, components.RemoteEmployees, components.Settings, components.Logging);
            CancellationToken stop = components.TokenSource.Token;
            RemoteTaskSender taskSender = new RemoteTaskSender(components.Database, sender, consult, components.Logging) { Tasks = components.AgentTasks, Stopping = stop };
            components.AgentTasks.Remote = taskSender;
            components.RemoteStages = new RemoteStageRunner(missions, components.Database, sender, consult, components.Settings, components.Logging) { Stopping = stop };
            missions.RemoteStages = components.RemoteStages;
            if (components.Consults.Answerers != null) components.Consults.Answerers = new RemoteConsultTurns(components.Database, components.Consults.Answerers, sender, consult);

            Action<A2APeerChange> changed = change => components.WebSocketHub?.BroadcastToTenant(change.TenantId, A2APeerChange.EventType, new
            {
                id = change.Id, change = change.Change, peerState = change.PeerState?.ToString(), agentState = change.AgentState?.ToString()
            });
            components.Peers.OnChanged = changed;
            components.RemoteEmployees.OnChanged = changed;

            _ = Task.Run(async () =>
            {
                try
                {
                    int requeued = await components.RemoteStages.RecoverAsync(stop).ConfigureAwait(false);
                    if (requeued > 0) components.Logging.Info(_Header + requeued + " remote stage(s) requeued after the restart");
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    components.Logging.Warn(_Header + "remote stage recovery failed: " + ex.Message);
                }

                while (!stop.IsCancellationRequested)
                {
                    try
                    {
                        await Task.Delay(TimeSpan.FromSeconds(components.Settings.RemoteEmployees.SweepIntervalSeconds), stop).ConfigureAwait(false);
                        await components.RemoteEmployees.SweepAsync(stop).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (stop.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        components.Logging.Warn(_Header + "remote employee sweep failed: " + ex.Message);
                    }
                }
            });
        }
    }
}
