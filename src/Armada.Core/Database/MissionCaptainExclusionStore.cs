namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Reads and writes <c>mission_captain_exclusions</c> (migration 152) on an open connection of either provider.
    /// Stateless and thread safe.
    /// </summary>
    internal static class MissionCaptainExclusionStore
    {
        internal static async Task AddAsync(DbConnection connection, bool isoText, string missionId, string captainId, string? reason, CancellationToken token)
        {
            using DbCommand command = connection.CreateCommand();
            command.CommandText = "INSERT INTO " + StageTimeSettingsSchema.ExclusionsTable + " (mission_id, captain_id, reason, created_utc) "
                + "VALUES (@mission_id, @captain_id, @reason, @created_utc) "
                + "ON CONFLICT (mission_id, captain_id) DO UPDATE SET reason = @reason;";
            CaptainTargetColumns.Add(command, "@mission_id", missionId);
            CaptainTargetColumns.Add(command, "@captain_id", captainId);
            CaptainTargetColumns.Add(command, "@reason", reason == null ? null : (reason.Length > 512 ? reason.Substring(0, 512) : reason));
            DateTime now = DateTime.UtcNow;
            CaptainTargetColumns.Add(command, "@created_utc", isoText ? Armada.Core.Database.Sqlite.SqliteDatabaseDriver.ToIso8601(now) : (object)DateTime.SpecifyKind(now, DateTimeKind.Unspecified));
            await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
        }

        internal static async Task<List<MissionCaptainExclusion>> ReadAsync(DbConnection connection, string missionId, CancellationToken token)
        {
            List<MissionCaptainExclusion> result = new List<MissionCaptainExclusion>();
            using DbCommand command = connection.CreateCommand();
            command.CommandText = "SELECT mission_id, captain_id, reason, created_utc FROM " + StageTimeSettingsSchema.ExclusionsTable
                + " WHERE mission_id = @mission_id ORDER BY created_utc, captain_id;";
            CaptainTargetColumns.Add(command, "@mission_id", missionId);
            using DbDataReader reader = await command.ExecuteReaderAsync(token).ConfigureAwait(false);
            while (await reader.ReadAsync(token).ConfigureAwait(false))
            {
                MissionCaptainExclusion exclusion = new MissionCaptainExclusion();
                exclusion.MissionId = Convert.ToString(reader.GetValue(0), CultureInfo.InvariantCulture) ?? missionId;
                exclusion.CaptainId = Convert.ToString(reader.GetValue(1), CultureInfo.InvariantCulture) ?? "";
                exclusion.Reason = reader.IsDBNull(2) ? null : Convert.ToString(reader.GetValue(2), CultureInfo.InvariantCulture);
                object created = reader.GetValue(3);
                if (created is DateTime date) exclusion.CreatedUtc = DateTime.SpecifyKind(date, DateTimeKind.Utc);
                else if (DateTime.TryParse(Convert.ToString(created, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime parsed)) exclusion.CreatedUtc = parsed;
                result.Add(exclusion);
            }
            return result;
        }
    }
}
