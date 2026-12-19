namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;

    /// <summary>
    /// Reads about the employees of a tenant for the organization advice and stage resolution, the same SQL for both providers.
    /// </summary>
    internal sealed class OrganizationReadMethods : IOrganizationReadMethods
    {
        // The statuses of a mission that still runs or waits to run.
        private const string _OpenStatuses = "'Pending', 'Assigned', 'InProgress', 'WorkProduced', 'PullRequestOpen', 'Testing', 'Review', 'Blocked', 'Verifying', 'WaitingForApproval', 'AwaitingAnswer', 'AwaitingAmendment'";
        private const int _Chunk = 200;
        private readonly BlackBoxSqlDialect _Sql;

        internal OrganizationReadMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<Dictionary<string, int>> CountOpenMissionsAsync(string tenantId, IReadOnlyCollection<string> employeeIds, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            ArgumentNullException.ThrowIfNull(employeeIds);
            Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
            List<string> ids = employeeIds.Where(i => !String.IsNullOrEmpty(i)).Distinct(StringComparer.Ordinal).ToList();
            for (int start = 0; start < ids.Count; start += _Chunk)
            {
                List<string> chunk = ids.Skip(start).Take(_Chunk).ToList();
                string names = String.Join(", ", chunk.Select((id, index) => "@e" + index));
                List<KeyValuePair<string, int>> rows = await _Sql.QueryAsync("SELECT employee_id, COUNT(*) AS open_count FROM missions WHERE tenant_id = @tenant_id AND employee_id IN (" + names
                    + ") AND status IN (" + _OpenStatuses + ") GROUP BY employee_id;", cmd =>
                {
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                    for (int index = 0; index < chunk.Count; index++) _Sql.Add(cmd, "@e" + index, chunk[index]);
                }, reader => new KeyValuePair<string, int>(reader["employee_id"].ToString()!, (int)BlackBoxSqlDialect.ReadLong(reader["open_count"], 0)), token).ConfigureAwait(false);
                foreach (KeyValuePair<string, int> row in rows) counts[row.Key] = row.Value;
            }

            return counts;
        }

        /// <inheritdoc />
        public async Task<Dictionary<string, DateTime>> ReadLastWorkAsync(string tenantId, DateTime sinceUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            Dictionary<string, DateTime> last = new Dictionary<string, DateTime>(StringComparer.Ordinal);
            foreach (string table in new[] { "missions", "turns" })
            {
                List<KeyValuePair<string, DateTime?>> rows = await _Sql.QueryAsync("SELECT employee_id, MAX(created_utc) AS last_utc FROM " + table
                    + " WHERE tenant_id = @tenant_id AND employee_id IS NOT NULL AND created_utc >= @since GROUP BY employee_id;", cmd =>
                {
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                    _Sql.AddDate(cmd, "@since", sinceUtc);
                }, reader => new KeyValuePair<string, DateTime?>(reader["employee_id"].ToString()!, _Sql.ReadDate(reader["last_utc"])), token).ConfigureAwait(false);
                foreach (KeyValuePair<string, DateTime?> row in rows)
                {
                    DateTime when = row.Value ?? sinceUtc;
                    if (!last.TryGetValue(row.Key, out DateTime seen) || when > seen) last[row.Key] = when;
                }
            }

            return last;
        }

        /// <inheritdoc />
        public async Task<Dictionary<string, string>> ReadContentHashesAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            List<KeyValuePair<string, string>> rows = await _Sql.QueryAsync("SELECT e.id AS employee_id, r.content_hash AS content_hash FROM employees e JOIN employee_revisions r ON r.id = e.current_revision_id "
                + "WHERE e.tenant_id = @tenant_id AND e.status <> 'Retired';", cmd => _Sql.Add(cmd, "@tenant_id", tenantId),
                reader => new KeyValuePair<string, string>(reader["employee_id"].ToString()!, reader["content_hash"].ToString() ?? ""), token).ConfigureAwait(false);
            return rows.Where(r => r.Value.Length > 0).ToDictionary(r => r.Key, r => r.Value, StringComparer.Ordinal);
        }
    }
}
