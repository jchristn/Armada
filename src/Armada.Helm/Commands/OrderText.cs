namespace Armada.Helm.Commands
{
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Insights;

    /// <summary>
    /// How the CLI writes a standing order's schedule.
    /// </summary>
    internal static class OrderText
    {
        internal static string Interval(int minutes)
        {
            if (minutes >= 1440 && minutes % 1440 == 0) return minutes / 1440 + "d";
            if (minutes >= 60 && minutes % 60 == 0) return minutes / 60 + "h";
            return minutes > 60 ? minutes / 60 + "h" + minutes % 60 + "m" : minutes + "m";
        }

        // The dashboard's words: "Every Monday at 06:00 (UTC)", or "Cron */15 * * * * (UTC)" for an expression the form does not name.
        internal static string Schedule(StandingOrder order)
        {
            if (order.Definition.Schedule == StandingOrderScheduleEnum.Cron)
                return StandingOrderScheduleWords.Cron(order.Definition.CronExpression, order.Definition.TimeZone);
            return "Every " + Interval(order.CurrentIntervalMinutes);
        }

        // What a wake found, as the dashboard says it: "Nothing found" for a quiet wake.
        internal static string Outcome(WakeOutcomeEnum outcome)
        {
            return InsightWords.Part("by_outcome", outcome.ToString());
        }
    }
}
