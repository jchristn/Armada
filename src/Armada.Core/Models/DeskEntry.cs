namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// One line of a desk: a record by its id, what it is called and where it stands.
    /// </summary>
    public class DeskEntry
    {
        /// <summary>
        /// The record's id.
        /// </summary>
        public string Id { get; set; } = String.Empty;

        /// <summary>
        /// Its title or summary, one line.
        /// </summary>
        public string Text { get; set; } = String.Empty;

        /// <summary>
        /// Where it stands, or null.
        /// </summary>
        public string? State { get; set; } = null;

        /// <summary>
        /// Who asked for it or who it is from, or null.
        /// </summary>
        public string? By { get; set; } = null;

        /// <summary>
        /// When it happened or was filed, UTC, or null.
        /// </summary>
        public DateTime? Utc { get; set; } = null;
    }
}
