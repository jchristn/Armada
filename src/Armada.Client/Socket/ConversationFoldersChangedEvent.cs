namespace Armada.Client.Socket
{
    /// <summary>
    /// Payload of <c>conversation.folders.changed</c>: the caller's folders for an executive, or the conversations in them,
    /// changed. Read them again.
    /// </summary>
    public class ConversationFoldersChangedEvent
    {
        /// <summary>
        /// Executive whose folders changed (emp_ prefix).
        /// </summary>
        public string? EmployeeId { get; set; } = null;
    }
}
