namespace Armada.Tui.Ask.Folders
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Why a drop is not accepted.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum FolderDropRefusalEnum
    {
        /// <summary>
        /// It would change nothing.
        /// </summary>
        Nothing = 0,

        /// <summary>
        /// A folder cannot go into itself or its own branch.
        /// </summary>
        OwnBranch = 1,

        /// <summary>
        /// The tree would get too many levels.
        /// </summary>
        TooDeep = 2,

        /// <summary>
        /// The place belongs to another executive.
        /// </summary>
        OtherExecutive = 3
    }
}
