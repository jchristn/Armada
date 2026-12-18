namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The guards. The name is what a refusal carries in its guard field.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum GuardEnum
    {
        /// <summary>
        /// Turns and missions under one root.
        /// </summary>
        LineageWork,

        /// <summary>
        /// Days a lineage stays open.
        /// </summary>
        LineageAge,

        /// <summary>
        /// Lineages that an organization opens by itself in a day.
        /// </summary>
        RootsOpened,

        /// <summary>
        /// Turns and missions of an organization in a day.
        /// </summary>
        RunsPerDay,

        /// <summary>
        /// Assignments nested inside assignments.
        /// </summary>
        DelegationDepth,

        /// <summary>
        /// Self-initiated retunes of one employee: one per interval, and only after enough finished missions.
        /// </summary>
        RetuneInterval,

        /// <summary>
        /// A retune whose definition matches an earlier revision of the same employee.
        /// </summary>
        RetuneOscillation,

        /// <summary>
        /// Missions replayed in one shadow run, charged to the lineage that asked for it.
        /// </summary>
        ShadowReplays,

        /// <summary>
        /// Levels below a root executive. A hire or a move that goes deeper is refused.
        /// </summary>
        TreeDepth,

        /// <summary>
        /// Direct reports of one manager. A hire or a move that adds one more is refused.
        /// </summary>
        Span,

        /// <summary>
        /// Employees in one organization. A hire past it becomes a hire request.
        /// </summary>
        Headcount,

        /// <summary>
        /// Hires by one manager in a day (UTC). A hire past it becomes a hire request.
        /// </summary>
        HireRate,

        /// <summary>
        /// Hops a message or a consult is from the root of its lineage.
        /// </summary>
        HopLimit,

        /// <summary>
        /// Consults nested inside consults, with no employee in the chain twice.
        /// </summary>
        ConsultStack,

        /// <summary>
        /// Minutes a consult may take.
        /// </summary>
        ConsultTime,

        /// <summary>
        /// Messages in one thread.
        /// </summary>
        ThreadSize,

        /// <summary>
        /// Messages and consults one employee sends in a minute.
        /// </summary>
        SendRate
    }
}
