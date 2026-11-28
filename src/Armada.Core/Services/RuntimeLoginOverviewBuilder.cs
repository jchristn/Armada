namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Aggregates a runtime login population into the summary route's <see cref="RuntimeLoginOverview"/> (UX2-21): the
    /// same answers the Logins tab's summary strip computed in the browser from every row. Not thread safe; build one
    /// per request.
    /// </summary>
    public class RuntimeLoginOverviewBuilder
    {
        #region Public-Members

        /// <summary>
        /// How account emails are shown. Default <see cref="RuntimeLoginIdentityDisplayEnum.Full"/>.
        /// </summary>
        public RuntimeLoginIdentityDisplayEnum IdentityDisplay { get; set; } = RuntimeLoginIdentityDisplayEnum.Full;

        /// <summary>
        /// Days before expiry that count as expiring. Default 7, minimum 0.
        /// </summary>
        public int ExpiryWarningDays
        {
            get => _ExpiryWarningDays;
            set => _ExpiryWarningDays = Math.Max(0, value);
        }

        #endregion

        #region Private-Members

        private int _ExpiryWarningDays = 7;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Why a login needs an operator, or null when it does not: its status first (signed out, expired, unreachable,
        /// check failed), then a renewal that failed at least twice in a row, then an expiry within the warning window.
        /// </summary>
        /// <param name="login">Login.</param>
        /// <param name="nowUtc">Current time.</param>
        /// <param name="expiryWarningDays">Days before expiry that count as expiring.</param>
        /// <returns>The reason, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="login"/> is null.</exception>
        public static RuntimeLoginAttentionEnum? AttentionOf(RuntimeLogin login, DateTime nowUtc, int expiryWarningDays)
        {
            ArgumentNullException.ThrowIfNull(login);
            switch (login.Status)
            {
                case RuntimeLoginStatusEnum.SignedOut: return RuntimeLoginAttentionEnum.SignedOut;
                case RuntimeLoginStatusEnum.Expired: return RuntimeLoginAttentionEnum.Expired;
                case RuntimeLoginStatusEnum.Unreachable: return RuntimeLoginAttentionEnum.Unreachable;
                case RuntimeLoginStatusEnum.Error: return RuntimeLoginAttentionEnum.Error;
            }
            if (login.RenewalFailureStreak >= 2) return RuntimeLoginAttentionEnum.RenewalFailing;
            if (login.LoginExpiresUtc.HasValue && login.LoginExpiresUtc.Value <= nowUtc.AddDays(Math.Max(0, expiryWarningDays)))
                return RuntimeLoginAttentionEnum.Expiring;
            return null;
        }

        /// <summary>
        /// Build the summary.
        /// </summary>
        /// <param name="logins">Logins in scope, with <see cref="RuntimeLogin.Usage"/> attached (a login without it never
        /// counts as closest to a limit). Account emails are the stored ones; the identity display rule is applied here.</param>
        /// <param name="hostNames">Host label per Harbor id (the Admiral host is "Admiral"), or null for the Harbor id.</param>
        /// <param name="nowUtc">Current time.</param>
        /// <returns>The summary.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="logins"/> is null.</exception>
        public RuntimeLoginOverview Build(IEnumerable<RuntimeLogin> logins, IReadOnlyDictionary<string, string>? hostNames, DateTime nowUtc)
        {
            ArgumentNullException.ThrowIfNull(logins);
            List<RuntimeLogin> rows = logins
                .Where(l => l != null)
                .OrderBy(l => l.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(l => l.Id, StringComparer.Ordinal)
                .ToList();

            RuntimeLoginOverview overview = new RuntimeLoginOverview
            {
                Total = rows.Count,
                Active = rows.Count(l => l.Active),
                SignedIn = rows.Count(l => l.Status == RuntimeLoginStatusEnum.SignedIn),
                ExpiryWarningDays = _ExpiryWarningDays,
                ComputedUtc = nowUtc
            };

            foreach (RuntimeLoginStatusEnum status in Enum.GetValues<RuntimeLoginStatusEnum>())
            {
                int count = rows.Count(l => l.Status == status);
                if (count > 0) overview.ByStatus.Add(new RuntimeLoginStatusCount { Status = status, Count = count });
            }

            overview.ByRuntime = rows
                .GroupBy(l => l.Runtime)
                .Select(g => new RuntimeLoginRuntimeCount { Runtime = g.Key, Count = g.Count(), SignedIn = g.Count(l => l.Status == RuntimeLoginStatusEnum.SignedIn) })
                .OrderByDescending(c => c.Count)
                .ThenBy(c => c.Runtime.ToString(), StringComparer.Ordinal)
                .ToList();

            overview.ByHost = rows
                .GroupBy(l => l.HarborId ?? String.Empty, StringComparer.Ordinal)
                .Select(g => new RuntimeLoginHostCount
                {
                    HarborId = g.Key.Length == 0 ? null : g.Key,
                    HostName = HostName(g.Key, hostNames),
                    Count = g.Count(),
                    SignedIn = g.Count(l => l.Status == RuntimeLoginStatusEnum.SignedIn)
                })
                .OrderBy(c => c.HarborId == null ? 0 : 1)
                .ThenByDescending(c => c.Count)
                .ThenBy(c => c.HarborId, StringComparer.Ordinal)
                .Take(RuntimeLoginOverview.MaxHosts)
                .OrderBy(c => c.HarborId == null ? 0 : 1)
                .ThenBy(c => c.HostName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(c => c.HarborId, StringComparer.Ordinal)
                .ToList();

            List<RuntimeLoginAttentionItem> attention = new List<RuntimeLoginAttentionItem>();
            foreach (RuntimeLogin login in rows)
            {
                RuntimeLoginAttentionEnum? reason = AttentionOf(login, nowUtc, _ExpiryWarningDays);
                if (reason.HasValue) attention.Add(new RuntimeLoginAttentionItem { Login = SummaryOf(login, hostNames), Reason = reason.Value, LoginExpiresUtc = login.LoginExpiresUtc });
            }
            overview.AttentionCount = attention.Count;
            // A stable sort: the same reason keeps name order.
            overview.Attention = attention.OrderBy(a => (int)a.Reason).Take(RuntimeLoginOverview.MaxAttention).ToList();

            overview.ClosestWeekly = Closest(rows, hostNames, u => u.WeeklyUsedPercent, u => u.WeeklyResetsUtc);
            overview.ClosestFiveHour = Closest(rows, hostNames, u => u.FiveHourUsedPercent, u => u.FiveHourResetsUtc);
            return overview;
        }

        #endregion

        #region Private-Methods

        private RuntimeLoginClosestToLimit? Closest(List<RuntimeLogin> rows, IReadOnlyDictionary<string, string>? hostNames, Func<RuntimeLoginUsageSummary, double?> used, Func<RuntimeLoginUsageSummary, DateTime?> resets)
        {
            RuntimeLogin? best = null;
            double bestLeft = 0;
            foreach (RuntimeLogin login in rows)
            {
                if (!login.Active) continue;
                RuntimeLoginUsageSummary? usage = login.Usage;
                if (usage == null || usage.Status == null || usage.SnapshotCount == 0) continue;
                double? percent = used(usage);
                if (!percent.HasValue) continue;
                double left = Math.Max(0, Math.Min(100, 100 - percent.Value));
                if (best == null || left < bestLeft)
                {
                    best = login;
                    bestLeft = left;
                }
            }
            if (best == null) return null;
            return new RuntimeLoginClosestToLimit { Login = SummaryOf(best, hostNames), LeftPercent = bestLeft, ResetsUtc = resets(best.Usage!) };
        }

        private RuntimeLoginSummary SummaryOf(RuntimeLogin login, IReadOnlyDictionary<string, string>? hostNames)
        {
            return RuntimeLoginSummary.From(login, IdentityDisplay, HostName(login.HarborId ?? String.Empty, hostNames));
        }

        private static string HostName(string harborId, IReadOnlyDictionary<string, string>? hostNames)
        {
            if (harborId.Length == 0) return "Admiral";
            if (hostNames != null && hostNames.TryGetValue(harborId, out string? name) && !String.IsNullOrWhiteSpace(name)) return name;
            return harborId;
        }

        #endregion
    }
}
