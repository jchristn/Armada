namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// One operator note of a runtime login's sign-in guidance in a form clients can localize (UX1-27): a stable key, the
    /// English template (the phrase key of the shared i18n catalog, with <c>{{name}}</c> placeholders), the values for
    /// those placeholders, and the English text already filled in. Not thread safe.
    /// </summary>
    public class RuntimeLoginSignInNote
    {
        #region Public-Members

        /// <summary>
        /// Stable note key, for example <c>runtimeLogins.signIn.confirmAccount</c>; see
        /// <see cref="RuntimeLoginSignInNotes"/>. Null for a note from a host that sends only English text.
        /// </summary>
        public string? Key { get; set; } = null;

        /// <summary>
        /// English template with <c>{{name}}</c> placeholders. It is the phrase key of the shared i18n catalog
        /// (<c>/i18n/armada.json</c>), so a client translates the template and fills in <see cref="Parameters"/>. Null
        /// when <see cref="Key"/> is null.
        /// </summary>
        public string? Template { get; set; } = null;

        /// <summary>
        /// Placeholder values (names without braces). Values are not translated: platform names, runtime names and the
        /// login's own name. Empty when the template has no placeholders.
        /// </summary>
        [CollectionBound(4, Reason = "At most a few placeholders per fixed sign-in note")]
        public Dictionary<string, string> Parameters
        {
            get => _Parameters;
            set => _Parameters = value ?? new Dictionary<string, string>(StringComparer.Ordinal);
        }

        /// <summary>
        /// The note in English with the placeholders filled in, the same text <c>RuntimeLoginSignIn.Notes</c> carries.
        /// </summary>
        public string Text { get; set; } = "";

        #endregion

        #region Private-Members

        private Dictionary<string, string> _Parameters = new Dictionary<string, string>(StringComparer.Ordinal);

        #endregion
    }
}
