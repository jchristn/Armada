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
        /// Agent-to-agent hands in one causal chain, counted from its root.
        /// </summary>
        HopLimit,

        /// <summary>
        /// Consults in progress within one run, with no employee asked twice.
        /// </summary>
        ConsultStack,

        /// <summary>
        /// Minutes one consult may take.
        /// </summary>
        ConsultTime,

        /// <summary>
        /// Parallel assignments from one act of assign_work. An act that names more is refused.
        /// </summary>
        FanOutWidth,

        /// <summary>
        /// The same question raised again by the same run while the first is open.
        /// </summary>
        RepeatEscalation,

        /// <summary>
        /// Judge and rework rounds on one piece of work (JudgeReworkRounds).
        /// </summary>
        ReviewRounds,

        /// <summary>
        /// Review rounds in a row whose findings and diff are the same.
        /// </summary>
        NoProgress,

        /// <summary>
        /// Exchanges between one pair of employees on one subject with no new state.
        /// </summary>
        PingPong,

        /// <summary>
        /// Messages in one thread.
        /// </summary>
        ThreadSize,

        /// <summary>
        /// Messages and consults sent by one employee in a minute.
        /// </summary>
        SendRate,

        /// <summary>
        /// Wakes of one employee in an hour, over all its standing orders and triggers.
        /// </summary>
        WakeRate,

        /// <summary>
        /// Minutes an agent manager may take to answer an escalation.
        /// </summary>
        EscalationServiceTime,

        /// <summary>
        /// The same issue raised again after it was answered.
        /// </summary>
        ReEscalation,

        /// <summary>
        /// A2A tasks from one peer: in an hour, at once and in a day.
        /// </summary>
        InboundPeerRate,

        /// <summary>
        /// Posts in one chat channel in an hour.
        /// </summary>
        ChatPostRate,

        /// <summary>
        /// Posts of employees in one chat thread without a message of a person between them.
        /// </summary>
        ChatReplies,

        /// <summary>
        /// Tokens, cost or allowance of a scope. There is none until a person sets one (AG-7.16).
        /// </summary>
        Budget
    }
}
