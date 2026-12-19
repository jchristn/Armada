namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The events a notification endpoint can subscribe to (AG-5.11). The five conditions the 1.x escalation rules watched are
    /// here: a stalled captain, a failed mission, exhausted recovery, an overdue mission and an exhausted pool.
    /// </summary>
    public static class NotificationEventCatalog
    {
        #region Public-Members

        /// <summary>A proposal waits for a person.</summary>
        public const string ProposalWaiting = "proposal.waiting";

        /// <summary>An employee raised an escalation to its manager.</summary>
        public const string EscalationRaised = "escalation.raised";

        /// <summary>An escalation reached a person.</summary>
        public const string EscalationToPerson = "escalation.to_person";

        /// <summary>A freeze was placed.</summary>
        public const string FreezePlaced = "freeze.placed";

        /// <summary>A guard tripped.</summary>
        public const string GuardTripped = "guard.tripped";

        /// <summary>A wake ended needing a person.</summary>
        public const string WakeAttention = "wake.attention";

        /// <summary>A report said Unhealthy.</summary>
        public const string ReportUnhealthy = "report.unhealthy";

        /// <summary>A brief was filed.</summary>
        public const string BriefFiled = "brief.filed";

        /// <summary>The weekly digest of Insights.</summary>
        public const string InsightsDigest = "insights.digest";

        /// <summary>A hire was applied.</summary>
        public const string HireApplied = "hire.applied";

        /// <summary>A retune was applied.</summary>
        public const string RetuneApplied = "retune.applied";

        /// <summary>A trial was rolled back.</summary>
        public const string TrialRolledBack = "trial.rolled_back";

        /// <summary>A release was published.</summary>
        public const string ReleasePublished = "release.published";

        /// <summary>A key is near its expiry.</summary>
        public const string KeyNearExpiry = "key.near_expiry";

        /// <summary>An employee's run failed.</summary>
        public const string RunFailed = "run.failed";

        /// <summary>A captain stalled.</summary>
        public const string CaptainStalled = "captain.stalled";

        /// <summary>A mission failed.</summary>
        public const string MissionFailed = "mission.failed";

        /// <summary>Recovery of a mission was exhausted.</summary>
        public const string RecoveryExhausted = "recovery.exhausted";

        /// <summary>A mission ran past its time.</summary>
        public const string MissionOverdue = "mission.overdue";

        /// <summary>Work waits and no captain is free.</summary>
        public const string PoolExhausted = "pool.exhausted";

        /// <summary>A test a person sent.</summary>
        public const string Test = "test";

        /// <summary>
        /// Subscribes an endpoint to every event.
        /// </summary>
        public const string All = "*";

        /// <summary>
        /// The events, in the order they are listed.
        /// </summary>
        public static IReadOnlyList<NotificationEventDefinition> Events { get; } = new List<NotificationEventDefinition>
        {
            Define(ProposalWaiting, NotificationEventSeverityEnum.Warning, "A proposal waits for a person's answer."),
            Define(EscalationRaised, NotificationEventSeverityEnum.Warning, "An employee filed an escalation in its manager's inbox."),
            Define(EscalationToPerson, NotificationEventSeverityEnum.Critical, "An escalation reached a person: nobody above could settle it."),
            Define(FreezePlaced, NotificationEventSeverityEnum.Critical, "A person, a manager or a guard placed a freeze."),
            Define(GuardTripped, NotificationEventSeverityEnum.Warning, "A guard stopped work: a loop, a depth, a rate or a budget."),
            Define(WakeAttention, NotificationEventSeverityEnum.Warning, "A standing order's wake ended in Attention or Escalated."),
            Define(ReportUnhealthy, NotificationEventSeverityEnum.Warning, "An employee filed a report whose health is Unhealthy."),
            Define(BriefFiled, NotificationEventSeverityEnum.Info, "A root executive filed a brief for its owner."),
            Define(InsightsDigest, NotificationEventSeverityEnum.Info, "The weekly digest of Insights: what the week took from people, and where the allowance went."),
            Define(HireApplied, NotificationEventSeverityEnum.Info, "A hire was applied."),
            Define(RetuneApplied, NotificationEventSeverityEnum.Info, "A retune of an employee was applied."),
            Define(TrialRolledBack, NotificationEventSeverityEnum.Warning, "A retune's trial did worse and was rolled back."),
            Define(ReleasePublished, NotificationEventSeverityEnum.Info, "A release was published."),
            Define(KeyNearExpiry, NotificationEventSeverityEnum.Warning, "A key or a credential is near its expiry."),
            Define(RunFailed, NotificationEventSeverityEnum.Warning, "An employee's run (a turn) failed."),
            Define(CaptainStalled, NotificationEventSeverityEnum.Warning, "A captain stopped sending heartbeats while it held work."),
            Define(MissionFailed, NotificationEventSeverityEnum.Warning, "A mission failed."),
            Define(RecoveryExhausted, NotificationEventSeverityEnum.Critical, "Armada gave up recovering a mission and opened an incident."),
            Define(MissionOverdue, NotificationEventSeverityEnum.Warning, "A mission has run longer than notificationEndpoints.missionOverdueMinutes."),
            Define(PoolExhausted, NotificationEventSeverityEnum.Critical, "Missions wait and no captain is free to take them.")
        }.AsReadOnly();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Find an event.
        /// </summary>
        /// <param name="name">Event name.</param>
        /// <returns>The event, or null.</returns>
        public static NotificationEventDefinition? Find(string? name)
        {
            return Events.FirstOrDefault(e => String.Equals(e.Name, name, StringComparison.Ordinal));
        }

        /// <summary>
        /// Whether an endpoint may subscribe to a name: an event of the catalog or "*".
        /// </summary>
        /// <param name="name">Name.</param>
        /// <returns>True when it may.</returns>
        public static bool IsSubscribable(string? name)
        {
            return name == All || Find(name) != null;
        }

        #endregion

        #region Private-Methods

        private static NotificationEventDefinition Define(string name, NotificationEventSeverityEnum severity, string description)
        {
            return new NotificationEventDefinition { Name = name, Severity = severity, Description = description };
        }

        #endregion
    }
}
