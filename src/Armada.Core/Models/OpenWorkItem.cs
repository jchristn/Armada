namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A piece of work an employee still holds.
    /// </summary>
    public class OpenWorkItem
    {
        /// <summary>
        /// mission, turn or inbox.
        /// </summary>
        public string Kind { get; set; } = "";

        /// <summary>
        /// Its id.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// What it is.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// Where it stands.
        /// </summary>
        public string Status { get; set; } = "";
    }
}
