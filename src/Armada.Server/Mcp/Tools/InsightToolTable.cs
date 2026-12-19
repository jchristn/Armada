namespace Armada.Server.Mcp.Tools
{
    using System.Collections.Generic;

    /// <summary>
    /// A table of Insights cut to a size that fits a prompt: every cell is text that holds the counts and the interval.
    /// </summary>
    public class InsightToolTable
    {
        /// <summary>
        /// Table id.
        /// </summary>
        public string Table { get; set; } = "";

        /// <summary>
        /// Title.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// Column names. The first columns say what the row is about.
        /// </summary>
        public List<string> Columns { get; set; } = new List<string>();

        /// <summary>
        /// Rows of cells, in the order of the columns.
        /// </summary>
        public List<List<string>> Rows { get; set; } = new List<List<string>>();

        /// <summary>
        /// What to know when reading it, such as how many rows were dropped, or null.
        /// </summary>
        public string? Note { get; set; } = null;
    }
}
