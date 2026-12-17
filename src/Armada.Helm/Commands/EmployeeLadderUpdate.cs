namespace Armada.Helm.Commands
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// Employee update body that carries only the tier-up ladder.
    /// </summary>
    public class EmployeeLadderUpdate
    {
        /// <summary>
        /// Tier-up ladder rungs in order; an empty list clears the ladder.
        /// </summary>
        public List<EmployeeCaptainPriority> Ladder { get; set; } = new List<EmployeeCaptainPriority>();
    }
}
