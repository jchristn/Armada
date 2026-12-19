namespace Armada.Core.Services.Triggers
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Chat;

    /// <summary>
    /// Gives the messages of a chat channel to the triggers that name it. Who may fire them is decided before, by the link.
    /// </summary>
    public sealed class ChatTriggers : IChatTriggers
    {
        private readonly DatabaseDriver _Database;
        private readonly TriggerReceiver _Receiver;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="receiver">Records the fires.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ChatTriggers(DatabaseDriver database, TriggerReceiver receiver)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Receiver = receiver ?? throw new ArgumentNullException(nameof(receiver));
        }

        /// <inheritdoc />
        public async Task<bool> AnyAsync(ChatLink link, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(link);
            return (await OfAsync(link, token).ConfigureAwait(false)).Count > 0;
        }

        /// <inheritdoc />
        public async Task<ChatTriggerResult> FireAsync(ChatLink link, ChatEvent message, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(link);
            ArgumentNullException.ThrowIfNull(message);
            ChatTriggerResult result = new ChatTriggerResult();
            foreach (Trigger trigger in await OfAsync(link, token).ConfigureAwait(false))
            {
                if (!await _Receiver.ReceiveChatAsync(trigger, message, token).ConfigureAwait(false)) continue;
                result.Any = true;
                if (String.Equals(trigger.EmployeeId, link.EmployeeId, StringComparison.Ordinal)) result.WakesListener = true;
            }

            return result;
        }

        private async Task<List<Trigger>> OfAsync(ChatLink link, CancellationToken token)
        {
            return (await _Database.Triggers.EnumerateEnabledAsync(TriggerKindEnum.Chat, token).ConfigureAwait(false))
                .Where(t => String.Equals(t.TenantId, link.TenantId, StringComparison.Ordinal) && String.Equals(t.ChatLinkId, link.Id, StringComparison.Ordinal)).ToList();
        }
    }
}
