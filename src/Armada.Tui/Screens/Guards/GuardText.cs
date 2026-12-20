namespace Armada.Tui.Screens.Guards
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Services;

    /// <summary>
    /// The guards in everyday words, the same as the dashboard's: what each limits, what it does, and one sentence about a
    /// trip for somebody who has never read the guard table. Thread-safe (stateless).
    /// </summary>
    public static class GuardText
    {
        #region Public-Methods

        /// <summary>
        /// The short name of a guard.
        /// </summary>
        /// <param name="guard">Guard.</param>
        /// <returns>English text for the catalog.</returns>
        public static string Name(GuardEnum guard)
        {
            switch (guard)
            {
                case GuardEnum.HopLimit: return "Hands from agent to agent";
                case GuardEnum.LineageWork: return "Work from one request";
                case GuardEnum.LineageAge: return "Age of one piece of work";
                case GuardEnum.RootsOpened: return "New work an organization starts";
                case GuardEnum.RunsPerDay: return "Runs in one day";
                case GuardEnum.DelegationDepth: return "Assignments inside assignments";
                case GuardEnum.FanOutWidth: return "Assignments at once";
                case GuardEnum.ConsultStack: return "Questions inside questions";
                case GuardEnum.ConsultTime: return "Time for one question";
                case GuardEnum.RepeatEscalation: return "The same question again";
                case GuardEnum.ReviewRounds: return "Review rounds";
                case GuardEnum.NoProgress: return "Reviews with nothing new";
                case GuardEnum.PingPong: return "Back and forth with nothing new";
                case GuardEnum.ThreadSize: return "Messages in one thread";
                case GuardEnum.SendRate: return "Messages from one employee";
                case GuardEnum.WakeRate: return "Wakes of one employee";
                case GuardEnum.EscalationServiceTime: return "Time a manager has to answer";
                case GuardEnum.ReEscalation: return "A question that comes back";
                case GuardEnum.InboundPeerRate: return "Tasks from another organization";
                case GuardEnum.ChatPostRate: return "Posts in one chat channel";
                case GuardEnum.ChatReplies: return "Posts in a chat thread without a person";
                case GuardEnum.TreeDepth: return "Levels of managers";
                case GuardEnum.Span: return "Employees under one manager";
                case GuardEnum.Headcount: return "Employees in an organization";
                case GuardEnum.HireRate: return "Hires by one manager";
                case GuardEnum.RetuneInterval: return "Changes to one employee";
                case GuardEnum.RetuneOscillation: return "Changing an employee back";
                case GuardEnum.ShadowReplays: return "Replays in one trial";
                case GuardEnum.Budget: return "Budget";
                default: return "Budget";
            }
        }

        /// <summary>
        /// What a guard counts.
        /// </summary>
        /// <param name="guard">Guard.</param>
        /// <returns>English text for the catalog.</returns>
        public static string Help(GuardEnum guard)
        {
            switch (guard)
            {
                case GuardEnum.HopLimit: return "How often work may be handed on in one chain, counted from where it started.";
                case GuardEnum.LineageWork: return "How many missions and answers one request may cause in all.";
                case GuardEnum.LineageAge: return "How long one piece of work may go on before a person says whether it continues.";
                case GuardEnum.RootsOpened: return "How many new pieces of work an organization may start by itself in a day.";
                case GuardEnum.RunsPerDay: return "How many missions and answers one organization may run in a day.";
                case GuardEnum.DelegationDepth: return "How deep an assignment may be nested inside other assignments.";
                case GuardEnum.FanOutWidth: return "How many assignments one employee may give out in one go.";
                case GuardEnum.ConsultStack: return "How deep questions between employees may be nested.";
                case GuardEnum.ConsultTime: return "How long an employee may take to answer one question of another.";
                case GuardEnum.RepeatEscalation: return "How often one run may ask the same question while it is still open.";
                case GuardEnum.ReviewRounds: return "How often work may go back and forth between the reviewer and the builder.";
                case GuardEnum.NoProgress: return "How many reviews in a row may find the same in the same change.";
                case GuardEnum.PingPong: return "How often two employees may go back and forth about one subject without anything changing.";
                case GuardEnum.ThreadSize: return "How many messages one thread may hold.";
                case GuardEnum.SendRate: return "How many messages and questions one employee may send in a minute.";
                case GuardEnum.WakeRate: return "How often one employee may be woken in an hour.";
                case GuardEnum.EscalationServiceTime: return "How long a manager may hold a question before it goes to the next level.";
                case GuardEnum.ReEscalation: return "How often a question may come back after an answer before it skips a level.";
                case GuardEnum.InboundPeerRate: return "How many tasks another organization may send here.";
                case GuardEnum.ChatPostRate: return "How many posts one Slack or Teams channel may get in an hour.";
                case GuardEnum.ChatReplies: return "How many posts employees may write in one chat thread before a person writes there again.";
                case GuardEnum.TreeDepth: return "How many levels an organization may have below its executive.";
                case GuardEnum.Span: return "How many employees may report to one manager.";
                case GuardEnum.Headcount: return "How many employees an organization may have.";
                case GuardEnum.HireRate: return "How many employees one manager may hire in a day without asking.";
                case GuardEnum.RetuneInterval: return "How soon a manager may change the same employee again, and after how much finished work.";
                case GuardEnum.RetuneOscillation: return "A manager that changes an employee back to an earlier definition asks a person first.";
                case GuardEnum.ShadowReplays: return "How many finished missions one trial may run again.";
                case GuardEnum.Budget: return "What a person allowed to be used: tokens, cost or a share of a login.";
                default: return "What a person allowed to be used: tokens, cost or a share of a login.";
            }
        }

        /// <summary>
        /// What happens when a guard trips.
        /// </summary>
        /// <param name="action">Action.</param>
        /// <returns>English text for the catalog.</returns>
        public static string Action(GuardActionEnum action)
        {
            switch (action)
            {
                case GuardActionEnum.Refuse: return "The next one is refused";
                case GuardActionEnum.FreezeLineage: return "The work is frozen until a person decides";
                case GuardActionEnum.FreezeOrganization: return "The organization is frozen until a person decides";
                case GuardActionEnum.RequestApproval: return "A person is asked first";
                case GuardActionEnum.Skip: return "The next one is skipped";
                case GuardActionEnum.Escalate: return "A manager decides";
                case GuardActionEnum.Stop: return "It is stopped";
                case GuardActionEnum.FreezeThread: return "The thread is put on hold";
                case GuardActionEnum.CloseThread: return "The thread is closed";
                case GuardActionEnum.ReturnOpen: return "The question that is open is returned";
                case GuardActionEnum.FreezeScope: return "The work is frozen until a person decides";
                case GuardActionEnum.Warn: return "A notice is sent, and work goes on";
                default: return "A notice is sent, and work goes on";
            }
        }

        /// <summary>
        /// Where the limit in force was set.
        /// </summary>
        /// <param name="scope">Scope.</param>
        /// <returns>English text for the catalog.</returns>
        public static string Source(GuardLimitScopeEnum scope)
        {
            switch (scope)
            {
                case GuardLimitScopeEnum.Server: return "The default of this server";
                case GuardLimitScopeEnum.Tenant: return "Set for this tenant";
                case GuardLimitScopeEnum.Subtree: return "Set for a team";
                case GuardLimitScopeEnum.Lineage: return "Set for this work only";
                default: return "Set for this work only";
            }
        }

        /// <summary>
        /// The name of a limit where its guard has more than one, or nothing.
        /// </summary>
        /// <param name="setting">Setting.</param>
        /// <returns>English text for the catalog.</returns>
        public static string Setting(string setting)
        {
            switch (setting)
            {
                case "lineageAge": return "Work in general";
                case "objectiveAge": return "Work for an objective";
                case "retuneInterval": return "Time between two changes";
                case "retuneEvidence": return "Finished missions before a change";
                case "inboundPeerRate": return "In an hour";
                case "inboundPeerConcurrent": return "At the same time";
                case "inboundPeerDaily": return "In a day";
                default: return "";
            }
        }

        /// <summary>
        /// One sentence about a trip: what happened and how much of the limit was used.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="guard">Guard.</param>
        /// <param name="used">What was counted.</param>
        /// <param name="limit">The limit.</param>
        /// <returns>Translated sentence.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loc"/> is null.</exception>
        public static string Trip(ITextLocalizer loc, GuardEnum guard, long used, long limit)
        {
            ArgumentNullException.ThrowIfNull(loc);
            return loc.T(TripText(guard), LocalizationArgs.Of("used", loc.FormatNumber(used), "limit", loc.FormatNumber(limit)));
        }

        /// <summary>
        /// A limit with its unit, or that it is off.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="limit">Limit in force.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Limit(ITextLocalizer loc, GuardLimitInForce limit)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(limit);
            return limit.Enabled ? loc.T(LimitText(limit.Setting), LocalizationArgs.Of("count", loc.FormatNumber(limit.Limit))) : loc.T("Off");
        }

        /// <summary>
        /// The counters of one piece of work that have a value, such as "Hop 5 of 8", the hands first.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="inForce">Guards in force for the lineage, or null.</param>
        /// <returns>The limits with their counters, translated.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loc"/> is null.</exception>
        public static List<LineageCounter> Counters(ITextLocalizer loc, GuardsInForce? inForce)
        {
            ArgumentNullException.ThrowIfNull(loc);
            List<string> order = new List<string> { "hopLimit", "lineageWork", "lineageAge", "objectiveAge" };
            return (inForce?.Guards ?? new List<GuardExplanation>()).SelectMany(g => g.Limits)
                .Where(l => order.Contains(l.Setting) && l.Enabled && l.Used.HasValue)
                .OrderBy(l => order.IndexOf(l.Setting))
                .Select(l => new LineageCounter(loc.T(CounterText(l.Setting), LocalizationArgs.Of("used", loc.FormatNumber(l.Used!.Value), "limit", loc.FormatNumber(l.Limit))), l.Used.Value, l.Limit))
                .ToList();
        }

        #endregion

        #region Private-Methods

        private static string CounterText(string setting)
        {
            switch (setting)
            {
                case "hopLimit": return "Hop {{used}} of {{limit}}";
                case "lineageWork": return "{{used}} of {{limit}} missions and answers";
                default: return "Day {{used}} of {{limit}}";
            }
        }

        private static string LimitText(string setting)
        {
            switch (setting)
            {
                case "lineageWork": return "{{count}} missions and answers";
                case "lineageAge": return "{{count}} days";
                case "objectiveAge": return "{{count}} days";
                case "rootsOpened": return "{{count}} a day";
                case "runsPerDay": return "{{count}} a day";
                case "delegationDepth": return "{{count}} deep";
                case "consultStack": return "{{count}} deep";
                case "retuneInterval": return "{{count}} hours";
                case "retuneEvidence": return "{{count}} missions";
                case "retuneOscillation": return "Any";
                case "shadowReplays": return "{{count}} missions";
                case "treeDepth": return "{{count}} levels";
                case "span": return "{{count}} direct reports";
                case "headcount": return "{{count}} employees";
                case "hireRate": return "{{count}} a day";
                case "hopLimit": return "{{count}} hands";
                case "consultTime": return "{{count}} minutes";
                case "fanOutWidth": return "{{count}} at once";
                case "repeatEscalation": return "{{count}} per question";
                case "judgeReworkRounds": return "{{count}} rounds";
                case "noProgress": return "{{count}} reviews";
                case "pingPong": return "{{count}} exchanges";
                case "threadSize": return "{{count}} messages";
                case "sendRate": return "{{count}} a minute";
                case "wakeRate": return "{{count}} an hour";
                case "escalationServiceTime": return "{{count}} minutes";
                case "reEscalation": return "{{count}} times";
                case "inboundPeerRate": return "{{count}} an hour";
                case "inboundPeerConcurrent": return "{{count}} at once";
                case "inboundPeerDaily": return "{{count}} a day";
                default: return "{{count}}";
            }
        }

        private static string TripText(GuardEnum guard)
        {
            switch (guard)
            {
                case GuardEnum.HopLimit: return "This work was handed from agent to agent {{used}} times. The limit is {{limit}}.";
                case GuardEnum.LineageWork: return "One request has caused {{used}} missions and answers. The limit is {{limit}}.";
                case GuardEnum.LineageAge: return "This work has been going on for {{used}} days. The limit is {{limit}}.";
                case GuardEnum.RootsOpened: return "The organization started {{used}} new pieces of work today. The limit is {{limit}}.";
                case GuardEnum.RunsPerDay: return "The organization ran {{used}} missions and answers today. The limit is {{limit}}.";
                case GuardEnum.DelegationDepth: return "An assignment was nested {{used}} deep inside others. The limit is {{limit}}.";
                case GuardEnum.FanOutWidth: return "One employee gave out {{used}} assignments at once. The limit is {{limit}}.";
                case GuardEnum.ConsultStack: return "Questions between employees were nested {{used}} deep. The limit is {{limit}}.";
                case GuardEnum.ConsultTime: return "An employee took {{used}} minutes to answer another. The limit is {{limit}}.";
                case GuardEnum.RepeatEscalation: return "The same question was asked {{used}} times while it was open. The limit is {{limit}}.";
                case GuardEnum.ReviewRounds: return "The work went through {{used}} review rounds. The limit is {{limit}}.";
                case GuardEnum.NoProgress: return "{{used}} reviews in a row found the same in the same change. The limit is {{limit}}.";
                case GuardEnum.PingPong: return "Two employees went back and forth {{used}} times and nothing changed. The limit is {{limit}}.";
                case GuardEnum.ThreadSize: return "One thread holds {{used}} messages. The limit is {{limit}}.";
                case GuardEnum.SendRate: return "One employee sent {{used}} messages in a minute. The limit is {{limit}}.";
                case GuardEnum.WakeRate: return "One employee was woken {{used}} times in an hour. The limit is {{limit}}.";
                case GuardEnum.EscalationServiceTime: return "A manager held a question for {{used}} minutes. The limit is {{limit}}.";
                case GuardEnum.ReEscalation: return "A question came back {{used}} times after an answer. The limit is {{limit}}.";
                case GuardEnum.InboundPeerRate: return "Another organization sent {{used}} tasks. The limit is {{limit}}.";
                case GuardEnum.ChatPostRate: return "The channel got {{used}} posts in an hour. The limit is {{limit}}.";
                case GuardEnum.ChatReplies: return "Employees wrote {{used}} posts in one thread with no person between them. The limit is {{limit}}.";
                case GuardEnum.TreeDepth: return "The organization would have {{used}} levels. The limit is {{limit}}.";
                case GuardEnum.Span: return "One manager would have {{used}} direct reports. The limit is {{limit}}.";
                case GuardEnum.Headcount: return "The organization would have {{used}} employees. The limit is {{limit}}.";
                case GuardEnum.HireRate: return "One manager hired {{used}} employees today. The limit is {{limit}}.";
                case GuardEnum.RetuneOscillation: return "A manager wants to change an employee back to an earlier definition.";
                case GuardEnum.RetuneInterval: return "A manager wants to change the same employee again too soon.";
                case GuardEnum.ShadowReplays: return "A trial asked for {{used}} replays. The limit is {{limit}}.";
                case GuardEnum.Budget: return "A budget is used up: {{used}} of {{limit}}.";
                default: return "A limit was reached: {{used}} of {{limit}}.";
            }
        }

        #endregion
    }
}
