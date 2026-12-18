namespace Armada.Server.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Text;
    using Armada.Core.Models;
    using Armada.Core.Services.Untrusted;

    /// <summary>
    /// The prompt section of a turn in a conversation on a vessel (AG-3.13): where the reading dock is, what it may do there,
    /// the vessel's project context, style guide and model context, and the playbooks chosen for the conversation.
    /// </summary>
    public static class ReadingDockPrompt
    {
        /// <summary>
        /// The prompt of a turn on a vessel: the turn's prompt with the imported backlog items it is about marked as outside
        /// text, then the reading dock section, with the guidance that explains the mark.
        /// </summary>
        /// <param name="prompt">The turn's prompt.</param>
        /// <param name="imported">Imported objectives the conversation is about.</param>
        /// <param name="section">The section <see cref="Render"/> wrote.</param>
        /// <returns>Prompt.</returns>
        /// <exception cref="ArgumentNullException">Thrown when imported or section is null.</exception>
        public static string Compose(string? prompt, IEnumerable<Objective> imported, string section)
        {
            if (imported == null) throw new ArgumentNullException(nameof(imported));
            if (section == null) throw new ArgumentNullException(nameof(section));
            return UntrustedContent.WithGuidance(ImportedObjectiveText.Guard(prompt, imported) + "\n\n" + section);
        }

        /// <summary>
        /// Render the section.
        /// </summary>
        /// <param name="vessel">Vessel.</param>
        /// <param name="dock">Reading dock, or null when none could be made.</param>
        /// <param name="unavailable">Why there is no dock, or null.</param>
        /// <param name="playbooks">Playbooks chosen for the conversation, each with its selection.</param>
        /// <returns>Markdown.</returns>
        /// <exception cref="ArgumentNullException">Thrown when vessel or playbooks is null.</exception>
        public static string Render(Vessel vessel, Dock? dock, string? unavailable, IReadOnlyList<ReadingDockPlaybook> playbooks)
        {
            ArgumentNullException.ThrowIfNull(vessel);
            ArgumentNullException.ThrowIfNull(playbooks);
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("## Vessel");
            builder.AppendLine("This conversation is about vessel `" + vessel.Name + "` (`" + vessel.Id + "`).");
            if (dock != null)
            {
                builder.AppendLine("Your working directory is a reading dock: a checkout of the vessel on branch `" + (dock.BranchName ?? vessel.DefaultBranch) + "`. Read and search it freely.");
                builder.AppendLine("Nothing you change in it is ever landed. To change the repository, propose the work (a mission or a plan) and let it be dispatched.");
            }
            else
            {
                builder.AppendLine("No checkout of the vessel is available for this turn" + (String.IsNullOrWhiteSpace(unavailable) ? "." : ": " + unavailable.Trim().TrimEnd('.') + ".") + " Answer from what you know and say what you could not check.");
            }

            AppendSection(builder, "Project Context", vessel.ProjectContext);
            AppendSection(builder, "Style Guide", vessel.StyleGuide);
            if (vessel.EnableModelContext) AppendSection(builder, "Model Context", vessel.ModelContext);
            if (playbooks.Count > 0)
            {
                builder.AppendLine();
                builder.AppendLine("## Selected Playbooks");
                foreach (ReadingDockPlaybook entry in playbooks)
                {
                    builder.AppendLine();
                    builder.AppendLine("### " + entry.Playbook.FileName);
                    builder.AppendLine("- Delivery Mode: `" + entry.Selection.DeliveryMode + "`");
                    if (!String.IsNullOrWhiteSpace(entry.Playbook.Description)) builder.AppendLine(entry.Playbook.Description.Trim());
                    builder.AppendLine();
                    builder.AppendLine(entry.Playbook.Content.Trim());
                }
            }

            return builder.ToString().TrimEnd();
        }

        private static void AppendSection(StringBuilder builder, string title, string? text)
        {
            if (String.IsNullOrWhiteSpace(text)) return;
            builder.AppendLine();
            builder.AppendLine("## " + title);
            builder.AppendLine(text.Trim());
        }
    }
}
