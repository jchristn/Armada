namespace Armada.Core.Harbor
{
    using System;
    using Armada.Core.Services.Localization;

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
            return TrayMessage(server, reason).Text;
        }

        /// <summary>
        /// The tray text as a message: the Admiral's address and the reason, cut to <see cref="MaxTrayReasonChars"/>.
        /// </summary>
        /// <param name="server">Admiral address.</param>
        /// <param name="reason">Reason the Admiral gave, or null.</param>
        /// <returns>Message.</returns>
        public static ServerMessage TrayMessage(string server, string? reason)
        {
            string text = Reason(reason);
            if (text.Length > MaxTrayReasonChars) text = text.Substring(0, MaxTrayReasonChars).TrimEnd() + "...";
            return new ServerMessage(HarborMessages.RefusedBy, "server", server, "reason", text);
        }

        /// <summary>
        /// The Status window's link line for a refusal.
        /// </summary>
        /// <param name="reason">Reason the Admiral gave, or null.</param>
        /// <returns>Text.</returns>
        public static string Status(string? reason)
        {
            return StatusMessage(reason).Text;
        }

        /// <summary>
        /// The Status window's link line for a refusal, as a message.
        /// </summary>
        /// <param name="reason">Reason the Admiral gave, or null.</param>
        /// <returns>Message.</returns>
        public static ServerMessage StatusMessage(string? reason)
        {
            return new ServerMessage(HarborMessages.Refused, "reason", Reason(reason));
        }

        /// <summary>
        /// The main window's detail line for a refusal: the reason, when the next attempt is, and how to try at once.
        /// </summary>
        /// <param name="reason">Reason the Admiral gave, or null.</param>
        /// <param name="delay">Wait before the next attempt.</param>
        /// <returns>Text.</returns>
        public static string Detail(string? reason, TimeSpan delay)
        {
            return DetailMessage(reason, delay).Text;
        }

        /// <summary>
        /// The main window's detail line for a refusal, as a message. Its <c>delay</c> value is
        /// <see cref="HarborReconnectPolicy.DescribeMessage"/> in English; a client words that one too.
        /// </summary>
        /// <param name="reason">Reason the Admiral gave, or null.</param>
        /// <param name="delay">Wait before the next attempt.</param>
        /// <returns>Message.</returns>
        public static ServerMessage DetailMessage(string? reason, TimeSpan delay)
        {
            return new ServerMessage(HarborMessages.RefusedDetail, "reason", Reason(reason), "delay", HarborReconnectPolicy.DescribeMessage(delay).Text);
        }

        #endregion

        #region Private-Methods

        private static string Reason(string? reason)
        {
            return String.IsNullOrWhiteSpace(reason) ? HarborMessages.NoReason : reason!.Trim();
        }

        #endregion
    }
}
