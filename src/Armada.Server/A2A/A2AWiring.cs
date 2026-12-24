namespace Armada.Server.A2A
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using WatsonWebserver.Core;

    /// <summary>
    /// Composes the A2A binding into the Admiral: the host, the approvers a waiting task asks about, and the decision that
    /// lets a task waiting on a proposal go on.
    /// </summary>
    internal static class A2AWiring
    {
        private const string _Header = "[A2AWiring] ";

        /// <summary>
        /// Create the host. Call after <see cref="AgentTaskWiring.Apply"/>, the vault's wiring and the peers' (RemoteWiring).
        /// </summary>
        /// <param name="components">The Admiral's components.</param>
        /// <param name="authenticate">How the Admiral authenticates a request, without counting a failure.</param>
        /// <param name="recordRefusal">Counts a credential that is neither a person's nor a peer's against the address.</param>
        /// <returns>The host.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        internal static async Task<A2AHost> ApplyAsync(ArmadaServerComponents components, Func<HttpContextBase, Task<AuthContext>> authenticate, Action<HttpContextBase>? recordRefusal = null)
        {
            ArgumentNullException.ThrowIfNull(components);
            ArgumentNullException.ThrowIfNull(authenticate);
            Armada.Server.Ask.ProposalDecisions? decisions = components.AskActions?.Decisions;
            if (decisions != null) components.AgentTasks.NameApprovers = (proposal, token) => decisions.NameApproversAsync(new List<Proposal> { proposal }, token);

            Action<string, string, string, object>? sink = components.Conversations.OnUserEvent;
            components.Conversations.OnUserEvent = (tenantId, userId, eventType, payload) =>
            {
                sink?.Invoke(tenantId, userId, eventType, payload);
                if (eventType == "proposal.changed") OnProposalChanged(components, payload);
            };

            A2AHost host = new A2AHost(components.Settings, components.Database, components.AgentTasks, components.AgentCards, components.SecretStore, decisions, new PeerA2AAuthenticator(components.Peers, components.Database), authenticate, components.Artifacts, components.Logging, recordRefusal);
            host.UsePushPolicy(await components.OutboundPolicy.PolicyForAsync(null).ConfigureAwait(false));
            return host;
        }

        private static void OnProposalChanged(ArmadaServerComponents components, object payload)
        {
            ProposalChange? change;
            try
            {
                change = JsonSerializer.Deserialize<ProposalChange>(JsonSerializer.Serialize(payload, ArmadaServer.JsonOptions), ArmadaServer.JsonOptions);
            }
            catch (JsonException)
            {
                return;
            }

            Proposal? proposal = change?.Proposal;
            if (proposal == null || proposal.Status == ProposalStatusEnum.Pending) return;
            _ = Task.Run(async () =>
            {
                try { await components.AgentTasks.OnProposalDecidedAsync(proposal, CancellationToken.None).ConfigureAwait(false); }
                catch (Exception ex) { components.Logging.Warn(_Header + "resuming the tasks of proposal " + proposal.Id + " failed: " + ex.Message); }
            });
        }
    }
}
