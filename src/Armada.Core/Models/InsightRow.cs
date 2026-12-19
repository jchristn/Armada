namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// One row of an Insights table: a thing, a part of it, a period, and its values by name.
    /// </summary>
    public class InsightRow
    {
        /// <summary>Id or name of what the row is about, such as an employee id or an outcome.</summary>
        public string Key { get; set; } = "";

        /// <summary>Its name, when it has one beside the key.</summary>
        public string? Name { get; set; } = null;

        /// <summary>What it belongs to, such as the manager of an employee or the unit of a stack, or null.</summary>
        public string? Group { get; set; } = null;

        /// <summary>First day of the period the row is about, as yyyy-MM-dd in the tenant time zone, or null.</summary>
        public string? Bucket { get; set; } = null;

        /// <summary>Values by column.</summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public Dictionary<string, InsightValue> Values { get; set; } = new Dictionary<string, InsightValue>();
    }
}
