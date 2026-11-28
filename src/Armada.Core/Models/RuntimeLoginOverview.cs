namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Response of <c>GET /api/v1/runtime-logins/summary</c>: every runtime login in the caller's scope that matches the
    /// filters, aggregated so a client can show the Logins tab's summary strip in one small request instead of reading
    /// every login. Counts by status, harness and host; the logins that need attention, most urgent first; and the
    /// active login closest to its weekly and to its five-hour limit. Never carries a credential. Not thread safe.
    /// </summary>
    public class RuntimeLoginOverview
    {
        #region Public-Members

        /// <summary>
        /// Most logins named in <see cref="Attention"/>; <see cref="AttentionCount"/> counts them all.
        /// </summary>
        public const int MaxAttention = 25;

        /// <summary>
        /// Most hosts listed in <see cref="ByHost"/>.
        /// </summary>
        public const int MaxHosts = 100;

        /// <summary>
        /// Logins that match the filters.
        /// </summary>
        public int Total { get; set; } = 0;

        /// <summary>
        /// Those that accept new missions (not drained or disabled).
        /// </summary>
        public int Active { get; set; } = 0;

        /// <summary>
        /// Those whose status is SignedIn, active or not.
        /// </summary>
        public int SignedIn { get; set; } = 0;

        /// <summary>
        /// Count per status, in status order; statuses with no login are left out.
        /// </summary>
        [CollectionBound(16, Reason = "At most one per RuntimeLoginStatusEnum value")]
        public List<RuntimeLoginStatusCount> ByStatus { get; set; } = new List<RuntimeLoginStatusCount>();

        /// <summary>
        /// Count per harness, most logins first.
        /// </summary>
        [CollectionBound(64, Reason = "At most one per AgentRuntimeEnum value")]
        public List<RuntimeLoginRuntimeCount> ByRuntime { get; set; } = new List<RuntimeLoginRuntimeCount>();

        /// <summary>
        /// Count per host, the Admiral host first, then Harbors by name; at most <see cref="MaxHosts"/> hosts (the
        /// hosts with the most logins are kept when there are more).
        /// </summary>
        [CollectionBound(MaxHosts, Reason = "Capped by RuntimeLoginOverviewBuilder")]
        public List<RuntimeLoginHostCount> ByHost { get; set; } = new List<RuntimeLoginHostCount>();

        /// <summary>
        /// Logins that need an operator.
        /// </summary>
        public int AttentionCount { get; set; } = 0;

        /// <summary>
        /// At most <see cref="MaxAttention"/> of them, most urgent first (signed out, expired, unreachable, check failed,
        /// renewal failing, expiring soon), then by name.
        /// </summary>
        [CollectionBound(MaxAttention, Reason = "Capped by RuntimeLoginOverviewBuilder")]
        public List<RuntimeLoginAttentionItem> Attention { get; set; } = new List<RuntimeLoginAttentionItem>();

        /// <summary>
        /// The active login with the least weekly allowance left, or null when no active login reports a weekly window.
        /// </summary>
        public RuntimeLoginClosestToLimit? ClosestWeekly { get; set; } = null;

        /// <summary>
        /// The active login with the least five-hour allowance left, or null when no active login reports a five-hour
        /// window.
        /// </summary>
        public RuntimeLoginClosestToLimit? ClosestFiveHour { get; set; } = null;

        /// <summary>
        /// Days before expiry that count as expiring (<c>RuntimeLogins.ExpiryWarningDays</c>).
        /// </summary>
        public int ExpiryWarningDays { get; set; } = 7;

        /// <summary>
        /// When the summary was computed (UTC).
        /// </summary>
        public DateTime ComputedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Milliseconds the server spent computing it.
        /// </summary>
        public double TotalMs { get; set; } = 0;

        #endregion
    }
}
