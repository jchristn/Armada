namespace Armada.Server
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Chat.Teams;

    /// <summary>
    /// Tells the proxy which Teams bots this Admiral takes calls for (AG-16.18).
    /// </summary>
    internal static class TeamsBotReader
    {
        internal static async Task<RemoteTunnelChatBots> ReadAsync(DatabaseDriver database, CancellationToken token)
        {
            List<ChatConnection> enabled = await database.ChatConnections.EnumerateEnabledAsync(token).ConfigureAwait(false);
            return new RemoteTunnelChatBots
            {
                Bots = enabled.Where(c => c.Provider == ChatProviderEnum.Teams && c.Delivery == ChatDeliveryEnum.Https && c.AppId != null && c.WorkspaceId != null)
                    .OrderBy(c => c.CreatedUtc).Take(RemoteTunnelChatBots.MaxBots)
                    .Select(c => new TeamsBot { ConnectionId = c.Id, AppId = c.AppId!, WorkspaceId = c.WorkspaceId! }).ToList()
            };
        }
    }
}
