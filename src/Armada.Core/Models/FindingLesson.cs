namespace Armada.Core.Models
{
    /// <summary>
    /// A lesson that one settled finding teaches one employee.
    /// </summary>
    public class FindingLesson
    {
        /// <summary>
        /// Whose memory it goes to.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// Stable key. A later lesson with the same key replaces it.
        /// </summary>
        public string Key { get; set; } = "";

        /// <summary>
        /// One line.
        /// </summary>
        public string Summary { get; set; } = "";

        /// <summary>
        /// The lesson.
        /// </summary>
        public string Content { get; set; } = "";

        /// <summary>
        /// The finding behind it.
        /// </summary>
        public string FindingId { get; set; } = "";
    }
}
