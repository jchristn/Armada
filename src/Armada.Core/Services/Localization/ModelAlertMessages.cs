namespace Armada.Core.Services.Localization
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What a person is told about a model alert on an inbox item or a push, built from the alert's typed fields. The
    /// alert record keeps its own longer English title and detail.
    /// </summary>
    public static class ModelAlertMessages
    {
        #region Public-Methods

        /// <summary>
        /// The title.
        /// </summary>
        /// <param name="alert">Alert.</param>
        /// <returns>The message.</returns>
        /// <exception cref="ArgumentNullException">Thrown when alert is null.</exception>
        public static ServerMessage Title(ModelAlert alert)
        {
            ArgumentNullException.ThrowIfNull(alert);
            string subject = Subject(alert);
            switch (alert.Rule)
            {
                case ModelAlertRuleEnum.FirstPassSuccess:
                    return new ServerMessage(ServerMessages.AlertFirstPass, "count", Number(alert.Count), "of", Number(alert.Of), "rate", Percent(alert.Value), "subject", subject);
                case ModelAlertRuleEnum.TierUpsInARow:
                    return new ServerMessage(ServerMessages.AlertTierUps, "count", Number(alert.Count), "subject", subject);
                case ModelAlertRuleEnum.ProtocolRepairRate:
                    return new ServerMessage(ServerMessages.AlertRepairs, "count", Number(alert.Count), "of", Number(alert.Of), "rate", Percent(alert.Value), "subject", subject);
                case ModelAlertRuleEnum.TierSuggestion:
                    return new ServerMessage(ServerMessages.AlertTier, "suggested", Tier(alert.Value), "subject", subject);
                default:
                    return new ServerMessage(ServerMessages.AlertCost, "tokens", Number(alert.Value), "subject", subject);
            }
        }

        /// <summary>
        /// The detail: the threshold and what the alert suggests.
        /// </summary>
        /// <param name="alert">Alert.</param>
        /// <returns>The message.</returns>
        /// <exception cref="ArgumentNullException">Thrown when alert is null.</exception>
        public static ServerMessage Detail(ModelAlert alert)
        {
            ArgumentNullException.ThrowIfNull(alert);
            switch (alert.Rule)
            {
                case ModelAlertRuleEnum.FirstPassSuccess:
                    return new ServerMessage(ServerMessages.AlertFirstPassDetail, "threshold", Percent(alert.Threshold), "employee", alert.EmployeeName);
                case ModelAlertRuleEnum.TierUpsInARow:
                    return new ServerMessage(ServerMessages.AlertTierUpsDetail, "count", Number(alert.Count), "employee", alert.EmployeeName);
                case ModelAlertRuleEnum.ProtocolRepairRate:
                    return new ServerMessage(ServerMessages.AlertRepairsDetail, "threshold", Percent(alert.Threshold));
                case ModelAlertRuleEnum.TierSuggestion:
                    return new ServerMessage(ServerMessages.AlertTierDetail, "current", Tier(alert.Threshold));
                default:
                    return new ServerMessage(ServerMessages.AlertCostDetail, "threshold", Number(alert.Threshold), "employee", alert.EmployeeName);
            }
        }

        #endregion

        #region Private-Methods

        private static string Subject(ModelAlert alert)
        {
            List<string> names = new List<string> { String.IsNullOrWhiteSpace(alert.Model) ? alert.ProfileId : alert.Model! };
            if (!String.IsNullOrWhiteSpace(alert.EmployeeName)) names.Add(alert.EmployeeName);
            string? vessel = String.IsNullOrWhiteSpace(alert.VesselName) ? alert.VesselId : alert.VesselName;
            if (!String.IsNullOrWhiteSpace(vessel)) names.Add(vessel!);
            return String.Join(", ", names);
        }

        private static string Number(double? value)
        {
            return value.HasValue ? Math.Round(value.Value).ToString("0", CultureInfo.InvariantCulture) : "?";
        }

        private static string Percent(double? value)
        {
            return value.HasValue ? Math.Round(value.Value * 100).ToString(CultureInfo.InvariantCulture) + "%" : "?";
        }

        private static string Tier(double? value)
        {
            return value.HasValue ? ((CaptainTierEnum)(int)value.Value).ToString() : "?";
        }

        #endregion
    }
}
