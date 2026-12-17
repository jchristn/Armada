namespace Armada.Core.Models
{
    /// <summary>
    /// How many managers have a number of direct reports.
    /// </summary>
    public class ManagerSpan
    {
        /// <summary>
        /// Direct reports, retired employees left out.
        /// </summary>
        public long DirectReports { get; set; } = 0;

        /// <summary>
        /// Managers with that many.
        /// </summary>
        public long Managers { get; set; } = 0;
    }
}
