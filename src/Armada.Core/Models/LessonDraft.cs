namespace Armada.Core.Models
{
    /// <summary>
    /// A lesson <see cref="Services.LessonRecorder"/> derived from the records of a closed lineage, before it is written.
    /// </summary>
    public class LessonDraft
    {
        /// <summary>
        /// The employee that learns it.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// Stable key: lesson/{duty}/{vessel}/{cause}. A later lesson with the same key replaces it.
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
    }
}
