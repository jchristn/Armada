namespace Armada.Tui.Screens.Kit
{
    using System;
    using Armada.Client.Localization;
    using Armada.Tui.Services;

    /// <summary>
    /// The one way a screen words a failed call: what failed, in the user's language, then the reason the server (or the
    /// connection) gave. A screen that shows only the first part hides what the user has to fix. Thread-safe (stateless).
    /// </summary>
    public static class FailureText
    {
        #region Public-Methods

        /// <summary>
        /// Word a failure.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="title">English text of what failed, for example "Failed to load users.".</param>
        /// <param name="ex">The failure, or null when there is none to quote.</param>
        /// <returns>The translated title, then the reason when the failure has one.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loc"/> is null.</exception>
        public static string Of(ITextLocalizer loc, string title, Exception? ex)
        {
            if (loc == null) throw new ArgumentNullException(nameof(loc));
            string text = loc.T(title ?? "");
            string reason = (ex?.Message ?? "").Trim();
            if (reason.Length == 0 || String.Equals(reason, text, StringComparison.OrdinalIgnoreCase)) return text;
            return text + " " + reason;
        }

        #endregion
    }
}
