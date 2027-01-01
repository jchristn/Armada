namespace Test.Shared.Infrastructure.ApiSurface
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Text.RegularExpressions;
    using System.Xml.Linq;

    /// <summary>
    /// Renders docs/CLI_REFERENCE.md from the command tree of the CLI (<c>armada cli xmldoc</c>).
    /// </summary>
    public static class CliReferenceMarkdown
    {
        #region Public-Members

        /// <summary>
        /// File name of the page.
        /// </summary>
        public const string FileName = "CLI_REFERENCE.md";

        #endregion

        #region Private-Members

        private const string _DefaultCommand = "__default_command";

        // Options that the base of nearly every command declares. They are described once, not under each command.
        private static readonly string[] _Shared = { "server", "token", "profile", "json", "verbose", "max-results", "skip", "continuation-token" };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Render the page.
        /// </summary>
        /// <param name="xml">Output of <c>Armada.Helm.Program.DescribeCommandModelXml</c>.</param>
        /// <returns>Markdown with LF line endings.</returns>
        /// <exception cref="ArgumentException">Thrown when the text is null or blank.</exception>
        public static string Render(string xml)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(xml);
            XElement model = XDocument.Parse(xml.Substring(Math.Max(0, xml.IndexOf("<Model", StringComparison.Ordinal)))).Root!;
            List<XElement> top = model.Elements("Command").OrderBy(Name, StringComparer.Ordinal).ToList();
            StringBuilder sb = new StringBuilder();
            sb.Append("# CLI reference\n\n");
            sb.Append("Every command of `armada`, with its arguments and options. `armada <command> --help` prints the same on the command line, and\n");
            sb.Append("`armada help` lists the commands by topic.\n\n");
            sb.Append("This page is generated from the command tree of the CLI by `scripts/common/generate-api-surface.sh`. `Docs.ApiReferences` fails when\n");
            sb.Append("it is out of date.\n\n");
            sb.Append("## Options of every command\n\n");
            sb.Append("A command that talks to an Admiral takes the first five. The last three page a command that prints a list; a command that\n");
            sb.Append("takes them says so. A list without them prints every record.\n\n");
            sb.Append("| Option | What it does |\n|---|---|\n");
            // The words of the commands that take all paging options, not of one that takes some of them for a special case.
            List<XElement> all = model.Descendants("Option").OrderByDescending(o => o.Parent!.Elements("Option").Any(p => (string?)p.Attribute("Long") == "continuation-token")).ToList();
            foreach (string shared in _Shared) sb.Append(Row(all.First(o => (string?)o.Attribute("Long") == shared)));
            sb.Append("\n`--help` (`-h`) prints the help of a command, and `armada --version` the version.\n\n");
            sb.Append("## Commands\n\n| Command | What it does |\n|---|---|\n");
            foreach (XElement command in top) sb.Append("| [`" + Name(command) + "`](#armada-" + Name(command) + ") | " + Cell(Description(command)) + " |\n");
            foreach (XElement command in top) Command(sb, command, "", 2, new List<XElement>());
            return sb.ToString();
        }

        #endregion

        #region Private-Methods

        private static void Command(StringBuilder sb, XElement command, string prefix, int level, List<XElement> inherited)
        {
            string path = (prefix + " " + Name(command)).Trim();
            List<XElement> own = inherited.Concat(command.Element("Parameters")?.Elements() ?? Enumerable.Empty<XElement>()).ToList();
            XElement? runsItself = command.Elements("Command").FirstOrDefault(c => Name(c) == _DefaultCommand);
            List<XElement> children = command.Elements("Command").Where(c => Name(c) != _DefaultCommand).OrderBy(Name, StringComparer.Ordinal).ToList();
            sb.Append("\n" + new string('#', Math.Min(level, 4)) + " armada " + path + "\n\n" + Escape(Description(command)) + "\n");
            if (runsItself != null) Usage(sb, path, own.Concat(runsItself.Element("Parameters")?.Elements() ?? Enumerable.Empty<XElement>()).ToList(), runsItself);
            else if (children.Count == 0) Usage(sb, path, own, command);
            foreach (XElement child in children) Command(sb, child, path, level + 1, own);
        }

        private static void Usage(StringBuilder sb, string path, List<XElement> parameters, XElement command)
        {
            List<XElement> arguments = parameters.Where(p => p.Name == "Argument").ToList();
            List<XElement> options = parameters.Where(p => p.Name == "Option" && !_Shared.Contains((string?)p.Attribute("Long"))).ToList();
            sb.Append("\n```\narmada " + path);
            foreach (XElement argument in arguments) sb.Append(Required(argument) ? " <" + Name(argument) + ">" : " [" + Name(argument) + "]");
            foreach (XElement option in options.Where(Required)) sb.Append(" " + Spelling(option));
            if (options.Any(o => !Required(o))) sb.Append(" [options]");
            sb.Append("\n```\n");
            if (parameters.Any(p => (string?)p.Attribute("Long") == "skip"))
            {
                bool token = parameters.Any(p => (string?)p.Attribute("Long") == "continuation-token");
                sb.Append("\nTakes the paging options `--max-results`" + (token ? ", `--skip` and `--continuation-token`" : " and `--skip`") + ".\n");
            }
            if (arguments.Count + options.Count > 0)
            {
                sb.Append("\n| Argument or option | What it does |\n|---|---|\n");
                foreach (XElement argument in arguments) sb.Append("| `" + Name(argument) + "` | " + Cell(Description(argument)) + " |\n");
                foreach (XElement option in options) sb.Append(Row(option));
            }

            List<string> examples = Examples(command, path.Split(' '));
            if (examples.Count > 0) sb.Append("\n```bash\n" + String.Join("\n", examples) + "\n```\n");
        }

        // The model writes each word of an example as an element of its own; an example starts where the command's first word comes back.
        private static List<string> Examples(XElement command, string[] path)
        {
            List<List<string>> examples = new List<List<string>>();
            foreach (XElement word in command.Element("Examples")?.Elements("Example") ?? Enumerable.Empty<XElement>())
            {
                string text = (string?)word.Attribute("commandLine") ?? "";
                if (examples.Count == 0 || (text == path[0] && examples[^1].Count >= path.Length)) examples.Add(new List<string>());
                examples[^1].Add(text.Contains(' ') && !text.StartsWith('"') ? "\"" + text + "\"" : text);
            }

            return examples.Select(e => "armada " + String.Join(" ", e)).ToList();
        }

        private static string Row(XElement option)
        {
            return "| `" + Spelling(option).Replace("|", "\\|") + "` | " + (Required(option) ? "Required. " : "") + Cell(Description(option)) + " |\n";
        }

        private static string Spelling(XElement option)
        {
            string name = (string?)option.Attribute("Short") is { Length: > 0 } letter ? "-" + letter + ", --" + (string?)option.Attribute("Long") : "--" + (string?)option.Attribute("Long");
            bool flag = (string?)option.Attribute("Kind") == "flag";
            string value = (string?)option.Attribute("Value") ?? "";
            return flag ? name : name + " <" + (value.Length == 0 || value == "NULL" ? "VALUE" : value) + ">";
        }

        private static bool Required(XElement parameter)
        {
            return (string?)parameter.Attribute("Required") == "true";
        }

        private static string Name(XElement element)
        {
            return (string?)element.Attribute("Name") ?? "";
        }

        private static string Description(XElement element)
        {
            return Regex.Replace(element.Element("Description")?.Value ?? "", @"\s+", " ").Trim();
        }

        private static string Cell(string text)
        {
            return Escape(text).Replace("|", "\\|");
        }

        private static string Escape(string text)
        {
            return text.Replace("<", "&lt;").Replace("\r", "");
        }

        #endregion
    }
}
