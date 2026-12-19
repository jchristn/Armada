namespace Armada.Core.Services
{
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What every guard counts and does. A guard exists when it has a row here. Its limits are the <see cref="GuardSettingCatalog"/>
    /// entries that Settings names, and <see cref="GuardPolicy"/> says which are in force.
    /// </summary>
    public static class GuardDecisionTable
    {
        /// <summary>
        /// The rows.
        /// </summary>
        public static IReadOnlyList<GuardRule> Rows { get; } = new List<GuardRule>
        {
            new GuardRule(GuardEnum.LineageWork, "turns and missions under one root", GuardActionEnum.FreezeLineage) { Settings = new[] { "lineageWork" }, Advice = "A person extends the lineage, or closes it and cancels its work." },
            new GuardRule(GuardEnum.LineageAge, "days since the root was opened", GuardActionEnum.FreezeLineage) { TripsAtLimit = true, Settings = new[] { "lineageAge", "objectiveAge" }, Advice = "A person extends the lineage, or closes it." },
            new GuardRule(GuardEnum.RootsOpened, "lineages the organization opened by itself today", GuardActionEnum.Refuse) { Settings = new[] { "rootsOpened" }, Advice = "Wait until the day ends (UTC), or join work that is open." },
            new GuardRule(GuardEnum.RunsPerDay, "turns and missions in the organization today", GuardActionEnum.FreezeOrganization) { Settings = new[] { "runsPerDay" }, Advice = "A person releases the organization, or it stays held." },
            new GuardRule(GuardEnum.DelegationDepth, "assignments nested inside assignments", GuardActionEnum.Refuse) { Escalates = true, Settings = new[] { "delegationDepth" }, Advice = "Do the work yourself, or tell the employee that assigned it to you." },
            new GuardRule(GuardEnum.RetuneInterval, "self-initiated retunes of one employee in the interval", GuardActionEnum.Refuse) { Settings = new[] { "retuneInterval", "retuneEvidence" }, Advice = "Wait for the interval and for more finished missions, or ask a person." },
            new GuardRule(GuardEnum.RetuneOscillation, "a retune back to an earlier definition", GuardActionEnum.RequestApproval) { TripsAtLimit = true, Settings = new[] { "retuneOscillation" }, Advice = "Ask a person to make the change." },
            new GuardRule(GuardEnum.ShadowReplays, "missions replayed in one shadow run", GuardActionEnum.Refuse) { Settings = new[] { "shadowReplays" }, Advice = "Ask for fewer replays." },
            new GuardRule(GuardEnum.TreeDepth, "levels below the root executive", GuardActionEnum.Refuse) { Settings = new[] { "treeDepth" }, Advice = "Hire or move under a manager higher up." },
            new GuardRule(GuardEnum.Span, "direct reports of one manager", GuardActionEnum.Refuse) { Settings = new[] { "span" }, Advice = "Choose another manager." },
            new GuardRule(GuardEnum.Headcount, "employees in the organization", GuardActionEnum.RequestApproval) { Settings = new[] { "headcount" }, Advice = "A person decides on the hire." },
            new GuardRule(GuardEnum.HireRate, "hires by one manager today", GuardActionEnum.RequestApproval) { Settings = new[] { "hireRate" }, Advice = "A person decides on the hire, or wait until tomorrow (UTC)." },
            new GuardRule(GuardEnum.HopLimit, "hands from agent to agent in one causal chain, counted from its root", GuardActionEnum.Refuse) { Escalates = true, Settings = new[] { "hopLimit" }, Advice = "Finish the work here, or report to whoever asked for it." },
            new GuardRule(GuardEnum.ConsultStack, "consults in progress within one run", GuardActionEnum.Refuse) { Settings = new[] { "consultStack" }, Advice = "Answer with what you know, or wait for the consult that is open." },
            new GuardRule(GuardEnum.ConsultTime, "minutes one consult has taken", GuardActionEnum.Stop) { TripsAtLimit = true, Settings = new[] { "consultTime" }, Advice = "Go on without the answer, or ask again with a smaller question." },
            new GuardRule(GuardEnum.FanOutWidth, "parallel assignments from one act", GuardActionEnum.Refuse) { Settings = new[] { "fanOutWidth" }, Advice = "Assign fewer at once, and the rest in a later act." },
            new GuardRule(GuardEnum.RepeatEscalation, "times one run raised the same question while it is open", GuardActionEnum.ReturnOpen) { Settings = new[] { "repeatEscalation" }, Advice = "Wait for the answer to the escalation that is open." },
            new GuardRule(GuardEnum.ReviewRounds, "review and rework rounds on one piece of work", GuardActionEnum.Escalate) { Escalates = true, Settings = new[] { "judgeReworkRounds" }, Advice = "The two sides' manager decides it as a dispute." },
            new GuardRule(GuardEnum.NoProgress, "review rounds in a row with the same findings and the same diff", GuardActionEnum.Escalate) { Escalates = true, TripsAtLimit = true, Settings = new[] { "noProgress" }, Advice = "The rounds stopped. The manager decides what changes before another one." },
            new GuardRule(GuardEnum.PingPong, "exchanges between two employees on one subject with no new state", GuardActionEnum.FreezeThread) { Escalates = true, TripsAtLimit = true, Settings = new[] { "pingPong" }, Advice = "Change something first: settle a finding, commit work, or accept an answer." },
            new GuardRule(GuardEnum.ThreadSize, "messages in one thread", GuardActionEnum.CloseThread) { Escalates = true, Settings = new[] { "threadSize" }, Advice = "Open a new thread about what is left, or decide it." },
            new GuardRule(GuardEnum.SendRate, "messages and consults sent by one employee in a minute", GuardActionEnum.Refuse) { Settings = new[] { "sendRate" }, Advice = "Wait a minute, and put more in one message." },
            new GuardRule(GuardEnum.WakeRate, "wakes of one employee in an hour, over all its standing orders and triggers", GuardActionEnum.Skip) { Settings = new[] { "wakeRate" }, Advice = "The next wake runs when the hour allows it. Ask for a longer interval." },
            new GuardRule(GuardEnum.EscalationServiceTime, "minutes a manager has held an escalation", GuardActionEnum.Escalate) { TripsAtLimit = true, Settings = new[] { "escalationServiceTime" }, Advice = "The next manager up has it now." },
            new GuardRule(GuardEnum.ReEscalation, "times one issue was raised again after an answer", GuardActionEnum.Escalate) { TripsAtLimit = true, Settings = new[] { "reEscalation" }, Advice = "It skips a level this time." },
            new GuardRule(GuardEnum.InboundPeerRate, "A2A tasks from one peer", GuardActionEnum.Refuse) { Settings = new[] { "inboundPeerRate", "inboundPeerConcurrent", "inboundPeerDaily" }, Advice = "Send fewer tasks, or ask the owner of this Admiral for a higher rate." },
            new GuardRule(GuardEnum.ChatPostRate, "posts in one chat channel in the last hour", GuardActionEnum.Skip) { Settings = new[] { "chatPostRate" }, Advice = "The posts wait until the hour allows them. Show summaries in the channel, or link less to it." },
            new GuardRule(GuardEnum.ChatReplies, "posts of employees in one chat thread without a message of a person between them", GuardActionEnum.Skip) { Settings = new[] { "chatReplies" }, Advice = "Armada keeps the text. Write in the thread to let the employees post there again." },
            new GuardRule(GuardEnum.Budget, "tokens, cost or allowance of a scope", GuardActionEnum.FreezeScope) { Advice = "A person raises the budget or releases the scope." }
        };

        /// <summary>
        /// The row of a guard.
        /// </summary>
        /// <param name="guard">The guard.</param>
        /// <returns>The row.</returns>
        public static GuardRule For(GuardEnum guard)
        {
            return Rows.Single(r => r.Guard == guard);
        }
    }
}
