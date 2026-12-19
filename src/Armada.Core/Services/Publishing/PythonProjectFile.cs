namespace Armada.Core.Services.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.Text;

    /// <summary>
    /// Reads the tables, strings and lists of strings of a pyproject.toml, which is all a dependency list needs. Anything else
    /// in the file is passed over. Not a general TOML reader.
    /// </summary>
    internal sealed class PythonProjectFile
    {
        /// <summary>
        /// Values by "table.key": one string, or the strings of a list. An inline table gives its strings in order, keys left out.
        /// </summary>
        internal Dictionary<string, List<string>> Values { get; } = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        internal static PythonProjectFile Parse(string text)
        {
            PythonProjectFile file = new PythonProjectFile();
            string table = "";
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = WithoutComment(lines[i]).Trim();
                if (line.Length == 0) continue;
                if (line[0] == '[')
                {
                    table = line.Trim('[', ']', ' ').Replace("\"", "");
                    continue;
                }

                int equals = line.IndexOf('=');
                if (equals <= 0) continue;
                string key = line.Substring(0, equals).Trim().Trim('"', '\'');
                StringBuilder value = new StringBuilder(line.Substring(equals + 1).Trim());
                while (OpensList(value.ToString()) && i + 1 < lines.Length) value.Append(' ').Append(WithoutComment(lines[++i]).Trim());
                file.Values[table.Length == 0 ? key : table + "." + key] = Strings(value.ToString());
            }

            return file;
        }

        internal string? First(string key)
        {
            return Values.TryGetValue(key, out List<string>? values) && values.Count > 0 ? values[0] : null;
        }

        private static bool OpensList(string value)
        {
            if (!value.StartsWith('[')) return false;
            int depth = 0;
            char quote = '\0';
            foreach (char c in value)
            {
                if (quote != '\0') { if (c == quote) quote = '\0'; continue; }
                if (c == '"' || c == '\'') quote = c;
                else if (c == '[') depth++;
                else if (c == ']') depth--;
            }

            return depth > 0;
        }

        private static string WithoutComment(string line)
        {
            char quote = '\0';
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (quote != '\0') { if (c == quote) quote = '\0'; continue; }
                if (c == '"' || c == '\'') quote = c;
                else if (c == '#') return line.Substring(0, i);
            }

            return line;
        }

        private static List<string> Strings(string value)
        {
            List<string> found = new List<string>();
            int start = -1;
            char quote = '\0';
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (quote == '\0' && (c == '"' || c == '\'')) { quote = c; start = i + 1; }
                else if (quote != '\0' && c == quote) { found.Add(value.Substring(start, i - start)); quote = '\0'; }
            }

            return found;
        }
    }
}
