namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Text;

    /// <summary>
    /// Reads identifiers out of schema SQL without a parser (AG-1.4): comments and string literals do not count, quoted
    /// and bare names do. Stateless and thread safe.
    /// </summary>
    internal static class SqlIdentifiers
    {
        /// <summary>
        /// Require a lower snake case name, the form every table, column and index of Armada has. Such a name needs no
        /// quoting and cannot carry SQL.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <param name="parameter">Parameter name for the exception.</param>
        /// <exception cref="ArgumentException">The name is not a lower snake case identifier.</exception>
        internal static void Require(string name, string parameter)
        {
            bool valid = !string.IsNullOrEmpty(name) && (name[0] == '_' || (name[0] >= 'a' && name[0] <= 'z'));
            for (int i = 0; valid && i < name.Length; i++)
                valid = name[i] == '_' || (name[i] >= 'a' && name[i] <= 'z') || (name[i] >= '0' && name[i] <= '9');
            if (!valid) throw new ArgumentException("'" + name + "' is not a lower snake case identifier.", parameter);
        }

        /// <summary>
        /// Quote a name for SQL.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <returns>The quoted name.</returns>
        /// <exception cref="ArgumentNullException">The name is missing.</exception>
        internal static string Quote(string name)
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            return "\"" + name.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
        }

        /// <summary>
        /// Replace every comment with a space.
        /// </summary>
        /// <param name="sql">SQL text.</param>
        /// <returns>The text without comments.</returns>
        /// <exception cref="ArgumentNullException">The text is missing.</exception>
        internal static string WithoutComments(string sql)
        {
            ArgumentNullException.ThrowIfNull(sql);
            StringBuilder sb = new StringBuilder(sql.Length);
            int i = 0;
            while (i < sql.Length)
            {
                int next = SkipComment(sql, i);
                if (next > i)
                {
                    sb.Append(' ');
                    i = next;
                    continue;
                }

                next = SkipQuoted(sql, i);
                if (next == i) next = i + 1;
                sb.Append(sql, i, next - i);
                i = next;
            }

            return sb.ToString();
        }

        /// <summary>
        /// Every bare word and quoted name in a text, in order, without comments and string literals.
        /// </summary>
        /// <param name="sql">SQL text.</param>
        /// <returns>The names and keywords.</returns>
        /// <exception cref="ArgumentNullException">The text is missing.</exception>
        internal static List<string> Words(string sql)
        {
            ArgumentNullException.ThrowIfNull(sql);
            List<string> words = new List<string>();
            int i = 0;
            while (i < sql.Length)
            {
                int next = SkipComment(sql, i);
                if (next > i)
                {
                    i = next;
                    continue;
                }

                next = SkipQuoted(sql, i);
                if (next > i)
                {
                    if (sql[i] != '\'') words.Add(Unquote(sql.Substring(i, next - i)));
                    i = next;
                    continue;
                }

                if (!IsWord(sql[i]))
                {
                    i++;
                    continue;
                }

                int start = i;
                while (i < sql.Length && IsWord(sql[i])) i++;
                words.Add(sql.Substring(start, i - start));
            }

            return words;
        }

        /// <summary>
        /// Whether a text names an identifier or keyword outside comments and string literals, ignoring case.
        /// </summary>
        /// <param name="sql">SQL text.</param>
        /// <param name="name">Name to look for.</param>
        /// <returns>True when the name occurs.</returns>
        /// <exception cref="ArgumentNullException">The text is missing.</exception>
        internal static bool Mentions(string sql, string name)
        {
            return Words(sql).Exists(word => string.Equals(word, name, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Index after the quoted text that starts at a position, or the position itself when none does.
        /// </summary>
        /// <param name="sql">SQL text.</param>
        /// <param name="start">Position.</param>
        /// <returns>Index after the closing quote.</returns>
        internal static int SkipQuoted(string sql, int start)
        {
            char open = sql[start];
            if (open != '\'' && open != '"' && open != '`' && open != '[') return start;
            char close = open == '[' ? ']' : open;
            int i = start + 1;
            while (i < sql.Length)
            {
                if (sql[i] != close)
                {
                    i++;
                    continue;
                }

                if (open == '[' || i + 1 >= sql.Length || sql[i + 1] != close) return i + 1;
                i += 2;
            }

            return sql.Length;
        }

        private static int SkipComment(string sql, int start)
        {
            if (start + 1 >= sql.Length) return start;
            if (sql[start] == '-' && sql[start + 1] == '-')
            {
                int end = sql.IndexOf('\n', start);
                return end < 0 ? sql.Length : end + 1;
            }

            if (sql[start] == '/' && sql[start + 1] == '*')
            {
                int end = sql.IndexOf("*/", start + 2, StringComparison.Ordinal);
                return end < 0 ? sql.Length : end + 2;
            }

            return start;
        }

        private static string Unquote(string quoted)
        {
            string inner = quoted.Length >= 2 ? quoted.Substring(1, quoted.Length - 2) : string.Empty;
            if (quoted[0] == '[') return inner;
            string quote = quoted.Substring(0, 1);
            return inner.Replace(quote + quote, quote, StringComparison.Ordinal);
        }

        private static bool IsWord(char c)
        {
            return char.IsLetterOrDigit(c) || c == '_' || c == '$';
        }
    }
}
