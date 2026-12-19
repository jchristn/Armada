namespace Armada.Core.Database.Sqlite.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Data.Sqlite;
    using Armada.Core.Database;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// SQLite implementation of tracked-work persistence.
    /// </summary>
    public class TrackedWorkMethods : ITrackedWorkMethods
    {
        #region Private-Members

        private static readonly string _Insert = @"INSERT INTO tracked_work
            (id, tenant_id, user_id, conversation_id, entity_type, entity_id, title, status, state, snapshot_hash, last_change_utc, completed_utc, created_utc, last_update_utc, employee_id, lineage_id, snapshot_json, milestones_json)
            VALUES
            (@id, @tenant_id, @user_id, @conversation_id, @entity_type, @entity_id, @title, @status, @state, @snapshot_hash, @last_change_utc, @completed_utc, @created_utc, @last_update_utc, @employee_id, @lineage_id, @snapshot_json, @milestones_json);";

        private readonly string _ConnectionString;
        private readonly SqliteWriteGate _WriteGate;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">SQLite database driver.</param>
        /// <param name="settings">Database settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when any argument is null.</exception>
        public TrackedWorkMethods(SqliteDatabaseDriver driver, DatabaseSettings settings, LoggingModule logging)
        {
            if (driver == null) throw new ArgumentNullException(nameof(driver));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (logging == null) throw new ArgumentNullException(nameof(logging));
            _ConnectionString = driver.ConnectionString;
            _WriteGate = driver.WriteGate;
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<TrackedWork> CreateOrGetAsync(TrackedWork work, CancellationToken token = default)
        {
            if (work == null) throw new ArgumentNullException(nameof(work));
            if (String.IsNullOrEmpty(work.TenantId)) throw new ArgumentException("TenantId is required.", nameof(work));
            if (String.IsNullOrEmpty(work.ConversationId) && String.IsNullOrEmpty(work.EmployeeId)) throw new ArgumentException("ConversationId or EmployeeId is required.", nameof(work));
            if (String.IsNullOrEmpty(work.EntityId)) throw new ArgumentException("EntityId is required.", nameof(work));

            // The unique index does not cover rows without a conversation, so their id says what they follow.
            if (String.IsNullOrEmpty(work.ConversationId)) work.Id = TrackedWork.IdFor(work.EmployeeId!, work.EntityType, work.EntityId);

            TrackedWork? existing = await ReadByKeyAsync(work, token).ConfigureAwait(false);
            if (existing != null) return existing;

            work.LastUpdateUtc = DateTime.UtcNow;
            try
            {
                await SqliteCommandHelper.WriteAsync(_ConnectionString, _WriteGate, async (SqliteConnection conn, SqliteTransaction tx) =>
                {
                    object? present = await SqliteCommandHelper.ScalarAsync(conn, tx,
                        "SELECT id FROM tracked_work WHERE " + KeyOf(work) + ";",
                        cmd => BindKey(cmd, work), token).ConfigureAwait(false);
                    if (present != null) return;
                    await SqliteCommandHelper.ExecuteAsync(conn, tx, _Insert, cmd => Bind(cmd, work), token).ConfigureAwait(false);
                }, token).ConfigureAwait(false);
            }
            catch (DbException)
            {
                // A concurrent insert of the same (conversation, entity) won the unique index; return that row below.
            }

            TrackedWork? stored = await ReadByKeyAsync(work, token).ConfigureAwait(false);
            if (stored == null) throw new InvalidOperationException("Tracked work for " + work.EntityType + " " + work.EntityId + " could not be stored.");
            return stored;
        }

        /// <inheritdoc />
        public async Task<TrackedWork?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            List<TrackedWork> rows = await SqliteCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM tracked_work WHERE tenant_id = @tenant_id AND id = @id;",
                cmd =>
                {
                    SqliteCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    SqliteCommandHelper.Add(cmd, "@id", id);
                }, FromReader, token).ConfigureAwait(false);
            return rows.FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<TrackedWork> UpdateAsync(TrackedWork work, CancellationToken token = default)
        {
            if (work == null) throw new ArgumentNullException(nameof(work));
            if (String.IsNullOrEmpty(work.TenantId)) throw new ArgumentException("TenantId is required.", nameof(work));

            work.LastUpdateUtc = DateTime.UtcNow;
            await SqliteCommandHelper.WriteAsync(_ConnectionString, _WriteGate, async (SqliteConnection conn, SqliteTransaction tx) =>
            {
                await SqliteCommandHelper.ExecuteAsync(conn, tx,
                    "UPDATE tracked_work SET title = @title, status = @status, state = @state, snapshot_hash = @snapshot_hash, last_change_utc = @last_change_utc, completed_utc = @completed_utc, snapshot_json = @snapshot_json, milestones_json = @milestones_json, last_update_utc = @last_update_utc WHERE tenant_id = @tenant_id AND id = @id;",
                    cmd =>
                    {
                        SqliteCommandHelper.Add(cmd, "@title", work.Title);
                        SqliteCommandHelper.Add(cmd, "@status", work.Status);
                        SqliteCommandHelper.Add(cmd, "@state", work.State.ToString());
                        SqliteCommandHelper.Add(cmd, "@snapshot_hash", work.SnapshotHash);
                        SqliteCommandHelper.Add(cmd, "@snapshot_json", work.SnapshotJson);
                        SqliteCommandHelper.Add(cmd, "@milestones_json", work.MilestonesJson);
                        SqliteCommandHelper.AddDate(cmd, "@last_change_utc", work.LastChangeUtc);
                        SqliteCommandHelper.AddDate(cmd, "@completed_utc", work.CompletedUtc);
                        SqliteCommandHelper.AddDate(cmd, "@last_update_utc", work.LastUpdateUtc);
                        SqliteCommandHelper.Add(cmd, "@tenant_id", work.TenantId);
                        SqliteCommandHelper.Add(cmd, "@id", work.Id);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return work;
        }

        /// <inheritdoc />
        public async Task<List<TrackedWork>> EnumerateByConversationAsync(string tenantId, string conversationId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(conversationId)) throw new ArgumentNullException(nameof(conversationId));

            return await SqliteCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM tracked_work WHERE tenant_id = @tenant_id AND conversation_id = @conversation_id ORDER BY created_utc DESC, id DESC;",
                cmd =>
                {
                    SqliteCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    SqliteCommandHelper.Add(cmd, "@conversation_id", conversationId);
                }, FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<TrackedWork>> EnumerateActiveAsync(CancellationToken token = default)
        {
            return await SqliteCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM tracked_work WHERE state = @state OR milestones_json IS NOT NULL ORDER BY created_utc ASC, id ASC;",
                cmd => SqliteCommandHelper.Add(cmd, "@state", TrackedWorkStateEnum.Active.ToString()),
                FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<TrackedWork>> EnumerateActiveByEntityAsync(TrackedEntityTypeEnum entityType, string entityId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(entityId)) throw new ArgumentNullException(nameof(entityId));

            return await SqliteCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM tracked_work WHERE entity_type = @entity_type AND entity_id = @entity_id AND state = @state ORDER BY created_utc ASC, id ASC;",
                cmd =>
                {
                    SqliteCommandHelper.Add(cmd, "@entity_type", entityType.ToString());
                    SqliteCommandHelper.Add(cmd, "@entity_id", entityId);
                    SqliteCommandHelper.Add(cmd, "@state", TrackedWorkStateEnum.Active.ToString());
                }, FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<TrackedWork>> EnumeratePageByConversationAsync(string tenantId, string conversationId, TrackedWorkStateEnum? state, EnumerationQuery query, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(conversationId)) throw new ArgumentNullException(nameof(conversationId));
            if (query == null) throw new ArgumentNullException(nameof(query));
            query.BindTo(tenantId, conversationId, state);
            string direction = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
            using (SqliteConnection conn = new SqliteProviderConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                return await SqliteBoundedPage.ReadAsync(conn,
                    "FROM tracked_work WHERE tenant_id = @tenant_id AND conversation_id = @conversation_id" + (state.HasValue ? " AND state = @state" : String.Empty),
                    "created_utc " + direction + ", id " + direction,
                    cmd =>
                    {
                        SqliteCommandHelper.Add(cmd, "@tenant_id", tenantId);
                        SqliteCommandHelper.Add(cmd, "@conversation_id", conversationId);
                        if (state.HasValue) SqliteCommandHelper.Add(cmd, "@state", state.Value.ToString());
                    }, FromReader, query, token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task<long> CountByConversationAsync(string tenantId, string conversationId, TrackedWorkStateEnum? state, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(conversationId)) throw new ArgumentNullException(nameof(conversationId));
            using (SqliteConnection conn = new SqliteProviderConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                return await SqliteCommandHelper.CountAsync(conn,
                    "SELECT COUNT(*) FROM tracked_work WHERE tenant_id = @tenant_id AND conversation_id = @conversation_id" + (state.HasValue ? " AND state = @state" : String.Empty) + ";",
                    cmd =>
                    {
                        SqliteCommandHelper.Add(cmd, "@tenant_id", tenantId);
                        SqliteCommandHelper.Add(cmd, "@conversation_id", conversationId);
                        if (state.HasValue) SqliteCommandHelper.Add(cmd, "@state", state.Value.ToString());
                    }, token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task<Dictionary<string, int>> CountByConversationsAsync(string tenantId, IReadOnlyList<string> conversationIds, TrackedWorkStateEnum state, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (conversationIds == null) throw new ArgumentNullException(nameof(conversationIds));
            if (conversationIds.Count == 0) return new Dictionary<string, int>(StringComparer.Ordinal);
            string names = String.Join(", ", conversationIds.Select((id, index) => "@conversation_id" + index));
            List<KeyValuePair<string, int>> rows = await SqliteCommandHelper.QueryAsync(_ConnectionString,
                "SELECT conversation_id, COUNT(*) AS works FROM tracked_work WHERE tenant_id = @tenant_id AND state = @state AND conversation_id IN (" + names + ") GROUP BY conversation_id;",
                cmd =>
                {
                    SqliteCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    SqliteCommandHelper.Add(cmd, "@state", state.ToString());
                    for (int i = 0; i < conversationIds.Count; i++) SqliteCommandHelper.Add(cmd, "@conversation_id" + i, conversationIds[i]);
                }, reader => new KeyValuePair<string, int>(reader.GetString(0), Convert.ToInt32(reader.GetValue(1))), token).ConfigureAwait(false);
            return new Dictionary<string, int>(rows, StringComparer.Ordinal);
        }

        #endregion

        #region Private-Methods

        private static string KeyOf(TrackedWork work)
        {
            return String.IsNullOrEmpty(work.ConversationId) ? "id = @id" : "conversation_id = @conversation_id AND entity_type = @entity_type AND entity_id = @entity_id";
        }

        private async Task<TrackedWork?> ReadByKeyAsync(TrackedWork work, CancellationToken token)
        {
            List<TrackedWork> rows = await SqliteCommandHelper.QueryAsync(_ConnectionString, "SELECT * FROM tracked_work WHERE " + KeyOf(work) + ";", cmd => BindKey(cmd, work), FromReader, token).ConfigureAwait(false);
            return rows.FirstOrDefault();
        }

        private static void BindKey(SqliteCommand cmd, TrackedWork work)
        {
            if (String.IsNullOrEmpty(work.ConversationId))
            {
                SqliteCommandHelper.Add(cmd, "@id", work.Id);
                return;
            }

            SqliteCommandHelper.Add(cmd, "@conversation_id", work.ConversationId);
            SqliteCommandHelper.Add(cmd, "@entity_type", work.EntityType.ToString());
            SqliteCommandHelper.Add(cmd, "@entity_id", work.EntityId);
        }

        private static void Bind(SqliteCommand cmd, TrackedWork work)
        {
            SqliteCommandHelper.Add(cmd, "@id", work.Id);
            SqliteCommandHelper.Add(cmd, "@tenant_id", work.TenantId);
            SqliteCommandHelper.Add(cmd, "@user_id", work.UserId);
            SqliteCommandHelper.Add(cmd, "@conversation_id", String.IsNullOrEmpty(work.ConversationId) ? null : work.ConversationId);
            SqliteCommandHelper.Add(cmd, "@entity_type", work.EntityType.ToString());
            SqliteCommandHelper.Add(cmd, "@entity_id", work.EntityId);
            SqliteCommandHelper.Add(cmd, "@title", work.Title);
            SqliteCommandHelper.Add(cmd, "@status", work.Status);
            SqliteCommandHelper.Add(cmd, "@state", work.State.ToString());
            SqliteCommandHelper.Add(cmd, "@snapshot_hash", work.SnapshotHash);
            SqliteCommandHelper.AddDate(cmd, "@last_change_utc", work.LastChangeUtc);
            SqliteCommandHelper.AddDate(cmd, "@completed_utc", work.CompletedUtc);
            SqliteCommandHelper.AddDate(cmd, "@created_utc", work.CreatedUtc);
            SqliteCommandHelper.AddDate(cmd, "@last_update_utc", work.LastUpdateUtc);
            SqliteCommandHelper.Add(cmd, "@employee_id", work.EmployeeId);
            SqliteCommandHelper.Add(cmd, "@lineage_id", work.LineageId);
            SqliteCommandHelper.Add(cmd, "@snapshot_json", work.SnapshotJson);
            SqliteCommandHelper.Add(cmd, "@milestones_json", work.MilestonesJson);
        }

        private static TrackedWork FromReader(SqliteDataReader reader)
        {
            TrackedWork work = new TrackedWork();
            work.Id = reader["id"].ToString()!;
            work.TenantId = SqliteCommandHelper.ReadString(reader["tenant_id"]);
            work.UserId = SqliteCommandHelper.ReadString(reader["user_id"]);
            work.ConversationId = SqliteCommandHelper.ReadString(reader["conversation_id"]) ?? String.Empty;
            work.EmployeeId = SqliteCommandHelper.ReadString(reader["employee_id"]);
            work.LineageId = SqliteCommandHelper.ReadString(reader["lineage_id"]);
            work.SnapshotJson = SqliteCommandHelper.ReadString(reader["snapshot_json"]);
            work.MilestonesJson = SqliteCommandHelper.ReadString(reader["milestones_json"]);
            work.EntityType = SqliteCommandHelper.ReadEnum(reader["entity_type"], TrackedEntityTypeEnum.Voyage);
            work.EntityId = reader["entity_id"].ToString()!;
            work.Title = reader["title"]?.ToString() ?? String.Empty;
            work.Status = SqliteCommandHelper.ReadString(reader["status"]);
            work.State = SqliteCommandHelper.ReadEnum(reader["state"], TrackedWorkStateEnum.Active);
            work.SnapshotHash = SqliteCommandHelper.ReadString(reader["snapshot_hash"]);
            work.LastChangeUtc = SqliteCommandHelper.ReadNullableDate(reader["last_change_utc"]);
            work.CompletedUtc = SqliteCommandHelper.ReadNullableDate(reader["completed_utc"]);
            work.CreatedUtc = SqliteCommandHelper.ReadDate(reader["created_utc"]);
            work.LastUpdateUtc = SqliteCommandHelper.ReadDate(reader["last_update_utc"]);
            return work;
        }

        #endregion
    }
}
