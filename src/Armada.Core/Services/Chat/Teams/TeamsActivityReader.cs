namespace Armada.Core.Services.Chat.Teams
{
    using System;
    using System.Linq;
    using System.Text.Json;
    using System.Text.RegularExpressions;
    using Armada.Core.Enums;

    /// <summary>
    /// Turns an activity of Teams into an event. It checks nothing: the caller has checked who sent it.
    /// </summary>
    internal static class TeamsActivityReader
    {
        internal const string BotPrefix = "28:";

        private static readonly Regex _Mention = new Regex("<at[^>]*>(.*?)</at>", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));

        internal static ChatIncoming? Read(TeamsActivity activity, string appId)
        {
            ChatEventKindEnum kind;
            switch (activity.Type)
            {
                case "message":
                    kind = ChatEventKindEnum.Message;
                    break;
                case "messageUpdate":
                    if (activity.ChannelData?.EventType != "editMessage") return null;
                    kind = ChatEventKindEnum.Edited;
                    break;
                case "messageDelete":
                    kind = ChatEventKindEnum.Deleted;
                    break;
                default:
                    return null;
            }

            bool channel = activity.Conversation?.ConversationType == "channel";
            // The id of a channel's conversation also names a thread, so the channel is read where Teams names it alone.
            string? channelId = channel ? activity.ChannelData?.Channel?.Id : activity.Conversation?.Id;
            if (String.IsNullOrEmpty(activity.Id) || String.IsNullOrEmpty(channelId)) return null;
            string? thread = activity.ChannelData?.ReplyChain?.Id;
            string text = Text(activity, out bool mentioned);
            string from = activity.From?.Id ?? String.Empty;
            string? click = kind == ChatEventKindEnum.Message ? Click(activity.Value) : null;
            bool own = from == BotPrefix + appId || (from.Length > 0 && from == activity.Recipient?.Id);
            return new ChatIncoming
            {
                Kind = click == null ? kind : ChatEventKindEnum.Action,
                ActionId = click == null ? null : activity.Id,
                ChannelId = channelId,
                ThreadId = String.IsNullOrEmpty(thread) || thread == activity.Id ? null : thread,
                MessageId = activity.Id,
                IsDirect = activity.Conversation?.ConversationType == "personal",
                AccountId = from.Length == 0 ? null : from,
                AccountName = activity.From?.Name,
                Text = click ?? text,
                Mentioned = mentioned,
                // The text itself comes as an attachment too, as HTML.
                HasFiles = activity.Attachments?.Any(a => a.ContentType != null && a.ContentType != "text/html") == true,
                IsOwn = own,
                IsBot = !own && (from.Length == 0 || from.StartsWith(BotPrefix, StringComparison.Ordinal) || activity.From?.Role == "bot"),
                ServiceUrl = activity.ServiceUrl
            };
        }

        private static string? Click(object? value)
        {
            return value == null ? null : ChatHttp.Read<TeamsClick>(JsonSerializer.Serialize(value))?.Click;
        }

        private static string Text(TeamsActivity activity, out bool mentioned)
        {
            string text = activity.Text ?? String.Empty;
            mentioned = false;
            foreach (TeamsEntity entity in activity.Entities ?? Enumerable.Empty<TeamsEntity>())
            {
                if (entity.Type != "mention" || entity.Mentioned?.Id == null || entity.Mentioned.Id != activity.Recipient?.Id) continue;
                mentioned = true;
                if (!String.IsNullOrEmpty(entity.Text)) text = text.Replace(entity.Text, String.Empty, StringComparison.Ordinal);
            }

            return _Mention.Replace(text, "@$1").Replace("&nbsp;", " ", StringComparison.Ordinal).Trim();
        }
    }
}
