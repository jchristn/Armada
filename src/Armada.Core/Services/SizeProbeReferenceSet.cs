namespace Armada.Core.Services
{
    using System.Collections.Generic;

    /// <summary>
    /// What a request names, as read by <see cref="SizeProbeReferences"/> (R17-5.1): file and directory paths, dotted
    /// module names and code symbols. Each list is distinct and in first-seen order.
    /// </summary>
    public sealed class SizeProbeReferenceSet
    {
        #region Public-Members

        /// <summary>Paths with a slash or a known file extension, for example <c>tally/discounts.py</c> or <c>tests/</c>.</summary>
        public List<string> Paths { get; set; } = new List<string>();

        /// <summary>Dotted names that may be modules, for example <c>tally.money.percent_of</c>.</summary>
        public List<string> Modules { get; set; } = new List<string>();

        /// <summary>Code symbols: backticked identifiers, calls, CamelCase and snake_case names.</summary>
        public List<string> Symbols { get; set; } = new List<string>();

        #endregion
    }
}
