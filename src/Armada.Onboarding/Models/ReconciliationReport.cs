namespace Armada.Onboarding.Models
{
    using System.Collections.Generic;

    /// <summary>
    /// Result of a reconciliation pass.
    /// </summary>
    public class ReconciliationReport
    {
        /// <summary>
        /// Accounts checked.
        /// </summary>
        public int Checked { get; set; } = 0;

        /// <summary>
        /// Differences fixed.
        /// </summary>
        public int Fixed { get; set; } = 0;

        /// <summary>
        /// Differences that need a person.
        /// </summary>
        public List<string> Problems { get; set; } = new List<string>();
    }
}
