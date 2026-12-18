namespace Armada.Core.Services.Localization
{
    using System;
    using System.Collections.Generic;
    using System.Text;

    /// <summary>
    /// One sentence the server writes for a person: its catalog key, the values it names, and the English text. The key is
    /// the English template itself (with <c>{{name}}</c> placeholders), or a shared semantic key such as
    /// <c>usageSelection.reason.reserve</c>. Immutable, so thread safe.
    /// </summary>
    public sealed class ServerMessage
    {
        #region Public-Members

        /// <summary>
        /// Catalog key, sent to clients as MessageKey.
        /// </summary>
        public string Key { get; }

        /// <summary>
        /// The values of the key's placeholders, sent to clients as MessageParams. Empty when it has none.
        /// </summary>
        public IReadOnlyDictionary<string, string> Params => _Params;

        /// <summary>
        /// The English sentence.
        /// </summary>
        public string Text { get; }

        #endregion

        #region Private-Members

        private readonly Dictionary<string, string> _Params = new Dictionary<string, string>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="key">A key of <see cref="ServerMessages.Templates"/>.</param>
        /// <param name="namesAndValues">Placeholder names and values, alternating. A null value reads as empty.</param>
        /// <exception cref="ArgumentNullException">Thrown when key is empty or namesAndValues is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the key is not declared, or the names are not its placeholders.</exception>
        public ServerMessage(string key, params string?[] namesAndValues)
        {
            if (String.IsNullOrEmpty(key)) throw new ArgumentNullException(nameof(key));
            ArgumentNullException.ThrowIfNull(namesAndValues);
            if (!ServerMessages.Templates.TryGetValue(key, out string? english)) throw new ArgumentException("Not a declared server message: " + key, nameof(key));
            if (namesAndValues.Length % 2 != 0) throw new ArgumentException("Names and values must alternate.", nameof(namesAndValues));
            for (int i = 0; i < namesAndValues.Length; i += 2) _Params[namesAndValues[i] ?? String.Empty] = namesAndValues[i + 1] ?? String.Empty;
            List<string> expected = Placeholders(english);
            if (expected.Count != _Params.Count || !expected.TrueForAll(_Params.ContainsKey))
                throw new ArgumentException("The message needs exactly these values: " + String.Join(", ", expected) + ".", nameof(namesAndValues));
            Key = key;
            Text = Fill(english, _Params);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// A copy of the values, for a response body; null when there are none.
        /// </summary>
        /// <returns>The values, or null.</returns>
        public Dictionary<string, string>? CopyParams()
        {
            return _Params.Count == 0 ? null : new Dictionary<string, string>(_Params, StringComparer.Ordinal);
        }

        /// <summary>
        /// Fill a template in one pass, so a value that looks like a placeholder stays as written.
        /// </summary>
        /// <param name="template">Template with <c>{{name}}</c> placeholders.</param>
        /// <param name="values">Values by name. An unknown placeholder stays as it is.</param>
        /// <returns>The text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when template or values is null.</exception>
        public static string Fill(string template, IReadOnlyDictionary<string, string> values)
        {
            ArgumentNullException.ThrowIfNull(template);
            ArgumentNullException.ThrowIfNull(values);
            StringBuilder text = new StringBuilder(template.Length + 32);
            int position = 0;
            while (position < template.Length)
            {
                int open = template.IndexOf("{{", position, StringComparison.Ordinal);
                int close = open < 0 ? -1 : template.IndexOf("}}", open + 2, StringComparison.Ordinal);
                if (close < 0) break;
                text.Append(template, position, open - position);
                string name = template.Substring(open + 2, close - open - 2);
                text.Append(values.TryGetValue(name, out string? value) ? value : template.Substring(open, close + 2 - open));
                position = close + 2;
            }

            return text.Append(template, position, template.Length - position).ToString();
        }

        /// <summary>
        /// The distinct placeholder names of a template, in order.
        /// </summary>
        /// <param name="template">Template.</param>
        /// <returns>The names.</returns>
        /// <exception cref="ArgumentNullException">Thrown when template is null.</exception>
        public static List<string> Placeholders(string template)
        {
            ArgumentNullException.ThrowIfNull(template);
            List<string> names = new List<string>();
            int position = 0;
            while (true)
            {
                int open = template.IndexOf("{{", position, StringComparison.Ordinal);
                int close = open < 0 ? -1 : template.IndexOf("}}", open + 2, StringComparison.Ordinal);
                if (close < 0) return names;
                string name = template.Substring(open + 2, close - open - 2);
                if (!names.Contains(name)) names.Add(name);
                position = close + 2;
            }
        }

        #endregion
    }
}
