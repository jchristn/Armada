namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A release or a revision that a table of Insights lists.
    /// </summary>
    internal sealed class InsightItem
    {
        internal string Id { get; set; } = "";

        internal string Name { get; set; } = "";

        internal string Group { get; set; } = "";

        internal DateTime AtUtc { get; set; } = DateTime.MinValue;
    }
}
