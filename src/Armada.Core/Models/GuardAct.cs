namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One act in the chain that led to a trip.
    /// </summary>
    public class GuardAct
    {
        /// <summary>
        /// What it is: Lineage, Mission or Turn.
        /// </summary>
        public GuardActKindEnum Kind { get; set; } = GuardActKindEnum.Mission;

        /// <summary>
        /// Its id.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// What it was, in a few words.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// The employee that did it, or null.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// How many hands from the root it stood, or null when it has no place.
        /// </summary>
        public int? Hop { get; set; } = null;

        /// <summary>
        /// When it was made (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
