namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The standing order each executive template brings as a draft (AG-16.12). Without one, nothing wakes a new executive: it
    /// works only when somebody talks to it. A person reads it at hiring, may change it, and starts it then or later. It asks
    /// only for what the executive may do under its own authority.
    /// </summary>
    public static class ExecutiveTemplateOrders
    {
        private static readonly Dictionary<string, StandingOrderDefinition> _Orders = new Dictionary<string, StandingOrderDefinition>(StringComparer.Ordinal)
        {
            ["VpOfProduct"] = new StandingOrderDefinition
            {
                Title = "Issues and unfinished work",
                Objective = "Look at new issues and pull requests of the repositories you look after, and at the work you started that has not landed.",
                Healthy = "Every new issue has been sorted, and nothing you started is stuck.",
                MayDo = "Have an issue sorted, and start work on the ones that are clear and small.",
                EscalateTo = "Your owner, for anything that changes what the product does, or when work has failed twice.",
                MinIntervalMinutes = 240,
                MaxIntervalMinutes = 1440
            },
            ["ReleaseDesk"] = Cron("What waits to ship", "Know what has landed and was not released, which releases have stopped, and which registry keys end soon.",
                "Nothing that users wait for is older than a week, no release is stuck, and no key ends within two weeks.", "File one Status report.",
                "Your owner, when a key ends within two weeks or a release has stopped.", "0 7 * * 1-5"),
            ["Watcher"] = new StandingOrderDefinition
            {
                Title = "Look again",
                Objective = "Compare what you watch with your last-seen note. If you have not been told what to watch, ask your owner once.",
                Healthy = "The facts are the ones in the note.",
                MayDo = "Update your own note and file one report.",
                EscalateTo = "Your owner, with Attention, when it could not be reached three times in a row.",
                MinIntervalMinutes = 60,
                MaxIntervalMinutes = 1440
            },
            ["ResearchLead"] = Cron("What changed in open questions", "Go through the questions your owner asked you. Say which answers have changed or are out of date, and which questions are still open.",
                "Every question has a sourced answer that is still true.", "Have sources checked again, and file one Status report when an answer changed.",
                "Your owner, when an answer that was relied on no longer holds.", "0 8 * * 1"),
            ["SupportDesk"] = new StandingOrderDefinition
            {
                Title = "New requests",
                Objective = "Sort what came in and draft a reply to each.",
                Healthy = "No request is older than a working day without a draft.",
                MayDo = "Have requests sorted and looked up, draft replies, and hand bugs over.",
                EscalateTo = "Your owner, for a security problem, a threat or anything about money or personal data.",
                MinIntervalMinutes = 60,
                MaxIntervalMinutes = 720
            },
            ["SiteReliability"] = new StandingOrderDefinition
            {
                Title = "Health of what runs",
                Objective = "Look at the incidents, the failed checks and the deployments of the services you look after.",
                Healthy = "No incident is open without somebody on it, the last deployment of each service is verified, and no check has failed twice in a row.",
                MayDo = "Have the cause looked into, and file one Incident report for each incident.",
                EscalateTo = "Your owner, with Attention, when users are affected.",
                MinIntervalMinutes = 30,
                MaxIntervalMinutes = 720
            },
            ["ChiefOfStaff"] = Cron("Morning brief", "Say what matters today across all organizations.", "One brief, shorter than a screen, that needs no second question.",
                "File one report of the kind Brief.", null, "0 6 * * 1-5")
        };

        /// <summary>
        /// The draft of a template.
        /// </summary>
        /// <param name="templateId">Template id.</param>
        /// <returns>A copy, which the caller may change.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when no template has the id.</exception>
        public static StandingOrderDefinition Of(string templateId)
        {
            return _Orders[templateId].Clone();
        }

        // The time zone is left open: it is the person's at hiring, or the tenant's.
        private static StandingOrderDefinition Cron(string title, string objective, string healthy, string mayDo, string? escalateTo, string expression)
        {
            return new StandingOrderDefinition
            {
                Title = title, Objective = objective, Healthy = healthy, MayDo = mayDo, EscalateTo = escalateTo,
                Schedule = StandingOrderScheduleEnum.Cron, CronExpression = expression, CatchUp = WakeCatchUpEnum.RunOnce
            };
        }
    }
}
