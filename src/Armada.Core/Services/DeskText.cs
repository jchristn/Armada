namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using Armada.Core.Models;

    /// <summary>
    /// Writes a desk as the organization section of a prompt.
    /// </summary>
    public static class DeskText
    {
        #region Public-Methods

        /// <summary>
        /// The section.
        /// </summary>
        /// <param name="desk">Desk.</param>
        /// <param name="heading">Heading line.</param>
        /// <returns>The text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when desk is null.</exception>
        public static string Render(Desk desk, string heading)
        {
            ArgumentNullException.ThrowIfNull(desk);
            StringBuilder text = new StringBuilder();
            text.AppendLine(heading);
            text.AppendLine("You are " + desk.Name + (String.IsNullOrWhiteSpace(desk.Title) ? String.Empty : ", " + desk.Title) + " (" + desk.EmployeeId + ").");
            text.AppendLine("Health: " + desk.Health + ". " + String.Join(" ", desk.HealthReasons));
            Append(text, "Your team:", desk.Team.Select(m => m.Name + " (" + m.EmployeeId + "): " + m.Duties + ", " + m.Status
                + (m.Doing.Count == 0 ? String.Empty : "; doing " + String.Join("; ", m.Doing))
                + (m.Incoming == 0 ? String.Empty : "; " + m.Incoming + " incoming")).ToList(), "You have no direct reports.", Truncated(desk, "team"));
            Append(text, "Objectives you own:", desk.Objectives.Select(o => o.Id + ": " + o.Text + ", " + o.State).ToList(), "You own no open objective.", Truncated(desk, "objectives"));
            Append(text, "Work under way:", desk.Work.Select(w => w.Id + ": " + w.Text + ", " + w.State + " (asked by " + w.By + ")").ToList(), "No work of yours is under way.", Truncated(desk, "work"));
            Append(text, "Proposals that wait for an answer:", desk.Proposals.Select(p => p.Id + ": " + p.Text + " (asked by " + p.By + ")").ToList(), "No proposal waits for an answer.", Truncated(desk, "proposals"));
            if (desk.Escalations.Count > 0)
                Append(text, "Escalations that wait for you:", desk.Escalations.Select(e => e.Id + ": " + e.Text + " (from " + e.By + ", " + e.State + ")").ToList(), String.Empty, Truncated(desk, "escalations"));
            Append(text, "Frozen now:", desk.Freezes.Select(f => f.Text + " (placed by " + f.By + ")").ToList(), "Nothing is frozen.", Truncated(desk, "freezes"));
            if (desk.Wakes.Count > 0)
                Append(text, "Your last wakes, newest first:", desk.Wakes.Select(w => w.State + (String.IsNullOrEmpty(w.Text) ? String.Empty : ": " + w.Text)).ToList(), String.Empty, false);
            if (desk.Reports.Count > 0)
                Append(text, "Reports from below, newest first (get_report reads one):", desk.Reports.Select(r => r.Id + " from " + r.By + ": " + r.Text + ", " + r.State).ToList(), String.Empty, false);
            if (desk.LastBrief != null) text.AppendLine("Your last brief: " + desk.LastBrief.Id + ": " + desk.LastBrief.Text + " (" + desk.LastBrief.Utc?.ToString("u", System.Globalization.CultureInfo.InvariantCulture) + ").");
            return text.ToString().TrimEnd();
        }

        #endregion

        #region Private-Methods

        private static bool Truncated(Desk desk, string list)
        {
            return desk.Truncated.Contains(list);
        }

        private static void Append(StringBuilder text, string heading, List<string> entries, string none, bool more)
        {
            if (entries.Count == 0)
            {
                if (none.Length > 0) text.AppendLine(none);
                return;
            }

            text.AppendLine(heading);
            foreach (string entry in entries) text.AppendLine("- " + entry);
            if (more) text.AppendLine("- and more; look them up when you need them");
        }

        #endregion
    }
}
