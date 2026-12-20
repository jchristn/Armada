namespace Armada.Tui.Screens.Organization
{
    using System;

    /// <summary>
    /// An employee's name with its job title, as the org chart and the organization dialogs show it. The title is left
    /// out when it says the same as the name ("VP of Product"), as the dashboard's lib/employees.ts jobTitle does.
    /// </summary>
    public static class EmployeeLabel
    {
        /// <summary>
        /// The job title to show beside the name, or null when there is none or it repeats the name (case ignored).
        /// </summary>
        /// <param name="name">Employee name.</param>
        /// <param name="title">Job title, or null.</param>
        /// <returns>The title, trimmed, or null.</returns>
        public static string? JobTitle(string? name, string? title)
        {
            if (String.IsNullOrWhiteSpace(title)) return null;
            string trimmed = title.Trim();
            return String.Equals(trimmed, (name ?? "").Trim(), StringComparison.OrdinalIgnoreCase) ? null : trimmed;
        }

        /// <summary>
        /// "Name, Title", or the name alone when the title is empty or repeats the name.
        /// </summary>
        /// <param name="name">Employee name.</param>
        /// <param name="title">Job title, or null.</param>
        /// <returns>The label.</returns>
        public static string NameAndTitle(string? name, string? title)
        {
            string? shown = JobTitle(name, title);
            return shown == null ? name ?? "" : (name ?? "") + ", " + shown;
        }
    }
}
