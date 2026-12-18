namespace Armada.Core.Database
{
    using System;
    using System.Data.Common;
    using System.Globalization;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Stage time setting columns shared by every provider (migration 152): first_response_timeout_ms,
    /// stage_budget_minutes and overrun_action on pipeline stages, employees and captains, and the mission's copied stage
    /// settings and budget clock. A projection that does not select a column, or an unknown enum name, reads as unset.
    /// Stateless and thread safe.
    /// </summary>
    internal static class StageTimeColumns
    {
        internal const string Columns = "first_response_timeout_ms, stage_budget_minutes, overrun_action";

        internal const string Values = "@first_response_timeout_ms, @stage_budget_minutes, @overrun_action";

        internal const string Assignments = "first_response_timeout_ms = @first_response_timeout_ms, stage_budget_minutes = @stage_budget_minutes, overrun_action = @overrun_action";

        internal static void AddParameters(DbCommand command, int? firstResponseTimeoutMs, int? stageBudgetMinutes, StageOverrunActionEnum? overrunAction)
        {
            CaptainTargetColumns.Add(command, "@first_response_timeout_ms", firstResponseTimeoutMs);
            CaptainTargetColumns.Add(command, "@stage_budget_minutes", stageBudgetMinutes);
            CaptainTargetColumns.Add(command, "@overrun_action", overrunAction?.ToString());
        }

        internal static void ReadStage(DbDataReader reader, PipelineStage stage)
        {
            stage.FirstResponseTimeoutMs = FirstResponse(reader, "first_response_timeout_ms");
            stage.StageBudgetMinutes = Budget(reader, "stage_budget_minutes");
            stage.OverrunAction = CaptainTargetColumns.ParseEnum<StageOverrunActionEnum>(CaptainTargetColumns.Text(reader, "overrun_action"));
        }

        /// <summary>
        /// Read the stage time settings of an employee row.
        /// </summary>
        internal static void ReadEmployee(DbDataReader reader, Employee employee)
        {
            employee.FirstResponseTimeoutMs = FirstResponse(reader, "first_response_timeout_ms");
            employee.StageBudgetMinutes = Budget(reader, "stage_budget_minutes");
            employee.OverrunAction = CaptainTargetColumns.ParseEnum<StageOverrunActionEnum>(CaptainTargetColumns.Text(reader, "overrun_action"));
        }

        internal static void ReadCaptain(DbDataReader reader, Captain captain)
        {
            captain.FirstResponseTimeoutMs = FirstResponse(reader, "first_response_timeout_ms");
            captain.StageBudgetMinutes = Budget(reader, "stage_budget_minutes");
            captain.OverrunAction = CaptainTargetColumns.ParseEnum<StageOverrunActionEnum>(CaptainTargetColumns.Text(reader, "overrun_action"));
        }

        internal static void AddMissionParameters(DbCommand command, Mission mission, bool isoText)
        {
            CaptainTargetColumns.Add(command, "@stage_first_response_timeout_ms", mission.StageFirstResponseTimeoutMs);
            CaptainTargetColumns.Add(command, "@stage_budget_minutes", mission.StageBudgetMinutes);
            CaptainTargetColumns.Add(command, "@stage_overrun_action", mission.StageOverrunAction?.ToString());
            CaptainTargetColumns.Add(command, "@stage_elapsed_ms", mission.StageElapsedMs);
            object? started = null;
            if (mission.StageSegmentStartedUtc.HasValue)
            {
                DateTime utc = DateTime.SpecifyKind(mission.StageSegmentStartedUtc.Value.ToUniversalTime(), DateTimeKind.Utc);
                started = isoText ? Armada.Core.Database.Sqlite.SqliteDatabaseDriver.ToIso8601(utc) : (object)DateTime.SpecifyKind(utc, DateTimeKind.Unspecified);
            }
            CaptainTargetColumns.Add(command, "@stage_segment_started_utc", started);
            CaptainTargetColumns.Add(command, "@first_response_timeouts", mission.FirstResponseTimeouts);
            CaptainTargetColumns.Add(command, "@stage_reroutes", mission.StageReroutes);
        }

        internal static void ReadMission(DbDataReader reader, Mission mission)
        {
            mission.StageFirstResponseTimeoutMs = FirstResponse(reader, "stage_first_response_timeout_ms");
            mission.StageBudgetMinutes = Budget(reader, "stage_budget_minutes");
            mission.StageOverrunAction = CaptainTargetColumns.ParseEnum<StageOverrunActionEnum>(CaptainTargetColumns.Text(reader, "stage_overrun_action"));
            string? elapsed = CaptainTargetColumns.Text(reader, "stage_elapsed_ms");
            mission.StageElapsedMs = elapsed != null && Int64.TryParse(elapsed, NumberStyles.Integer, CultureInfo.InvariantCulture, out long ms) && ms > 0 ? ms : 0;
            mission.StageSegmentStartedUtc = Date(reader, "stage_segment_started_utc");
            mission.FirstResponseTimeouts = Math.Max(0, CaptainTargetColumns.Integer(reader, "first_response_timeouts") ?? 0);
            mission.StageReroutes = Math.Max(0, CaptainTargetColumns.Integer(reader, "stage_reroutes") ?? 0);
            mission.FirstOutputUtc = Date(reader, "first_output_utc");
        }

        // An out-of-range stored value (written by hand) reads as unset rather than failing the whole read.
        private static int? FirstResponse(DbDataReader reader, string column)
        {
            int? value = CaptainTargetColumns.Integer(reader, column);
            if (value == null || value < StageTimeLimits.MinFirstResponseTimeoutMs || value > StageTimeLimits.MaxFirstResponseTimeoutMs) return null;
            return value;
        }

        private static int? Budget(DbDataReader reader, string column)
        {
            int? value = CaptainTargetColumns.Integer(reader, column);
            if (value == null || value < StageTimeLimits.MinStageBudgetMinutes || value > StageTimeLimits.MaxStageBudgetMinutes) return null;
            return value;
        }

        internal static DateTime? Date(DbDataReader reader, string column)
        {
            for (int index = 0; index < reader.FieldCount; index++)
            {
                if (!String.Equals(reader.GetName(index), column, StringComparison.OrdinalIgnoreCase)) continue;
                if (reader.IsDBNull(index)) return null;
                object value = reader.GetValue(index);
                if (value is DateTime date) return DateTime.SpecifyKind(date, DateTimeKind.Utc);
                if (DateTime.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime parsed)) return parsed;
                return null;
            }
            return null;
        }
    }
}
