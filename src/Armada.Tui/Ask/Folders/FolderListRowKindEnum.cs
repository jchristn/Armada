namespace Armada.Tui.Ask.Folders
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a row of the conversation list shows.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum FolderListRowKindEnum
    {
        /// <summary>
        /// A folder.
        /// </summary>
        Folder = 0,

        /// <summary>
        /// A conversation.
        /// </summary>
        Conversation = 1,

        /// <summary>
        /// The folder is open and holds nothing.
        /// </summary>
        Empty = 2,

        /// <summary>
        /// The folder is open and its conversations are not read yet.
        /// </summary>
        Loading = 3,

        /// <summary>
        /// There are more conversations to read in this part.
        /// </summary>
        More = 4,

        /// <summary>
        /// The name of the executive whose folders follow, or the heading of the conversations outside folders.
        /// </summary>
        Heading = 5
    }
}
