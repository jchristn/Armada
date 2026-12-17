namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// The one place that knows the precedence of stage time settings (R17-4.2): pipeline stage (as copied onto the
    /// mission), then employee, then captain, then the captain's model endpoint (first-response timeout only), then the
    /// server default. A stage with nothing set anywhere behaves as in 1.6.0.
    /// </summary>
    public static class StageTimeResolver
    {
        #region Public-Methods

        /// <summary>
        /// Resolve the effective time settings of a stage run.
        /// </summary>
        /// <param name="settings">Server settings.</param>
        /// <param name="mission">The stage (carries the pipeline stage's settings), or null.</param>
        /// <param name="employee">The stage's employee, or null.</param>
        /// <param name="captain">The captain running it, or null.</param>
        /// <param name="endpoint">The captain's model endpoint, or null.</param>
        /// <returns>The effective settings and their sources.</returns>
        /// <exception cref="ArgumentNullException">Thrown when settings is null.</exception>
        public static StageTimeSettings Resolve(ArmadaSettings settings, Mission? mission, Employee? employee, Captain? captain, ModelEndpoint? endpoint)
        {
            ArgumentNullException.ThrowIfNull(settings);
            StageTimeSettings result = new StageTimeSettings();

            if (mission?.StageFirstResponseTimeoutMs != null) Set(result, mission.StageFirstResponseTimeoutMs.Value, StageTimeSourceEnum.Stage);
            else if (employee?.FirstResponseTimeoutMs != null) Set(result, employee.FirstResponseTimeoutMs.Value, StageTimeSourceEnum.Employee);
            else if (captain?.FirstResponseTimeoutMs != null) Set(result, captain.FirstResponseTimeoutMs.Value, StageTimeSourceEnum.Captain);
            else if (endpoint?.InferenceOptions?.FirstResponseTimeoutMs != null) Set(result, endpoint.InferenceOptions.FirstResponseTimeoutMs.Value, StageTimeSourceEnum.Endpoint);
            else if (settings.FirstResponseTimeoutMs != null) Set(result, settings.FirstResponseTimeoutMs.Value, StageTimeSourceEnum.Server);

            if (mission?.StageBudgetMinutes != null) Budget(result, mission.StageBudgetMinutes.Value, StageTimeSourceEnum.Stage);
            else if (employee?.StageBudgetMinutes != null) Budget(result, employee.StageBudgetMinutes.Value, StageTimeSourceEnum.Employee);
            else if (captain?.StageBudgetMinutes != null) Budget(result, captain.StageBudgetMinutes.Value, StageTimeSourceEnum.Captain);
            else if (settings.StageBudgetMinutes != null) Budget(result, settings.StageBudgetMinutes.Value, StageTimeSourceEnum.Server);

            if (mission?.StageOverrunAction != null) Action(result, mission.StageOverrunAction.Value, StageTimeSourceEnum.Stage);
            else if (employee?.OverrunAction != null) Action(result, employee.OverrunAction.Value, StageTimeSourceEnum.Employee);
            else if (captain?.OverrunAction != null) Action(result, captain.OverrunAction.Value, StageTimeSourceEnum.Captain);
            else Action(result, settings.StageOverrunAction, StageTimeSourceEnum.Server);

            return result;
        }

        #endregion

        #region Private-Methods

        private static void Set(StageTimeSettings result, int value, StageTimeSourceEnum source)
        {
            result.FirstResponseTimeoutMs = value;
            result.FirstResponseTimeoutSource = source;
        }

        private static void Budget(StageTimeSettings result, int value, StageTimeSourceEnum source)
        {
            result.StageBudgetMinutes = value;
            result.StageBudgetSource = source;
        }

        private static void Action(StageTimeSettings result, StageOverrunActionEnum value, StageTimeSourceEnum source)
        {
            result.OverrunAction = value;
            result.OverrunActionSource = source;
        }

        #endregion
    }
}
