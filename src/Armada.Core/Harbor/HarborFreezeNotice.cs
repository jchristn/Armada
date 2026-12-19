namespace Armada.Core.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Core.Services.Localization;

    /// <summary>
    /// What the Harbor app's banner says while a freeze holds work on this computer (AG-9.19).
    /// </summary>
    public class HarborFreezeNotice
    {
        private const int _MaxNames = 3;

        /// <summary>
        /// What is frozen.
        /// </summary>
        public string Title
        {
            get { return TitleMessage?.Text ?? String.Empty; }
        }

        /// <summary>
        /// <see cref="Title"/> as a message the Harbor app words in its language.
        /// </summary>
        public ServerMessage? TitleMessage { get; set; } = null;

        /// <summary>
        /// What that means for the work here.
        /// </summary>
        public string Detail
        {
            get { return DetailMessage?.Text ?? String.Empty; }
        }

        /// <summary>
        /// <see cref="Detail"/> as a message the Harbor app words in its language.
        /// </summary>
        public ServerMessage? DetailMessage { get; set; } = null;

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
                notice.TitleMessage = new ServerMessage(HarborMessages.FreezeAll);
                notice.DetailMessage = jobs.Count == 0 ? new ServerMessage(HarborMessages.FreezeAllNoJobs)
                    : jobs.Count == 1 ? new ServerMessage(HarborMessages.FreezeAllOneJob)
                    : new ServerMessage(HarborMessages.FreezeAllJobs, "count", Number(jobs.Count));
                return notice;
            }

            if (held.Count == jobs.Count) notice.TitleMessage = held.Count == 1 ? new ServerMessage(HarborMessages.FreezeTheJob) : new ServerMessage(HarborMessages.FreezeEveryJob, "count", Number(held.Count));
            else notice.TitleMessage = held.Count == 1 ? new ServerMessage(HarborMessages.FreezeOneOf, "total", Number(jobs.Count)) : new ServerMessage(HarborMessages.FreezeSomeOf, "held", Number(held.Count), "total", Number(jobs.Count));
            List<string> names = held.Select(j => j.Display?.EmployeeName?.Trim()).Where(n => !String.IsNullOrEmpty(n)).Select(n => n!).Distinct(StringComparer.Ordinal).ToList();
            bool one = held.Count == 1;
            string shown = String.Join(", ", names.Take(_MaxNames));
            if (names.Count == 0) notice.DetailMessage = new ServerMessage(one ? HarborMessages.FreezeRun : HarborMessages.FreezeRuns);
            else if (names.Count <= _MaxNames) notice.DetailMessage = new ServerMessage(one ? HarborMessages.FreezeWhoRun : HarborMessages.FreezeWhoRuns, "names", shown);
            else notice.DetailMessage = new ServerMessage(one ? HarborMessages.FreezeWhoMoreRun : HarborMessages.FreezeWhoMoreRuns, "names", shown, "more", Number(names.Count - _MaxNames));
            return notice;
        }

        private static string Number(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
