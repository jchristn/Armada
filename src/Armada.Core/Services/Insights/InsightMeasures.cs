namespace Armada.Core.Services.Insights
{
    /// <summary>
    /// Names of the measures that the daily rollups keep.
    /// </summary>
    internal static class InsightMeasures
    {
        // An employee that was not retired on the day. The breakdown is Executive, Manager, Contributor or Remote.
        internal const string Present = "employee.present";

        // Written once per tenant and day, so that a day with no work differs from a day that was never rolled up.
        internal const string DayRolled = "day.rolled";

        internal const string MissionsFinished = "missions.finished";
        internal const string MissionsVerified = "missions.verified";
        internal const string ReworkItems = "rework.items";
        internal const string ReworkRounds = "rework.rounds";
        internal const string Landed = "changes.landed";
        internal const string Releases = "releases.finished";
        internal const string Dependents = "dependents.found";
        internal const string Objectives = "objectives.completed";
        internal const string FindingsRaised = "findings.raised";
        internal const string FindingsReceived = "findings.received";

        internal const string FindingsUpheld = "findings.received.upheld";
        internal const string FindingsDisputed = "findings.disputed";
        internal const string DefectsSeeded = "reviews.seeded";
        internal const string DefectsDetected = "reviews.detected";
        internal const string Escalations = "escalations.filed";
        internal const string GuardTrips = "guards.tripped";
        internal const string LineagesFrozen = "guards.lineages_frozen";
        internal const string GuardReleases = "guards.released";
        internal const string Wakes = "wakes.ended";
        internal const string SlicesPlanned = "slices.planned";
        internal const string SlicesLowerTier = "slices.lower_tier";
        internal const string Tokens = "tokens.used";
        internal const string TokensUnpriced = "tokens.unpriced";
        internal const string CostMicros = "cost.micros";
        internal const string SeatMs = "seats.ms";
        internal const string WaitMs = "capacity.wait_ms";
        internal const string Attention = "attention.acts";
        internal const string HarnessApprovals = "attention.harness";
        internal const string Consults = "consults.asked";
        internal const string Messages = "messages.sent";
        internal const string RemoteTasks = "a2a.tasks";
        internal const string Retunes = "retunes.applied";
        internal const string Trials = "trials.finished";
        internal const string PublishIntents = "publishing.intents";
        internal const string OutwardPosts = "publishing.posts";
        internal const string LineagesClosed = "lineages.closed";
    }
}
