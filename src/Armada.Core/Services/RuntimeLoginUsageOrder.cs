namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// Orders runtime logins by how much of their binding plan window is used (UX1-23), for the <c>Usage</c> sort key
    /// of the runtime login list. Stateless and thread safe.
    /// </summary>
    public static class RuntimeLoginUsageOrder
    {
        /// <summary>
        /// Percent used of the binding window: the higher of the five-hour and weekly used percent, or 100 minus the
        /// remaining percent when only that is known. Null when the summary has no usable observation.
        /// </summary>
        /// <param name="usage">Usage summary, or null.</param>
        /// <returns>0 to 100, or null.</returns>
        public static double? BindingUsedPercent(RuntimeLoginUsageSummary? usage)
        {
            if (usage == null) return null;
            if (usage.FiveHourUsedPercent.HasValue || usage.WeeklyUsedPercent.HasValue)
                return Math.Max(usage.FiveHourUsedPercent ?? 0, usage.WeeklyUsedPercent ?? 0);
            if (usage.RemainingPercent.HasValue) return 100 - usage.RemainingPercent.Value;
            return null;
        }

        /// <summary>
        /// Order logins by <see cref="BindingUsedPercent"/>. Logins with no usable observation come last in both
        /// directions; the login id breaks ties in the same direction, so the order is total and pages never overlap.
        /// </summary>
        /// <param name="logins">Logins with <see cref="RuntimeLogin.Usage"/> attached.</param>
        /// <param name="descending">True for the most used first, false for the least used first.</param>
        /// <returns>A new ordered list.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="logins"/> is null.</exception>
        public static List<RuntimeLogin> Sort(IEnumerable<RuntimeLogin> logins, bool descending)
        {
            ArgumentNullException.ThrowIfNull(logins);
            List<RuntimeLogin> rows = logins.Where(l => l != null).ToList();
            IOrderedEnumerable<RuntimeLogin> ordered = rows.OrderBy(l => BindingUsedPercent(l.Usage).HasValue ? 0 : 1);
            ordered = descending
                ? ordered.ThenByDescending(l => BindingUsedPercent(l.Usage) ?? 0).ThenByDescending(l => l.Id, StringComparer.Ordinal)
                : ordered.ThenBy(l => BindingUsedPercent(l.Usage) ?? 0).ThenBy(l => l.Id, StringComparer.Ordinal);
            return ordered.ToList();
        }
    }
}
