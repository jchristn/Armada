namespace Armada.Core.Models
{
    using System.Collections.Generic;

    /// <summary>
    /// One table of an Insights view. Every chart draws from one, and it is what exports.
    /// </summary>
    public class InsightTable
    {
        /// <summary>Table id, unique within its view.</summary>
        public string Id { get; set; } = "";

        /// <summary>Title.</summary>
        public string Title { get; set; } = "";

        /// <summary>Columns of Values, in order.</summary>
        public List<string> Columns { get; set; } = new List<string>();

        /// <summary>Rows.</summary>
        public List<InsightRow> Rows { get; set; } = new List<InsightRow>();

        /// <summary>Rows there are, before the limit.</summary>
        public int TotalRows { get; set; } = 0;

        /// <summary>Rows left out by the limit.</summary>
        public int Dropped { get; set; } = 0;

        /// <summary>What to know when reading it, or null.</summary>
        public string? Note { get; set; } = null;
    }
}
