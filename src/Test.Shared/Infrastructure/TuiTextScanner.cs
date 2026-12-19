namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Text;

    /// <summary>
    /// Reads the string literals of C# sources together with the call, the assignment and the member each one is used in,
    /// so a test can tell text a person reads from keys and formats. It reads tokens, not types: it knows the name of a
    /// call and not what it is bound to.
    /// </summary>
    public static class TuiTextScanner
    {
        #region Private-Members

        private static readonly string[] _Operators = { "=>", "==", "!=", "<=", ">=", "&&", "||", "??", "?.", "+=", "-=", "++", "--", "::" };
        private static readonly HashSet<string> _Statements = new HashSet<string>(StringComparer.Ordinal) { "if", "while", "for", "foreach", "switch", "using", "lock", "catch", "return", "when", "in", "is", "await", "typeof", "nameof", "default" };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Every string literal of the C# files below a folder (build output left out).
        /// </summary>
        /// <param name="folder">Folder.</param>
        /// <returns>The literals, by file and line.</returns>
        /// <exception cref="ArgumentNullException">The folder is null.</exception>
        public static List<TuiTextLiteral> Folder(string folder)
        {
            ArgumentNullException.ThrowIfNull(folder);
            List<TuiTextLiteral> found = new List<TuiTextLiteral>();
            foreach (string path in Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal))
            {
                string file = Path.GetRelativePath(folder, path).Replace('\\', '/');
                if (file.StartsWith("obj/", StringComparison.Ordinal) || file.StartsWith("bin/", StringComparison.Ordinal)) continue;
                found.AddRange(Source(file, File.ReadAllText(path)));
            }

            return found;
        }

        /// <summary>
        /// Every string literal of one source.
        /// </summary>
        /// <param name="file">File name to report.</param>
        /// <param name="source">Source code.</param>
        /// <returns>The literals in order.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static List<TuiTextLiteral> Source(string file, string source)
        {
            ArgumentNullException.ThrowIfNull(file);
            ArgumentNullException.ThrowIfNull(source);
            int at = 0;
            int line = 1;
            List<TuiTextLiteral> found = new List<TuiTextLiteral>();
            Collect(file, Tokens(source, ref at, ref line, false), new List<string>(), "", found);
            return found;
        }

        #endregion

        #region Private-Methods

        private static List<TuiTextToken> Tokens(string s, ref int i, ref int line, bool hole)
        {
            List<TuiTextToken> tokens = new List<TuiTextToken>();
            int depth = 0;
            while (i < s.Length)
            {
                char c = s[i];
                if (c == '\n') { line++; i++; continue; }
                if (Char.IsWhiteSpace(c)) { i++; continue; }
                if (c == '/' && Peek(s, i + 1) == '/')
                {
                    while (i < s.Length && s[i] != '\n') i++;
                    continue;
                }

                if (c == '/' && Peek(s, i + 1) == '*')
                {
                    int end = s.IndexOf("*/", i + 2, StringComparison.Ordinal);
                    end = end < 0 ? s.Length : end + 2;
                    for (; i < end; i++) if (s[i] == '\n') line++;
                    continue;
                }

                if (c == '#' && (tokens.Count == 0 || tokens[tokens.Count - 1].Line < line))
                {
                    while (i < s.Length && s[i] != '\n') i++;
                    continue;
                }

                if (c == '"' || ((c == '$' || c == '@') && (Peek(s, i + 1) == '"' || ((Peek(s, i + 1) == '$' || Peek(s, i + 1) == '@') && (Peek(s, i + 2) == '"' || Peek(s, i + 2) == '$')))))
                {
                    tokens.Add(ReadString(s, ref i, ref line));
                    continue;
                }

                if (c == '\'')
                {
                    int start = i++;
                    while (i < s.Length && s[i] != '\'') i += s[i] == '\\' ? 2 : 1;
                    i++;
                    tokens.Add(new TuiTextToken { Kind = 'c', Text = s.Substring(start, Math.Min(i, s.Length) - start), Line = line });
                    continue;
                }

                if (Char.IsLetterOrDigit(c) || c == '_' || c == '@')
                {
                    int start = i++;
                    while (i < s.Length && (Char.IsLetterOrDigit(s[i]) || s[i] == '_')) i++;
                    tokens.Add(new TuiTextToken { Kind = 'w', Text = s.Substring(start, i - start), Line = line });
                    continue;
                }

                if (hole && depth == 0 && (c == '}' || (c == ':' && Peek(s, i + 1) != ':')))
                {
                    // A format such as {value:0.#} is not part of the expression.
                    while (i < s.Length && s[i] != '}') i++;
                    i++;
                    return tokens;
                }

                if (c == '(' || c == '[' || c == '{') depth++;
                if (c == ')' || c == ']' || c == '}') depth--;
                int here = i;
                string text = _Operators.FirstOrDefault(o => String.CompareOrdinal(s, here, o, 0, o.Length) == 0) ?? c.ToString();
                tokens.Add(new TuiTextToken { Text = text, Line = line });
                i += text.Length;
            }

            return tokens;
        }

        private static TuiTextToken ReadString(string s, ref int i, ref int line)
        {
            int dollars = 0;
            bool verbatim = false;
            for (; s[i] != '"'; i++)
            {
                if (s[i] == '$') dollars++;
                else verbatim = true;
            }

            int quotes = 0;
            while (Peek(s, i + quotes) == '"') quotes++;
            bool raw = quotes >= 3;
            if (!raw) quotes = 1;
            string close = new string('"', quotes);
            string open = raw ? new string('{', Math.Max(1, dollars)) : "{";
            i += quotes;
            TuiTextToken token = new TuiTextToken { Kind = 's', Line = line, Values = dollars > 0 ? new List<List<TuiTextToken>>() : null };
            StringBuilder text = new StringBuilder();
            while (i < s.Length)
            {
                char c = s[i];
                if (c == '\n') line++;
                if (verbatim && !raw && c == '"' && Peek(s, i + 1) == '"') { text.Append('"'); i += 2; continue; }
                if (String.CompareOrdinal(s, i, close, 0, close.Length) == 0) { i += close.Length; break; }
                if (dollars > 0 && !raw && (c == '{' || c == '}') && Peek(s, i + 1) == c) { text.Append(c); i += 2; continue; }
                if (dollars > 0 && String.CompareOrdinal(s, i, open, 0, open.Length) == 0)
                {
                    i += open.Length;
                    token.Values!.Add(Tokens(s, ref i, ref line, true));
                    i += open.Length - 1;
                    text.Append("{}");
                    continue;
                }

                if (c == '\\' && !verbatim && !raw) { text.Append(Escape(s, ref i)); continue; }
                text.Append(c);
                i++;
            }

            token.Text = text.ToString();
            return token;
        }

        private static string Escape(string s, ref int i)
        {
            char c = Peek(s, i + 1);
            i += 2;
            switch (c)
            {
                case 'n': return "\n";
                case 'r': return "\r";
                case 't': return "\t";
                case '0': return "\0";
                case 'u':
                    string code = s.Substring(i, 4);
                    i += 4;
                    return ((char)Int32.Parse(code, NumberStyles.HexNumber, CultureInfo.InvariantCulture)).ToString();
                default: return c.ToString();
            }
        }

        private static char Peek(string s, int i)
        {
            return i < s.Length ? s[i] : '\0';
        }

        private static void Collect(string file, List<TuiTextToken> tokens, List<string> outerCalls, string outerMember, List<TuiTextLiteral> found)
        {
            string member = outerMember;
            for (int i = 0; i < tokens.Count; i++)
            {
                TuiTextToken token = tokens[i];
                if (outerMember.Length == 0) member = MemberAt(tokens, i) ?? member;
                if (token.Kind != 's') continue;
                TuiTextLiteral literal = new TuiTextLiteral { File = file, Line = token.Line, Text = token.Text, Interpolated = token.Values != null, Member = member };
                Place(tokens, i, literal);
                literal.Calls.AddRange(outerCalls);
                found.Add(literal);
                if (token.Values == null) continue;
                foreach (List<TuiTextToken> value in token.Values) Collect(file, value, literal.Calls, member, found);
            }
        }

        // The name of the member whose declaration starts at this token: "public string Name", "private static int Name(".
        private static string? MemberAt(List<TuiTextToken> tokens, int i)
        {
            if (tokens[i].Kind != 'w' || (tokens[i].Text != "public" && tokens[i].Text != "private" && tokens[i].Text != "protected" && tokens[i].Text != "internal")) return null;
            if (i > 0 && tokens[i - 1].Text != "}" && tokens[i - 1].Text != "{" && tokens[i - 1].Text != ";" && tokens[i - 1].Text != "]") return null;
            int angle = 0;
            for (int j = i + 1; j < tokens.Count; j++)
            {
                string text = tokens[j].Text;
                if (text == "<") angle++;
                else if (text == ">") angle--;
                else if (angle == 0 && (text == "(" || text == "{" || text == "=" || text == ";" || text == "=>" || text == ":"))
                {
                    int name = j - 1;
                    if (tokens[name].Text == ">")
                    {
                        int depth = 0;
                        for (; name > i; name--)
                        {
                            if (tokens[name].Text == ">") depth++;
                            if (tokens[name].Text == "<" && --depth == 0) break;
                        }

                        name--;
                    }

                    return tokens[name].Kind == 'w' ? tokens[name].Text : null;
                }
            }

            return null;
        }

        private static void Place(List<TuiTextToken> tokens, int at, TuiTextLiteral literal)
        {
            TuiTextToken? before = at > 0 ? tokens[at - 1] : null;
            TuiTextToken? after = at + 1 < tokens.Count ? tokens[at + 1] : null;
            literal.Joined = before?.Text == "+" || after?.Text == "+" || before?.Text == "+=";
            literal.Compared = before?.Text == "case" || before?.Text == "==" || before?.Text == "!=" || before?.Text == "is" || before?.Text == "or" || (before?.Text == "not" && before.Kind == 'w')
                || after?.Text == "==" || after?.Text == "!=" || after?.Text == "=>" || (after?.Text == "or" && after.Kind == 'w');

            int argument = 0;
            bool first = true;
            for (int i = at - 1; i >= 0; i--)
            {
                string text = tokens[i].Kind == 'p' ? tokens[i].Text : "";
                if (text == ")" || text == "]" || text == "}")
                {
                    i = Open(tokens, i);
                    continue;
                }

                if (text == ";") return;
                if (text == ",")
                {
                    argument++;
                    continue;
                }

                if (text == "{")
                {
                    // An object or collection initializer belongs to its constructor; any other brace ends the statement.
                    int owner = Constructed(tokens, i);
                    if (owner < 0) return;
                    if (first) literal.Argument = argument;
                    first = false;
                    literal.Calls.Add(tokens[owner + 1].Kind == 'w' ? "{" + Name(tokens, owner + 1) : "{");
                    argument = 0;
                    i = owner;
                    continue;
                }

                if (text == "[" || text == "(")
                {
                    string name = text == "[" ? "[]" : Called(tokens, i);
                    if (text == "[" && (i == 0 || tokens[i - 1].Kind != 'w' && tokens[i - 1].Text != ")" && tokens[i - 1].Text != "]")) name = "";
                    if (name.Length > 0)
                    {
                        if (first) literal.Argument = argument;
                        first = false;
                        literal.Calls.Add(name);
                    }

                    argument = 0;
                    continue;
                }

                if ((text == "=" || text == "+=") && literal.Target.Length == 0 && literal.Calls.Count == 0 && argument == 0 && i > 0)
                {
                    int left = i - 1;
                    if (tokens[left].Text == "]") left = Open(tokens, left) - 1;
                    if (left >= 0) literal.Target = tokens[left].Text;
                }

                if (tokens[i].Kind == 'w' && tokens[i].Text == "return" && literal.Calls.Count == 0 && literal.Target.Length == 0) literal.Target = "return";
            }
        }

        private static int Open(List<TuiTextToken> tokens, int close)
        {
            int depth = 0;
            for (int i = close; i >= 0; i--)
            {
                if (tokens[i].Kind != 'p') continue;
                string text = tokens[i].Text;
                if (text == ")" || text == "]" || text == "}") depth++;
                if ((text == "(" || text == "[" || text == "{") && --depth == 0) return i;
            }

            return 0;
        }

        // The index of "new" when the brace opens an initializer, or -1.
        private static int Constructed(List<TuiTextToken> tokens, int brace)
        {
            int i = brace - 1;
            if (i >= 0 && tokens[i].Text == ")" && tokens[i].Kind == 'p') i = Open(tokens, i) - 1;
            while (i >= 0)
            {
                string text = tokens[i].Text;
                if (tokens[i].Kind == 'w' && text == "new") return i;
                if (tokens[i].Kind == 'w' || (tokens[i].Kind == 'p' && (text == "." || text == "<" || text == ">" || text == "," || text == "?" || text == "[" || text == "]"))) i--;
                else return -1;
            }

            return -1;
        }

        private static string Called(List<TuiTextToken> tokens, int open)
        {
            int i = open - 1;
            if (i >= 0 && tokens[i].Text == ">" && tokens[i].Kind == 'p')
            {
                int depth = 0;
                for (; i >= 0; i--)
                {
                    if (tokens[i].Kind != 'p') continue;
                    if (tokens[i].Text == ">") depth++;
                    if (tokens[i].Text == "<" && --depth == 0) break;
                }

                i--;
            }

            if (i < 0 || tokens[i].Kind != 'w' || _Statements.Contains(tokens[i].Text)) return "";
            string name = tokens[i].Text;
            while (i > 1 && (tokens[i - 1].Text == "." || tokens[i - 1].Text == "?.") && tokens[i - 2].Kind == 'w') i -= 2;
            return i > 0 && tokens[i - 1].Text == "new" ? "new " + name : name;
        }

        private static string Name(List<TuiTextToken> tokens, int i)
        {
            while (i + 2 < tokens.Count && tokens[i + 1].Text == ".") i += 2;
            return tokens[i].Text;
        }

        #endregion
    }
}
