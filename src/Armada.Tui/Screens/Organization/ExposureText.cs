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
    /// Who outside its organization can reach an employee, in words: the setting itself, what it opens, and the peers and
    /// employees on either side of it. Thread-safe (stateless).
    /// </summary>
    public static class ExposureText
    {
        #region Public-Members

        /// <summary>
        /// Most names a confirmation lists before it counts the rest.
        /// </summary>
        public const int MaxNames = 6;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Who can reach it, in English, in the dashboard's words.
        /// </summary>
        /// <param name="exposure">Exposure.</param>
        /// <returns>Label.</returns>
        public static string Name(EmployeeExposureEnum exposure)
        {
            switch (exposure)
            {
                case EmployeeExposureEnum.Public: return "Anybody";
                case EmployeeExposureEnum.Tenant: return "Callers of this tenant";
                default: return "Nobody";
            }
        }

        /// <summary>
        /// The same for a narrow column, in English.
        /// </summary>
        /// <param name="exposure">Exposure.</param>
        /// <returns>Label.</returns>
        public static string Short(EmployeeExposureEnum exposure)
        {
            return exposure == EmployeeExposureEnum.Tenant ? "Tenant" : Name(exposure);
        }

        /// <summary>
        /// What the setting opens in a few English words, for a list to choose from.
        /// </summary>
        /// <param name="exposure">Exposure.</param>
        /// <returns>Words.</returns>
        public static string Summary(EmployeeExposureEnum exposure)
        {
            switch (exposure)
            {
                case EmployeeExposureEnum.Public: return "Its card is public";
                case EmployeeExposureEnum.Tenant: return "Callers with a credential";
                default: return "Closed to the outside";
            }
        }

        /// <summary>
        /// What the setting means, as one English sentence.
        /// </summary>
        /// <param name="exposure">Exposure.</param>
        /// <returns>Sentence.</returns>
        public static string Meaning(EmployeeExposureEnum exposure)
        {
            switch (exposure)
            {
                case EmployeeExposureEnum.Public: return "Anyone who has the address can read its Agent Card without signing in. Sending it a task still takes a credential of this tenant or of a peer.";
                case EmployeeExposureEnum.Tenant: return "People and agents of this tenant, and the peers you let in, can read its Agent Card and send it tasks. Each needs its own credential.";
                default: return "Nobody outside its organization can reach it. Its address answers as if it did not exist.";
            }
        }

        /// <summary>
        /// Whether a setting lets in more callers than another.
        /// </summary>
        /// <param name="from">Setting now.</param>
        /// <param name="to">New setting.</param>
        /// <returns>True when it opens the employee further, which only a person may do.</returns>
        public static bool Raises(EmployeeExposureEnum from, EmployeeExposureEnum to)
        {
            return Rank(to) > Rank(from);
        }

        /// <summary>
        /// Whether a scope of employees and duties covers an employee, as the server decides it.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="employeeIds">Employees of the scope.</param>
        /// <param name="duties">Duties of the scope.</param>
        /// <returns>True when covered.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static bool InScope(Employee employee, IEnumerable<string> employeeIds, IEnumerable<DutyEnum> duties)
        {
            ArgumentNullException.ThrowIfNull(employee);
            ArgumentNullException.ThrowIfNull(employeeIds);
            ArgumentNullException.ThrowIfNull(duties);
            return employee.Status == EmployeeStatusEnum.Active && (employeeIds.Contains(employee.Id, StringComparer.Ordinal) || duties.Any(d => employee.Duties.Contains(d)));
        }

        /// <summary>
        /// Names on one line, the first few and then how many more.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="names">Names.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Names(ITextLocalizer loc, IEnumerable<string> names)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(names);
            List<string> all = names.ToList();
            string shown = String.Join(", ", all.Take(MaxNames));
            return all.Count <= MaxNames ? shown : loc.T("{{names}} and {{count}} more", LocalizationArgs.Of("names", shown, "count", all.Count - MaxNames));
        }

        /// <summary>
        /// What a change of the setting opens or closes, for the confirmation.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="employee">Employee, as it is now.</param>
        /// <param name="exposure">New setting.</param>
        /// <param name="card">Its Agent Card, or null when it could not be read.</param>
        /// <param name="peers">The tenant's active peers, or null when they could not be read.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loc"/> or <paramref name="employee"/> is null.</exception>
        public static string Change(ITextLocalizer loc, Employee employee, EmployeeExposureEnum exposure, AgentCardDetail? card, IReadOnlyList<A2APeer>? peers)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(employee);
            List<string> lines = new List<string>();
            lines.Add(employee.Name + ": " + loc.T(Name(employee.Exposure)) + " -> " + loc.T(Name(exposure)));
            lines.Add(loc.T(Meaning(exposure)));
            lines.Add("");
            List<string>? reaching = peers?.Where(p => p.State == A2APeerStateEnum.Active && InScope(employee, p.Employees, p.Duties)).Select(p => p.Name).ToList();
            if (exposure == EmployeeExposureEnum.None)
            {
                if (reaching != null && reaching.Count > 0) lines.Add(loc.T("Peers that can no longer reach it") + ": " + Names(loc, reaching));
                lines.Add(loc.T("Tasks it already has go on."));
                return String.Join("\n", lines);
            }

            string? address = Address(card);
            if (address != null) lines.Add(loc.T("Address") + ": " + address);
            if (card != null)
            {
                string skills = card.Card.Skills.Count == 0 ? "" : ". " + loc.T("Skills") + ": " + Names(loc, card.Card.Skills.Select(s => s.Name));
                lines.Add(loc.T("What its card shows") + ": " + Clip(card.Card.Name + ". " + card.Card.Description.Trim().TrimEnd('.'), 160) + skills);
            }

            if (reaching == null) lines.Add(loc.T("The peers could not be read. A peer whose scope covers it can send it tasks."));
            else if (reaching.Count == 0) lines.Add(loc.T("No peer has it in its scope yet, so no agent of another organization can send it tasks."));
            else lines.Add(loc.T("Peers that can send it tasks") + ": " + Names(loc, reaching));
            lines.Add(loc.T("What it may do alone, it may also do because they ask. Anything else waits for a person in Needs You."));
            return String.Join("\n", lines);
        }

        /// <summary>
        /// The address an outside caller uses, from the card.
        /// </summary>
        /// <param name="card">Card, or null.</param>
        /// <returns>Address, or null.</returns>
        public static string? Address(AgentCardDetail? card)
        {
            return card?.Card.SupportedInterfaces.FirstOrDefault()?.Url;
        }

        #endregion

        #region Private-Methods

        private static string Clip(string text, int length)
        {
            return text.Length <= length ? text : text.Substring(0, length).TrimEnd() + "...";
        }

        private static int Rank(EmployeeExposureEnum exposure)
        {
            return exposure == EmployeeExposureEnum.Public ? 2 : exposure == EmployeeExposureEnum.Tenant ? 1 : 0;
        }

        #endregion
    }
}
