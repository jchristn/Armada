namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using Armada.Core.Models;

    /// <summary>
    /// Knows which placeholders of a prompt template Armada fills when it renders it, and finds the ones it does not
    /// (AG-1.13). A placeholder nothing fills reaches the captain as it is written. Thread-safe.
    /// </summary>
    public static class PromptTemplatePlaceholders
    {
        #region Private-Members

        private static readonly Regex _Placeholder = new Regex("\\{([A-Za-z][A-Za-z0-9]*)\\}", RegexOptions.CultureInvariant);

        private static readonly HashSet<string> _Mission = new HashSet<string>(MissionPromptBuilder.TemplateParameterNames, StringComparer.Ordinal);

        private static readonly HashSet<string> _PullRequest = new HashSet<string>(StringComparer.Ordinal) { "MissionTitle", "MissionDescription" };

        private static readonly HashSet<string> _None = new HashSet<string>(StringComparer.Ordinal);

        #endregion

        #region Public-Methods

        /// <summary>
        /// The placeholders in a template that nothing fills. Text in braces counts when it begins with a capital, as every
        /// placeholder does, or when it is a known placeholder in another case.
        /// </summary>
        /// <param name="template">Template.</param>
        /// <returns>Placeholder names without braces, each once, in the order they appear.</returns>
        /// <exception cref="ArgumentNullException">Thrown when template is null.</exception>
        public static List<string> Unfilled(PromptTemplate template)
        {
            if (template == null) throw new ArgumentNullException(nameof(template));
            HashSet<string> filled = FilledIn(template.Name);
            return _Placeholder.Matches(template.Content)
                .Select(match => match.Groups[1].Value)
                .Where(name => !filled.Contains(name) && (Char.IsUpper(name[0]) || _Mission.Any(known => String.Equals(known, name, StringComparison.OrdinalIgnoreCase))))
                .Distinct(StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>
        /// What replaced a placeholder that 2.0.0 renamed.
        /// </summary>
        /// <param name="name">Placeholder name without braces.</param>
        /// <returns>The present name, or null when the name is not a renamed one.</returns>
        public static string? ReplacementFor(string name)
        {
            switch (name)
            {
                case "MissionPersona": return "MissionEmployee";
                case "PersonaPrompt": return "EmployeePrompt";
                default: return null;
            }
        }

        #endregion

        #region Private-Methods

        // These groups are used as plain text or with their own few values. Every other template can be part of a mission
        // prompt, because an employee may name any template.
        private static HashSet<string> FilledIn(string templateName)
        {
            if (String.Equals(templateName, "landing.pr_body", StringComparison.Ordinal)) return _PullRequest;
            foreach (string prefix in new[] { "executive.", "commit.", "import." })
                if (templateName.StartsWith(prefix, StringComparison.Ordinal)) return _None;
            return _Mission;
        }

        #endregion
    }
}
