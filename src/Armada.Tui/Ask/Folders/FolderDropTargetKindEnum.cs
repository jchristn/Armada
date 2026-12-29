namespace Armada.Tui.Ask.Folders
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where something is dropped.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum FolderDropTargetKindEnum
    {
        /// <summary>
        /// Into a folder, at its top.
        /// </summary>
        Into = 0,

        /// <summary>
        /// In front of a conversation in a folder.
        /// </summary>
        BeforeConversation = 1,

        /// <summary>
        /// Below the last conversation of a folder.
        /// </summary>
        EndOfFolder = 2,

        /// <summary>
        /// The conversations outside folders.
        /// </summary>
        Unfiled = 3,

        /// <summary>
        /// In front of a folder, at its level.
        /// </summary>
        BeforeFolder = 4,

        /// <summary>
        /// Below the last folder of a parent.
        /// </summary>
        LastFolder = 5
    }
}
