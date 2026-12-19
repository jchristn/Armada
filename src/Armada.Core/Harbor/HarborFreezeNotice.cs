namespace Armada.Core.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;

    /// <summary>
    /// What the Harbor app's banner says while a freeze holds work on this computer (AG-9.19).
    /// </summary>
    public class HarborFreezeNotice
    {
        private const int _MaxNames = 3;

        /// <summary>
        /// What is frozen.
        /// </summary>
        public string Title { get; set; } = String.Empty;

        /// <summary>
        /// What that means for the work here.
        /// </summary>
        public string Detail { get; set; } = String.Empty;

        /// <summary>
        /// The dashboard page that lists the freezes, or null without a dashboard address.
        /// </summary>
        public string? DashboardLink { get; set; } = null;

        /// <summary>
        /// The notice for the current state.
        /// </summary>
        /// <param name="jobs">Jobs running here.</param>
        /// <param name="allWorkHeld">Whether a freeze holds all work the Admiral could send here.</param>
        /// <param name="dashboardUrl">Dashboard address, or null.</param>
        /// <returns>The notice, or null when nothing is frozen.</returns>
        /// <exception cref="ArgumentNullException">jobs is null.</exception>
        public static HarborFreezeNotice? For(IReadOnlyCollection<HarborJobInfo> jobs, bool allWorkHeld, string? dashboardUrl)
        {
            ArgumentNullException.ThrowIfNull(jobs);
            List<HarborJobInfo> held = jobs.Where(j => j.Held).ToList();
            if (!allWorkHeld && held.Count == 0) return null;

            HarborFreezeNotice notice = new HarborFreezeNotice { DashboardLink = HarborRunningJobView.DashboardPage(dashboardUrl, "/server?tab=guards") };
            if (allWorkHeld)
            {
                notice.Title = "All work is frozen";
                notice.Detail = (jobs.Count == 0 ? "Nothing" : jobs.Count == 1 ? "The job running here finishes. Nothing" : "The " + Number(jobs.Count) + " jobs running here finish. Nothing")
                    + " new starts on this computer until a person releases the freeze.";
                return notice;
            }

            notice.Title = held.Count == jobs.Count ? (held.Count == 1 ? "The job running here is frozen" : "All " + Number(held.Count) + " jobs running here are frozen") : Number(held.Count) + " of " + Number(jobs.Count) + " jobs running here " + (held.Count == 1 ? "is" : "are") + " frozen";
            List<string> names = held.Select(j => j.Display?.EmployeeName?.Trim()).Where(n => !String.IsNullOrEmpty(n)).Select(n => n!).Distinct(StringComparer.Ordinal).ToList();
            string who = names.Count == 0 ? String.Empty : "Work of " + String.Join(", ", names.Take(_MaxNames)) + (names.Count > _MaxNames ? " and " + Number(names.Count - _MaxNames) + " more" : String.Empty) + ". ";
            notice.Detail = who + (held.Count == 1 ? "The run finishes" : "The runs finish") + ", and nothing follows until a person releases the freeze.";
            return notice;
        }

        private static string Number(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
