namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Services;

    /// <summary>
    /// The words of the confirmations of the org tree: what a move, a retirement or a hire would do, from the server's preview.
    /// </summary>
    public static class TreeOperationText
    {
        #region Public-Methods

        /// <summary>
        /// What a move would do: where the employee goes, how many go with it, the permissions taken back and why it is refused.
        /// </summary>
        /// <param name="loc">Translations.</param>
        /// <param name="preview">The server's preview.</param>
        /// <returns>Translated lines.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Move(ITextLocalizer loc, MovePreview preview)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(preview);
            List<string> lines = new List<string>();
            lines.Add(loc.T("{{name}} moves from {{from}} to {{to}}.", LocalizationArgs.Of("name", preview.EmployeeName, "from", Place(loc, preview.FromManagerName, preview.FromManagerId), "to", Place(loc, preview.ToManagerName, preview.ToManagerId))));
            int others = Math.Max(0, preview.Moving - 1);
            if (others > 0) lines.Add(loc.T("{count, plural, one {# employee below it moves with it.} other {# employees below it move with it.}}", LocalizationArgs.Of("count", others)));
            lines.Add("");
            if (preview.AuthorityLost.Count == 0) lines.Add(loc.T("No permission is taken back."));
            else
            {
                lines.Add(loc.T("Permissions taken back, because the new manager cannot pass them on:"));
                lines.AddRange(preview.AuthorityLost.Select(change => "- " + Change(loc, change)));
            }

            AddRefusals(loc, lines, preview.Refusals, "It cannot move:");
            return String.Join("\n", lines);
        }

        /// <summary>
        /// What retiring would do: who takes the direct reports, the open work, and what stops with the employee.
        /// </summary>
        /// <param name="loc">Translations.</param>
        /// <param name="preview">The server's preview.</param>
        /// <returns>Translated lines.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Retire(ITextLocalizer loc, RetirePreview preview)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(preview);
            List<string> lines = new List<string>();
            lines.Add(loc.T("{{name}} takes no new work. Its inbox closes, its permissions stop, and every record stays.", LocalizationArgs.Of("name", preview.EmployeeName)));
            if (preview.DirectReports.Count == 0) lines.Add(loc.T("It has no direct reports."));
            else
            {
                lines.Add(loc.T("Its direct reports move to {{successor}}:", LocalizationArgs.Of("successor", Place(loc, preview.SuccessorName, preview.SuccessorId))));
                lines.AddRange(preview.DirectReports.Select(m => "- " + m.Name + (String.IsNullOrEmpty(m.Title) ? "" : ", " + m.Title)));
            }

            if (preview.OpenWork.Count > 0)
            {
                lines.Add(loc.T("Work that is not finished:"));
                lines.AddRange(preview.OpenWork.Select(w => "- " + loc.T(w.Kind) + ": " + w.Title + " (" + EnumWords.Say(loc, w.Status) + ")"));
            }

            if (preview.Authority.Count > 0)
            {
                lines.Add(loc.T("Permissions that stop with it:"));
                lines.AddRange(preview.Authority.Select(change => "- " + Change(loc, change)));
            }

            if (preview.StandingOrders.Count > 0) lines.Add(loc.T("Standing orders it holds: {{count}}.", LocalizationArgs.Of("count", preview.StandingOrders.Count)));
            if (preview.SecretGrants.Count > 0) lines.Add(loc.T("Secret grants it holds: {{count}}.", LocalizationArgs.Of("count", preview.SecretGrants.Count)));
            AddRefusals(loc, lines, preview.Refusals, "It cannot be retired:");
            return String.Join("\n", lines);
        }

        /// <summary>
        /// What a hire would do: who it makes, where in the tree, and whether it is hired, sent to a person, or refused.
        /// </summary>
        /// <param name="loc">Translations.</param>
        /// <param name="preview">The server's preview.</param>
        /// <param name="managerName">Name of the manager chosen, or null for the top of the tree.</param>
        /// <param name="templateTitle">Title of the template chosen, or null to show its id.</param>
        /// <returns>Translated lines.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loc"/> or <paramref name="preview"/> is null.</exception>
        public static string Hire(ITextLocalizer loc, HirePreview preview, string? managerName, string? templateTitle = null)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(preview);
            Employee e = preview.Employee;
            List<string> lines = new List<string>();
            lines.Add(e.Name + (String.IsNullOrEmpty(e.Title) ? "" : ", " + e.Title));
            lines.Add(loc.T("Reports to") + ": " + Place(loc, managerName, e.ParentEmployeeId));
            lines.Add(loc.T("Duties") + ": " + (e.Duties.Count == 0 ? loc.T("None") : DutyText.Names(e.Duties, loc.T)));
            if (!String.IsNullOrEmpty(preview.TemplateId)) lines.Add(loc.T("Template") + ": " + (templateTitle ?? preview.TemplateId));
            foreach (HireAuthorityLine line in preview.Authority.Where(l => l.Cut || l.Granted == null))
            {
                string what = line.Asked.Kind.HasValue ? loc.T(PermissionText.Name(line.Asked.Kind.Value)) : "";
                lines.Add("- " + what + ": " + (line.Granted == null ? loc.T("not given") : loc.T("given narrower than asked")) + (String.IsNullOrEmpty(line.Why) ? "" : ". " + line.Why));
            }

            lines.Add("");
            lines.Add(Outcome(loc, preview.Outcome));
            if (!String.IsNullOrEmpty(preview.Message) && preview.Outcome != HireOutcomeEnum.Hired) lines.Add(preview.Message!);
            return String.Join("\n", lines);
        }

        /// <summary>
        /// What happens to a hire, in a person's words.
        /// </summary>
        /// <param name="loc">Translations.</param>
        /// <param name="outcome">Outcome.</param>
        /// <returns>Translated sentence.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loc"/> is null.</exception>
        public static string Outcome(ITextLocalizer loc, HireOutcomeEnum outcome)
        {
            ArgumentNullException.ThrowIfNull(loc);
            switch (outcome)
            {
                case HireOutcomeEnum.Hired: return loc.T("It is hired now.");
                case HireOutcomeEnum.Requested: return loc.T("It goes to Needs You as a hire request, for a person to approve.");
                default: return loc.T("It is refused.");
            }
        }

        #endregion

        #region Private-Methods

        private static string Place(ITextLocalizer loc, string? name, string? id)
        {
            if (!String.IsNullOrEmpty(name)) return name!;
            if (!String.IsNullOrEmpty(id)) return id!;
            return loc.T("the top of the tree");
        }

        private static string Change(ITextLocalizer loc, AuthorityChange change)
        {
            string text = change.EmployeeName + ": " + loc.T(PermissionText.Name(change.Kind));
            return String.IsNullOrEmpty(change.Reason) ? text : text + ". " + change.Reason;
        }

        private static void AddRefusals(ITextLocalizer loc, List<string> lines, List<OrganizationRefusal> refusals, string heading)
        {
            if (refusals.Count == 0) return;
            lines.Add("");
            lines.Add(loc.T(heading));
            lines.AddRange(refusals.Select(r => "- " + r.Message));
        }

        #endregion
    }
}
