namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Lineage persistence, the same SQL for both providers.
    /// </summary>
    internal sealed class LineageMethods : ILineageMethods
    {
        // The stage in front of a mission's title ("[Worker] Add refunds") says how the work ran, not what was asked.
        private static readonly Regex _Stage = new Regex(@"^(\[[^\]]+\]\s*)+", RegexOptions.Compiled);

        private static readonly string _UnfinishedStatuses = String.Join(", ", Enum.GetValues<MissionStatusEnum>().Where(s => !MissionStateMachine.IsTerminal(s)).Select(s => "'" + s + "'"));

        private static readonly string _Unfinished = "(EXISTS (SELECT 1 FROM missions m WHERE m.lineage_id = l.id AND m.status IN (" + _UnfinishedStatuses + "))"
            + " OR EXISTS (SELECT 1 FROM voyages v WHERE v.lineage_id = l.id AND v.status IN ('Open', 'InProgress', 'Building'))"
            + " OR EXISTS (SELECT 1 FROM escalations e WHERE e.lineage_id = l.id AND e.state = 'Open')"
            + " OR EXISTS (SELECT 1 FROM disputes d WHERE d.lineage_id = l.id AND d.state = 'Open')"
            + " OR EXISTS (SELECT 1 FROM lineages c WHERE c.caused_by_lineage_id = l.id AND c.state <> 'Closed'))";

        // A finding somebody still has to answer or decide keeps a lineage from closing by itself. One in work that failed or
        // was cancelled has nobody left to answer it. A person can always close the lineage.
        private const string _HeldByFinding = "EXISTS (SELECT 1 FROM findings f WHERE f.lineage_id = l.id AND (f.state = 'Disputed' OR (f.severity = 'Blocking' AND f.state IN ('Open', 'Reopened')"
            + " AND NOT EXISTS (SELECT 1 FROM voyages w WHERE w.id = f.voyage_id AND w.status IN ('Failed', 'Cancelled')))))";

        private readonly BlackBoxSqlDialect _Sql;

        internal LineageMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<Lineage> CreateAsync(Lineage lineage, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(lineage);
            if (String.IsNullOrEmpty(lineage.RootLineageId)) lineage.RootLineageId = lineage.Id;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO lineages (id, tenant_id, root_kind, root_reference, root_employee_id, root_lineage_id, caused_by_lineage_id, origin_hop, origin_depth, state, turn_count, mission_count, highest_hop, greatest_depth, created_utc, last_activity_utc, closed_utc, closed_by_user_id, trace_parent) "
                    + "VALUES (@id, @tenant_id, @root_kind, @root_reference, @root_employee_id, @root_lineage_id, @caused_by_lineage_id, @origin_hop, @origin_depth, @state, @turn_count, @mission_count, @highest_hop, @greatest_depth, @created_utc, @last_activity_utc, @closed_utc, @closed_by_user_id, @trace_parent);", cmd =>
                {
                    _Sql.Add(cmd, "@id", lineage.Id);
                    _Sql.Add(cmd, "@tenant_id", lineage.TenantId);
                    _Sql.Add(cmd, "@root_kind", lineage.RootKind.ToString());
                    _Sql.Add(cmd, "@root_reference", lineage.RootReference);
                    _Sql.Add(cmd, "@root_employee_id", lineage.RootEmployeeId);
                    _Sql.Add(cmd, "@root_lineage_id", lineage.RootLineageId);
                    _Sql.Add(cmd, "@caused_by_lineage_id", lineage.CausedByLineageId);
                    _Sql.Add(cmd, "@origin_hop", lineage.OriginHop);
                    _Sql.Add(cmd, "@origin_depth", lineage.OriginDepth);
                    _Sql.Add(cmd, "@state", lineage.State.ToString());
                    _Sql.Add(cmd, "@turn_count", lineage.TurnCount);
                    _Sql.Add(cmd, "@mission_count", lineage.MissionCount);
                    _Sql.Add(cmd, "@highest_hop", lineage.HighestHop);
                    _Sql.Add(cmd, "@greatest_depth", lineage.GreatestDepth);
                    _Sql.AddDate(cmd, "@created_utc", lineage.CreatedUtc);
                    _Sql.AddDate(cmd, "@last_activity_utc", lineage.LastActivityUtc);
                    _Sql.AddDate(cmd, "@closed_utc", lineage.ClosedUtc);
                    _Sql.Add(cmd, "@closed_by_user_id", lineage.ClosedByUserId);
                    _Sql.Add(cmd, "@trace_parent", lineage.TraceParent);
                }, token).ConfigureAwait(false);
                foreach (LineagePerson person in lineage.People.DistinctBy(p => p.UserId)) await InsertPersonAsync(conn, tx, lineage.Id, lineage.TenantId, person, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return lineage;
        }

        /// <inheritdoc />
        public async Task<Lineage?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return (await ReadManyAsync("WHERE l.id = @id", "", cmd => _Sql.Add(cmd, "@id", id), token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<Lineage?> FindOpenAsync(string? tenantId, LineageRootKindEnum rootKind, string rootReference, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(rootReference)) throw new ArgumentNullException(nameof(rootReference));
            return (await ReadManyAsync("WHERE l.root_reference = @root_reference AND l.root_kind = @root_kind AND l.tenant_id = @tenant_id AND l.state <> 'Closed'", " ORDER BY l.created_utc DESC, l.id DESC" + _Sql.Page(0, 1), cmd =>
            {
                _Sql.Add(cmd, "@root_reference", rootReference);
                _Sql.Add(cmd, "@root_kind", rootKind.ToString());
                _Sql.Add(cmd, "@tenant_id", tenantId);
            }, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Lineage>> EnumeratePageAsync(EnumerationQuery query, ScopedEnumerationFilter filter, LineageCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            ArgumentNullException.ThrowIfNull(filter);
            query.BindTo(filter, criteria);
            List<string> conditions = new List<string>();
            List<QueryParameter> parameters = new List<QueryParameter>();
            if (filter.RestrictToViewer)
            {
                conditions.Add("id IN (SELECT lineage_id FROM lineage_people WHERE user_id = @viewer_user_id)");
                parameters.Add(new QueryParameter("@viewer_user_id", filter.ViewerUserId));
            }
            Equal(conditions, parameters, "state", criteria?.State?.ToString());
            Equal(conditions, parameters, "root_kind", criteria?.RootKind?.ToString());
            Equal(conditions, parameters, "root_reference", criteria?.RootReference);
            Equal(conditions, parameters, "root_employee_id", criteria?.RootEmployeeId);
            Equal(conditions, parameters, "root_lineage_id", criteria?.RootLineageId);
            Equal(conditions, parameters, "caused_by_lineage_id", criteria?.CausedByLineageId);
            ScopedEnumerationFilter tenant = new ScopedEnumerationFilter { RestrictTenant = filter.RestrictTenant, TenantId = filter.TenantId, ExcludeTenantId = filter.ExcludeTenantId };
            ScopedEnumerationSqlQuery sql = ScopedEnumerationQueryBuilder.Build(query, tenant, false, conditions);
            sql.Parameters.AddRange(parameters);
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM lineages" + sql.Where + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), token).ConfigureAwait(false);
            List<Lineage> page = await ReadManyAsync("WHERE l.id IN (SELECT id FROM (SELECT id FROM lineages" + sql.Where + sql.OrderBy + _Sql.Page(query.Offset, query.Limit) + ") page_ids)", sql.OrderBy,
                cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), token).ConfigureAwait(false);
            return EnumerationResult<Lineage>.Create(query, page, total);
        }

        /// <inheritdoc />
        public async Task<string> SetTraceParentAsync(string id, string traceParent, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            if (String.IsNullOrEmpty(traceParent)) throw new ArgumentNullException(nameof(traceParent));
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE lineages SET trace_parent = @trace_parent WHERE id = @id AND trace_parent IS NULL;", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.Add(cmd, "@trace_parent", traceParent);
            }, token), token).ConfigureAwait(false);
            return (await ReadAsync(id, token).ConfigureAwait(false))?.TraceParent ?? traceParent;
        }

        /// <inheritdoc />
        public Task AddUserAsync(string id, string? tenantId, string userId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => InsertPersonAsync(conn, tx, id, tenantId, new LineagePerson { UserId = userId }, token), token);
        }

        /// <inheritdoc />
        public Task AddWorkAsync(string id, int missions, int turns, int hop, int depth, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx,
                "UPDATE lineages SET mission_count = mission_count + @missions, turn_count = turn_count + @turns, "
                + "highest_hop = CASE WHEN highest_hop < @hop THEN @hop ELSE highest_hop END, greatest_depth = CASE WHEN greatest_depth < @depth THEN @depth ELSE greatest_depth END, "
                + "state = CASE WHEN state = 'Closed' THEN 'Open' ELSE state END, closed_utc = NULL, closed_by_user_id = NULL, last_activity_utc = @now WHERE id = @id;", cmd =>
                {
                    _Sql.Add(cmd, "@id", id);
                    _Sql.Add(cmd, "@missions", missions);
                    _Sql.Add(cmd, "@turns", turns);
                    _Sql.Add(cmd, "@hop", hop);
                    _Sql.Add(cmd, "@depth", depth);
                    _Sql.AddDate(cmd, "@now", DateTime.UtcNow);
                }, token), token);
        }

        /// <inheritdoc />
        public async Task<LineageTotals> ReadTotalsAsync(string rootLineageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(rootLineageId)) throw new ArgumentNullException(nameof(rootLineageId));
            List<LineageTotals> rows = await _Sql.QueryAsync("SELECT COUNT(*) AS lineages, SUM(turn_count) AS turns, SUM(mission_count) AS missions, MAX(highest_hop) AS highest_hop, MAX(greatest_depth) AS greatest_depth FROM lineages WHERE root_lineage_id = @root;",
                cmd => _Sql.Add(cmd, "@root", rootLineageId), reader => new LineageTotals
                {
                    Lineages = (int)BlackBoxSqlDialect.ReadLong(reader["lineages"], 0), Turns = BlackBoxSqlDialect.ReadLong(reader["turns"], 0), Missions = BlackBoxSqlDialect.ReadLong(reader["missions"], 0),
                    HighestHop = (int)BlackBoxSqlDialect.ReadLong(reader["highest_hop"], 0), GreatestDepth = (int)BlackBoxSqlDialect.ReadLong(reader["greatest_depth"], 0)
                }, token).ConfigureAwait(false);
            return rows[0];
        }

        /// <inheritdoc />
        public async Task<bool> CloseAsync(string id, string? userId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE lineages SET state = 'Closed', closed_utc = @now, closed_by_user_id = @user_id WHERE id = @id AND state <> 'Closed';", cmd =>
                {
                    _Sql.Add(cmd, "@id", id);
                    _Sql.Add(cmd, "@user_id", userId);
                    _Sql.AddDate(cmd, "@now", DateTime.UtcNow);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed > 0;
        }

        /// <inheritdoc />
        public async Task<bool> HasUnfinishedWorkAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM lineages l WHERE l.id = @id AND " + _Unfinished + ";", cmd => _Sql.Add(cmd, "@id", id), token).ConfigureAwait(false) > 0;
        }

        /// <inheritdoc />
        public Task<List<string>> EnumerateUnfinishedMissionsAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return _Sql.QueryAsync("SELECT id FROM missions WHERE lineage_id = @id AND status IN (" + _UnfinishedStatuses + ") ORDER BY created_utc, id;", cmd => _Sql.Add(cmd, "@id", id), reader => reader["id"].ToString()!, token);
        }

        /// <inheritdoc />
        public async Task<int> CancelVoyagesAsync(string id, DateTime nowUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) => changed = await _Sql.ExecuteAsync(conn, tx,
                "UPDATE voyages SET status = 'Cancelled', completed_utc = @now, last_update_utc = @now WHERE lineage_id = @id AND status IN ('Open', 'InProgress', 'Building');", cmd =>
                {
                    _Sql.Add(cmd, "@id", id);
                    _Sql.AddDate(cmd, "@now", nowUtc);
                }, token).ConfigureAwait(false), token).ConfigureAwait(false);
            return changed;
        }

        /// <inheritdoc />
        public Task<List<string>> SetFrozenAsync(string rootLineageId, bool frozen, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(rootLineageId)) throw new ArgumentNullException(nameof(rootLineageId));
            return ChangeStateAsync(frozen ? LineageStateEnum.Open : LineageStateEnum.Frozen, frozen ? LineageStateEnum.Frozen : LineageStateEnum.Open,
                "SELECT id FROM lineages WHERE root_lineage_id = @root AND state = @from_state;", cmd => _Sql.Add(cmd, "@root", rootLineageId), token);
        }

        /// <inheritdoc />
        public Task<List<Lineage>> EnumerateFinishedAsync(DateTime quietSinceUtc, int limit, CancellationToken token = default)
        {
            return ReadManyAsync("WHERE l.state = 'Open' AND l.last_activity_utc < @quiet AND NOT " + _Unfinished + " AND NOT " + _HeldByFinding, " ORDER BY l.created_utc, l.id" + _Sql.Page(0, limit),
                cmd => _Sql.AddDate(cmd, "@quiet", quietSinceUtc), token);
        }

        /// <inheritdoc />
        public Task<List<string>> ReopenUnfinishedAsync(CancellationToken token = default)
        {
            return ChangeStateAsync(LineageStateEnum.Closed, LineageStateEnum.Open,
                "SELECT DISTINCT l.id AS id FROM missions m JOIN lineages l ON l.id = m.lineage_id WHERE m.status IN (" + _UnfinishedStatuses + ") AND l.state = @from_state;", null, token);
        }

        /// <inheritdoc />
        public Task<List<Lineage>> EnumerateRootsAsync(DateTime createdBeforeUtc, int limit, CancellationToken token = default)
        {
            return ReadManyAsync("WHERE l.state = 'Open' AND l.id = l.root_lineage_id AND l.created_utc < @before AND (l.root_employee_id IS NOT NULL OR l.highest_hop > 0"
                + " OR EXISTS (SELECT 1 FROM lineages c WHERE c.root_lineage_id = l.id AND c.id <> l.id))", " ORDER BY l.created_utc, l.id" + _Sql.Page(0, limit),
                cmd => _Sql.AddDate(cmd, "@before", createdBeforeUtc), token);
        }

        /// <inheritdoc />
        public async Task<List<string>> EnumerateIdsAsync(string? tenantId, string? rootLineageId, List<string>? rootEmployeeIds, CancellationToken token = default)
        {
            if (rootLineageId != null)
            {
                return await _Sql.QueryAsync("SELECT id FROM lineages WHERE root_lineage_id = @root AND state <> 'Closed';", cmd => _Sql.Add(cmd, "@root", rootLineageId), reader => reader["id"].ToString()!, token).ConfigureAwait(false);
            }

            List<string> ids = new List<string>();
            foreach (string[] chunk in (rootEmployeeIds ?? new List<string>()).Distinct().Chunk(200))
            {
                ids.AddRange(await _Sql.QueryAsync("SELECT id FROM lineages WHERE tenant_id = @tenant_id AND state <> 'Closed' AND root_employee_id IN (" + String.Join(", ", chunk.Select((string _, int i) => "@e" + i)) + ");", cmd =>
                {
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                    for (int i = 0; i < chunk.Length; i++) _Sql.Add(cmd, "@e" + i, chunk[i]);
                }, reader => reader["id"].ToString()!, token).ConfigureAwait(false));
            }

            return ids;
        }

        /// <inheritdoc />
        public Task<List<string>> EnumerateIdsUnderRootAsync(string rootLineageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(rootLineageId)) throw new ArgumentNullException(nameof(rootLineageId));
            return _Sql.QueryAsync("SELECT id FROM lineages WHERE root_lineage_id = @root ORDER BY id;", cmd => _Sql.Add(cmd, "@root", rootLineageId), reader => reader["id"].ToString()!, token);
        }

        /// <inheritdoc />
        public Task<long> CountOpenedAsync(string? tenantId, string rootEmployeeId, DateTime sinceUtc, CancellationToken token = default)
        {
            return CountAsync("SELECT COUNT(*) FROM lineages WHERE root_employee_id = @employee_id AND tenant_id = @tenant_id AND created_utc >= @since AND (root_kind <> 'Person' OR caused_by_lineage_id IS NOT NULL);", tenantId, rootEmployeeId, sinceUtc, token);
        }

        /// <inheritdoc />
        public Task<long> CountMissionsAsync(string? tenantId, string rootEmployeeId, DateTime sinceUtc, CancellationToken token = default)
        {
            return CountAsync("SELECT COUNT(*) FROM lineages l JOIN missions m ON m.lineage_id = l.id WHERE l.root_employee_id = @employee_id AND l.tenant_id = @tenant_id AND l.last_activity_utc >= @since AND m.created_utc >= @since;", tenantId, rootEmployeeId, sinceUtc, token);
        }

        /// <inheritdoc />
        public async Task ReadTitlesAsync(IReadOnlyCollection<Lineage> lineages, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(lineages);
            ILookup<string, Lineage> byId = lineages.ToLookup(l => l.Id, StringComparer.Ordinal);
            foreach (string[] chunk in byId.Select(g => g.Key).Chunk(200))
            {
                await _Sql.QueryAsync("SELECT l.id, (SELECT m.title FROM missions m WHERE m.lineage_id = l.id ORDER BY m.created_utc, m.id LIMIT 1) AS title FROM lineages l WHERE l.id IN ("
                    + String.Join(", ", chunk.Select((string _, int i) => "@l" + i)) + ");", cmd =>
                {
                    for (int i = 0; i < chunk.Length; i++) _Sql.Add(cmd, "@l" + i, chunk[i]);
                }, reader =>
                {
                    string title = _Stage.Replace(BlackBoxSqlDialect.ReadString(reader["title"]) ?? "", "").Trim();
                    foreach (Lineage lineage in byId[reader["id"].ToString()!]) lineage.Title = title.Length == 0 ? null : title;
                    return true;
                }, token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public Task<List<LineageMission>> EnumerateMissionsAsync(string id, int limit, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return _Sql.QueryAsync("SELECT id, title, status, employee_id, voyage_id, hop, lineage_depth, created_utc FROM missions WHERE lineage_id = @id ORDER BY created_utc DESC, id DESC" + _Sql.Page(0, limit) + ";",
                cmd => _Sql.Add(cmd, "@id", id), reader => new LineageMission
                {
                    Id = reader["id"].ToString()!, Title = reader["title"].ToString() ?? "", Status = BlackBoxSqlDialect.ReadEnum(reader["status"], MissionStatusEnum.Pending),
                    EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]), VoyageId = BlackBoxSqlDialect.ReadString(reader["voyage_id"]),
                    Hop = (int)BlackBoxSqlDialect.ReadLong(reader["hop"], 0), Depth = (int)BlackBoxSqlDialect.ReadLong(reader["lineage_depth"], 0), CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow
                }, token);
        }

        private static void Equal(List<string> conditions, List<QueryParameter> parameters, string column, string? value)
        {
            if (value == null) return;
            conditions.Add(column + " = @" + column);
            parameters.Add(new QueryParameter("@" + column, value));
        }

        private Task<long> CountAsync(string sql, string? tenantId, string rootEmployeeId, DateTime sinceUtc, CancellationToken token)
        {
            if (String.IsNullOrEmpty(rootEmployeeId)) throw new ArgumentNullException(nameof(rootEmployeeId));
            return _Sql.ScalarLongAsync(sql, cmd =>
            {
                _Sql.Add(cmd, "@employee_id", rootEmployeeId);
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.AddDate(cmd, "@since", sinceUtc);
            }, token);
        }

        private async Task<List<string>> ChangeStateAsync(LineageStateEnum from, LineageStateEnum to, string select, Action<DbCommand>? bind, CancellationToken token)
        {
            List<string> changed = new List<string>();
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                changed.Clear();
                List<string> ids = await _Sql.QueryAsync(conn, tx, select, cmd =>
                {
                    _Sql.Add(cmd, "@from_state", from.ToString());
                    bind?.Invoke(cmd);
                }, reader => reader["id"].ToString()!, token).ConfigureAwait(false);
                foreach (string id in ids)
                {
                    int rows = await _Sql.ExecuteAsync(conn, tx, "UPDATE lineages SET state = @to_state, closed_utc = NULL, closed_by_user_id = NULL WHERE id = @id AND state = @from_state;", cmd =>
                    {
                        _Sql.Add(cmd, "@id", id);
                        _Sql.Add(cmd, "@from_state", from.ToString());
                        _Sql.Add(cmd, "@to_state", to.ToString());
                    }, token).ConfigureAwait(false);
                    if (rows > 0) changed.Add(id);
                }
            }, token).ConfigureAwait(false);
            return changed;
        }

        private async Task InsertPersonAsync(DbConnection conn, DbTransaction tx, string id, string? tenantId, LineagePerson person, CancellationToken token)
        {
            await _Sql.ExecuteAsync(conn, tx, "INSERT INTO lineage_people (lineage_id, user_id, tenant_id, added_utc) VALUES (@lineage_id, @user_id, @tenant_id, @added_utc) ON CONFLICT (lineage_id, user_id) DO NOTHING;", cmd =>
            {
                _Sql.Add(cmd, "@lineage_id", id);
                _Sql.Add(cmd, "@user_id", person.UserId);
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.AddDate(cmd, "@added_utc", person.AddedUtc);
            }, token).ConfigureAwait(false);
        }

        private async Task<List<Lineage>> ReadManyAsync(string where, string orderBy, Action<DbCommand> bind, CancellationToken token)
        {
            List<Lineage> lineages = await _Sql.QueryAsync("SELECT l.* FROM lineages l " + where + orderBy + ";", bind, FromReader, token).ConfigureAwait(false);
            Dictionary<string, Lineage> byId = lineages.ToDictionary(l => l.Id, StringComparer.Ordinal);
            foreach (string[] chunk in byId.Keys.Chunk(200))
            {
                await _Sql.QueryAsync("SELECT lineage_id, user_id, added_utc FROM lineage_people WHERE lineage_id IN (" + String.Join(", ", chunk.Select((string _, int i) => "@l" + i)) + ") ORDER BY added_utc, user_id;", cmd =>
                {
                    for (int i = 0; i < chunk.Length; i++) _Sql.Add(cmd, "@l" + i, chunk[i]);
                }, reader =>
                {
                    byId[reader["lineage_id"].ToString()!].People.Add(new LineagePerson { UserId = reader["user_id"].ToString()!, AddedUtc = _Sql.ReadDate(reader["added_utc"]) ?? DateTime.UtcNow });
                    return true;
                }, token).ConfigureAwait(false);
            }

            return lineages;
        }

        private Lineage FromReader(DbDataReader reader)
        {
            return new Lineage
            {
                Id = reader["id"].ToString()!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                RootKind = BlackBoxSqlDialect.ReadEnum(reader["root_kind"], LineageRootKindEnum.Person),
                RootReference = BlackBoxSqlDialect.ReadString(reader["root_reference"]),
                RootEmployeeId = BlackBoxSqlDialect.ReadString(reader["root_employee_id"]),
                RootLineageId = reader["root_lineage_id"].ToString()!,
                CausedByLineageId = BlackBoxSqlDialect.ReadString(reader["caused_by_lineage_id"]),
                OriginHop = (int)BlackBoxSqlDialect.ReadLong(reader["origin_hop"], 0),
                OriginDepth = (int)BlackBoxSqlDialect.ReadLong(reader["origin_depth"], 0),
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], LineageStateEnum.Open),
                TurnCount = BlackBoxSqlDialect.ReadLong(reader["turn_count"], 0),
                MissionCount = BlackBoxSqlDialect.ReadLong(reader["mission_count"], 0),
                HighestHop = (int)BlackBoxSqlDialect.ReadLong(reader["highest_hop"], 0),
                GreatestDepth = (int)BlackBoxSqlDialect.ReadLong(reader["greatest_depth"], 0),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastActivityUtc = _Sql.ReadDate(reader["last_activity_utc"]) ?? DateTime.UtcNow,
                ClosedUtc = _Sql.ReadDate(reader["closed_utc"]),
                ClosedByUserId = BlackBoxSqlDialect.ReadString(reader["closed_by_user_id"]),
                TraceParent = BlackBoxSqlDialect.ReadString(reader["trace_parent"])
            };
        }
    }
}
