namespace Armada.Core.Services.Chat.Teams
{
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// A card as an Adaptive Card. Its texts are text runs, in which Markdown is only characters, so that what an item says can
    /// neither mention anybody nor hide a link.
    /// </summary>
    internal static class TeamsCards
    {
        private const string _Type = "application/vnd.microsoft.card.adaptive";
        private const int _MaxTitle = 250;
        private const int _MaxText = 6000;

        internal static TeamsAttachment Build(ChatOutgoing message, ChatCard card)
        {
            List<object> body = new List<object> { Text(ChatText.Short(card.Title, _MaxTitle), true) };
            body.AddRange(new[] { card.Detail, string.Join("\n", card.Facts), card.Outcome }.Where(t => !string.IsNullOrWhiteSpace(t)).OfType<string>().Select(t => Text(ChatText.Short(t, _MaxText), false)));
            // Action.Submit arrives as a message, which is stored and answered like any other.
            List<object> actions = card.Options.Select(o => (object)new { type = "Action.Submit", title = o.Label, data = new TeamsClick { Click = ChatClick.Write(message.PostId, message.CardVersion, o.Name) } }).ToList();
            if (card.Url != null) actions.Add(new { type = "Action.OpenUrl", title = ChatText.OpenInArmada, url = card.Url });
            return new TeamsAttachment { ContentType = _Type, Content = new { type = "AdaptiveCard", version = "1.4", body, actions } };
        }

        private static object Text(string text, bool title)
        {
            return new { type = "RichTextBlock", inlines = new[] { new { type = "TextRun", text, weight = title ? "Bolder" : "Default", size = title ? "Medium" : "Default" } } };
        }
    }
}
