namespace Armada.PerfSeed
{
    using System;
    using System.Data.Common;
    using System.Globalization;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Microsoft.Data.Sqlite;
    using Npgsql;

    /// <summary>
    /// Seeds what the rollups of Insights count beside the missions: how each finished stage ended and the tokens it took.
    /// </summary>
    internal static class WorkHistorySeeder
    {
        /// <summary>
        /// Seed the outcome and the token usage of a finished mission. Other missions get nothing.
        /// </summary>
        /// <param name="db">Database.</param>
        /// <param name="mission">Mission, as stored.</param>
        /// <param name="random">Source of the spread.</param>
        /// <returns>Task.</returns>
        internal static async Task SeedAsync(DatabaseDriver db, Mission mission, Random random)
        {
            if (!mission.CompletedUtc.HasValue) return;
            DateTime ended = mission.CompletedUtc.Value;
            await db.StageOutcomes.CreateAsync(new StageOutcome
            {
                TenantId = mission.TenantId, UserId = mission.UserId, MissionId = mission.Id, VoyageId = mission.VoyageId, VesselId = mission.VesselId, EmployeeName = mission.EmployeeName, Model = "perf-model",
                Disposition = mission.Status == MissionStatusEnum.Complete ? StageDispositionEnum.Completed : StageDispositionEnum.Failed,
                StartedUtc = mission.StartedUtc, EndedUtc = ended, DurationMs = (long)(ended - mission.StartedUtc!.Value).TotalMilliseconds, CreatedUtc = ended, LastUpdateUtc = ended
            }).ConfigureAwait(false);
            await db.TokenUsage.CreateAsync(new TokenUsageRecord
            {
                TenantId = mission.TenantId, UserId = mission.UserId, Model = "perf-model", Source = "Mission", SourceId = mission.Id, VesselId = mission.VesselId,
                InputTokens = random.Next(10000, 200000), OutputTokens = random.Next(1000, 20000), CreatedUtc = ended
            }).ConfigureAwait(false);
        }

        /// <summary>
        /// Date the tenant back. The rollups start at the day a tenant was created, which would be the day of the run.
        /// </summary>
        /// <param name="settings">Database.</param>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="createdUtc">When it was created.</param>
        /// <returns>Task.</returns>
        internal static async Task BackdateTenantAsync(DatabaseSettings settings, string tenantId, DateTime createdUtc)
        {
            bool sqlite = settings.Type == DatabaseTypeEnum.Sqlite;
            using DbConnection connection = sqlite ? new SqliteConnection(settings.GetConnectionString()) : new NpgsqlConnection(settings.GetConnectionString());
            await connection.OpenAsync().ConfigureAwait(false);
            using DbCommand command = connection.CreateCommand();
            command.CommandText = "UPDATE tenants SET created_utc = @created WHERE id = @id;";
            foreach (string name in new[] { "@created", "@id" })
            {
                DbParameter parameter = command.CreateParameter();
                parameter.ParameterName = name;
                parameter.Value = name == "@id" ? tenantId : sqlite ? createdUtc.ToString("o", CultureInfo.InvariantCulture) : createdUtc;
                command.Parameters.Add(parameter);
            }

            await command.ExecuteNonQueryAsync().ConfigureAwait(false);
        }
    }
}
