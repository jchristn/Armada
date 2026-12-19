namespace Armada.DemoSeed.Organization
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Column values of one seeded row.
    /// </summary>
    public sealed class Row : Dictionary<string, object?>
    {
        /// <summary>
        /// Create an empty row.
        /// </summary>
        public Row() : base(StringComparer.Ordinal)
        {
        }
    }
}
