namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Reads the most recent first-response times from <c>stage_outcomes</c> (R17-4.7) on an open connection of either
    /// provider. Stateless and thread safe.
    /// </summary>
    internal static class FirstResponseSampleStore
    {
        internal static async Task<List<long>> ReadRecentAsync(DbConnection connection, string column, string id, int limit, CancellationToken token)
        {
            if (column != "captain_id" && column != "model_endpoint_id") throw new ArgumentOutOfRangeException(nameof(column));
            List<long> samples = new List<long>();
            using DbCommand command = connection.CreateCommand();
            command.CommandText = "SELECT first_response_ms FROM stage_outcomes WHERE " + column + " = @id AND first_response_ms IS NOT NULL "
                + "ORDER BY ended_utc DESC LIMIT " + Math.Clamp(limit, 1, 1000).ToString(CultureInfo.InvariantCulture) + ";";
            CaptainTargetColumns.Add(command, "@id", id);
            using DbDataReader reader = await command.ExecuteReaderAsync(token).ConfigureAwait(false);
            while (await reader.ReadAsync(token).ConfigureAwait(false))
                if (!reader.IsDBNull(0)) samples.Add(Convert.ToInt64(reader.GetValue(0), CultureInfo.InvariantCulture));
            return samples;
        }
    }
}
