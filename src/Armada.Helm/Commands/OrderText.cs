namespace Armada.Helm.Commands
{
    using Armada.Core.Enums;
    using Armada.Core.Models;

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

        internal static string Schedule(StandingOrder order)
        {
            if (order.Definition.Schedule == StandingOrderScheduleEnum.Cron)
                return "cron " + order.Definition.CronExpression + (string.IsNullOrEmpty(order.Definition.TimeZone) ? "" : " " + order.Definition.TimeZone);
            return "every " + Interval(order.CurrentIntervalMinutes);
        }
    }
}
