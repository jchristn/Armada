namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The options of a Needs You item in plain English, for the terminal clients. <see cref="InboxKindCatalog"/> says which
    /// options an item has; the dashboard, the phone app and VS Code have the same words in lib/inboxAnswers.ts. Immutable.
    /// </summary>
    public sealed class InboxAnswerWords
    {
        #region Public-Members

        /// <summary>
        /// What is sent to the server.
        /// </summary>
        public string Option { get; }

        /// <summary>
        /// Label, which says what it acts on.
        /// </summary>
        public string Label { get; }

        /// <summary>
        /// The question before it is sent, with {{title}} for the item, or null when nothing is asked.
        /// </summary>
        public string? Question { get; }

        #endregion

        #region Private-Members

        private static readonly Dictionary<string, InboxAnswerWords> _Words = new[]
        {
            new InboxAnswerWords("retry_landing", "Retry Landing", null),
            new InboxAnswerWords("restart", "Restart Mission", "Restart mission \"{{title}}\"? This will reset the mission to Pending status."),
            new InboxAnswerWords("cancel", "Cancel Mission", "Cancel mission \"{{title}}\"? The mission will be set to Cancelled status but remains in the database. Use Purge to permanently remove it."),
            new InboxAnswerWords("resume", "Resume the order", null),
            new InboxAnswerWords("pause", "Pause the order", null)
        }.ToDictionary(w => w.Option, StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        private InboxAnswerWords(string option, string label, string? question)
        {
            Option = option;
            Label = label;
            Question = question;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The words of one option. An option without words is called by its name.
        /// </summary>
        /// <param name="option">Option, for example retry_landing.</param>
        /// <returns>The words.</returns>
        /// <exception cref="ArgumentException">Thrown when option is empty.</exception>
        public static InboxAnswerWords Of(string option)
        {
            ArgumentException.ThrowIfNullOrEmpty(option);
            if (_Words.TryGetValue(option, out InboxAnswerWords? words)) return words;
            string name = Char.ToUpperInvariant(option[0]) + option.Substring(1).Replace('_', ' ');
            return new InboxAnswerWords(option, name, name + ": {{title}}");
        }

        /// <summary>
        /// The options of an item that a press answers. A decision with a screen of its own and a model alert need more.
        /// </summary>
        /// <param name="item">Item, or null.</param>
        /// <returns>The words of each, in the item's order.</returns>
        public static List<InboxAnswerWords> For(InboxItem? item)
        {
            InboxKind? kind = InboxKindCatalog.Find(item?.Kind);
            if (item == null || kind == null || kind.Name == InboxItemKinds.ModelAlert) return new List<InboxAnswerWords>();
            if (kind.Tier == InboxTierEnum.Decision && kind.Name != InboxItemKinds.WakeAttention) return new List<InboxAnswerWords>();
            return item.Options.Select(Of).ToList();
        }

        #endregion
    }
}
