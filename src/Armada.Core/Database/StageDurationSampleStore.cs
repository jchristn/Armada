namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Reads the most recent completed stage durations per captain and persona from <c>stage_outcomes</c> (R17-5.17) on an
    /// open connection of either provider. Evaluation runs and attempts that did not complete are left out. Stateless and
    /// thread safe.
    /// </summary>
    internal static class StageDurationSampleStore
    {
        internal static async Task<List<StageDurationSample>> ReadRecentAsync(DbConnection connection, string? tenantId, int limit, CancellationToken token)
        {
            List<StageDurationSample> samples = new List<StageDurationSample>();
            using DbCommand command = connection.CreateCommand();
            command.CommandText = "SELECT captain_id, persona, duration_ms FROM ("
                + "SELECT captain_id, persona, duration_ms, ROW_NUMBER() OVER (PARTITION BY captain_id, persona ORDER BY ended_utc DESC) AS rn "
                + "FROM stage_outcomes WHERE disposition = @disposition AND is_evaluation = @is_evaluation AND duration_ms IS NOT NULL AND duration_ms >= 0 "
                + "AND captain_id IS NOT NULL AND persona IS NOT NULL"
                + (String.IsNullOrEmpty(tenantId) ? "" : " AND tenant_id = @tenant_id")
                + ") ranked WHERE rn <= " + Math.Clamp(limit, 1, 1000).ToString(CultureInfo.InvariantCulture) + ";";
            CaptainTargetColumns.Add(command, "@disposition", StageDispositionEnum.Completed.ToString());
            CaptainTargetColumns.Add(command, "@is_evaluation", false);
            if (!String.IsNullOrEmpty(tenantId)) CaptainTargetColumns.Add(command, "@tenant_id", tenantId);
            using DbDataReader reader = await command.ExecuteReaderAsync(token).ConfigureAwait(false);
            while (await reader.ReadAsync(token).ConfigureAwait(false))
            {
                if (reader.IsDBNull(0) || reader.IsDBNull(1) || reader.IsDBNull(2)) continue;
                samples.Add(new StageDurationSample
                {
                    CaptainId = reader.GetString(0),
                    Persona = reader.GetString(1),
                    DurationMs = Convert.ToInt64(reader.GetValue(2), CultureInfo.InvariantCulture)
                });
            }

            return samples;
        }
    }
}
