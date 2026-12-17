namespace Armada.Server.Responses
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// One page of the current log of a captain.
    /// </summary>
    public class CaptainLogPage
    {
        /// <summary>
        /// The captain.
        /// </summary>
        public string CaptainId { get; set; } = "";

        /// <summary>
        /// The lines, joined with line feeds. Empty when the captain has no log.
        /// </summary>
        public string Log { get; set; } = "";

        /// <summary>
        /// The lines with their flags, when formatted=true was asked for.
        /// </summary>
        [CollectionBound(5000, Reason = "Constants.MaxLogLinesPerRequest")]
        public List<CaptainLogEntry>? Entries { get; set; } = null;

        /// <summary>
        /// Lines in this page.
        /// </summary>
        public int Lines { get; set; } = 0;

        /// <summary>
        /// Lines in the log.
        /// </summary>
        public int TotalLines { get; set; } = 0;
    }
}
