namespace Armada.Proxy.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Models;
    using Armada.Core.Services.Chat.Teams;

    /// <summary>
    /// Knows which Teams bots each connected Admiral takes calls for. It asks the Admiral over the tunnel, with a question that
    /// holds nothing of a call, and keeps the answer in memory. Thread safe.
    /// </summary>
    internal sealed class TeamsBotCache
    {
        // A connection that was turned off or changed is read again after this. The Admiral refuses its calls meanwhile.
        private static readonly TimeSpan _KeptFor = TimeSpan.FromMinutes(5);

        // Calls for an unknown connection cannot make the proxy ask at will.
        private readonly TimeSpan _Pause;
        private readonly InstanceRegistry _Registry;
        private readonly ConcurrentDictionary<string, TeamsBotList> _Lists = new ConcurrentDictionary<string, TeamsBotList>(StringComparer.Ordinal);

        internal TeamsBotCache(InstanceRegistry registry, TimeSpan pause)
        {
            _Registry = registry;
            _Pause = pause;
        }

        /// <summary>
        /// Find a bot.
        /// </summary>
        /// <param name="instanceId">Connected instance.</param>
        /// <param name="connectionId">Connection.</param>
        /// <param name="newerThan">A bot that a call did not match, or null. The Admiral is asked again when the pause allows it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The bot, or null when the Admiral has none of that id.</returns>
        internal async Task<TeamsBot?> FindAsync(string instanceId, string connectionId, TeamsBot? newerThan, CancellationToken token)
        {
            TeamsBotList list = _Lists.GetOrAdd(instanceId, _ => new TeamsBotList());
            TeamsBot? known = Find(list, connectionId);
            TimeSpan age = DateTime.UtcNow - list.ReadUtc;
            if (age < (known == null || newerThan != null ? _Pause : _KeptFor)) return known;
            await list.One.WaitAsync(token).ConfigureAwait(false);
            try
            {
                if (DateTime.UtcNow - list.ReadUtc < age) return Find(list, connectionId);
                RemoteTunnelEnvelope answer = await _Registry.SendRequestAsync(instanceId, RemoteTunnelProtocol.ChatBotsMethod, null, token).ConfigureAwait(false);
                // An Admiral of an older release does not know the question, and takes no calls.
                RemoteTunnelChatBots? read = answer.StatusCode == 200 ? answer.Payload?.Deserialize<RemoteTunnelChatBots>(RemoteTunnelProtocol.JsonOptions) : null;
                list.Bots = read?.Bots ?? new List<TeamsBot>();
                list.ReadUtc = DateTime.UtcNow;
                return Find(list, connectionId);
            }
            catch (JsonException ex)
            {
                throw new IOException("The Admiral's answer could not be read.", ex);
            }
            finally
            {
                list.One.Release();
            }
        }

        private static TeamsBot? Find(TeamsBotList list, string connectionId)
        {
            return list.Bots.FirstOrDefault(b => String.Equals(b.ConnectionId, connectionId, StringComparison.Ordinal));
        }
    }
}
