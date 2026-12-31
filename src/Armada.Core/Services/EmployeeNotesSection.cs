namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Untrusted;
    using Armada.Core.Settings;

    /// <summary>
    /// The pinned notes section of an employee's prompt (AG-5.1), the generated <c>{EmployeeNotes}</c> placeholder. It holds the
    /// employee's pinned notes, its managers' pinned team notes and its organization's pinned notes, within a byte cap that the
    /// prompt variant sizes: the whole cap for Current, half for Lean and a quarter for Compact. A note that came from untrusted
    /// content is marked as such. Everything else stays behind <c>search_memory</c>.
    /// </summary>
    public static class EmployeeNotesSection
    {
        #region Public-Members

        /// <summary>
        /// The placeholder of the section in an employee's prompt template.
        /// </summary>
        public const string PromptPlaceholder = "{EmployeeNotes}";

        /// <summary>
        /// The parameter that fills the placeholder.
        /// </summary>
        public const string PromptParameter = "EmployeeNotes";

        /// <summary>
        /// Heading of the section.
        /// </summary>
        public const string PromptHeading = "## Your pinned notes";

        #endregion

        #region Public-Methods

        /// <summary>
        /// The byte cap of the section for a prompt variant.
        /// </summary>
        /// <param name="settings">Memory settings.</param>
        /// <param name="variant">Prompt variant.</param>
        /// <returns>Bytes.</returns>
        /// <exception cref="ArgumentNullException">Thrown when settings is null.</exception>
        public static int CapFor(MemorySettings settings, PromptVariantEnum variant)
        {
            ArgumentNullException.ThrowIfNull(settings);
            return variant == PromptVariantEnum.Compact ? settings.PinnedBytesPerEmployee / 4 : variant == PromptVariantEnum.Lean ? settings.PinnedBytesPerEmployee / 2 : settings.PinnedBytesPerEmployee;
        }

        /// <summary>
        /// Write the section of an employee as things stand now, or an empty string when it has no pinned note to show.
        /// </summary>
        /// <param name="memory">Employee memory.</param>
        /// <param name="settings">Memory settings.</param>
        /// <param name="tenantId">Tenant of the employee.</param>
        /// <param name="employeeId">The employee, or null.</param>
        /// <param name="variant">Prompt variant.</param>
        /// <param name="origin">MemoryTelemetry.OriginMission or OriginTurn.</param>
        /// <param name="asksForNotes">Whether the section also tells the employee to write what it learns.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The section, starting with a blank line, or an empty string.</returns>
        /// <exception cref="ArgumentNullException">Thrown when memory or settings is null.</exception>
        public static async Task<string> BuildAsync(EmployeeMemoryService memory, MemorySettings settings, string? tenantId, string? employeeId, PromptVariantEnum variant, string origin, bool asksForNotes = true, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(memory);
            ArgumentNullException.ThrowIfNull(settings);
            if (String.IsNullOrEmpty(employeeId)) return "";
            List<Memory> notes = await memory.ReadPinnedAsync(tenantId, employeeId, token).ConfigureAwait(false);
            string section = Render(notes, employeeId, CapFor(settings, variant), asksForNotes);
            foreach (IGrouping<MemoryScopeEnum, Memory> group in notes.GroupBy(n => n.MemoryScope))
            {
                int shown = group.Where(n => section.Contains(n.Id, StringComparison.Ordinal)).Sum(n => (n.Summary ?? "").Length + (n.Content ?? "").Length);
                MemoryTelemetry.Injected(group.Key, origin, shown);
            }

            return section;
        }

        /// <summary>
        /// Render pinned notes, in the order given, until the next one would pass the cap. Each note names its id, its scope
        /// and who wrote it.
        /// </summary>
        /// <param name="notes">Pinned notes, in the order to show them.</param>
        /// <param name="employeeId">The employee the prompt is for.</param>
        /// <param name="maxBytes">Byte cap of the notes.</param>
        /// <param name="asksForNotes">Whether the section also tells the employee to write what it learns.</param>
        /// <returns>The section, starting with a blank line, or an empty string when no note fits.</returns>
        /// <exception cref="ArgumentNullException">Thrown when notes is null.</exception>
        public static string Render(IReadOnlyList<Memory> notes, string employeeId, int maxBytes, bool asksForNotes = true)
        {
            ArgumentNullException.ThrowIfNull(notes);
            List<string> lines = new List<string>();
            int used = 0;
            int left = 0;
            foreach (Memory note in notes)
            {
                string line = Line(note, employeeId);
                int size = Encoding.UTF8.GetByteCount(line);
                if (used + size > maxBytes)
                {
                    left++;
                    continue;
                }

                lines.Add(line);
                used += size;
            }

            if (lines.Count == 0) return "";
            StringBuilder section = new StringBuilder("\n\n" + PromptHeading + "\n");
            foreach (string line in lines) section.Append(line).Append('\n');
            if (left > 0) section.Append("- ").Append(left).Append(left == 1 ? " more pinned note did" : " more pinned notes did").Append(" not fit; get_memory reads one by id.\n");
            section.Append("Everything else you remember is behind search_memory. Search it before you guess")
                .Append(asksForNotes ? ", and write what you learn with create_memory." : ".");
            return section.ToString();
        }

        /// <summary>
        /// Append the section to a rendered employee prompt whose template has no placeholder for it. The stored template is
        /// not changed.
        /// </summary>
        /// <param name="employeePrompt">Rendered prompt.</param>
        /// <param name="templateContent">The template it was rendered from, or null.</param>
        /// <param name="section">The section, or an empty string.</param>
        /// <returns>The prompt with the section.</returns>
        public static string EnsurePromptSection(string employeePrompt, string? templateContent, string? section)
        {
            if (String.IsNullOrEmpty(section)) return employeePrompt ?? "";
            if (templateContent != null && templateContent.Contains(PromptPlaceholder, StringComparison.Ordinal)) return employeePrompt ?? "";
            if ((employeePrompt ?? "").Contains(PromptHeading, StringComparison.Ordinal)) return employeePrompt!;
            return (employeePrompt ?? "").TrimEnd('\n') + section + "\n";
        }

        #endregion

        #region Private-Methods

        private static string Line(Memory note, string employeeId)
        {
            string from = note.MemoryScope == MemoryScopeEnum.Organization ? "organization"
                : note.MemoryScope == MemoryScopeEnum.Team ? (String.Equals(note.EmployeeId, employeeId, StringComparison.Ordinal) ? "your team" : "your manager's team")
                : "yours";
            string text = String.IsNullOrWhiteSpace(note.Summary) ? note.Content : note.Summary!.Trim() + ": " + note.Content;
            text = text.Replace("\r", " ").Replace("\n", " ").Trim();
            if (note.FromUntrusted) text = UntrustedContent.WrapInline(UntrustedSourceEnum.MemoryNote, text, note.Id);
            return "- (" + from + ", " + note.Id + ") " + text;
        }

        #endregion
    }
}
