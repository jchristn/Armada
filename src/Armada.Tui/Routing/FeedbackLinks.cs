namespace Armada.Tui.Routing
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Addresses of the feedback records and of the guards, the same as the dashboard's. Thread-safe (stateless).
    /// </summary>
    public static class FeedbackLinks
    {
        #region Public-Members

        /// <summary>
        /// The Feedback tab of Missions.
        /// </summary>
        public const string FeedbackPath = "/missions?tab=feedback";

        /// <summary>
        /// The Guards tab of Settings.
        /// </summary>
        public const string GuardsPath = "/server?tab=security&part=guards&view=limits";

        /// <summary>
        /// The budgets, in the Guards tab of Settings.
        /// </summary>
        public const string BudgetsPath = "/server?tab=security&part=guards&view=budgets";

        /// <summary>
        /// Query parameter that picks a section of either tab.
        /// </summary>
        public const string ViewParam = "view";

        #endregion

        #region Public-Methods

        /// <summary>
        /// A finding, and the dispute over it.
        /// </summary>
        /// <param name="id">Finding id.</param>
        /// <returns>Address.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        public static string Finding(string id)
        {
            return "/findings/" + Uri.EscapeDataString(id);
        }

        /// <summary>
        /// An escalation.
        /// </summary>
        /// <param name="id">Escalation id.</param>
        /// <returns>Address.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        public static string Escalation(string id)
        {
            return "/escalations/" + Uri.EscapeDataString(id);
        }

        /// <summary>
        /// A consult.
        /// </summary>
        /// <param name="id">Consult id.</param>
        /// <returns>Address.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        public static string Consult(string id)
        {
            return "/consults/" + Uri.EscapeDataString(id);
        }

        /// <summary>
        /// A message thread.
        /// </summary>
        /// <param name="id">Thread id.</param>
        /// <returns>Address.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        public static string Thread(string id)
        {
            return "/message-threads/" + Uri.EscapeDataString(id);
        }

        /// <summary>
        /// A section of the Feedback tab, for one lineage or employee when given.
        /// </summary>
        /// <param name="view">Section: findings, disputes, escalations, consults or messages.</param>
        /// <param name="lineageId">Lineage, or null.</param>
        /// <param name="employeeId">Employee, or null.</param>
        /// <returns>Address.</returns>
        public static string Feedback(string view, string? lineageId = null, string? employeeId = null)
        {
            return "/missions" + Query("feedback", view, lineageId, employeeId);
        }

        /// <summary>
        /// What the guards stopped, for one lineage when given.
        /// </summary>
        /// <param name="lineageId">Lineage, or null.</param>
        /// <returns>Address.</returns>
        public static string Trips(string? lineageId = null)
        {
            return "/server" + Query("guards", "trips", lineageId, null);
        }

        #endregion

        #region Private-Methods

        private static string Query(string tab, string view, string? lineageId, string? employeeId)
        {
            Dictionary<string, string> query = new Dictionary<string, string>(StringComparer.Ordinal) { ["tab"] = tab, [ViewParam] = view };
            if (!String.IsNullOrEmpty(lineageId)) query["lineage"] = lineageId;
            if (!String.IsNullOrEmpty(employeeId)) query["employee"] = employeeId;
            return RouteMatch.BuildQuery(query);
        }

        #endregion
    }
}
