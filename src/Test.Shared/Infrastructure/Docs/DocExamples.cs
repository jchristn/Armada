namespace Test.Shared.Infrastructure.Docs
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Reads the examples of the documents: fenced blocks, and the armada commands written in the text. Stateless and thread safe.
    /// </summary>
    internal static class DocExamples
    {
        /// <summary>
        /// Pages whose examples belong to another release or are not for a reader, with the reason.
        /// </summary>
        internal static readonly IReadOnlyDictionary<string, string> SkippedPages = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["AGENTS_PLAN.md"] = "the plan of the release, not a guide",
            ["SAAS_PLATFORM_PLAN.md"] = "a plan, not a guide",
            ["CHANGELOG.md"] = "history",
            ["docs/API_SURFACE_1.0.md"] = "the frozen surface of 1.0",
            ["docs/REMOVED_IN_2.0.md"] = "names that are gone",
            ["docs/SDK_MIGRATION_1.5.md"] = "programs for 1.5",
            ["docs/SDK_MIGRATION_1.6.md"] = "programs for 1.6",
            ["docs/SECURITY_REVIEW.md"] = "findings about commands as they were when reviewed"
        };

        private static readonly string[] _Folders = { "", "docs", "k8s", "k3s", "minikube", "factory", "sdk/python", "sdk/typescript", "src/Armada.VSCode", "src/Armada.Mobile" };

        private static readonly HashSet<string> _ShellLanguages = new HashSet<string>(StringComparer.Ordinal) { "", "bash", "sh", "shell", "powershell", "text" };

        /// <summary>
        /// Every example of every page that is checked.
        /// </summary>
        /// <returns>Examples, in the order of the pages.</returns>
        internal static List<DocExample> All()
        {
            string root = DashboardSource.RepoRoot();
            List<DocExample> examples = new List<DocExample>();
            foreach (string folder in _Folders.Where(f => Directory.Exists(Path.Combine(root, f))))
            {
                foreach (string file in Directory.GetFiles(Path.Combine(root, folder), "*.md").OrderBy(f => f, StringComparer.Ordinal))
                {
                    string page = Path.GetRelativePath(root, file).Replace('\\', '/');
                    if (!SkippedPages.ContainsKey(page)) examples.AddRange(Read(page, File.ReadAllText(file).Replace("\r\n", "\n")));
                }
            }

            return examples;
        }

        /// <summary>
        /// The commands of the shell examples that start with one program.
        /// </summary>
        /// <param name="examples">Examples.</param>
        /// <param name="program">Program, for example curl.</param>
        /// <returns>Commands.</returns>
        internal static List<DocCommand> Commands(IEnumerable<DocExample> examples, string program)
        {
            List<DocCommand> commands = new List<DocCommand>();
            foreach (DocExample example in examples.Where(e => _ShellLanguages.Contains(e.Language) && e.Text.Contains(program, StringComparison.Ordinal)))
            {
                foreach (List<string> words in Split(example.Text))
                {
                    int start = 0;
                    while (start < words.Count && (words[start] == "$" || words[start] == "sudo" || words[start] == "(" || Regex.IsMatch(words[start], "^[A-Za-z_]+="))) start++;
                    if (start < words.Count && words[start] == program) commands.Add(new DocCommand { Example = example, Words = words.Skip(start).ToList() });
                }
            }

            return commands;
        }

        private static List<DocExample> Read(string page, string text)
        {
            List<DocExample> examples = new List<DocExample>();
            string[] lines = text.Split('\n');
            string heading = "";
            DocExample? open = null;
            StringBuilder body = new StringBuilder();
            int indent = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                Match fence = Regex.Match(lines[i], @"^(\s*)```(\w*)");
                if (open != null)
                {
                    if (fence.Success)
                    {
                        open.Text = body.ToString();
                        examples.Add(open);
                        open = null;
                        body.Clear();
                    }
                    else body.Append(lines[i].Length >= indent && lines[i].Substring(0, indent).Trim().Length == 0 ? lines[i].Substring(indent) : lines[i]).Append('\n');
                    continue;
                }

                if (fence.Success)
                {
                    indent = fence.Groups[1].Length;
                    open = new DocExample { Page = page, Line = i + 1, Language = fence.Groups[2].Value, Heading = heading };
                    continue;
                }

                if (lines[i].StartsWith('#')) heading = lines[i].TrimStart('#').Trim();
                foreach (Match match in Regex.Matches(lines[i], "`(armada [^`]+)`"))
                    examples.Add(new DocExample { Page = page, Line = i + 1, Heading = heading, Text = match.Groups[1].Value.Replace("\\|", "/") });
            }

            return examples;
        }

        // Enough of a shell for what the documents write: quotes, continued lines, comments and operators between commands.
        private static List<List<string>> Split(string text)
        {
            List<List<string>> commands = new List<List<string>> { new List<string>() };
            StringBuilder word = new StringBuilder();
            bool inWord = false;
            char quote = '\0';
            void EndWord()
            {
                if (inWord) commands[commands.Count - 1].Add(word.ToString());
                word.Clear();
                inWord = false;
            }

            void EndCommand()
            {
                EndWord();
                if (commands[commands.Count - 1].Count > 0) commands.Add(new List<string>());
            }

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                char next = i + 1 < text.Length ? text[i + 1] : '\0';
                if (quote != '\0')
                {
                    if (c == quote) quote = '\0';
                    else if (c == '\\' && quote == '"' && (next == '"' || next == '\\' || next == '$')) { word.Append(next); i++; }
                    else word.Append(c);
                }
                else if (c == '\'' || c == '"') { quote = c; inWord = true; }
                else if (c == '\\' && next == '\n') { EndWord(); i++; }
                else if (c == '#' && !inWord) { while (i + 1 < text.Length && text[i + 1] != '\n') i++; }
                else if (c == '\n' || c == ';' || c == '|' || c == '`' || (c == '&' && next == '&') || (c == '$' && next == '(')) { EndCommand(); if (c == '&' || c == '$') i++; }
                else if (Char.IsWhiteSpace(c)) EndWord();
                else { word.Append(c); inWord = true; }
            }

            EndCommand();
            return commands.Where(x => x.Count > 0).ToList();
        }
    }
}
