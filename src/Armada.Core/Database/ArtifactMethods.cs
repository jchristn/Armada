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
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Artifacts, their attachments and their database bytes, the same SQL for both providers. Thread safe.
    /// </summary>
    internal sealed class ArtifactMethods : IArtifactMethods
    {
        private const string _Table = ArtifactsSchema.Table;
        private const string _Attachments = ArtifactsSchema.AttachmentsTable;
        private const string _Contents = ArtifactsSchema.ContentsTable;
        private const string _Columns = "id, tenant_id, user_id, name, media_type, size_bytes, sha256, origin, run_id, mission_id, run_token_id, "
            + "storage_target, storage_key, retention_days, expires_utc, written_by_agent, created_utc";
        private static readonly string _Select = _Columns + AttributionColumns.Names(AttributionColumns.All);
        private readonly BlackBoxSqlDialect _Sql;

        internal ArtifactMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<Artifact> CreateAsync(Artifact artifact, IReadOnlyList<ArtifactAttachment> attachments, byte[]? data, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(artifact);
            ArgumentNullException.ThrowIfNull(attachments);
            string values = "@" + String.Join(", @", _Columns.Split(", "));
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (" + _Columns + AttributionColumns.Names(AttributionColumns.All) + ") VALUES (" + values
                    + AttributionColumns.Values(AttributionColumns.All) + ");", cmd =>
                    {
                        Bind(cmd, artifact);
                        AttributionColumns.Bind(cmd, AttributionColumns.All, artifact, artifact.MissionId, null);
                    }, token).ConfigureAwait(false);
                if (data != null)
                {
                    await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Contents + " (artifact_id, data) VALUES (@artifact_id, @data);", cmd =>
                    {
                        _Sql.Add(cmd, "@artifact_id", artifact.Id);
                        _Sql.AddBlob(cmd, "@data", data);
                    }, token).ConfigureAwait(false);
                }

                foreach (ArtifactAttachment attachment in attachments)
                    await InsertAttachmentAsync(conn, tx, attachment, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return artifact;
        }

        /// <inheritdoc />
        public async Task<Artifact?> ReadAsync(string? tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            string where = tenantId == null ? "id = @id" : "id = @id AND tenant_id = @tenant_id";
            return (await _Sql.QueryAsync("SELECT " + _Select + " FROM " + _Table + " WHERE " + where + ";", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                if (tenantId != null) _Sql.Add(cmd, "@tenant_id", tenantId);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<byte[]?> ReadContentAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            List<byte[]?> rows = await _Sql.QueryAsync("SELECT data FROM " + _Contents + " WHERE artifact_id = @id;", cmd => _Sql.Add(cmd, "@id", id),
                reader => BlackBoxSqlDialect.ReadBlob(reader["data"]), token).ConfigureAwait(false);
            return rows.FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task AttachAsync(ArtifactAttachment attachment, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(attachment);
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => InsertAttachmentAsync(conn, tx, attachment, token), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<List<ArtifactAttachment>> ReadAttachmentsAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return _Sql.QueryAsync("SELECT artifact_id, kind, target_id, tenant_id, created_utc FROM " + _Attachments + " WHERE artifact_id = @id ORDER BY created_utc;",
                cmd => _Sql.Add(cmd, "@id", id), reader => new ArtifactAttachment
                {
                    ArtifactId = reader["artifact_id"].ToString()!,
                    Kind = BlackBoxSqlDialect.ReadEnum(reader["kind"], ArtifactAttachmentKindEnum.Mission),
                    TargetId = BlackBoxSqlDialect.ReadString(reader["target_id"]) ?? "",
                    TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                    CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow
                }, token);
        }

        /// <inheritdoc />
        public async Task<List<Artifact>> EnumerateAttachedToMissionsAsync(IReadOnlyCollection<string> missionIds, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(missionIds);
            List<string> ids = missionIds.Where(i => !String.IsNullOrEmpty(i)).Distinct(StringComparer.Ordinal).Take(200).ToList();
            if (ids.Count == 0) return new List<Artifact>();
            string names = String.Join(", ", ids.Select((_, i) => "@m" + i));
            return await _Sql.QueryAsync("SELECT " + String.Join(", ", _Select.Split(", ").Select(c => "a." + c)) + " FROM " + _Table + " a WHERE a.id IN (SELECT artifact_id FROM "
                + _Attachments + " WHERE kind = @kind AND target_id IN (" + names + ")) ORDER BY a.created_utc;", cmd =>
                {
                    _Sql.Add(cmd, "@kind", ArtifactAttachmentKindEnum.Mission.ToString());
                    for (int i = 0; i < ids.Count; i++) _Sql.Add(cmd, "@m" + i, ids[i]);
                }, FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<List<Artifact>> EnumerateAttachedAsync(ArtifactAttachmentKindEnum kind, string targetId, int limit, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(targetId)) throw new ArgumentNullException(nameof(targetId));
            return _Sql.QueryAsync("SELECT " + _Select + " FROM " + _Table + " WHERE id IN (SELECT artifact_id FROM " + _Attachments + " WHERE kind = @kind AND target_id = @target_id) ORDER BY created_utc, id"
                + _Sql.Page(0, Math.Max(1, limit)) + ";", cmd =>
                {
                    _Sql.Add(cmd, "@kind", kind.ToString());
                    _Sql.Add(cmd, "@target_id", targetId);
                }, FromReader, token);
        }

        /// <inheritdoc />
        public async Task<bool> DeleteAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            int deleted = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Attachments + " WHERE artifact_id = @id;", cmd => _Sql.Add(cmd, "@id", id), token).ConfigureAwait(false);
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Contents + " WHERE artifact_id = @id;", cmd => _Sql.Add(cmd, "@id", id), token).ConfigureAwait(false);
                deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Table + " WHERE id = @id;", cmd => _Sql.Add(cmd, "@id", id), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted > 0;
        }

        /// <inheritdoc />
        public Task<long> SumBytesByLineageAsync(string lineageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(lineageId)) throw new ArgumentNullException(nameof(lineageId));
            return _Sql.ScalarLongAsync("SELECT COALESCE(SUM(size_bytes), 0) FROM " + _Table + " WHERE lineage_id = @lineage_id;", cmd => _Sql.Add(cmd, "@lineage_id", lineageId), token);
        }

        /// <inheritdoc />
        public Task<long> SumBytesByTenantAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return _Sql.ScalarLongAsync("SELECT COALESCE(SUM(size_bytes), 0) FROM " + _Table + " WHERE tenant_id = @tenant_id;", cmd => _Sql.Add(cmd, "@tenant_id", tenantId), token);
        }

        /// <inheritdoc />
        public Task<List<Artifact>> EnumerateExpiredAsync(DateTime utcNow, int limit, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT " + _Select + " FROM " + _Table + " WHERE expires_utc IS NOT NULL AND expires_utc <= @now ORDER BY expires_utc, id" + _Sql.Page(0, Math.Max(1, limit)) + ";",
                cmd => _Sql.AddDate(cmd, "@now", utcNow), FromReader, token);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Artifact>> EnumerateAsync(EnumerationQuery query, string? tenantId, string? lineageId = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            List<string> conditions = new List<string>();
            if (tenantId != null) conditions.Add("tenant_id = @tenant_id");
            if (lineageId != null) conditions.Add("lineage_id = @lineage_id");
            if (!String.IsNullOrEmpty(query.MissionId))
                conditions.Add("(mission_id = @mission_id OR id IN (SELECT artifact_id FROM " + _Attachments + " WHERE kind = @mission_kind AND target_id = @mission_id))");
            if (!String.IsNullOrEmpty(query.LineageId)) conditions.Add("lineage_id = @of_lineage_id");
            if (!String.IsNullOrEmpty(query.ConversationId))
                conditions.Add("(run_id IN (SELECT id FROM turns WHERE conversation_id = @conversation_id) OR id IN (SELECT artifact_id FROM " + _Attachments
                    + " WHERE kind = @turn_kind AND target_id IN (SELECT id FROM turns WHERE conversation_id = @conversation_id)))");
            if (!String.IsNullOrEmpty(query.Employee)) conditions.Add("employee_id = @employee_id");
            if (query.CreatedAfter.HasValue) conditions.Add("created_utc > @created_after");
            if (query.CreatedBefore.HasValue) conditions.Add("created_utc < @created_before");
            string where = conditions.Count > 0 ? " WHERE " + String.Join(" AND ", conditions) : "";
            string direction = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
            Action<DbCommand> bind = cmd =>
            {
                if (tenantId != null) _Sql.Add(cmd, "@tenant_id", tenantId);
                if (lineageId != null) _Sql.Add(cmd, "@lineage_id", lineageId);
                if (!String.IsNullOrEmpty(query.MissionId))
                {
                    _Sql.Add(cmd, "@mission_id", query.MissionId);
                    _Sql.Add(cmd, "@mission_kind", ArtifactAttachmentKindEnum.Mission.ToString());
                }
                if (!String.IsNullOrEmpty(query.LineageId)) _Sql.Add(cmd, "@of_lineage_id", query.LineageId);
                if (!String.IsNullOrEmpty(query.ConversationId))
                {
                    _Sql.Add(cmd, "@conversation_id", query.ConversationId);
                    _Sql.Add(cmd, "@turn_kind", ArtifactAttachmentKindEnum.Turn.ToString());
                }
                if (!String.IsNullOrEmpty(query.Employee)) _Sql.Add(cmd, "@employee_id", query.Employee);
                if (query.CreatedAfter.HasValue) _Sql.AddDate(cmd, "@created_after", query.CreatedAfter);
                if (query.CreatedBefore.HasValue) _Sql.AddDate(cmd, "@created_before", query.CreatedBefore);
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + where + ";", bind, token).ConfigureAwait(false);
            List<Artifact> page = await _Sql.QueryAsync("SELECT " + _Select + " FROM " + _Table + where + " ORDER BY created_utc " + direction + ", id " + direction
                + _Sql.Page(query.Offset, query.Limit) + ";", bind, FromReader, token).ConfigureAwait(false);
            return EnumerationResult<Artifact>.Create(query, page, total);
        }

        private async Task InsertAttachmentAsync(DbConnection conn, DbTransaction tx, ArtifactAttachment attachment, CancellationToken token)
        {
            long exists = await _Sql.ScalarLongAsync(conn, tx, "SELECT COUNT(*) FROM " + _Attachments + " WHERE artifact_id = @artifact_id AND kind = @kind AND target_id = @target_id;",
                cmd => BindAttachment(cmd, attachment), token).ConfigureAwait(false);
            if (exists > 0) return;
            await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Attachments + " (artifact_id, kind, target_id, tenant_id, created_utc) VALUES (@artifact_id, @kind, @target_id, @tenant_id, @created_utc);",
                cmd => BindAttachment(cmd, attachment), token).ConfigureAwait(false);
        }

        private void BindAttachment(DbCommand cmd, ArtifactAttachment attachment)
        {
            _Sql.Add(cmd, "@artifact_id", attachment.ArtifactId);
            _Sql.Add(cmd, "@kind", attachment.Kind.ToString());
            _Sql.Add(cmd, "@target_id", attachment.TargetId);
            _Sql.Add(cmd, "@tenant_id", attachment.TenantId);
            _Sql.AddDate(cmd, "@created_utc", attachment.CreatedUtc);
        }

        private void Bind(DbCommand cmd, Artifact artifact)
        {
            _Sql.Add(cmd, "@id", artifact.Id);
            _Sql.Add(cmd, "@tenant_id", artifact.TenantId);
            _Sql.Add(cmd, "@user_id", artifact.UserId);
            _Sql.Add(cmd, "@name", artifact.Name);
            _Sql.Add(cmd, "@media_type", artifact.MediaType);
            _Sql.Add(cmd, "@size_bytes", artifact.SizeBytes);
            _Sql.Add(cmd, "@sha256", artifact.Sha256);
            _Sql.Add(cmd, "@origin", artifact.Origin.ToString());
            _Sql.Add(cmd, "@run_id", artifact.RunId);
            _Sql.Add(cmd, "@mission_id", artifact.MissionId);
            _Sql.Add(cmd, "@run_token_id", artifact.RunTokenId);
            _Sql.Add(cmd, "@storage_target", artifact.StorageTarget.ToString());
            _Sql.Add(cmd, "@storage_key", artifact.StorageKey);
            _Sql.Add(cmd, "@retention_days", artifact.RetentionDays);
            _Sql.AddDate(cmd, "@expires_utc", artifact.ExpiresUtc);
            _Sql.Add(cmd, "@written_by_agent", artifact.WrittenByAgent ? 1 : 0);
            _Sql.AddDate(cmd, "@created_utc", artifact.CreatedUtc);
        }

        private Artifact FromReader(DbDataReader reader)
        {
            Artifact artifact = new Artifact
            {
                Id = reader["id"].ToString()!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                UserId = BlackBoxSqlDialect.ReadString(reader["user_id"]),
                Name = BlackBoxSqlDialect.ReadString(reader["name"]) ?? "",
                MediaType = BlackBoxSqlDialect.ReadString(reader["media_type"]) ?? "application/octet-stream",
                SizeBytes = BlackBoxSqlDialect.ReadLong(reader["size_bytes"], 0),
                Sha256 = BlackBoxSqlDialect.ReadString(reader["sha256"]) ?? "",
                Origin = BlackBoxSqlDialect.ReadEnum(reader["origin"], ArtifactOriginEnum.Person),
                RunId = BlackBoxSqlDialect.ReadString(reader["run_id"]),
                MissionId = BlackBoxSqlDialect.ReadString(reader["mission_id"]),
                RunTokenId = BlackBoxSqlDialect.ReadString(reader["run_token_id"]),
                StorageTarget = BlackBoxSqlDialect.ReadEnum(reader["storage_target"], BlackBoxStorageTargetEnum.Database),
                StorageKey = BlackBoxSqlDialect.ReadString(reader["storage_key"]),
                RetentionDays = BlackBoxSqlDialect.ReadNullableInt(reader["retention_days"]),
                ExpiresUtc = _Sql.ReadDate(reader["expires_utc"]),
                WrittenByAgent = BlackBoxSqlDialect.ReadBool(reader["written_by_agent"], false),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow
            };
            AttributionColumns.Read(reader, AttributionColumns.All, artifact);
            return artifact;
        }
    }
}
