namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a mission works.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum WorkspaceKindEnum
    {
        /// <summary>
        /// A git worktree of a vessel.
        /// </summary>
        Dock,

        /// <summary>
        /// A plain directory, empty or seeded with files.
        /// </summary>
        Scratch,

        /// <summary>
        /// No directory: the work is done entirely through tools.
        /// </summary>
        None
    }
}
