namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Text;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Finds <c>switch</c> statements and expressions over <c>AgentRuntimeEnum</c> (a switch whose body names an
    /// <c>AgentRuntimeEnum</c> member as a case label or a switch-expression arm) that do not mention a required member,
    /// so a new runtime cannot silently fall through to a default arm. String and character literals are blanked before
    /// braces are matched; comments are expected to be stripped already (<see cref="SourceFile.Code"/>).
    /// </summary>
    public static class RuntimeSwitchScanner
    {
        #region Private-Members

        private static readonly Regex _SwitchKeyword = new Regex(@"\bswitch\b", RegexOptions.Compiled);

        private static readonly Regex _RuntimeLabel = new Regex(
            @"\bcase\s+(?:global::)?(?:[\w.]*\.)?AgentRuntimeEnum\.\w+|(?:^|[\s(,{|])(?:[\w.]*\.)?AgentRuntimeEnum\.\w+\s*(?:=>|or\b)",
            RegexOptions.Compiled | RegexOptions.Multiline);

        #endregion

        #region Public-Methods

        /// <summary>
        /// Zero-based line indexes of the runtime switches that do not mention <paramref name="requiredMember"/>.
        /// </summary>
        /// <param name="code">Source lines with comments removed.</param>
        /// <param name="requiredMember">Member that must appear, for example <c>AgentRuntimeEnum.Antigravity</c>.</param>
        /// <returns>Line indexes of offending <c>switch</c> keywords.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static List<int> FindSwitchesMissing(string[] code, string requiredMember)
        {
            if (code == null) throw new ArgumentNullException(nameof(code));
            if (String.IsNullOrEmpty(requiredMember)) throw new ArgumentNullException(nameof(requiredMember));

            string text = BlankLiterals(String.Join("\n", code));
            List<int> offenders = new List<int>();
            foreach (Match keyword in _SwitchKeyword.Matches(text))
            {
                int open = text.IndexOf('{', keyword.Index + keyword.Length);
                if (open < 0) continue;
                int depth = 0;
                int end = open;
                for (; end < text.Length; end++)
                {
                    if (text[end] == '{') depth++;
                    else if (text[end] == '}')
                    {
                        depth--;
                        if (depth == 0) break;
                    }
                }

                string body = text.Substring(open, Math.Min(end, text.Length - 1) - open + 1);
                if (!_RuntimeLabel.IsMatch(body)) continue;
                if (body.Contains(requiredMember, StringComparison.Ordinal)) continue;
                offenders.Add(LineOf(text, keyword.Index));
            }

            return offenders;
        }

        #endregion

        #region Private-Methods

        private static int LineOf(string text, int index)
        {
            int line = 0;
            for (int i = 0; i < index; i++) if (text[i] == '\n') line++;
            return line;
        }

        private static string BlankLiterals(string text)
        {
            StringBuilder result = new StringBuilder(text.Length);
            int i = 0;
            while (i < text.Length)
            {
                char c = text[i];
                bool verbatim = c == '@' && i + 1 < text.Length && text[i + 1] == '"';
                bool interpolatedVerbatim = (c == '$' && i + 2 < text.Length && text[i + 1] == '@' && text[i + 2] == '"')
                    || (c == '@' && i + 2 < text.Length && text[i + 1] == '$' && text[i + 2] == '"');
                if (verbatim || interpolatedVerbatim)
                {
                    int start = i;
                    i = text.IndexOf('"', i) + 1;
                    while (i < text.Length)
                    {
                        if (text[i] == '"' && i + 1 < text.Length && text[i + 1] == '"') { i += 2; continue; }
                        if (text[i] == '"') break;
                        i++;
                    }
                    AppendBlank(result, text, start, Math.Min(i + 1, text.Length));
                    i++;
                    continue;
                }

                if (c == '"' || c == '\'')
                {
                    int start = i;
                    i++;
                    while (i < text.Length && text[i] != c && text[i] != '\n')
                    {
                        if (text[i] == '\\') i++;
                        i++;
                    }
                    AppendBlank(result, text, start, Math.Min(i + 1, text.Length));
                    i++;
                    continue;
                }

                result.Append(c);
                i++;
            }

            return result.ToString();
        }

        private static void AppendBlank(StringBuilder result, string text, int start, int end)
        {
            for (int k = start; k < end; k++) result.Append(text[k] == '\n' ? '\n' : ' ');
        }

        #endregion
    }
}
