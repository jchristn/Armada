namespace Armada.Core.Harbor
{
    using System;

    /// <summary>
    /// The words a Harbor shows for a refused handshake, the same reason in its window, its tray menu and its Status page.
    /// Pure, and free of Avalonia so it can be tested.
    /// </summary>
    public static class HarborRefusalText
    {
        #region Public-Members

        /// <summary>
        /// Longest reason in the tray menu, in characters. The window and the Status page show all of it.
        /// </summary>
        public const int MaxTrayReasonChars = 90;

        #endregion

        #region Public-Methods

        /// <summary>
        /// The one-line status at the top of the tray menu.
        /// </summary>
        /// <param name="server">The Admiral's host and port.</param>
        /// <param name="reason">Why the handshake was refused.</param>
        /// <returns>Text.</returns>
        public static string Tray(string server, string? reason)
        {
            string text = Reason(reason);
            if (text.Length > MaxTrayReasonChars) text = text.Substring(0, MaxTrayReasonChars).TrimEnd() + "...";
            return "Refused by " + server + ": " + text;
        }

        /// <summary>
        /// The link row of the Status page.
        /// </summary>
        /// <param name="reason">Why the handshake was refused.</param>
        /// <returns>Text.</returns>
        public static string Status(string? reason)
        {
            return "Refused: " + Reason(reason);
        }

        /// <summary>
        /// The detail under the window's status: the reason and when Harbor tries again.
        /// </summary>
        /// <param name="reason">Why the handshake was refused.</param>
        /// <param name="delay">Wait before the next attempt.</param>
        /// <returns>Text.</returns>
        public static string Detail(string? reason, TimeSpan delay)
        {
            return Reason(reason) + " Trying again in " + HarborReconnectPolicy.Describe(delay) + ". To try now, click Disconnect, then Connect.";
        }

        #endregion

        #region Private-Methods

        private static string Reason(string? reason)
        {
            return String.IsNullOrWhiteSpace(reason) ? "No reason was given." : reason!.Trim();
        }

        #endregion
    }
}
