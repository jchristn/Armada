namespace Armada.Core.Database
{
    using System.Data.Common;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Models;

    /// <summary>
    /// The columns of the employees table that hold an executive's own turn settings (migration 201).
    /// </summary>
    internal static class ExecutiveTurnColumns
    {
        internal const string Columns = "turn_history_turns, turn_timeout_minutes, turn_narrate_milestones, turn_narration_timeout_seconds, turn_report_results";

        internal const string Values = "@turn_history_turns, @turn_timeout_minutes, @turn_narrate_milestones, @turn_narration_timeout_seconds, @turn_report_results";

        internal const string Assignments = "turn_history_turns = @turn_history_turns, turn_timeout_minutes = @turn_timeout_minutes, turn_narrate_milestones = @turn_narrate_milestones, turn_narration_timeout_seconds = @turn_narration_timeout_seconds, turn_report_results = @turn_report_results";

        internal static void AddParameters(BlackBoxSqlDialect sql, DbCommand command, ExecutiveTurnSettings? settings)
        {
            sql.Add(command, "@turn_history_turns", settings?.HistoryTurns);
            sql.Add(command, "@turn_timeout_minutes", settings?.TurnTimeoutMinutes);
            sql.Add(command, "@turn_narrate_milestones", Flag(settings?.NarrateMilestones));
            sql.Add(command, "@turn_narration_timeout_seconds", settings?.NarrationTimeoutSeconds);
            sql.Add(command, "@turn_report_results", Flag(settings?.ReportResultsOnCompletion));
        }

        internal static ExecutiveTurnSettings? Read(DbDataReader reader)
        {
            return ExecutiveTurnSettings.CopyOf(new ExecutiveTurnSettings
            {
                HistoryTurns = BlackBoxSqlDialect.ReadNullableInt(reader["turn_history_turns"]),
                TurnTimeoutMinutes = BlackBoxSqlDialect.ReadNullableInt(reader["turn_timeout_minutes"]),
                NarrateMilestones = Flag(reader["turn_narrate_milestones"]),
                NarrationTimeoutSeconds = BlackBoxSqlDialect.ReadNullableInt(reader["turn_narration_timeout_seconds"]),
                ReportResultsOnCompletion = Flag(reader["turn_report_results"])
            });
        }

        private static int? Flag(bool? value)
        {
            return value.HasValue ? (value.Value ? 1 : 0) : null;
        }

        private static bool? Flag(object value)
        {
            int? number = BlackBoxSqlDialect.ReadNullableInt(value);
            return number.HasValue ? number.Value != 0 : null;
        }
    }
}
