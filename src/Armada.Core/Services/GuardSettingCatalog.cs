namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// The limits of the guards by name, and how to read and write one in <see cref="GuardSettings"/>. A guard names its limits
    /// in its row of <see cref="GuardDecisionTable"/>.
    /// </summary>
    public static class GuardSettingCatalog
    {
        /// <summary>
        /// Name of the review rounds limit, which is a server setting of its own and not one under guards.
        /// </summary>
        public const string ReviewRounds = "judgeReworkRounds";

        /// <summary>
        /// The limits.
        /// </summary>
        public static IReadOnlyList<GuardSetting> All { get; } = new List<GuardSetting>
        {
            Of("lineageWork", GuardEnum.LineageWork, "turns and missions"),
            Of("lineageAge", GuardEnum.LineageAge, "days"),
            Of("objectiveAge", GuardEnum.LineageAge, "days, for an objective", "lineageAge"),
            Of("rootsOpened", GuardEnum.RootsOpened, "a day"),
            Of("runsPerDay", GuardEnum.RunsPerDay, "a day"),
            Of("delegationDepth", GuardEnum.DelegationDepth, "deep"),
            new GuardSetting { Name = "retuneInterval", Guard = GuardEnum.RetuneInterval, Unit = "hours", HigherIsStricter = true },
            new GuardSetting { Name = "retuneEvidence", Guard = GuardEnum.RetuneInterval, Unit = "finished missions", HigherIsStricter = true, OnWith = "retuneInterval" },
            Of("retuneOscillation", GuardEnum.RetuneOscillation, "match"),
            Of("shadowReplays", GuardEnum.ShadowReplays, "missions"),
            Of("treeDepth", GuardEnum.TreeDepth, "levels"),
            Of("span", GuardEnum.Span, "direct reports"),
            Of("headcount", GuardEnum.Headcount, "employees"),
            Of("hireRate", GuardEnum.HireRate, "a day"),
            Of("hopLimit", GuardEnum.HopLimit, "hops"),
            Of("consultStack", GuardEnum.ConsultStack, "at once"),
            Of("consultTime", GuardEnum.ConsultTime, "minutes"),
            Of("fanOutWidth", GuardEnum.FanOutWidth, "at once"),
            Of("repeatEscalation", GuardEnum.RepeatEscalation, "per question"),
            Of(ReviewRounds, GuardEnum.ReviewRounds, "rounds"),
            Of("noProgress", GuardEnum.NoProgress, "rounds"),
            Of("pingPong", GuardEnum.PingPong, "exchanges"),
            Of("threadSize", GuardEnum.ThreadSize, "messages"),
            Of("sendRate", GuardEnum.SendRate, "a minute"),
            Of("wakeRate", GuardEnum.WakeRate, "an hour"),
            Of("escalationServiceTime", GuardEnum.EscalationServiceTime, "minutes"),
            Of("reEscalation", GuardEnum.ReEscalation, "times"),
            Of("inboundPeerRate", GuardEnum.InboundPeerRate, "an hour"),
            Of("inboundPeerConcurrent", GuardEnum.InboundPeerRate, "at once", "inboundPeerRate"),
            Of("inboundPeerDaily", GuardEnum.InboundPeerRate, "a day", "inboundPeerRate"),
            Of("chatPostRate", GuardEnum.ChatPostRate, "an hour"),
            Of("chatReplies", GuardEnum.ChatReplies, "posts")
        };

        /// <summary>
        /// Find a limit.
        /// </summary>
        /// <param name="name">Name, ignoring case.</param>
        /// <returns>The limit, or null.</returns>
        public static GuardSetting? Find(string? name)
        {
            return All.FirstOrDefault(s => String.Equals(s.Name, name?.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Read a limit.
        /// </summary>
        /// <param name="guards">Settings.</param>
        /// <param name="name">Name.</param>
        /// <returns>The limit.</returns>
        /// <exception cref="ArgumentNullException">guards is null.</exception>
        /// <exception cref="KeyNotFoundException">No limit has the name.</exception>
        public static GuardLimitSettings Read(GuardSettings guards, string name)
        {
            ArgumentNullException.ThrowIfNull(guards);
            switch (name)
            {
                case "lineageWork": return guards.LineageWork;
                case "lineageAge": return guards.LineageAge;
                case "objectiveAge": return guards.ObjectiveAge;
                case "rootsOpened": return guards.RootsOpened;
                case "runsPerDay": return guards.RunsPerDay;
                case "delegationDepth": return guards.DelegationDepth;
                case "retuneInterval": return guards.RetuneInterval;
                case "retuneEvidence": return guards.RetuneEvidence;
                case "retuneOscillation": return guards.RetuneOscillation;
                case "shadowReplays": return guards.ShadowReplays;
                case "treeDepth": return guards.TreeDepth;
                case "span": return guards.Span;
                case "headcount": return guards.Headcount;
                case "hireRate": return guards.HireRate;
                case "hopLimit": return guards.HopLimit;
                case "consultStack": return guards.ConsultStack;
                case "consultTime": return guards.ConsultTime;
                case "fanOutWidth": return guards.FanOutWidth;
                case "repeatEscalation": return guards.RepeatEscalation;
                case ReviewRounds: return guards.ReviewRounds;
                case "noProgress": return guards.NoProgress;
                case "pingPong": return guards.PingPong;
                case "threadSize": return guards.ThreadSize;
                case "sendRate": return guards.SendRate;
                case "wakeRate": return guards.WakeRate;
                case "escalationServiceTime": return guards.EscalationServiceTime;
                case "reEscalation": return guards.ReEscalation;
                case "inboundPeerRate": return guards.InboundPeerRate;
                case "chatPostRate": return guards.ChatPostRate;
                case "chatReplies": return guards.ChatReplies;
                case "inboundPeerConcurrent": return guards.InboundPeerConcurrent;
                case "inboundPeerDaily": return guards.InboundPeerDaily;
                default: throw new KeyNotFoundException("No guard limit is named " + name + ".");
            }
        }

        private static GuardSetting Of(string name, GuardEnum guard, string unit, string? onWith = null)
        {
            return new GuardSetting { Name = name, Guard = guard, Unit = unit, OnWith = onWith };
        }
    }
}
