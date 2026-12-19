namespace Armada.Core.Services.Chat
{
    using System;
    using System.Globalization;

    /// <summary>
    /// What a button of a card sends back: the card, the version of it that the person saw, and the option. It proves nothing: who
    /// clicked and what they may do is checked when it arrives.
    /// </summary>
    public sealed class ChatClick
    {
        private const string _Prefix = "armada";

        /// <summary>
        /// The card.
        /// </summary>
        public string PostId { get; private init; } = String.Empty;

        /// <summary>
        /// The version of the card that the person saw.
        /// </summary>
        public int Version { get; private init; } = 0;

        /// <summary>
        /// The option.
        /// </summary>
        public string Option { get; private init; } = String.Empty;

        /// <summary>
        /// The value of a button.
        /// </summary>
        /// <param name="postId">Post of the card.</param>
        /// <param name="version">Version of the card.</param>
        /// <param name="option">Option.</param>
        /// <returns>The value.</returns>
        public static string Write(string postId, int version, string option)
        {
            return String.Join('|', _Prefix, postId, version.ToString(CultureInfo.InvariantCulture), option);
        }

        /// <summary>
        /// Read the value of a button.
        /// </summary>
        /// <param name="value">What arrived.</param>
        /// <returns>The click, or null when it is none of Armada's.</returns>
        public static ChatClick? Read(string? value)
        {
            string[] parts = (value ?? String.Empty).Split('|');
            if (parts.Length != 4 || parts[0] != _Prefix || parts[1].Length == 0 || parts[3].Length == 0 || !Int32.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out int version)) return null;
            return new ChatClick { PostId = parts[1], Version = version, Option = parts[3] };
        }
    }
}
