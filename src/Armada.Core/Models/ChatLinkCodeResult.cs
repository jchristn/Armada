namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// The answer of POST /api/v1/chat/connections/{id}/link-code: the code, shown this once.
    /// </summary>
    public class ChatLinkCodeResult
    {
        /// <summary>
        /// The code. Send it to the app in a direct message.
        /// </summary>
        public string Code { get; set; } = String.Empty;

        /// <summary>
        /// Until when it works (UTC).
        /// </summary>
        public DateTime ExpiresUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// What to write, and where.
        /// </summary>
        public string Instruction { get; set; } = String.Empty;
    }
}
