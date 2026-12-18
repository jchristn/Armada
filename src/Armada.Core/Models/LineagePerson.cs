namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A person a lineage runs for.
    /// </summary>
    public class LineagePerson
    {
        /// <summary>
        /// User id (usr_).
        /// </summary>
        public string UserId { get; set; } = "";

        /// <summary>
        /// When the person was added (UTC).
        /// </summary>
        public DateTime AddedUtc { get; set; } = DateTime.UtcNow;
    }
}
