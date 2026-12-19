namespace Armada.Core.Services.Chat.Teams
{
    /// <summary>
    /// Which bot of which tenant a Teams connection is. None of it is secret: a call must be meant for it.
    /// </summary>
    public sealed class TeamsBot
    {
        /// <summary>
        /// Chat connection (chc_ prefix).
        /// </summary>
        public string ConnectionId { get; set; } = string.Empty;

        /// <summary>
        /// App id of the bot in Microsoft Entra ID.
        /// </summary>
        public string AppId { get; set; } = string.Empty;

        /// <summary>
        /// Microsoft tenant the connection serves.
        /// </summary>
        public string WorkspaceId { get; set; } = string.Empty;
    }
}
