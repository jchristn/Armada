namespace Armada.Tui.Services
{
    using System;
    using System.Collections.Generic;
    using Armada.Client.Localization;
    using Armada.Core.Models;
    using Armada.Core.Services.Localization;

    /// <summary>
    /// Words the sentences the server sends with a catalog key, in the TUI's language. Thread safe (stateless).
    /// </summary>
    public static class ServerWords
    {
        #region Public-Methods

        /// <summary>
        /// A server sentence in the active locale. Without a key (an older server, or stored text) the English text is shown
        /// as it came.
        /// </summary>
        /// <param name="loc">Localizer, or null for English.</param>
        /// <param name="key">Catalog key, or null.</param>
        /// <param name="values">Values of the key's placeholders, or null.</param>
        /// <param name="english">English text.</param>
        /// <returns>The text.</returns>
        public static string Say(ITextLocalizer? loc, string? key, IReadOnlyDictionary<string, string>? values, string english)
        {
            if (loc == null || String.IsNullOrEmpty(key)) return english;
            return ServerMessage.Fill(loc.T(key), values ?? new Dictionary<string, string>());
        }

        /// <summary>
        /// Title of an inbox item.
        /// </summary>
        /// <param name="loc">Localizer, or null for English.</param>
        /// <param name="item">Item.</param>
        /// <returns>The title.</returns>
        /// <exception cref="ArgumentNullException">Thrown when item is null.</exception>
        public static string Title(ITextLocalizer? loc, InboxItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            return Say(loc, item.TitleKey, item.MessageParams, item.Title);
        }

        /// <summary>
        /// Detail of an inbox item.
        /// </summary>
        /// <param name="loc">Localizer, or null for English.</param>
        /// <param name="item">Item.</param>
        /// <returns>The detail.</returns>
        /// <exception cref="ArgumentNullException">Thrown when item is null.</exception>
        public static string Detail(ITextLocalizer? loc, InboxItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            return Say(loc, item.MessageKey, item.MessageParams, item.Detail);
        }

        #endregion
    }
}
