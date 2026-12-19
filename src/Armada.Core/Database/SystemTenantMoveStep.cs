namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Localization;

    /// <summary>
    /// The data step of migration 210 (2.0.0). In 1.x the API key acted as system@armada in the tenant ten_system, so the
    /// records the CLI created sit there, where nobody who signs in to 2.0 finds them by name. Every row of every table
    /// with a tenant id moves from ten_system to default, except what belongs to the system identity itself: the tenant
    /// row, the user system@armada with its tokens, codes, devices and page views, and the tenant's limits. A column that
    /// names system@armada as owner keeps it.
    /// <list type="bullet">
    /// <item><description>A name that default has already: a copy of a built-in employee that nothing uses is removed,
    /// every other record gets a free name (<see cref="SystemTenantEmployees"/>, <see cref="SystemTenantNames"/>).</description></item>
    /// <item><description>A person of ten_system whose email default has stays where it is.</description></item>
    /// <item><description>A captain selection policy that default has with the same fingerprint is the same policy: the
    /// decisions of ten_system use the one of default.</description></item>
    /// <item><description>Any other row whose unique key default has already stays in ten_system.</description></item>
    /// </list>
    /// Each such case is a finding of the upgrade report. A second run finds nothing to move. Stateless and thread safe.
    /// </summary>
    internal sealed class SystemTenantMoveStep : ISchemaDataStep
    {
        #region Public-Members

        /// <inheritdoc />
        public string Name => "move the records of the 1.x API key from ten_system to default";

        /// <inheritdoc />
        public int Revision => 1;

        /// <summary>
        /// The tenant of the 1.x API key, as a SQL literal.
        /// </summary>
        internal static readonly string FromLiteral = "'" + Constants.SystemTenantId + "'";

        /// <summary>
        /// The tenant the records move to, as a SQL literal.
        /// </summary>
        internal static readonly string ToLiteral = "'" + Constants.DefaultTenantId + "'";

        /// <summary>
        /// The captain selection policies of ten_system that default has too, each with the one of default.
        /// </summary>
        internal static readonly string SamePolicies = "SELECT s.id, d.id FROM " + _Policies + " s JOIN " + _Policies + " d ON d.fingerprint = s.fingerprint AND d.tenant_id = " + ToLiteral
            + " WHERE s.tenant_id = " + FromLiteral;

        #endregion

        #region Private-Members

        private const string _Policies = "captain_selection_policy_revisions";

        // What stays: the tenant's own limits, and the rows of the people who stay in ten_system.
        private static readonly string _StayingUsers = "SELECT id FROM users WHERE tenant_id = " + FromLiteral;
        private static readonly Dictionary<string, string> _FollowUser = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "credentials", "user_id" },
            { "one_time_codes", "user_id" },
            { "push_devices", "user_id" },
            { "upgrade_report_views", "user_id" },
            { "reveals", "owner_user_id" }
        };

        // The persona tables stay as migration 162 read them, for the closing phase to check against the employees and drop.
        internal static readonly HashSet<string> Stays = new HashSet<string>(StringComparer.Ordinal) { "tenant_entitlements", "personas", "persona_captain_priorities", "persona_escalation_rungs" };

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task RunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (!await context.TableExistsAsync("tenants", token).ConfigureAwait(false)) return;
            long tenants = await context.CountAsync("SELECT COUNT(*) FROM tenants WHERE id IN (" + FromLiteral + ", " + ToLiteral + ")", token).ConfigureAwait(false);
            if (tenants < 2) return;

            SystemTenantLayout layout = await SystemTenantLayout.ReadAsync(context, token).ConfigureAwait(false);
            List<string> tables = layout.TenantTables().Where(t => !Stays.Contains(t)).ToList();
            Dictionary<string, long> before = new Dictionary<string, long>(StringComparer.Ordinal);
            long waiting = 0;
            foreach (string table in tables)
            {
                before[table] = await context.CountAsync("SELECT COUNT(*) FROM " + table, token).ConfigureAwait(false);
                waiting += await context.CountAsync("SELECT COUNT(*) FROM " + table + " WHERE tenant_id = " + FromLiteral + " AND " + Moves(table), token).ConfigureAwait(false);
            }

            if (waiting == 0) return;

            List<UpgradeFinding> findings = new List<UpgradeFinding>();
            await layout.SuspendForeignKeysAsync(context, token).ConfigureAwait(false);
            SystemTenantEmployees employees = new SystemTenantEmployees();
            await employees.RunAsync(context, layout, findings, token).ConfigureAwait(false);
            await employees.FreeHandlesAsync(context, layout, token).ConfigureAwait(false);
            long renamed = employees.Renamed.Count + await SystemTenantNames.RunAsync(context, layout, findings, true, token).ConfigureAwait(false);
            Dictionary<string, long> deleted = new Dictionary<string, long>(employees.Deleted, StringComparer.Ordinal);
            long samePolicies = await JoinSamePoliciesAsync(context, layout, deleted, token).ConfigureAwait(false);

            // People first and their tokens next: what follows a person or a token asks where it went.
            long moved = 0;
            foreach (string table in tables.OrderBy(t => t == "users" ? 0 : t == "credentials" ? 1 : 2).ThenBy(t => t, StringComparer.Ordinal))
                moved += await MoveAsync(context, layout, table, token).ConfigureAwait(false);
            await layout.RestoreForeignKeysAsync(context, token).ConfigureAwait(false);

            List<string> mismatches = new List<string>();
            foreach (string table in tables)
            {
                long after = await context.CountAsync("SELECT COUNT(*) FROM " + table, token).ConfigureAwait(false);
                long expected = before[table] - (deleted.TryGetValue(table, out long gone) ? gone : 0);
                if (after != expected) mismatches.Add(table + ": " + after + " rows, expected " + expected + ".");
                long left = await context.CountAsync("SELECT COUNT(*) FROM " + table + " WHERE tenant_id = " + FromLiteral + " AND " + Moves(table), token).ConfigureAwait(false);
                if (left == 0) continue;
                string collides = layout.Collides(table, ToLiteral);
                long explained = collides.Length == 0 && table != "users" ? 0
                    : await context.CountAsync("SELECT COUNT(*) FROM " + table + " WHERE tenant_id = " + FromLiteral + " AND " + Moves(table) + " AND " + (table == "users" ? SameEmail() : collides), token).ConfigureAwait(false);
                if (explained != left)
                {
                    mismatches.Add(table + ": " + (left - explained) + " rows are still in " + Constants.SystemTenantId + ".");
                    continue;
                }

                findings.Add(table == "users"
                    ? new UpgradeFinding(UpgradeFindingKindEnum.SystemTenantMoved, UpgradeFindingSeverityEnum.Warning, "users",
                        new ServerMessage(UpgradeMessages.UsersStay, "count", left.ToString(System.Globalization.CultureInfo.InvariantCulture), "tenant", Constants.SystemTenantId), left)
                    : new UpgradeFinding(UpgradeFindingKindEnum.SystemTenantMoved, UpgradeFindingSeverityEnum.Warning, table,
                        new ServerMessage(UpgradeMessages.RowsStay, "count", left.ToString(System.Globalization.CultureInfo.InvariantCulture), "table", table, "tenant", Constants.SystemTenantId), left));
            }

            if (mismatches.Count > 0) throw new SchemaVerificationException(Name, mismatches);

            await NameMovedEmployeesAsync(context, employees, token).ConfigureAwait(false);
            UpgradeReportDetail done = new UpgradeReportDetail { Findings = findings };
            done.Counts.Add(new UpgradeCount("records moved from " + Constants.SystemTenantId + " to " + Constants.DefaultTenantId, moved));
            done.Counts.Add(new UpgradeCount("records of " + Constants.SystemTenantId + " renamed in " + Constants.DefaultTenantId, renamed));
            done.Counts.Add(new UpgradeCount("unused copies of built-in employees removed", deleted.TryGetValue("employees", out long removed) ? removed : 0));
            done.Counts.Add(new UpgradeCount("identical captain selection policies joined", samePolicies));
            await UpgradeReportRows.RecordAsync(context, done, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Whether migration 210 has run, so that an employee of ten_system may be in default under another name or gone.
        /// </summary>
        /// <param name="context">Connection and provider.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it has.</returns>
        internal static async Task<bool> HasRunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            return await context.CountAsync("SELECT COUNT(*) FROM schema_migrations WHERE version = " + SystemTenantMoveSchema.Version, token).ConfigureAwait(false) > 0;
        }

        /// <summary>
        /// The condition that a row of a table moves to default, as the check before the upgrade counts it: a name that
        /// default has does not hold a row back, since the row is renamed first.
        /// </summary>
        /// <param name="table">Table.</param>
        /// <param name="layout">Tables and columns.</param>
        /// <returns>The condition.</returns>
        internal static string MovingRows(string table, SystemTenantLayout layout)
        {
            ArgumentNullException.ThrowIfNull(layout);
            string collides = table == "users" ? SameEmail() : SystemTenantNames.Renames(table) ? "" : layout.Collides(table, ToLiteral);
            return "tenant_id = " + FromLiteral + " AND " + Moves(table) + (collides.Length == 0 ? "" : " AND NOT " + collides);
        }

        #endregion

        #region Private-Methods

        // The condition that a row of ten_system in the table moves.
        private static string Moves(string table)
        {
            if (table == "users") return "id <> '" + Constants.SystemUserId + "'";
            if (_FollowUser.TryGetValue(table, out string? column)) return "(" + column + " IS NULL OR " + column + " NOT IN (" + _StayingUsers + "))";
            if (table == "credential_approval_kinds") return "credential_id NOT IN (SELECT id FROM credentials WHERE tenant_id = " + FromLiteral + ")";
            return "1 = 1";
        }

        private static string SameEmail()
        {
            return "EXISTS (SELECT 1 FROM users d WHERE d.tenant_id = " + ToLiteral + " AND LOWER(d.email) = LOWER(users.email))";
        }

        private static async Task<long> MoveAsync(SchemaStepContext context, SystemTenantLayout layout, string table, CancellationToken token)
        {
            string collides = table == "users" ? SameEmail() : layout.Collides(table, ToLiteral);
            return await context.ExecuteAsync("UPDATE " + table + " SET tenant_id = " + ToLiteral + " WHERE tenant_id = " + FromLiteral + " AND " + Moves(table)
                + (collides.Length == 0 ? "" : " AND NOT " + collides), token).ConfigureAwait(false);
        }

        // A policy revision is identified by its fingerprint: the one default has with the same fingerprint holds the same values.
        private static async Task<long> JoinSamePoliciesAsync(SchemaStepContext context, SystemTenantLayout layout, Dictionary<string, long> deleted, CancellationToken token)
        {
            const string policies = _Policies;
            if (!layout.Has(policies, "fingerprint") || !layout.Has("captain_selection_decisions", "policy_revision_id")) return 0;
            List<string[]> same = await context.QueryAsync(SamePolicies, reader => new[] { Convert.ToString(reader[0])!, Convert.ToString(reader[1])! }, token).ConfigureAwait(false);
            foreach (string[] pair in same)
            {
                await context.ExecuteAsync("UPDATE captain_selection_decisions SET policy_revision_id = @to WHERE tenant_id = " + FromLiteral + " AND policy_revision_id = @from", command =>
                {
                    SchemaStepContext.Add(command, "@to", pair[1]);
                    SchemaStepContext.Add(command, "@from", pair[0]);
                }, token).ConfigureAwait(false);
                await context.ExecuteAsync("DELETE FROM " + policies + " WHERE id = @id", command => SchemaStepContext.Add(command, "@id", pair[0]), token).ConfigureAwait(false);
            }

            deleted[policies] = same.Count;
            return same.Count;
        }

        // The upgrade report says which employee each persona became: it names the tenant and the name they have now.
        private static async Task NameMovedEmployeesAsync(SchemaStepContext context, SystemTenantEmployees employees, CancellationToken token)
        {
            UpgradeReport? report = await UpgradeReportRows.ReadLatestAsync(context, token).ConfigureAwait(false);
            if (report == null || report.Status == UpgradeReportStatusEnum.Completed) return;
            bool changed = false;
            foreach (UpgradeMovedEmployee entry in report.Detail.Employees.Where(e => String.Equals(e.TenantId, Constants.SystemTenantId, StringComparison.Ordinal)))
            {
                long stays = await context.CountAsync("SELECT COUNT(*) FROM employees WHERE tenant_id = " + FromLiteral + " AND id = '" + entry.EmployeeId.Replace("'", "''", StringComparison.Ordinal) + "'", token).ConfigureAwait(false);
                if (stays > 0) continue;
                entry.TenantId = Constants.DefaultTenantId;
                if (employees.Renamed.TryGetValue(entry.EmployeeId, out string? name)) entry.EmployeeName = name;
                changed = true;
            }

            if (changed) await UpgradeReportRows.SaveAsync(context, report, token).ConfigureAwait(false);
        }

        #endregion
    }
}
