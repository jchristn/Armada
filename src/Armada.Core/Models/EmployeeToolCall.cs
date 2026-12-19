namespace Armada.Core.Models
{
    /// <summary>
    /// The arguments of a call of an employee tool (AG-4.15).
    /// </summary>
    public class EmployeeToolCall
    {
        /// <summary>
        /// What to ask or ask for.
        /// </summary>
        public string? Text { get; set; } = null;

        /// <summary>
        /// A short title. Defaults to the first line of the text.
        /// </summary>
        public string? Title { get; set; } = null;
    }
}
