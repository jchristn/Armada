namespace Armada.Helm.Commands
{
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// How the CLI writes a standing order's schedule.
    /// </summary>
    internal static class OrderText
    {
        internal static string Schedule(StandingOrder order)
        {
            if (order.Definition.Schedule == StandingOrderScheduleEnum.Cron)
                return "cron " + order.Definition.CronExpression + (string.IsNullOrEmpty(order.Definition.TimeZone) ? "" : " " + order.Definition.TimeZone);
            return "every " + order.CurrentIntervalMinutes + "m";
        }
    }
}
