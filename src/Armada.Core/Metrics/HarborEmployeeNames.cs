namespace Armada.Core.Metrics
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The employees a caller may see by name in a Harbor's metrics.
    /// </summary>
    public class HarborEmployeeNames
    {
        /// <summary>
        /// Name by employee id. The work of any other employee is counted under Others.
        /// </summary>
        public Dictionary<string, string> Names { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Whether the caller also sees the work of no employee apart.
        /// </summary>
        public bool IncludesUnattributed { get; set; } = true;

        /// <summary>
        /// Why there is no breakdown at all, or null.
        /// </summary>
        public string? Withheld { get; set; } = null;
    }
}
