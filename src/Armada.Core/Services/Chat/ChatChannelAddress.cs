namespace Armada.Core.Services.Chat
{
    using System;
    using System.Text.RegularExpressions;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Reads a channel out of what a person pastes: its link in Slack or Teams, its id, or the word for direct messages.
    /// </summary>
    public static class ChatChannelAddress
    {
        #region Private-Members

        private static readonly Regex _SlackId = new Regex("^[CG][A-Z0-9]{6,}$", RegexOptions.CultureInvariant | RegexOptions.ECMAScript, TimeSpan.FromSeconds(1));

        #endregion

        #region Public-Methods

        /// <summary>
        /// The id of a channel.
        /// </summary>
        /// <param name="provider">Chat service.</param>
        /// <param name="text">A link to the channel, its id, or "direct".</param>
        /// <returns>The id that the service uses, <see cref="ChatLink.Direct"/>, or null when the text names no channel.</returns>
        public static string? Read(ChatProviderEnum provider, string? text)
        {
            string value = (text ?? String.Empty).Trim();
            if (value.Length == 0) return null;
            if (String.Equals(value, ChatLink.Direct, StringComparison.OrdinalIgnoreCase)) return ChatLink.Direct;
            if (Uri.TryCreate(value, UriKind.Absolute, out Uri? link) && (link.Scheme == Uri.UriSchemeHttps || link.Scheme == Uri.UriSchemeHttp)) return FromLink(provider, link);
            return IsId(provider, value) ? value : null;
        }

        #endregion

        #region Private-Methods

        private static string? FromLink(ChatProviderEnum provider, Uri link)
        {
            foreach (string part in link.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries))
            {
                string value = Uri.UnescapeDataString(part);
                if (IsId(provider, value)) return value;
            }

            return null;
        }

        // A channel of Slack is C or G and capitals; one of Teams is a thread such as 19:...@thread.tacv2.
        private static bool IsId(ChatProviderEnum provider, string value)
        {
            if (provider == ChatProviderEnum.Slack) return _SlackId.IsMatch(value);
            return value.StartsWith("19:", StringComparison.Ordinal) && value.Contains("@thread.", StringComparison.Ordinal);
        }

        #endregion
    }
}
