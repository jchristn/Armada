namespace Armada.Core.Services.Hiring
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Reflection;
    using Armada.Core.Models;

    /// <summary>
    /// The library of role templates that ships with Armada: the 31 role files of examples/employee-templates, embedded in the
    /// Admiral. A tenant adds the ones it wants; its own list starts with the built-in employees alone.
    /// </summary>
    public static class EmployeeTemplateLibrary
    {
        #region Public-Members

        /// <summary>
        /// Duties the role files name that this version does not have yet. A template keeps them, and a later version that
        /// adds the duty gives it to the employees hired from then on.
        /// </summary>
        public static IReadOnlyList<string> PlannedDuties { get; } = new[] { "Release", "Triage", "Research" };

        /// <summary>
        /// Every entry, in the order a whole company is hired in: each role after the one it reports to.
        /// </summary>
        public static IReadOnlyList<EmployeeTemplateLibraryEntry> Entries
        {
            get { return _Entries.Value.Select(Copy).ToList(); }
        }

        #endregion

        #region Private-Members

        private const string _Prefix = "Armada.Core.EmployeeTemplates.";
        private static readonly Lazy<List<EmployeeTemplateLibraryEntry>> _Entries = new Lazy<List<EmployeeTemplateLibraryEntry>>(Load);

        #endregion

        #region Public-Methods

        /// <summary>
        /// One entry with its whole file.
        /// </summary>
        /// <param name="name">Library name, in any case.</param>
        /// <returns>The entry, or null.</returns>
        public static EmployeeTemplateLibraryEntry? Find(string? name)
        {
            if (String.IsNullOrWhiteSpace(name)) return null;
            EmployeeTemplateLibraryEntry? entry = _Entries.Value.FirstOrDefault(e => String.Equals(e.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));
            return entry == null ? null : Copy(entry, true);
        }

        #endregion

        #region Private-Methods

        private static EmployeeTemplateLibraryEntry Copy(EmployeeTemplateLibraryEntry entry)
        {
            return Copy(entry, false);
        }

        private static EmployeeTemplateLibraryEntry Copy(EmployeeTemplateLibraryEntry entry, bool withText)
        {
            return new EmployeeTemplateLibraryEntry
            {
                Name = entry.Name, Title = entry.Title, Category = entry.Category, Description = entry.Description, Duties = entry.Duties.ToList(), PlannedDuties = entry.PlannedDuties.ToList(),
                ReportsTo = entry.ReportsTo, Order = entry.Order, Markdown = withText ? entry.Markdown : null
            };
        }

        private static List<EmployeeTemplateLibraryEntry> Load()
        {
            Assembly assembly = typeof(EmployeeTemplateLibrary).Assembly;
            List<EmployeeTemplateLibraryEntry> entries = new List<EmployeeTemplateLibraryEntry>();
            foreach (string resource in assembly.GetManifestResourceNames().Where(n => n.StartsWith(_Prefix, StringComparison.Ordinal) && n.EndsWith(".md", StringComparison.Ordinal)).OrderBy(n => n, StringComparer.Ordinal))
            {
                using Stream stream = assembly.GetManifestResourceStream(resource)!;
                using StreamReader reader = new StreamReader(stream);
                string text = reader.ReadToEnd();
                EmployeeTemplate template = EmployeeTemplateMarkdown.Parse(text);
                entries.Add(new EmployeeTemplateLibraryEntry
                {
                    Name = template.Name, Title = template.Title, Category = template.Category, Description = template.Description, Duties = template.Duties,
                    PlannedDuties = template.PlannedDuties, ReportsTo = template.ReportsTo, Markdown = text
                });
            }

            // Breadth first from the top roles, so that every role is hired after its manager. A role whose manager is not in
            // the library starts a tree of its own.
            HashSet<string> names = new HashSet<string>(entries.Select(e => e.Name), StringComparer.OrdinalIgnoreCase);
            List<EmployeeTemplateLibraryEntry> ordered = new List<EmployeeTemplateLibraryEntry>();
            Queue<EmployeeTemplateLibraryEntry> next = new Queue<EmployeeTemplateLibraryEntry>(entries.Where(e => e.ReportsTo == null || !names.Contains(e.ReportsTo)));
            while (next.Count > 0)
            {
                EmployeeTemplateLibraryEntry entry = next.Dequeue();
                if (ordered.Contains(entry)) continue;
                entry.Order = ordered.Count + 1;
                ordered.Add(entry);
                foreach (EmployeeTemplateLibraryEntry report in entries.Where(e => String.Equals(e.ReportsTo, entry.Name, StringComparison.OrdinalIgnoreCase))) next.Enqueue(report);
            }

            foreach (EmployeeTemplateLibraryEntry entry in entries.Where(e => !ordered.Contains(e)))
            {
                entry.Order = ordered.Count + 1;
                ordered.Add(entry);
            }

            return ordered;
        }

        #endregion
    }
}
