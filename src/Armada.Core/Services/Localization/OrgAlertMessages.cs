namespace Armada.Core.Services.Localization
{
    using System;
    using System.Globalization;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The words of an organization alert (AG-9.11).
    /// </summary>
    public static class OrgAlertMessages
    {
        /// <summary>
        /// Title.
        /// </summary>
        /// <param name="alert">Alert.</param>
        /// <param name="employee">Name of the employee it is about.</param>
        /// <returns>The message.</returns>
        /// <exception cref="ArgumentNullException">Thrown when alert is null.</exception>
        public static ServerMessage Title(OrgAlert alert, string employee)
        {
            ArgumentNullException.ThrowIfNull(alert);
            string text = alert.Rule switch
            {
                OrgAlertRuleEnum.FirstPassFell => ServerMessages.InboxOrgFirstPassFell,
                OrgAlertRuleEnum.SpanLimit => ServerMessages.InboxOrgSpanLimit,
                OrgAlertRuleEnum.GuardRepeated => ServerMessages.InboxOrgGuardRepeated,
                _ => ServerMessages.InboxOrgEscalationWaiting
            };
            return new ServerMessage(text, "employee", employee);
        }

        /// <summary>
        /// Detail.
        /// </summary>
        /// <param name="alert">Alert.</param>
        /// <returns>The message.</returns>
        /// <exception cref="ArgumentNullException">Thrown when alert is null.</exception>
        public static ServerMessage Detail(OrgAlert alert)
        {
            ArgumentNullException.ThrowIfNull(alert);
            switch (alert.Rule)
            {
                case OrgAlertRuleEnum.FirstPassFell:
                    return new ServerMessage(ServerMessages.InboxOrgFirstPassFellDetail, "passed", Text(alert.Numerator), "verified", Text(alert.Denominator), "passedBefore", Text(alert.PreviousNumerator), "verifiedBefore", Text(alert.PreviousDenominator));
                case OrgAlertRuleEnum.SpanLimit:
                    return new ServerMessage(ServerMessages.InboxOrgSpanLimitDetail, "reports", Text(alert.Numerator), "limit", Text(alert.Denominator));
                case OrgAlertRuleEnum.GuardRepeated:
                    return new ServerMessage(ServerMessages.InboxOrgGuardRepeatedDetail, "guard", alert.Guard?.ToString() ?? "", "trips", Text(alert.Numerator));
                default:
                    return new ServerMessage(ServerMessages.InboxOrgEscalationWaitingDetail, "days", Text(alert.Numerator));
            }
        }

        private static string Text(long value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
