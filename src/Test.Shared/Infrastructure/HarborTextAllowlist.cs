namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Text in the Harbor app's sources (<c>src/Armada.Harbor</c>) that may stay out of the translation catalog, each with
    /// the reason. Add an entry only for something that is not prose for a person: a name, a command, a log line, or text
    /// for another program.
    /// </summary>
    public static class HarborTextAllowlist
    {
        #region Public-Members

        /// <summary>
        /// Whole files, relative to <c>src/Armada.Harbor</c>.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> Files = new Dictionary<string, string>(StringComparer.Ordinal)
        {
        };

        /// <summary>
        /// Members, as <c>file#member</c>.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> Members = new Dictionary<string, string>(StringComparer.Ordinal)
        {
        };

        /// <summary>
        /// Exact texts (surrounding blanks and punctuation left out).
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> Texts = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "Armada Harbor", "product name" },
            { "Armada", "product name" }
        };

        /// <summary>
        /// Calls whose text a person never reads. A name that starts with <c>*</c> matches the end of the call.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> Calls = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "*Exception", "a programming error, which the log keeps in English" }
        };

        #endregion
    }
}
