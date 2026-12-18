namespace Armada.Core.ApiSurface
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One filter a list takes: its name on the wire, where the list reads it, and the filter it stands for when it is an
    /// alias.
    /// </summary>
    public sealed class ListFilter
    {
        #region Public-Members

        /// <summary>
        /// Name as a caller sends it, in camel case. Names match without case.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Where the list reads it.
        /// </summary>
        public ListFilterCarrierEnum Carrier { get; }

        /// <summary>
        /// The filter this name is another spelling of, or null.
        /// </summary>
        public string? AliasOf { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="name">Name on the wire.</param>
        /// <param name="carrier">Where the list reads it.</param>
        /// <param name="aliasOf">The filter it stands for, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when name is null or empty.</exception>
        public ListFilter(string name, ListFilterCarrierEnum carrier, string? aliasOf = null)
        {
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            Name = name;
            Carrier = carrier;
            AliasOf = aliasOf;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read one entry of the catalog's short form: "name" for both carriers, "?name" for the querystring only, "@name" for
        /// the body only, and "alias=name" for a querystring alias.
        /// </summary>
        /// <param name="text">Short form.</param>
        /// <returns>The filter.</returns>
        /// <exception cref="ArgumentNullException">Thrown when text is null or empty.</exception>
        public static ListFilter Parse(string text)
        {
            if (String.IsNullOrEmpty(text)) throw new ArgumentNullException(nameof(text));
            int equals = text.IndexOf('=', StringComparison.Ordinal);
            if (equals > 0) return new ListFilter(text.Substring(0, equals), ListFilterCarrierEnum.Query, text.Substring(equals + 1));
            if (text[0] == '?') return new ListFilter(text.Substring(1), ListFilterCarrierEnum.Query);
            if (text[0] == '@') return new ListFilter(text.Substring(1), ListFilterCarrierEnum.Body);
            return new ListFilter(text, ListFilterCarrierEnum.Both);
        }

        /// <summary>
        /// Whether the querystring may carry it.
        /// </summary>
        /// <returns>True for both carriers and the querystring.</returns>
        public bool InQuery()
        {
            return Carrier != ListFilterCarrierEnum.Body;
        }

        /// <summary>
        /// Whether the JSON body may carry it.
        /// </summary>
        /// <returns>True for both carriers and the body.</returns>
        public bool InBody()
        {
            return Carrier != ListFilterCarrierEnum.Query;
        }

        #endregion
    }
}
