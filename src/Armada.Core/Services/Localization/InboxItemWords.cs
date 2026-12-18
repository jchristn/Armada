namespace Armada.Core.Services.Localization
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// Puts server messages on an inbox item: the keys, their values and the English text together.
    /// </summary>
    public static class InboxItemWords
    {
        #region Public-Methods

        /// <summary>
        /// Word an item.
        /// </summary>
        /// <param name="item">Item.</param>
        /// <param name="title">Title.</param>
        /// <param name="detail">Detail.</param>
        /// <returns>The same item.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static InboxItem Say(this InboxItem item, ServerMessage title, ServerMessage detail)
        {
            ArgumentNullException.ThrowIfNull(item);
            ArgumentNullException.ThrowIfNull(title);
            ArgumentNullException.ThrowIfNull(detail);
            SetTitle(item, title);
            item.Detail = detail.Text;
            item.MessageKey = detail.Key;
            foreach (KeyValuePair<string, string> value in detail.Params) (item.MessageParams ??= new Dictionary<string, string>(StringComparer.Ordinal))[value.Key] = value.Value;
            return item;
        }

        /// <summary>
        /// Word an item whose detail is stored text, shown as written, when there is any.
        /// </summary>
        /// <param name="item">Item.</param>
        /// <param name="title">Title.</param>
        /// <param name="stored">Stored text, or null.</param>
        /// <param name="otherwise">Detail when nothing is stored.</param>
        /// <returns>The same item.</returns>
        /// <exception cref="ArgumentNullException">Thrown when item, title or otherwise is null.</exception>
        public static InboxItem SayOrQuote(this InboxItem item, ServerMessage title, string? stored, ServerMessage otherwise)
        {
            ArgumentNullException.ThrowIfNull(item);
            ArgumentNullException.ThrowIfNull(title);
            ArgumentNullException.ThrowIfNull(otherwise);
            if (String.IsNullOrWhiteSpace(stored)) return Say(item, title, otherwise);
            SetTitle(item, title);
            item.Detail = stored;
            return item;
        }

        #endregion

        #region Private-Methods

        private static void SetTitle(InboxItem item, ServerMessage title)
        {
            item.Title = title.Text;
            item.TitleKey = title.Key;
            item.MessageParams = title.CopyParams();
        }

        #endregion
    }
}
