namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// A direct report on a desk and what it is doing.
    /// </summary>
    public class DeskMember
    {
        /// <summary>
        /// Employee id.
        /// </summary>
        public string EmployeeId { get; set; } = String.Empty;

        /// <summary>
        /// Name.
        /// </summary>
        public string Name { get; set; } = String.Empty;

        /// <summary>
        /// Duties, comma separated.
        /// </summary>
        public string Duties { get; set; } = String.Empty;

        /// <summary>
        /// Status.
        /// </summary>
        public string Status { get; set; } = String.Empty;

        /// <summary>
        /// Open tasks it was given, by title.
        /// </summary>
        [CollectionBound(Desk.MaxEntries, Reason = "The first few")]
        public List<string> Doing { get; set; } = new List<string>();

        /// <summary>
        /// How many items wait in its inbox.
        /// </summary>
        public long Incoming { get; set; } = 0;
    }
}
