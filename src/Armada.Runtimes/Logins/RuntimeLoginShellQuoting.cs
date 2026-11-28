namespace Armada.Runtimes.Logins
{
    using System;
    using System.Text;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Quotes values for the shells sign-in commands are written for (ML-3.9): POSIX sh (bash, zsh), PowerShell and Windows
    /// cmd. Values with spaces, quotes and non-ASCII characters survive unchanged. cmd expands <c>%</c> and <c>!</c> even
    /// inside quotes and cannot carry a double quote in <c>set "NAME=value"</c>, so <see cref="CanQuoteForCmd"/> reports
    /// those and the caller omits the cmd variant. Thread safe (stateless).
    /// </summary>
    public static class RuntimeLoginShellQuoting
    {
        #region Private-Members

        private static readonly Regex _PosixSafe = new Regex("^[A-Za-z0-9_@%+=:,./-]+$", RegexOptions.CultureInvariant);
        private static readonly Regex _PowerShellSafe = new Regex("^[A-Za-z0-9_][A-Za-z0-9_.:/\\\\=-]*$", RegexOptions.CultureInvariant);
        private static readonly Regex _PowerShellFlag = new Regex("^--?[A-Za-z][A-Za-z0-9_-]*$", RegexOptions.CultureInvariant);
        private static readonly Regex _CmdSafe = new Regex("^[A-Za-z0-9_.:/\\\\=+-]+$", RegexOptions.CultureInvariant);
        private const string _CmdMeta = "&|<>^()";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Quote for POSIX sh: unchanged when it has only safe characters, else single-quoted with each embedded single quote
        /// written as <c>'\''</c>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The quoted value.</returns>
        /// <exception cref="ArgumentNullException">value is null.</exception>
        public static string Posix(string value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            if (value.Length > 0 && _PosixSafe.IsMatch(value)) return value;
            return "'" + value.Replace("'", "'\\''") + "'";
        }

        /// <summary>
        /// Quote for PowerShell: unchanged when it is a plain word or flag, else single-quoted with each single quote
        /// (including the typographic ones PowerShell also treats as quotes) doubled.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The quoted value.</returns>
        /// <exception cref="ArgumentNullException">value is null.</exception>
        public static string PowerShell(string value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            if (value.Length > 0 && (_PowerShellSafe.IsMatch(value) || _PowerShellFlag.IsMatch(value))) return value;
            string escaped = value
                .Replace("'", "''")
                .Replace("‘", "‘‘")
                .Replace("’", "’’")
                .Replace("‚", "‚‚")
                .Replace("‛", "‛‛");
            return "'" + escaped + "'";
        }

        /// <summary>
        /// Whether cmd can carry a value unchanged: no <c>%</c> or <c>!</c> (expanded even inside quotes), no line break, and
        /// for a variable's value (<c>set "NAME=value"</c>) no double quote.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <param name="variable">Whether the value is a variable's value rather than an argument.</param>
        /// <returns>True when it can.</returns>
        public static bool CanQuoteForCmd(string? value, bool variable = true)
        {
            if (value == null) return false;
            if (variable && value.IndexOf('"') >= 0) return false;
            return value.IndexOfAny(new char[] { '%', '!', '\r', '\n' }) < 0;
        }

        /// <summary>
        /// Quote an argument for cmd: unchanged when it has only safe characters, else double-quoted with embedded double
        /// quotes (and the backslashes before them) escaped the way Windows programs split their command line. cmd itself
        /// flips its quote state at every double quote, so a metacharacter it would then read as unquoted is caret-escaped.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The quoted value.</returns>
        /// <exception cref="ArgumentNullException">value is null.</exception>
        /// <exception cref="ArgumentException">The value cannot be carried by cmd (see <see cref="CanQuoteForCmd"/>).</exception>
        public static string Cmd(string value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            if (!CanQuoteForCmd(value, false)) throw new ArgumentException("The value cannot be quoted for cmd.", nameof(value));
            if (value.Length > 0 && _CmdSafe.IsMatch(value)) return value;

            StringBuilder quoted = new StringBuilder("\"");
            int backslashes = 0;
            foreach (char c in value)
            {
                if (c == '\\')
                {
                    backslashes++;
                    continue;
                }

                if (c == '"')
                {
                    quoted.Append('\\', backslashes * 2 + 1);
                    quoted.Append('"');
                }
                else
                {
                    quoted.Append('\\', backslashes);
                    quoted.Append(c);
                }

                backslashes = 0;
            }

            quoted.Append('\\', backslashes * 2);
            quoted.Append('"');
            return EscapeOutsideCmdQuotes(quoted.ToString());
        }

        #endregion

        #region Private-Methods

        private static string EscapeOutsideCmdQuotes(string value)
        {
            // cmd does not read \" as an escaped quote: its quote state flips at every double quote, so a value with an
            // embedded quote leaves a stretch that cmd sees as unquoted. A metacharacter there would end the command, so it
            // is escaped with a caret, which cmd removes before the program reads its command line.
            StringBuilder escaped = new StringBuilder();
            bool inQuotes = false;
            foreach (char c in value)
            {
                if (c == '"') inQuotes = !inQuotes;
                else if (!inQuotes && _CmdMeta.IndexOf(c) >= 0) escaped.Append('^');
                escaped.Append(c);
            }

            return escaped.ToString();
        }

        #endregion
    }
}
