namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// What one client's sources may keep out of the translation catalog, each entry with the reason: whole files, members
    /// (<c>file#member</c>), exact texts, and calls whose text a person never reads (<see cref="TuiTextRules"/>).
    /// </summary>
    public sealed class TextAllowlist
    {
        #region Public-Members

        /// <summary>
        /// The terminal UI's (<see cref="TuiTextAllowlist"/>).
        /// </summary>
        public static TextAllowlist Tui { get; } = new TextAllowlist(TuiTextAllowlist.Files, TuiTextAllowlist.Members, TuiTextAllowlist.Texts, TuiTextAllowlist.Calls);

        /// <summary>
        /// The Harbor app's (<see cref="HarborTextAllowlist"/>).
        /// </summary>
        public static TextAllowlist Harbor { get; } = new TextAllowlist(HarborTextAllowlist.Files, HarborTextAllowlist.Members, HarborTextAllowlist.Texts, HarborTextAllowlist.Calls);

        /// <summary>
        /// Whole files, relative to the scanned folder.
        /// </summary>
        public IReadOnlyDictionary<string, string> Files { get; }

        /// <summary>
        /// Members, as <c>file#member</c>.
        /// </summary>
        public IReadOnlyDictionary<string, string> Members { get; }

        /// <summary>
        /// Exact texts.
        /// </summary>
        public IReadOnlyDictionary<string, string> Texts { get; }

        /// <summary>
        /// Calls; a name that starts with <c>*</c> matches the end of the call.
        /// </summary>
        public IReadOnlyDictionary<string, string> Calls { get; }

        /// <summary>
        /// Every part, for a check of the reasons.
        /// </summary>
        public IEnumerable<IReadOnlyDictionary<string, string>> Parts
        {
            get { return new[] { Files, Members, Texts, Calls }; }
        }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="files">Files.</param>
        /// <param name="members">Members.</param>
        /// <param name="texts">Texts.</param>
        /// <param name="calls">Calls.</param>
        /// <exception cref="ArgumentNullException">A part is null.</exception>
        public TextAllowlist(IReadOnlyDictionary<string, string> files, IReadOnlyDictionary<string, string> members, IReadOnlyDictionary<string, string> texts, IReadOnlyDictionary<string, string> calls)
        {
            Files = files ?? throw new ArgumentNullException(nameof(files));
            Members = members ?? throw new ArgumentNullException(nameof(members));
            Texts = texts ?? throw new ArgumentNullException(nameof(texts));
            Calls = calls ?? throw new ArgumentNullException(nameof(calls));
        }

        #endregion
    }
}
