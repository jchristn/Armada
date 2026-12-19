namespace Armada.Core.Services.Chat
{
    using System;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Reads which channel a person means: they paste its id, or the link that Slack or Teams copies for it, or
    /// write the name of a Slack channel, which comes back as <c>#name</c> and has to be looked up.
    /// </summary>
    internal static class ChatChannelReference
    {
        internal static string Read(ChatProviderEnum provider, string? given)
        {
            string text = (given ?? String.Empty).Trim();
            if (String.Equals(text, ChatLink.Direct, StringComparison.OrdinalIgnoreCase)) return ChatLink.Direct;
            if (text.StartsWith('#'))
            {
                string name = text.Substring(1).Trim();
                if (provider != ChatProviderEnum.Slack) throw new ArgumentException("Teams cannot look a channel up by its name. In Teams, open the channel's menu, choose Copy link, and give that link.", nameof(given));
                if (name.Length == 0 || name.Any(Char.IsWhiteSpace)) throw new ArgumentException("This is no name of a Slack channel. Give the name as Slack shows it, such as #builds, or the channel's link.", nameof(given));
                return "#" + name.ToLowerInvariant();
            }

            if (!Uri.TryCreate(text, UriKind.Absolute, out Uri? url) || (url.Scheme != "https" && url.Scheme != "http")) return text;
            string[] parts = url.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(Uri.UnescapeDataString).ToArray();
            if (provider == ChatProviderEnum.Slack)
            {
                // https://example.slack.com/archives/C0123 and https://app.slack.com/client/T0123/C0123
                if (Is(url, "slack.com") && parts.Length >= 2 && parts[0] == "archives") return parts[1];
                if (Is(url, "slack.com") && parts.Length >= 3 && parts[0] == "client") return parts[2];
            }
            else if ((Is(url, "microsoft.com") || Is(url, "cloud.microsoft")) && parts.Length >= 3 && parts[0] == "l" && (parts[1] == "channel" || parts[1] == "chat"))
            {
                // https://teams.microsoft.com/l/channel/19%3Aabc%40thread.tacv2/General?groupId=...
                return parts[2];
            }

            throw new ArgumentException("This link names no channel of " + (provider == ChatProviderEnum.Slack ? "Slack. In Slack, open the channel's menu and choose Copy, Copy link." : "Teams. In Teams, open the channel's menu and choose Copy link."), nameof(given));
        }

        private static bool Is(Uri url, string domain)
        {
            return url.Host.Equals(domain, StringComparison.OrdinalIgnoreCase) || url.Host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase);
        }
    }
}
