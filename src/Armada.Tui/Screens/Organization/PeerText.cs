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
    /// What a peer may do, in words. Thread-safe (stateless).
    /// </summary>
    public static class PeerText
    {
        #region Public-Methods

        /// <summary>
        /// The scope of a peer on one line: its employees by name, then its duties.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="peer">Peer.</param>
        /// <param name="name">Name of an employee by id.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Scope(ITextLocalizer loc, A2APeer peer, Func<string, string> name)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(peer);
            ArgumentNullException.ThrowIfNull(name);
            List<string> parts = new List<string>();
            if (peer.Employees.Count > 0) parts.Add(String.Join(", ", peer.Employees.Select(name)));
            if (peer.Duties.Count > 0) parts.Add(loc.T("any with the duty {{duties}}", LocalizationArgs.Of("duties", DutyText.Names(peer.Duties, loc.T))));
            return parts.Count == 0 ? loc.T("Nobody") : String.Join("; ", parts);
        }

        /// <summary>
        /// The rates of a peer.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="perHour">Tasks an hour.</param>
        /// <param name="atOnce">Unfinished tasks at once.</param>
        /// <param name="perDay">Tasks a day.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loc"/> is null.</exception>
        public static string Rates(ITextLocalizer loc, int perHour, int atOnce, int perDay)
        {
            ArgumentNullException.ThrowIfNull(loc);
            return loc.T("At most {{hour}} tasks an hour, {{once}} unfinished at once, {{day}} a day.", LocalizationArgs.Of("hour", perHour, "once", atOnce, "day", perDay));
        }

        /// <summary>
        /// Which employees a scope reaches now and which stay closed, for a confirmation and the peer's page.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="peerName">Name of the peer.</param>
        /// <param name="employeeIds">Employees of the scope.</param>
        /// <param name="duties">Duties of the scope.</param>
        /// <param name="everyone">The tenant's employees.</param>
        /// <returns>Lines.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static List<string> Reach(ITextLocalizer loc, string peerName, IReadOnlyList<string> employeeIds, IReadOnlyList<DutyEnum> duties, IReadOnlyList<Employee> everyone)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(peerName);
            ArgumentNullException.ThrowIfNull(everyone);
            List<Employee> covered = everyone.Where(e => ExposureText.InScope(e, employeeIds, duties)).OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
            List<string> open = covered.Where(e => e.Exposure != EmployeeExposureEnum.None).Select(e => e.Name).ToList();
            List<string> closed = covered.Where(e => e.Exposure == EmployeeExposureEnum.None).Select(e => e.Name).ToList();
            List<string> lines = new List<string>();
            if (open.Count > 0) lines.Add(loc.T("{{name}} can send tasks to", LocalizationArgs.Of("name", peerName)) + ": " + ExposureText.Names(loc, open));
            else lines.Add(loc.T("{{name}} can send tasks to nobody yet: no employee in its scope is reachable from outside.", LocalizationArgs.Of("name", peerName)));
            if (closed.Count > 0) lines.Add(loc.T("In its scope, but closed until you open them to the outside") + ": " + ExposureText.Names(loc, closed));
            if (duties.Count > 0) lines.Add(loc.T("Employees you open later are in its scope too when they have a duty of it: {{duties}}.", LocalizationArgs.Of("duties", DutyText.Names(duties, loc.T))));
            return lines;
        }

        #endregion
    }
}
