namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// How one employee reaches another it found in the directory (AG-3.9): directly where a line exists, and through the
    /// common manager where none does.
    /// </summary>
    public class DirectoryReach
    {
        /// <summary>
        /// Directly, through a manager, or not at all.
        /// </summary>
        public DirectoryReachEnum Kind { get; set; } = DirectoryReachEnum.Direct;

        /// <summary>
        /// The line, when the reach is direct.
        /// </summary>
        public DirectoryLineEnum? Line { get; set; } = null;

        /// <summary>
        /// The common manager to ask, or the employee the team connection names on the searcher's side.
        /// </summary>
        public string? ViaEmployeeId { get; set; } = null;

        /// <summary>
        /// Its name.
        /// </summary>
        public string? ViaEmployeeName { get; set; } = null;

        /// <summary>
        /// The team connection that makes the line.
        /// </summary>
        public string? TeamConnectionId { get; set; } = null;

        /// <summary>
        /// The same in a sentence.
        /// </summary>
        public string Text { get; set; } = "";
    }
}
