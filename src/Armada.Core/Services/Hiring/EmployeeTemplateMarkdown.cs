namespace Armada.Core.Services.Hiring
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Reads a role file: markdown with YAML front matter, in the shape of the files in examples/employee-templates. The front
    /// matter gives the title (role or title), the name (slug or name), category, reports_to, duties, description,
    /// suggested_skills, suggested_envelope and suggested_tier; other keys are kept in the text and otherwise ignored. The
    /// body is the role's instructions. Only plain scalars and lists of plain scalars are read.
    /// </summary>
    public static class EmployeeTemplateMarkdown
    {
        #region Public-Members

        /// <summary>
        /// Longest file that is read.
        /// </summary>
        public const int MaxLength = 200000;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read a role file into a template. The template has no id, tenant or source yet.
        /// </summary>
        /// <param name="markdown">The file.</param>
        /// <returns>The template.</returns>
        /// <exception cref="ArgumentException">The file cannot be read as a role, with the line that is wrong.</exception>
        public static EmployeeTemplate Parse(string? markdown)
        {
            if (String.IsNullOrWhiteSpace(markdown)) throw new ArgumentException("The file is empty. A role file starts with front matter between two lines of ---.");
            if (markdown.Length > MaxLength) throw new ArgumentException("The file is longer than " + MaxLength + " characters.");
            string[] lines = markdown.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
            if (lines[0].Trim() != "---") throw new ArgumentException("Line 1: a role file starts with --- and its front matter.");
            int end = Array.FindIndex(lines, 1, l => l.Trim() == "---");
            if (end < 0) throw new ArgumentException("Line " + lines.Length + ": the front matter has no closing --- line.");

            Dictionary<string, string> scalars = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, List<string>> lists = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, int> lineOf = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            string? listKey = null;
            for (int i = 1; i < end; i++)
            {
                string line = lines[i];
                string trimmed = line.Trim();
                if (trimmed.Length == 0 || trimmed.StartsWith('#')) continue;
                if (trimmed.StartsWith("- ", StringComparison.Ordinal) || trimmed == "-")
                {
                    if (listKey == null) throw new ArgumentException("Line " + (i + 1) + ": a list item with no key above it.");
                    string item = Unquote(trimmed.Substring(1).Trim());
                    if (item.Length > 0) lists[listKey].Add(item);
                    continue;
                }

                int colon = trimmed.IndexOf(':');
                if (colon <= 0 || Char.IsWhiteSpace(line[0])) throw new ArgumentException("Line " + (i + 1) + ": expected key: value, or a list item under a key.");
                string key = trimmed.Substring(0, colon).Trim();
                string value = Unquote(trimmed.Substring(colon + 1).Trim());
                lineOf[key] = i + 1;
                if (value.Length == 0)
                {
                    listKey = key;
                    lists[key] = new List<string>();
                    continue;
                }

                listKey = null;
                if (value.StartsWith('[') && value.EndsWith(']'))
                {
                    lists[key] = value.Substring(1, value.Length - 2).Split(',').Select(v => Unquote(v.Trim())).Where(v => v.Length > 0).ToList();
                    continue;
                }

                scalars[key] = value;
            }

            string body = String.Join("\n", lines.Skip(end + 1)).Trim();
            string? title = Get(scalars, "title") ?? Get(scalars, "role") ?? FirstHeading(body);
            if (String.IsNullOrWhiteSpace(title)) throw new ArgumentException("Line 1: the front matter needs role or title.");
            if (title.Length > 200) throw new ArgumentException("Line " + Line(lineOf, "title", "role") + ": the title is longer than 200 characters.");
            string name = NameOf(Get(scalars, "name") ?? Get(scalars, "slug") ?? title);
            if (name.Length == 0) throw new ArgumentException("Line " + Line(lineOf, "name", "slug") + ": the name needs letters or digits.");

            EmployeeTemplate template = new EmployeeTemplate
            {
                Name = name,
                Title = title.Trim(),
                Category = Get(scalars, "category"),
                ReportsTo = ReportsTo(Get(scalars, "reports_to")),
                Description = Get(scalars, "description") ?? Purpose(body),
                SuggestedEnvelope = Get(scalars, "suggested_envelope"),
                Instructions = body.Length > 0 ? body : null
            };

            if (!lists.TryGetValue("duties", out List<string>? duties) || duties.Count == 0)
                throw new ArgumentException("Line " + Line(lineOf, "duties") + ": the front matter needs duties, a list of at least one of " + String.Join(", ", Enum.GetNames<DutyEnum>()) + ".");
            foreach (string duty in duties)
            {
                if (Enum.TryParse(duty, true, out DutyEnum known) && Enum.IsDefined(known) && !Char.IsDigit(duty[0]))
                {
                    if (!template.Duties.Contains(known)) template.Duties.Add(known);
                }
                else if (EmployeeTemplateLibrary.PlannedDuties.Contains(duty, StringComparer.OrdinalIgnoreCase))
                {
                    string planned = EmployeeTemplateLibrary.PlannedDuties.First(d => String.Equals(d, duty, StringComparison.OrdinalIgnoreCase));
                    if (!template.PlannedDuties.Contains(planned)) template.PlannedDuties.Add(planned);
                }
                else
                {
                    throw new ArgumentException("Line " + Line(lineOf, "duties") + ": '" + duty + "' is not a duty. The duties are " + String.Join(", ", Enum.GetNames<DutyEnum>().Concat(EmployeeTemplateLibrary.PlannedDuties)) + ".");
                }
            }

            if (lists.TryGetValue("suggested_skills", out List<string>? skills)) template.SuggestedSkills = skills.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            string? tier = Get(scalars, "suggested_tier");
            if (tier != null)
            {
                if (!Enum.TryParse(tier, true, out CaptainTierEnum parsed) || !Enum.IsDefined(parsed) || Char.IsDigit(tier[0]))
                    throw new ArgumentException("Line " + Line(lineOf, "suggested_tier") + ": suggested_tier must be one of " + String.Join(", ", Enum.GetNames<CaptainTierEnum>()) + ".");
                template.SuggestedRouting.Add(new EmployeeCaptainPriority { MinimumTier = parsed });
            }

            CollectionBounds.Validate(template);
            return template;
        }

        /// <summary>
        /// The name a title or slug stands for: lower case letters, digits and dashes.
        /// </summary>
        /// <param name="text">Title or slug.</param>
        /// <returns>The name, empty when the text holds no letter or digit.</returns>
        public static string NameOf(string? text)
        {
            if (String.IsNullOrWhiteSpace(text)) return "";
            StringBuilder name = new StringBuilder();
            foreach (char c in text.Trim().ToLowerInvariant())
            {
                if (c < 128 && Char.IsLetterOrDigit(c)) name.Append(c);
                else if (name.Length > 0 && name[name.Length - 1] != '-') name.Append('-');
            }

            string result = name.ToString().Trim('-');
            return result.Length > 100 ? result.Substring(0, 100).Trim('-') : result;
        }

        #endregion

        #region Private-Methods

        private static string? Get(Dictionary<string, string> scalars, string key)
        {
            return scalars.TryGetValue(key, out string? value) && !String.IsNullOrWhiteSpace(value) ? value.Trim() : null;
        }

        private static int Line(Dictionary<string, int> lineOf, params string[] keys)
        {
            foreach (string key in keys)
            {
                if (lineOf.TryGetValue(key, out int line)) return line;
            }

            return 1;
        }

        private static string Unquote(string value)
        {
            if (value.Length >= 2 && (value[0] == '"' && value[value.Length - 1] == '"' || value[0] == '\'' && value[value.Length - 1] == '\'')) return value.Substring(1, value.Length - 2);
            return value;
        }

        // A role that reports to a person ("Board / Founders") is a top role.
        private static string? ReportsTo(string? value)
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            string name = NameOf(value);
            return name.Length == 0 || value.Contains('/') || value.Contains(' ') ? null : name;
        }

        private static string? FirstHeading(string body)
        {
            string? heading = body.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.StartsWith("# ", StringComparison.Ordinal));
            return heading?.Substring(2).Trim();
        }

        // The first quoted line of the body, the role's one-line purpose in the library's files.
        private static string? Purpose(string body)
        {
            string? quote = body.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.StartsWith("> ", StringComparison.Ordinal));
            if (quote == null) return null;
            string text = quote.Substring(2).Trim();
            return text.Length > 1000 ? text.Substring(0, 1000) : text;
        }

        #endregion
    }
}
