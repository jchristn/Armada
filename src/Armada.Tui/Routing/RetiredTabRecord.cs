namespace Armada.Tui.Routing
{
    using System;

    /// <summary>
    /// A retired hub tab that opened one record: the query parameter that named it and the path prefix it opens under now.
    /// </summary>
    public sealed class RetiredTabRecord
    {
        /// <summary>
        /// Query parameter that held the record id.
        /// </summary>
        public string Param { get; }

        /// <summary>
        /// Path prefix the record opens under, ending in a slash.
        /// </summary>
        public string Prefix { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="param">Query parameter.</param>
        /// <param name="prefix">Path prefix.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null or empty.</exception>
        public RetiredTabRecord(string param, string prefix)
        {
            if (String.IsNullOrEmpty(param)) throw new ArgumentNullException(nameof(param));
            if (String.IsNullOrEmpty(prefix)) throw new ArgumentNullException(nameof(prefix));
            Param = param;
            Prefix = prefix;
        }
    }
}
