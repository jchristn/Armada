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
    /// Outward posts, the same SQL for both providers. Thread safe.
    /// </summary>
    internal sealed class OutwardPostMethods : IOutwardPostMethods
    {
        private const string _Table = OutwardPostsSchema.Table;
        private readonly BlackBoxSqlDialect _Sql;

        internal OutwardPostMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<OutwardPost> CreateAsync(OutwardPost post, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(post);
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (id, tenant_id, kind, channel, target, vessel_id, release_id, post_text, text_hash, redacted, state, url, message, employee_id, employee_name, revision_id, executive_id, user_id, mission_id, conversation_id, lineage_id, after_untrusted, created_utc, completed_utc) VALUES (@id, @tenant_id, @kind, @channel, @target, @vessel_id, @release_id, @post_text, @text_hash, @redacted, @state, @url, @message, @employee_id, @employee_name, @revision_id, @executive_id, @user_id, @mission_id, @conversation_id, @lineage_id, @after_untrusted, @created_utc, @completed_utc);", cmd => Bind(cmd, post), token), token).ConfigureAwait(false);
            return post;
        }

        /// <inheritdoc />
        public Task SettleAsync(OutwardPost post, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(post);
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET state = @state, url = @url, message = @message, completed_utc = @completed_utc WHERE id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@state", post.State.ToString());
                _Sql.Add(cmd, "@url", post.Url);
                _Sql.Add(cmd, "@message", post.Message);
                _Sql.AddDate(cmd, "@completed_utc", post.CompletedUtc);
                _Sql.Add(cmd, "@id", post.Id);
            }, token), token);
        }

        /// <inheritdoc />
        public async Task<int> SettleInterruptedAsync(DateTime beforeUtc, string message, CancellationToken token = default)
        {
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET state = @unconfirmed, message = @message, completed_utc = @now WHERE state = @sending AND created_utc < @before;", cmd =>
                {
                    _Sql.Add(cmd, "@unconfirmed", OutwardPostStateEnum.Unconfirmed.ToString());
                    _Sql.Add(cmd, "@message", message);
                    _Sql.AddDate(cmd, "@now", DateTime.UtcNow);
                    _Sql.Add(cmd, "@sending", OutwardPostStateEnum.Sending.ToString());
                    _Sql.AddDate(cmd, "@before", beforeUtc);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed;
        }

        /// <inheritdoc />
        public async Task<OutwardPost?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id AND id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@id", id);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public Task<long> CountSinceAsync(string tenantId, string channel, string? employeeId, DateTime sinceUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(channel)) throw new ArgumentNullException(nameof(channel));
            return _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + " WHERE tenant_id = @tenant_id AND channel = @channel AND created_utc > @since AND state <> 'Failed'" + (employeeId == null ? "" : " AND employee_id = @employee_id") + ";", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@channel", channel);
                _Sql.AddDate(cmd, "@since", sinceUtc);
                if (employeeId != null) _Sql.Add(cmd, "@employee_id", employeeId);
            }, token);
        }

        /// <inheritdoc />
        public Task<List<OutwardPost>> ListByReleaseAsync(string tenantId, string releaseId, int limit, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(releaseId)) throw new ArgumentNullException(nameof(releaseId));
            return _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id AND release_id = @release_id ORDER BY created_utc, id" + _Sql.Page(0, limit) + ";", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@release_id", releaseId);
            }, FromReader, token);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<OutwardPost>> EnumerateAsync(EnumerationQuery query, string? tenantId, string? releaseId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            List<string> conditions = new List<string>();
            if (tenantId != null) conditions.Add("tenant_id = @tenant_id");
            if (query.CreatedAfter.HasValue) conditions.Add("created_utc > @created_after");
            if (query.CreatedBefore.HasValue) conditions.Add("created_utc < @created_before");
            if (!String.IsNullOrWhiteSpace(query.Status)) conditions.Add("state = @state");
            if (releaseId != null) conditions.Add("release_id = @release_id");
            if (!String.IsNullOrEmpty(query.VesselId)) conditions.Add("vessel_id = @vessel_id");
            if (!String.IsNullOrEmpty(query.MissionId)) conditions.Add("mission_id = @mission_id");
            if (!String.IsNullOrEmpty(query.Employee)) conditions.Add("employee_id = @employee_id");
            if (!String.IsNullOrEmpty(query.UserId)) conditions.Add("user_id = @user_id");
            string where = conditions.Count > 0 ? " WHERE " + String.Join(" AND ", conditions) : "";
            string direction = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
            Action<DbCommand> bind = cmd =>
            {
                if (tenantId != null) _Sql.Add(cmd, "@tenant_id", tenantId);
                if (query.CreatedAfter.HasValue) _Sql.AddDate(cmd, "@created_after", query.CreatedAfter);
                if (query.CreatedBefore.HasValue) _Sql.AddDate(cmd, "@created_before", query.CreatedBefore);
                if (!String.IsNullOrWhiteSpace(query.Status)) _Sql.Add(cmd, "@state", query.Status!.Trim());
                if (releaseId != null) _Sql.Add(cmd, "@release_id", releaseId);
                if (!String.IsNullOrEmpty(query.VesselId)) _Sql.Add(cmd, "@vessel_id", query.VesselId);
                if (!String.IsNullOrEmpty(query.MissionId)) _Sql.Add(cmd, "@mission_id", query.MissionId);
                if (!String.IsNullOrEmpty(query.Employee)) _Sql.Add(cmd, "@employee_id", query.Employee);
                if (!String.IsNullOrEmpty(query.UserId)) _Sql.Add(cmd, "@user_id", query.UserId);
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + where + ";", bind, token).ConfigureAwait(false);
            List<OutwardPost> page = await _Sql.QueryAsync("SELECT * FROM " + _Table + where + " ORDER BY created_utc " + direction + ", id " + direction + _Sql.Page(query.Offset, query.Limit) + ";", bind, FromReader, token).ConfigureAwait(false);
            return EnumerationResult<OutwardPost>.Create(query, page, total);
        }

        private void Bind(DbCommand cmd, OutwardPost post)
        {
            _Sql.Add(cmd, "@id", post.Id);
            _Sql.Add(cmd, "@tenant_id", post.TenantId);
            _Sql.Add(cmd, "@kind", post.Kind.ToString());
            _Sql.Add(cmd, "@channel", post.Channel);
            _Sql.Add(cmd, "@target", post.Target);
            _Sql.Add(cmd, "@vessel_id", post.VesselId);
            _Sql.Add(cmd, "@release_id", post.ReleaseId);
            _Sql.Add(cmd, "@post_text", post.Text);
            _Sql.Add(cmd, "@text_hash", post.TextHash);
            _Sql.Add(cmd, "@redacted", post.Redacted ? 1 : 0);
            _Sql.Add(cmd, "@state", post.State.ToString());
            _Sql.Add(cmd, "@url", post.Url);
            _Sql.Add(cmd, "@message", post.Message);
            _Sql.Add(cmd, "@employee_id", post.EmployeeId);
            _Sql.Add(cmd, "@employee_name", post.EmployeeName);
            _Sql.Add(cmd, "@revision_id", post.RevisionId);
            _Sql.Add(cmd, "@executive_id", post.ExecutiveId);
            _Sql.Add(cmd, "@user_id", post.UserId);
            _Sql.Add(cmd, "@mission_id", post.MissionId);
            _Sql.Add(cmd, "@conversation_id", post.ConversationId);
            _Sql.Add(cmd, "@lineage_id", post.LineageId);
            _Sql.Add(cmd, "@after_untrusted", post.AfterUntrusted ? 1 : 0);
            _Sql.AddDate(cmd, "@created_utc", post.CreatedUtc);
            _Sql.AddDate(cmd, "@completed_utc", post.CompletedUtc);
        }

        private OutwardPost FromReader(DbDataReader reader)
        {
            return new OutwardPost
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"]) ?? "",
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                Kind = BlackBoxSqlDialect.ReadEnum(reader["kind"], OutwardPostKindEnum.IssueComment),
                Channel = BlackBoxSqlDialect.ReadString(reader["channel"]) ?? "",
                Target = BlackBoxSqlDialect.ReadString(reader["target"]) ?? "",
                VesselId = BlackBoxSqlDialect.ReadString(reader["vessel_id"]),
                ReleaseId = BlackBoxSqlDialect.ReadString(reader["release_id"]),
                Text = BlackBoxSqlDialect.ReadString(reader["post_text"]) ?? "",
                TextHash = BlackBoxSqlDialect.ReadString(reader["text_hash"]) ?? "",
                Redacted = BlackBoxSqlDialect.ReadBool(reader["redacted"], false),
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], OutwardPostStateEnum.Unconfirmed),
                Url = BlackBoxSqlDialect.ReadString(reader["url"]),
                Message = BlackBoxSqlDialect.ReadString(reader["message"]),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                EmployeeName = BlackBoxSqlDialect.ReadString(reader["employee_name"]),
                RevisionId = BlackBoxSqlDialect.ReadString(reader["revision_id"]),
                ExecutiveId = BlackBoxSqlDialect.ReadString(reader["executive_id"]),
                UserId = BlackBoxSqlDialect.ReadString(reader["user_id"]),
                MissionId = BlackBoxSqlDialect.ReadString(reader["mission_id"]),
                ConversationId = BlackBoxSqlDialect.ReadString(reader["conversation_id"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                AfterUntrusted = BlackBoxSqlDialect.ReadBool(reader["after_untrusted"], false),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                CompletedUtc = _Sql.ReadDate(reader["completed_utc"])
            };
        }
    }
}
