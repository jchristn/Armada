namespace Armada.Core.Services.Chat
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Says of the messages of a conversation which were written in a chat.
    /// </summary>
    internal static class ChatSources
    {
        internal static async Task FillAsync(DatabaseDriver database, IReadOnlyCollection<ConversationMessage> messages, CancellationToken token)
        {
            List<string> said = messages.Where(m => m.Role == ConversationMessageRoleEnum.User).Select(m => m.Id).ToList();
            if (said.Count == 0) return;
            Dictionary<string, ChatConnection?> connections = new Dictionary<string, ChatConnection?>(StringComparer.Ordinal);
            Dictionary<string, ChatLink?> links = new Dictionary<string, ChatLink?>(StringComparer.Ordinal);
            foreach (ChatEvent written in await database.ChatEvents.EnumerateByMessagesAsync(said, token).ConfigureAwait(false))
            {
                ConversationMessage? message = messages.FirstOrDefault(m => m.Id == written.ConversationMessageId);
                if (message == null || message.TenantId != written.TenantId) continue;
                if (!connections.TryGetValue(written.ConnectionId, out ChatConnection? connection)) connections[written.ConnectionId] = connection = await database.ChatConnections.ReadAsync(written.ConnectionId, token).ConfigureAwait(false);
                if (connection == null) continue;
                ChatLink? link = null;
                if (written.LinkId != null && !links.TryGetValue(written.LinkId, out link)) links[written.LinkId] = link = await database.ChatLinks.ReadAsync(written.TenantId, written.LinkId, token).ConfigureAwait(false);
                message.ChatSource = new ChatMessageSource
                {
                    Provider = connection.Provider, ConnectionId = connection.Id, ConnectionName = connection.Name, LinkId = link?.Id, ChannelName = written.IsDirect ? null : link?.ChannelName,
                    IsDirect = written.IsDirect, EditedUtc = written.EditedUtc, DeletedUtc = written.DeletedUtc
                };
            }
        }
    }
}
