namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data;
    using System.Data.Common;
    using System.Globalization;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// The SQL of upgrade_reports (AG-1.7), used by the data steps inside their own transaction and by
    /// <see cref="UpgradeReportMethods"/>. Stateless and thread safe.
    /// </summary>
    internal static class UpgradeReportRows
    {
        private const int _LastBefore20 = Armada.Core.Services.MigrationBackupService.LastSchemaVersionBefore20;
        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

        /// <summary>
        /// The report that began last.
        /// </summary>
        /// <param name="context">Connection and provider.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The report, or null when there is none or the table does not exist yet.</returns>
        internal static async Task<UpgradeReport?> ReadLatestAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (!await context.TableExistsAsync(UpgradeReportsSchema.Table, token).ConfigureAwait(false)) return null;
            List<UpgradeReport> rows = await context.QueryAsync("SELECT * FROM upgrade_reports ORDER BY started_utc DESC, id DESC LIMIT 1", reader => FromReader(context, reader), token).ConfigureAwait(false);
            return rows.FirstOrDefault();
        }

        /// <summary>
        /// The report of the upgrade in progress, or a new one that says which schema the database came from.
        /// </summary>
        /// <param name="context">Connection and provider.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The report. A new one is not stored yet.</returns>
        internal static async Task<UpgradeReport> OpenAsync(SchemaStepContext context, CancellationToken token = default)
        {
            UpgradeReport? latest = await ReadLatestAsync(context, token).ConfigureAwait(false);
            if (latest != null && latest.Status != UpgradeReportStatusEnum.Completed) return latest;
            if (latest != null) return new UpgradeReport { FromSchemaVersion = latest.ToSchemaVersion, FromProductVersion = latest.ToProductVersion, ToProductVersion = Constants.ProductVersion };
            long from = await context.CountAsync("SELECT COALESCE(MAX(version), 0) FROM schema_migrations WHERE version <= " + _LastBefore20, token).ConfigureAwait(false);
            return new UpgradeReport { FromSchemaVersion = (int)from, FromProductVersion = ReleaseOf((int)from), ToProductVersion = Constants.ProductVersion };
        }

        /// <summary>
        /// The 1.x release that left a schema version.
        /// </summary>
        /// <param name="schemaVersion">Schema version.</param>
        /// <returns>The release, or null when the version belongs to none.</returns>
        internal static string? ReleaseOf(int schemaVersion)
        {
            if (schemaVersion == _LastBefore20) return "1.8.0";
            return schemaVersion == _LastBefore20 - 1 ? "1.7.0" : null;
        }

        /// <summary>
        /// Store a report, new or changed.
        /// </summary>
        /// <param name="context">Connection, open transaction and provider.</param>
        /// <param name="report">Report.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        internal static async Task SaveAsync(SchemaStepContext context, UpgradeReport report, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(report);
            int updated = await context.ExecuteAsync("UPDATE upgrade_reports SET from_schema_version = @from_schema_version, to_schema_version = @to_schema_version, "
                + "from_product_version = @from_product_version, to_product_version = @to_product_version, status = @status, failure_reason = @failure_reason, "
                + "report_json = @report_json, started_utc = @started_utc, completed_utc = @completed_utc WHERE id = @id", command => Bind(context, command, report), token).ConfigureAwait(false);
            if (updated > 0) return;
            await context.ExecuteAsync("INSERT INTO upgrade_reports (id, from_schema_version, to_schema_version, from_product_version, to_product_version, status, failure_reason, report_json, started_utc, completed_utc) "
                + "VALUES (@id, @from_schema_version, @to_schema_version, @from_product_version, @to_product_version, @status, @failure_reason, @report_json, @started_utc, @completed_utc)",
                command => Bind(context, command, report), token).ConfigureAwait(false);
        }

        /// <summary>
        /// Add what a data step did to the report of the upgrade in progress. A step that found nothing to do writes
        /// nothing, and a step that runs again after the upgrade writes only when it changed a row.
        /// </summary>
        /// <param name="context">Connection, open transaction and provider.</param>
        /// <param name="step">What the step did.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        internal static async Task RecordAsync(SchemaStepContext context, UpgradeReportDetail step, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(step);
            bool changed = step.Employees.Count > 0 || step.Counts.Any(c => c.Count > 0);
            if (!changed && step.Findings.Count == 0 && step.Dropped.Count == 0) return;
            UpgradeReport? latest = await ReadLatestAsync(context, token).ConfigureAwait(false);

            // A new database runs the same steps and has no report. What is dropped there never held anything.
            if (!changed && step.Findings.Count == 0 && latest == null) return;
            if (!changed && latest != null && latest.Status == UpgradeReportStatusEnum.Completed) return;
            UpgradeReport report = await OpenAsync(context, token).ConfigureAwait(false);
            Merge(report.Detail, step);
            await SaveAsync(context, report, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Add one set of details to another. Counts of the same name are summed and a finding is kept once.
        /// </summary>
        /// <param name="target">Details to extend.</param>
        /// <param name="added">Details to add.</param>
        internal static void Merge(UpgradeReportDetail target, UpgradeReportDetail added)
        {
            target.Employees.AddRange(added.Employees.Where(e => !target.Employees.Any(t => t.PersonaId == e.PersonaId)));
            foreach (UpgradeCount count in added.Counts.Where(c => c.Count > 0))
            {
                UpgradeCount? same = target.Counts.FirstOrDefault(c => c.Name == count.Name);
                if (same == null) target.Counts.Add(count);
                else same.Count += count.Count;
            }

            foreach (UpgradeFinding finding in added.Findings)
            {
                target.Findings.RemoveAll(f => f.Kind == finding.Kind && f.Subject == finding.Subject);
                target.Findings.Add(finding);
            }

            target.Dropped = target.Dropped.Union(added.Dropped).ToList();
        }

        private static void Bind(SchemaStepContext context, DbCommand command, UpgradeReport report)
        {
            SchemaStepContext.Add(command, "@id", report.Id);
            AddNumber(command, "@from_schema_version", report.FromSchemaVersion);
            AddNumber(command, "@to_schema_version", report.ToSchemaVersion);
            SchemaStepContext.Add(command, "@from_product_version", report.FromProductVersion);
            SchemaStepContext.Add(command, "@to_product_version", report.ToProductVersion);
            SchemaStepContext.Add(command, "@status", report.Status.ToString());
            SchemaStepContext.Add(command, "@failure_reason", report.FailureReason);
            UpgradeReportBounds.Apply(report.Detail);
            SchemaStepContext.Add(command, "@report_json", JsonSerializer.Serialize(report.Detail, _Json));
            context.AddDate(command, "@started_utc", report.StartedUtc);
            context.AddDate(command, "@completed_utc", report.CompletedUtc);
        }

        private static void AddNumber(DbCommand command, string name, int? value)
        {
            if (value.HasValue) SchemaStepContext.Add(command, name, value.Value);
            else SchemaStepContext.AddNull(command, name, DbType.Int32);
        }

        private static UpgradeReport FromReader(SchemaStepContext context, DbDataReader reader)
        {
            string? json = BlackBoxSqlDialect.ReadString(reader["report_json"]);
            return new UpgradeReport
            {
                Id = Convert.ToString(reader["id"], CultureInfo.InvariantCulture)!,
                FromSchemaVersion = BlackBoxSqlDialect.ReadNullableInt(reader["from_schema_version"]),
                ToSchemaVersion = BlackBoxSqlDialect.ReadNullableInt(reader["to_schema_version"]),
                FromProductVersion = BlackBoxSqlDialect.ReadString(reader["from_product_version"]),
                ToProductVersion = BlackBoxSqlDialect.ReadString(reader["to_product_version"]),
                Status = BlackBoxSqlDialect.ReadEnum(reader["status"], UpgradeReportStatusEnum.Running),
                FailureReason = BlackBoxSqlDialect.ReadString(reader["failure_reason"]),
                StartedUtc = context.ReadDate(reader["started_utc"]) ?? DateTime.UtcNow,
                CompletedUtc = context.ReadDate(reader["completed_utc"]),
                Detail = json == null ? new UpgradeReportDetail() : JsonSerializer.Deserialize<UpgradeReportDetail>(json, _Json) ?? new UpgradeReportDetail()
            };
        }
    }
}
