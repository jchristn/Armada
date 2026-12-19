namespace Armada.Core.Services.Routing
{
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Where <see cref="CheapestTierChooser"/> sends a slice.
    /// </summary>
    public sealed class CheapestTierChoice
    {
        /// <summary>
        /// The employee.
        /// </summary>
        public Employee? Employee { get; set; } = null;

        /// <summary>
        /// The tier, or null when no envelope says anything about the size, or every tier is too small.
        /// </summary>
        public CaptainTierEnum? Tier { get; set; } = null;

        /// <summary>
        /// The envelope to check the slice against: the one that fits, or the largest one it is over. Null when none applies.
        /// </summary>
        public EmployeeEnvelope? Envelope { get; set; } = null;
    }
}
