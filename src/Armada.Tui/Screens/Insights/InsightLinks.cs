namespace Armada.Tui.Screens.Insights
{
    using System;
    using Armada.Core;
    using Armada.Core.Models;

    /// <summary>
    /// Where a row of Insights leads, and the routes of Insights.
    /// </summary>
    public static class InsightLinks
    {
        /// <summary>
        /// Route of Insights.
        /// </summary>
        public const string Path = "/insights";

        /// <summary>
        /// Route of a tab.
        /// </summary>
        /// <param name="tab">Tab key.</param>
        /// <param name="table">Section to open, such as "People/by_employee", or null.</param>
        /// <returns>Route.</returns>
        public static string Tab(string tab, string? table = null)
        {
            return Path + "?tab=" + Uri.EscapeDataString(tab) + (table == null ? "" : "&show=" + Uri.EscapeDataString(table));
        }

        /// <summary>
        /// Route of the cost by employee and team, under Token Usage.
        /// </summary>
        /// <returns>Route.</returns>
        public static string Cost()
        {
            return "/activity?source=tokens&by=employee";
        }

        /// <summary>
        /// Route of the figures of one employee.
        /// </summary>
        /// <param name="employeeId">Employee.</param>
        /// <returns>Route.</returns>
        public static string Scorecard(string employeeId)
        {
            return Tab("people") + "&range=30d&employeeId=" + Uri.EscapeDataString(employeeId);
        }

        /// <summary>
        /// The record a row is about.
        /// </summary>
        /// <param name="tableId">Table id.</param>
        /// <param name="row">Row.</param>
        /// <returns>Route, or null when the row is about no record.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="row"/> is null.</exception>
        public static string? Record(string? tableId, InsightRow row)
        {
            ArgumentNullException.ThrowIfNull(row);
            string id = Uri.EscapeDataString(row.Key);
            if (tableId == "releases") return "/releases/" + id;
            if (row.Key.StartsWith(Constants.EmployeeIdPrefix, StringComparison.Ordinal)) return "/employees/" + id;
            if (row.Key.StartsWith(Constants.CaptainIdPrefix, StringComparison.Ordinal)) return "/captains/" + id;
            if (row.Key.StartsWith(Constants.RuntimeLoginIdPrefix, StringComparison.Ordinal)) return "/captains/logins/" + id;
            if (row.Key.StartsWith(Constants.VesselIdPrefix, StringComparison.Ordinal)) return "/vessels/" + id;
            if (row.Key.StartsWith(Constants.LineageIdPrefix, StringComparison.Ordinal)) return "/lineages/" + id;
            if (row.Key.StartsWith(Constants.PeerIdPrefix, StringComparison.Ordinal)) return "/peers/" + id;
            return null;
        }
    }
}
