namespace Armada.Core.Services.Localization
{
    using System;
    using System.Globalization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Push;

    /// <summary>
    /// What a person is told about a stage that overran its time, by what Armada did and what made it overrun.
    /// </summary>
    public static class StageOverrunMessages
    {
        #region Public-Methods

        /// <summary>
        /// The short title.
        /// </summary>
        /// <param name="action">What Armada did: Fail, Reroute, HoldForPerson, or anything else for a warning.</param>
        /// <returns>The message.</returns>
        public static ServerMessage Title(WorkRecoveryActionEnum action)
        {
            switch (action)
            {
                case WorkRecoveryActionEnum.Fail: return new ServerMessage(ServerMessages.StageFailedForTime);
                case WorkRecoveryActionEnum.Reroute: return new ServerMessage(ServerMessages.StageRerouted);
                case WorkRecoveryActionEnum.HoldForPerson: return new ServerMessage(ServerMessages.StageOverBudget);
                default: return new ServerMessage(ServerMessages.StageOverTime);
            }
        }

        /// <summary>
        /// The sentence with the reason.
        /// </summary>
        /// <param name="verdict">The verdict, with its trigger, settings and elapsed time.</param>
        /// <param name="missionTitle">Title of the stage.</param>
        /// <param name="captainName">Captain the stage was taken from, used by a reroute.</param>
        /// <returns>The message.</returns>
        /// <exception cref="ArgumentNullException">Thrown when verdict is null.</exception>
        public static ServerMessage Body(StageOverrunVerdict verdict, string? missionTitle, string? captainName)
        {
            ArgumentNullException.ThrowIfNull(verdict);
            string mission = PushContentFormatter.Name(missionTitle);
            string captain = PushContentFormatter.Name(captainName);
            if (verdict.Trigger == StageOverrunTriggerEnum.FirstResponse)
            {
                string seconds = ((verdict.Settings.FirstResponseTimeoutMs ?? 0) / 1000).ToString(CultureInfo.InvariantCulture);
                switch (verdict.Action)
                {
                    case WorkRecoveryActionEnum.Fail: return new ServerMessage(ServerMessages.StageSilentFailBody, "mission", mission, "seconds", seconds);
                    case WorkRecoveryActionEnum.Reroute: return new ServerMessage(ServerMessages.StageSilentRerouteBody, "mission", mission, "captain", captain, "seconds", seconds);
                    case WorkRecoveryActionEnum.HoldForPerson: return new ServerMessage(ServerMessages.StageSilentHoldBody, "mission", mission, "seconds", seconds);
                    default: return new ServerMessage(ServerMessages.StageSilentWarnBody, "mission", mission, "seconds", seconds);
                }
            }

            string budget = (verdict.Settings.StageBudgetMinutes ?? 0).ToString(CultureInfo.InvariantCulture);
            string elapsed = verdict.ElapsedMinutes.ToString(CultureInfo.InvariantCulture);
            switch (verdict.Action)
            {
                case WorkRecoveryActionEnum.Fail: return new ServerMessage(ServerMessages.StageBudgetFailBody, "mission", mission, "budget", budget, "elapsed", elapsed);
                case WorkRecoveryActionEnum.Reroute: return new ServerMessage(ServerMessages.StageBudgetRerouteBody, "mission", mission, "captain", captain, "budget", budget, "elapsed", elapsed);
                case WorkRecoveryActionEnum.HoldForPerson: return new ServerMessage(ServerMessages.StageBudgetHoldBody, "mission", mission, "budget", budget, "elapsed", elapsed);
                default: return new ServerMessage(ServerMessages.StageBudgetWarnBody, "mission", mission, "budget", budget, "elapsed", elapsed);
            }
        }

        #endregion
    }
}
