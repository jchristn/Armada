namespace Armada.Core.Models
{
    using System;
    using System.Text.Json.Serialization;
    using Armada.Core.Settings;

    /// <summary>
    /// What an executive sets for its own turns. Null fields follow the server's <see cref="ExecutiveSettings"/>.
    /// </summary>
    public class ExecutiveTurnSettings
    {
        #region Public-Members

        /// <summary>
        /// Recent messages given to the model with each turn (2 to 200), or null.
        /// </summary>
        public int? HistoryTurns { get; set; } = null;

        /// <summary>
        /// Minutes a turn may run (1 to 120), or null.
        /// </summary>
        public int? TurnTimeoutMinutes { get; set; } = null;

        /// <summary>
        /// Whether the executive words the milestones of its work, or null.
        /// </summary>
        public bool? NarrateMilestones { get; set; } = null;

        /// <summary>
        /// Seconds the wording of a milestone may take (10 to 600), or null.
        /// </summary>
        public int? NarrationTimeoutSeconds { get; set; } = null;

        /// <summary>
        /// Whether the executive reports the result of finished work, or null.
        /// </summary>
        public bool? ReportResultsOnCompletion { get; set; } = null;

        /// <summary>
        /// Whether nothing is set.
        /// </summary>
        [JsonIgnore]
        public bool IsEmpty => HistoryTurns == null && TurnTimeoutMinutes == null && NarrateMilestones == null && NarrationTimeoutSeconds == null && ReportResultsOnCompletion == null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ExecutiveTurnSettings()
        {
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Say what is wrong with the values.
        /// </summary>
        /// <returns>The problem, or null.</returns>
        public string? Validate()
        {
            if (HistoryTurns < 2 || HistoryTurns > 200) return "TurnSettings.HistoryTurns must be between 2 and 200";
            if (TurnTimeoutMinutes < 1 || TurnTimeoutMinutes > 120) return "TurnSettings.TurnTimeoutMinutes must be between 1 and 120";
            if (NarrationTimeoutSeconds < 10 || NarrationTimeoutSeconds > 600) return "TurnSettings.NarrationTimeoutSeconds must be between 10 and 600";
            return null;
        }

        /// <summary>
        /// A copy, or null when nothing is set.
        /// </summary>
        /// <param name="settings">Settings, or null.</param>
        /// <returns>The copy, or null.</returns>
        public static ExecutiveTurnSettings? CopyOf(ExecutiveTurnSettings? settings)
        {
            return settings == null || settings.IsEmpty ? null : (ExecutiveTurnSettings)settings.MemberwiseClone();
        }

        /// <summary>
        /// The settings that hold for the turns of an executive.
        /// </summary>
        /// <param name="server">The server's settings.</param>
        /// <param name="executive">The executive, or null.</param>
        /// <returns>The server's settings with those of the executive put over them.</returns>
        /// <exception cref="ArgumentNullException">Thrown when server is null.</exception>
        public static ExecutiveSettings Resolve(ExecutiveSettings server, Employee? executive)
        {
            ArgumentNullException.ThrowIfNull(server);
            ExecutiveTurnSettings own = executive?.TurnSettings ?? new ExecutiveTurnSettings();
            return new ExecutiveSettings
            {
                HistoryTurns = own.HistoryTurns ?? server.HistoryTurns,
                TurnTimeoutMinutes = own.TurnTimeoutMinutes ?? server.TurnTimeoutMinutes,
                NarrateMilestones = own.NarrateMilestones ?? server.NarrateMilestones,
                NarrationTimeoutSeconds = own.NarrationTimeoutSeconds ?? server.NarrationTimeoutSeconds,
                ReportResultsOnCompletion = own.ReportResultsOnCompletion ?? server.ReportResultsOnCompletion,
                TrackerIntervalSeconds = server.TrackerIntervalSeconds
            };
        }

        #endregion
    }
}
