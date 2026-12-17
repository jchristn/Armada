namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// A table whose rows name a persona and get an employee id in the upgrade to 2.0 (AG-1.5): the column that holds the
    /// name and the way to the row's tenant. Immutable and thread safe.
    /// </summary>
    internal sealed class LegacyPersonaReference
    {
        /// <summary>
        /// The stages of pipelines.
        /// </summary>
        internal static readonly LegacyPersonaReference Stages = new LegacyPersonaReference("pipeline_stages", "persona_name", "pipelines", "pipeline_id");

        /// <summary>
        /// Every table migration 158 gave an employee_id.
        /// </summary>
        internal static readonly IReadOnlyList<LegacyPersonaReference> All = new List<LegacyPersonaReference>
        {
            new LegacyPersonaReference("missions", "persona", null, null),
            Stages,
            new LegacyPersonaReference("stage_outcomes", "persona", null, null),
            new LegacyPersonaReference("stage_submissions", "persona", null, null),
            new LegacyPersonaReference("handoff_artifacts", "persona", null, null),
            new LegacyPersonaReference("fleet_actions", "persona", null, null),
            new LegacyPersonaReference("fleet_action_runs", "persona", null, null),
            new LegacyPersonaReference("battery_task_results", "persona", null, null),
            new LegacyPersonaReference("model_alerts", "persona", null, null),
            new LegacyPersonaReference("voyage_captain_assignments", "persona", "voyages", "voyage_id")
        };

        private const string _RenamedColumn = "employee_name";
        private const string _Everyone = "*";

        private readonly string _LegacyColumn;
        private readonly string? _Parent;
        private readonly string? _ParentKey;

        /// <summary>
        /// Table name.
        /// </summary>
        internal string Table { get; }

        private LegacyPersonaReference(string table, string legacyColumn, string? parent, string? parentKey)
        {
            Table = table;
            _LegacyColumn = legacyColumn;
            _Parent = parent;
            _ParentKey = parentKey;
        }

        /// <summary>
        /// The column that holds the name: the one of 1.x, or employee_name once a migration has renamed it.
        /// </summary>
        /// <param name="context">Connection and provider.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The column, or null when the table has neither.</returns>
        internal async Task<string?> NameColumnAsync(SchemaStepContext context, CancellationToken token = default)
        {
            if (await context.ColumnExistsAsync(Table, _LegacyColumn, token).ConfigureAwait(false)) return _LegacyColumn;
            return await context.ColumnExistsAsync(Table, _RenamedColumn, token).ConfigureAwait(false) ? _RenamedColumn : null;
        }

        /// <summary>
        /// The names in use, per tenant, on rows that have no employee id yet.
        /// </summary>
        /// <param name="context">Connection and provider.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The names with their row counts, in a stable order.</returns>
        internal async Task<List<LegacyNameUse>> ReadUsesAsync(SchemaStepContext context, CancellationToken token = default)
        {
            string? column = await NameColumnAsync(context, token).ConfigureAwait(false);
            if (column == null) return new List<LegacyNameUse>();
            bool hasId = await context.ColumnExistsAsync(Table, "employee_id", token).ConfigureAwait(false);
            string from = _Parent == null ? Table + " t" : Table + " t JOIN " + _Parent + " p ON p.id = t." + _ParentKey;
            string tenant = (_Parent == null ? "t" : "p") + ".tenant_id";
            List<LegacyNameUse> uses = await context.QueryAsync("SELECT " + tenant + ", t." + column + ", COUNT(*) FROM " + from + " WHERE t." + column + " IS NOT NULL"
                + (hasId ? " AND t.employee_id IS NULL" : "") + " GROUP BY " + tenant + ", t." + column,
                reader => new LegacyNameUse { TenantId = reader.IsDBNull(0) ? null : reader.GetString(0), Name = reader.GetString(1), Rows = reader.GetInt64(2) }, token).ConfigureAwait(false);
            return uses.Where(u => !String.IsNullOrWhiteSpace(u.Name) && u.Name != _Everyone)
                .OrderBy(u => u.TenantId, StringComparer.Ordinal).ThenBy(u => u.Name, StringComparer.Ordinal).ToList();
        }

        /// <summary>
        /// Write the employee id on the rows of one use.
        /// </summary>
        /// <param name="context">Connection, open transaction and provider.</param>
        /// <param name="use">Tenant and name.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Rows filled.</returns>
        internal async Task<int> FillAsync(SchemaStepContext context, LegacyNameUse use, string employeeId, CancellationToken token = default)
        {
            string column = (await NameColumnAsync(context, token).ConfigureAwait(false))!;
            string tenant = "tenant_id " + (use.TenantId == null ? "IS NULL" : "= @tenant_id");
            string ofTenant = _Parent == null ? tenant : _ParentKey + " IN (SELECT id FROM " + _Parent + " WHERE " + tenant + ")";
            return await context.ExecuteAsync("UPDATE " + Table + " SET employee_id = @employee_id WHERE employee_id IS NULL AND " + column + " = @name AND " + ofTenant, (DbCommand command) =>
            {
                SchemaStepContext.Add(command, "@employee_id", employeeId);
                SchemaStepContext.Add(command, "@name", use.Name);
                if (use.TenantId != null) SchemaStepContext.Add(command, "@tenant_id", use.TenantId);
            }, token).ConfigureAwait(false);
        }
    }
}
