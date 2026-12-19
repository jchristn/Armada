namespace Armada.Core.Services.Chat
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// Cuts a text for a chat: its first part for a channel that shows summaries, or as many posts as the whole takes.
    /// </summary>
    public static class ChatText
    {
        /// <summary>
        /// Most characters of a summary.
        /// </summary>
        public const int SummaryLength = 2000;

        /// <summary>
        /// Most characters of one post. Slack advises fewer than 4,000, and the author's name and its markup need room.
        /// </summary>
        public const int PostLength = 3500;

        /// <summary>
        /// Most posts of one text. What is left after them is in Armada.
        /// </summary>
        public const int MaxPosts = 10;

        /// <summary>
        /// The line after a text that was cut.
        /// </summary>
        public const string MoreInArmada = "_This is the first part. The whole text is in Armada._";

        internal const string OpenInArmada = "Open in Armada";

        internal static string Short(string text, int max)
        {
            if (text.Length <= max) return text;
            int length = max - 3;
            if (Char.IsHighSurrogate(text[length - 1])) length--;
            return text.Substring(0, length) + "...";
        }

        /// <summary>
        /// The posts of a text.
        /// </summary>
        /// <param name="text">Text.</param>
        /// <param name="show">How much to show.</param>
        /// <returns>One or more posts, or none for an empty text.</returns>
        public static List<string> Posts(string? text, ChatShowEnum show)
        {
            string rest = (text ?? String.Empty).Trim();
            List<string> posts = new List<string>();
            if (rest.Length == 0) return posts;
            if (show == ChatShowEnum.Summaries)
            {
                posts.Add(rest.Length <= SummaryLength ? rest : Closed(rest.Substring(0, CutAt(rest, SummaryLength)).TrimEnd()) + "\n\n" + MoreInArmada);
                return posts;
            }

            while (rest.Length > PostLength && posts.Count < MaxPosts)
            {
                int cut = CutAt(rest, PostLength);
                string part = rest.Substring(0, cut).TrimEnd();
                rest = rest.Substring(cut).TrimStart('\r', '\n');
                bool open = IsFenceOpen(part);
                posts.Add(open ? part + "\n```" : part);
                if (open) rest = "```\n" + rest;
            }

            if (posts.Count == MaxPosts && rest.Length > 0) posts[MaxPosts - 1] += "\n\n" + MoreInArmada;
            else if (rest.Length > 0) posts.Add(rest);
            return posts;
        }

        // The end of a paragraph, a line or a word, and never the middle of a character that takes two.
        private static int CutAt(string text, int limit)
        {
            foreach (string mark in new[] { "\n\n", "\n", " " })
            {
                int at = text.LastIndexOf(mark, limit - 1, limit - limit / 3, StringComparison.Ordinal);
                if (at > 0) return at;
            }

            return Char.IsLowSurrogate(text[limit]) ? limit - 1 : limit;
        }

        private static string Closed(string part)
        {
            return IsFenceOpen(part) ? part + "\n```" : part;
        }

        private static bool IsFenceOpen(string part)
        {
            bool open = false;
            foreach (string line in part.Split('\n')) if (line.TrimStart().StartsWith("```", StringComparison.Ordinal)) open = !open;
            return open;
        }
    }
}
