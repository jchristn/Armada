namespace Armada.Core.Services.Chat.Slack
{
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// A card as blocks of Slack.
    /// </summary>
    internal static class SlackCards
    {
        private const int _MaxHeader = 150;
        private const int _MaxSection = 3000;
        private const int _MaxButton = 75;

        internal static List<SlackBlock>? Build(ChatOutgoing message)
        {
            ChatCard? card = message.Card;
            if (card == null) return null;
            List<SlackBlock> blocks = new List<SlackBlock> { new SlackBlock { Type = "header", Text = SlackTextObject.Of(card.Title, _MaxHeader) } };
            foreach (string text in new[] { card.Detail, string.Join("\n", card.Facts), card.Outcome }.Where(t => !string.IsNullOrWhiteSpace(t)).OfType<string>()) blocks.Add(new SlackBlock { Text = SlackTextObject.Of(text, _MaxSection) });
            List<SlackButton> buttons = card.Options.Select(o => new SlackButton { Text = SlackTextObject.Of(o.Label, _MaxButton), ActionId = o.Name, Value = ChatClick.Write(message.PostId, message.CardVersion, o.Name) }).ToList();
            if (card.Url != null) buttons.Add(new SlackButton { Text = SlackTextObject.Of(ChatText.OpenInArmada, _MaxButton), ActionId = "open", Url = card.Url });
            if (buttons.Count > 0) blocks.Add(new SlackBlock { Type = "actions", Elements = buttons });
            return blocks;
        }
    }
}
