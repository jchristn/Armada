namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// Keeps the lists of an upgrade report within <see cref="CollectionLimits.MaxRequestItems"/>, however many personas,
    /// captains and tenants an installation has. What is left out is counted, and blockers are kept before anything else.
    /// </summary>
    internal static class UpgradeReportBounds
    {
        /// <summary>
        /// Shorten the lists of a stored report.
        /// </summary>
        /// <param name="detail">Details of the report.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="detail"/> is null.</exception>
        internal static void Apply(UpgradeReportDetail detail)
        {
            ArgumentNullException.ThrowIfNull(detail);
            detail.Findings = MostSevere(detail.Findings, detail.Counts);
            detail.Employees = First(detail.Employees, "employees not listed", detail.Counts);
            detail.Mismatches = First(detail.Mismatches, "mismatches not listed", detail.Counts);
        }

        /// <summary>
        /// Shorten the findings of an upgrade check.
        /// </summary>
        /// <param name="report">Result of the check.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="report"/> is null.</exception>
        internal static void Apply(UpgradeCheckReport report)
        {
            ArgumentNullException.ThrowIfNull(report);
            report.Findings = MostSevere(report.Findings, report.Moves);
        }

        private static List<UpgradeFinding> MostSevere(List<UpgradeFinding> findings, List<UpgradeCount> counts)
        {
            if (findings.Count <= CollectionLimits.MaxRequestItems) return findings;
            return First(findings.OrderByDescending(f => f.Severity).ToList(), "findings not listed", counts);
        }

        private static List<T> First<T>(List<T> items, string name, List<UpgradeCount> counts)
        {
            int left = items.Count - CollectionLimits.MaxRequestItems;
            if (left <= 0) return items;
            UpgradeCount? same = counts.FirstOrDefault(c => c.Name == name);
            if (same == null) counts.Add(new UpgradeCount(name, left));
            else same.Count += left;
            return items.GetRange(0, CollectionLimits.MaxRequestItems);
        }
    }
}
