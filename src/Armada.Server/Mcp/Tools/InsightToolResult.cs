namespace Armada.Server.Mcp.Tools
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What an Insights tool answers.
    /// </summary>
    public class InsightToolResult
    {
        /// <summary>
        /// The days it covers and their time zone.
        /// </summary>
        public string Range { get; set; } = "";

        /// <summary>
        /// Whose work it counts.
        /// </summary>
        public string Scope { get; set; } = "";

        /// <summary>
        /// The headline values, by definition id.
        /// </summary>
        public Dictionary<string, string> Values { get; set; } = new Dictionary<string, string>();

        /// <summary>
        /// The values against the range before it. A difference is named only when it is measurable.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> AgainstBefore { get; set; } = new List<string>();

        /// <summary>
        /// Tables.
        /// </summary>
        public List<InsightToolTable> Tables { get; set; } = new List<InsightToolTable>();

        /// <summary>
        /// Tables of the view that were not read. Ask for one with table.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> OtherTables { get; set; } = new List<string>();

        /// <summary>
        /// Notes, such as days that were not counted.
        /// </summary>
        public List<string> Notes { get; set; } = new List<string>();
    }
}
