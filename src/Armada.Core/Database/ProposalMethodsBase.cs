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
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// Proposal database operations shared by both providers. A list never reads the diffs; only a read of one proposal does.
    /// Thread safe.
    /// </summary>
    public abstract class ProposalMethodsBase : IProposalMethods
    {
        private const int _MaxLapsed = 1000;
        private const string _Columns = "id, tenant_id, user_id, conversation_id, employee_id, turn_id, lineage_id, message_id, tool_name, arguments_text, summary_text, source, status, result_text, error_text, decided_by_user_id, decided_utc, executed_utc, created_utc, last_update_utc, executive_id, mission_id, authority_reason, missing_kind, reason_text, basis_kind, basis_reference, basis_value, expires_utc, decided_client, decided_credential_id, decision_reason, granted_item_id, origin_key, files_changed, lines_added, lines_removed, decided_by_employee_id, standing_approval_id";
        private readonly BlackBoxSqlDialect _Sql;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="sql">Provider dialect.</param>
        /// <exception cref="ArgumentNullException">Thrown when sql is null.</exception>
        protected ProposalMethodsBase(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<Proposal> CreateAsync(Proposal proposal, CancellationToken token = default)
        {
            if (proposal == null) throw new ArgumentNullException(nameof(proposal));
            if (String.IsNullOrEmpty(proposal.TenantId)) throw new ArgumentException("TenantId is required.", nameof(proposal));
            proposal.LastUpdateUtc = DateTime.UtcNow;
            int created = await ExecuteAsync("INSERT INTO proposals (" + _Columns + ", diff_text) VALUES (@" + _Columns.Replace(", ", ", @", StringComparison.Ordinal) + ", @diff_text)"
                + (proposal.OriginKey == null ? "" : " ON CONFLICT (origin_key) DO NOTHING") + ";", cmd =>
                {
                    _Sql.Add(cmd, "@id", proposal.Id);
                    _Sql.Add(cmd, "@tenant_id", proposal.TenantId);
                    _Sql.Add(cmd, "@user_id", proposal.UserId);
                    _Sql.Add(cmd, "@conversation_id", String.IsNullOrEmpty(proposal.ConversationId) ? null : proposal.ConversationId);
                    _Sql.Add(cmd, "@employee_id", proposal.EmployeeId);
                    _Sql.Add(cmd, "@turn_id", proposal.TurnId);
                    _Sql.Add(cmd, "@lineage_id", proposal.LineageId);
                    _Sql.Add(cmd, "@message_id", proposal.MessageId);
                    _Sql.Add(cmd, "@tool_name", proposal.ToolName);
                    _Sql.Add(cmd, "@arguments_text", DeliveredSecrets.Redact(proposal.ArgumentsText, RedactionStreamEnum.Message));
                    _Sql.Add(cmd, "@summary_text", DeliveredSecrets.Redact(proposal.SummaryText, RedactionStreamEnum.Message));
                    _Sql.Add(cmd, "@source", proposal.Source.ToString());
                    _Sql.Add(cmd, "@status", proposal.Status.ToString());
                    _Sql.Add(cmd, "@result_text", DeliveredSecrets.Redact(proposal.ResultText, RedactionStreamEnum.Message));
                    _Sql.Add(cmd, "@error_text", DeliveredSecrets.Redact(proposal.ErrorText, RedactionStreamEnum.Message));
                    _Sql.Add(cmd, "@decided_by_user_id", proposal.DecidedByUserId);
                    _Sql.AddDate(cmd, "@decided_utc", proposal.DecidedUtc);
                    _Sql.AddDate(cmd, "@executed_utc", proposal.ExecutedUtc);
                    _Sql.AddDate(cmd, "@created_utc", proposal.CreatedUtc);
                    _Sql.AddDate(cmd, "@last_update_utc", proposal.LastUpdateUtc);
                    _Sql.Add(cmd, "@executive_id", proposal.ExecutiveId);
                    _Sql.Add(cmd, "@mission_id", proposal.MissionId);
                    _Sql.Add(cmd, "@authority_reason", proposal.Reason?.ToString());
                    _Sql.Add(cmd, "@missing_kind", proposal.MissingKind?.ToString());
                    _Sql.Add(cmd, "@reason_text", DeliveredSecrets.Redact(proposal.ReasonText, RedactionStreamEnum.Message));
                    _Sql.Add(cmd, "@basis_kind", proposal.BasisKind?.ToString());
                    _Sql.Add(cmd, "@basis_reference", proposal.BasisReference);
                    _Sql.Add(cmd, "@basis_value", proposal.BasisValue);
                    _Sql.AddDate(cmd, "@expires_utc", proposal.ExpiresUtc);
                    _Sql.Add(cmd, "@decided_client", proposal.DecidedClient?.ToString());
                    _Sql.Add(cmd, "@decided_credential_id", proposal.DecidedCredentialId);
                    _Sql.Add(cmd, "@decision_reason", DeliveredSecrets.Redact(proposal.DecisionReason, RedactionStreamEnum.Message));
                    _Sql.Add(cmd, "@granted_item_id", proposal.GrantedItemId);
                    _Sql.Add(cmd, "@origin_key", proposal.OriginKey);
                    _Sql.Add(cmd, "@files_changed", proposal.FilesChanged);
                    _Sql.Add(cmd, "@lines_added", proposal.LinesAdded);
                    _Sql.Add(cmd, "@lines_removed", proposal.LinesRemoved);
                    _Sql.Add(cmd, "@decided_by_employee_id", proposal.DecidedByEmployeeId);
                    _Sql.Add(cmd, "@standing_approval_id", proposal.StandingApprovalId);
                    _Sql.Add(cmd, "@diff_text", DeliveredSecrets.Redact(proposal.DiffText, RedactionStreamEnum.Message));
                }, token).ConfigureAwait(false);
            if (created == 1) return proposal;
            return (await _Sql.QueryAsync("SELECT * FROM proposals WHERE origin_key = @origin_key;", cmd => _Sql.Add(cmd, "@origin_key", proposal.OriginKey), reader => FromReader(reader, true), token).ConfigureAwait(false)).Single();
        }

        /// <inheritdoc />
        public async Task<Proposal?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return (await _Sql.QueryAsync("SELECT * FROM proposals WHERE tenant_id = @tenant_id AND id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@id", id);
            }, reader => FromReader(reader, true), token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<Proposal> UpdateAsync(Proposal proposal, CancellationToken token = default)
        {
            if (proposal == null) throw new ArgumentNullException(nameof(proposal));
            if (String.IsNullOrEmpty(proposal.TenantId)) throw new ArgumentException("TenantId is required.", nameof(proposal));
            proposal.LastUpdateUtc = DateTime.UtcNow;
            await ExecuteAsync("UPDATE proposals SET message_id = @message_id, summary_text = @summary_text, status = @status, result_text = @result_text, error_text = @error_text, decided_by_user_id = @decided_by_user_id, decided_utc = @decided_utc, executed_utc = @executed_utc, last_update_utc = @last_update_utc, reason_text = @reason_text, expires_utc = @expires_utc, decided_client = @decided_client, decided_credential_id = @decided_credential_id, decision_reason = @decision_reason, granted_item_id = @granted_item_id, basis_kind = @basis_kind, basis_reference = @basis_reference, basis_value = @basis_value, conversation_id = @conversation_id WHERE tenant_id = @tenant_id AND id = @id;", cmd =>
                {
                    _Sql.Add(cmd, "@message_id", proposal.MessageId);
                    _Sql.Add(cmd, "@summary_text", DeliveredSecrets.Redact(proposal.SummaryText, RedactionStreamEnum.Message));
                    _Sql.Add(cmd, "@status", proposal.Status.ToString());
                    _Sql.Add(cmd, "@result_text", DeliveredSecrets.Redact(proposal.ResultText, RedactionStreamEnum.Message));
                    _Sql.Add(cmd, "@error_text", DeliveredSecrets.Redact(proposal.ErrorText, RedactionStreamEnum.Message));
                    _Sql.Add(cmd, "@decided_by_user_id", proposal.DecidedByUserId);
                    _Sql.AddDate(cmd, "@decided_utc", proposal.DecidedUtc);
                    _Sql.AddDate(cmd, "@executed_utc", proposal.ExecutedUtc);
                    _Sql.AddDate(cmd, "@last_update_utc", proposal.LastUpdateUtc);
                    _Sql.Add(cmd, "@reason_text", DeliveredSecrets.Redact(proposal.ReasonText, RedactionStreamEnum.Message));
                    _Sql.AddDate(cmd, "@expires_utc", proposal.ExpiresUtc);
                    _Sql.Add(cmd, "@decided_client", proposal.DecidedClient?.ToString());
                    _Sql.Add(cmd, "@decided_credential_id", proposal.DecidedCredentialId);
                    _Sql.Add(cmd, "@decision_reason", DeliveredSecrets.Redact(proposal.DecisionReason, RedactionStreamEnum.Message));
                    _Sql.Add(cmd, "@granted_item_id", proposal.GrantedItemId);
                    _Sql.Add(cmd, "@basis_kind", proposal.BasisKind?.ToString());
                    _Sql.Add(cmd, "@basis_reference", proposal.BasisReference);
                    _Sql.Add(cmd, "@basis_value", proposal.BasisValue);
                    _Sql.Add(cmd, "@conversation_id", String.IsNullOrEmpty(proposal.ConversationId) ? null : proposal.ConversationId);
                    _Sql.Add(cmd, "@tenant_id", proposal.TenantId);
                    _Sql.Add(cmd, "@id", proposal.Id);
                }, token).ConfigureAwait(false);
            return proposal;
        }

        /// <inheritdoc />
        public async Task<bool> TryTransitionAsync(string tenantId, string id, ProposalStatusEnum from, ProposalStatusEnum to, string? decidedByUserId, CancellationToken token = default)
        {
            return await MoveAsync(tenantId, id, from, to, new ProposalAnswer { UserId = decidedByUserId }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> TryAnswerAsync(string tenantId, string id, ProposalStatusEnum to, ProposalAnswer answer, CancellationToken token = default)
        {
            if (answer == null) throw new ArgumentNullException(nameof(answer));
            return await MoveAsync(tenantId, id, ProposalStatusEnum.Pending, to, answer, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> TryExplainAsync(string tenantId, string id, string? reason, DateTime? expiresUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            string changes = (reason == null ? "" : "reason_text = @reason, ") + (expiresUtc.HasValue ? "expires_utc = @expires, " : "");
            return await ExecuteAsync("UPDATE proposals SET " + changes + "last_update_utc = @now WHERE tenant_id = @tenant_id AND id = @id AND status = @pending;", cmd =>
            {
                if (reason != null) _Sql.Add(cmd, "@reason", reason);
                if (expiresUtc.HasValue) _Sql.AddDate(cmd, "@expires", expiresUtc);
                _Sql.AddDate(cmd, "@now", DateTime.UtcNow);
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@id", id);
                _Sql.Add(cmd, "@pending", ProposalStatusEnum.Pending.ToString());
            }, token).ConfigureAwait(false) == 1;
        }

        /// <inheritdoc />
        public async Task<bool> TryEditAsync(string tenantId, string id, string argumentsText, string summaryText, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            ArgumentNullException.ThrowIfNull(argumentsText);
            ArgumentNullException.ThrowIfNull(summaryText);
            return await ExecuteAsync("UPDATE proposals SET arguments_text = @arguments, summary_text = @summary, last_update_utc = @now WHERE tenant_id = @tenant_id AND id = @id AND status = @pending;", cmd =>
            {
                _Sql.Add(cmd, "@arguments", DeliveredSecrets.Redact(argumentsText, RedactionStreamEnum.Message));
                _Sql.Add(cmd, "@summary", DeliveredSecrets.Redact(summaryText, RedactionStreamEnum.Message));
                _Sql.AddDate(cmd, "@now", DateTime.UtcNow);
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@id", id);
                _Sql.Add(cmd, "@pending", ProposalStatusEnum.Pending.ToString());
            }, token).ConfigureAwait(false) == 1;
        }

        /// <inheritdoc />
        public async Task<List<Proposal>> EnumerateByConversationAsync(string tenantId, string conversationId, ProposalStatusEnum? status, CancellationToken token = default)
        {
            return await _Sql.QueryAsync("SELECT " + _Columns + ConversationWhere(tenantId, conversationId, status) + " ORDER BY created_utc ASC, id ASC;",
                cmd => BindConversation(cmd, tenantId, conversationId, status), reader => FromReader(reader, false), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<Proposal>> EnumeratePendingBeforeAsync(DateTime cutoffUtc, CancellationToken token = default)
        {
            return await _Sql.QueryAsync("SELECT " + _Columns + " FROM proposals WHERE status = @status AND created_utc < @cutoff ORDER BY created_utc ASC, id ASC;", cmd =>
            {
                _Sql.Add(cmd, "@status", ProposalStatusEnum.Pending.ToString());
                _Sql.AddDate(cmd, "@cutoff", cutoffUtc);
            }, reader => FromReader(reader, false), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<Proposal>> EnumerateApprovedBeforeAsync(DateTime cutoffUtc, CancellationToken token = default)
        {
            return await _Sql.QueryAsync("SELECT " + _Columns + " FROM proposals WHERE status = @status AND decided_utc < @cutoff ORDER BY decided_utc ASC, id ASC;", cmd =>
            {
                _Sql.Add(cmd, "@status", ProposalStatusEnum.Approved.ToString());
                _Sql.AddDate(cmd, "@cutoff", cutoffUtc);
            }, reader => FromReader(reader, false), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<Proposal>> EnumerateLapsedAsync(DateTime nowUtc, CancellationToken token = default)
        {
            return await _Sql.QueryAsync("SELECT " + _Columns + " FROM proposals WHERE status = @status AND expires_utc <= @now ORDER BY expires_utc ASC, id ASC" + _Sql.Page(0, _MaxLapsed) + ";", cmd =>
            {
                _Sql.Add(cmd, "@status", ProposalStatusEnum.Pending.ToString());
                _Sql.AddDate(cmd, "@now", nowUtc);
            }, reader => FromReader(reader, false), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Proposal>> EnumerateAsync(ProposalQuery query, CancellationToken token = default)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            List<string> conditions = new List<string>();
            if (query.TenantId != null) conditions.Add("tenant_id = @tenant_id");
            if (query.Status.HasValue) conditions.Add("status = @status");
            if (query.MissionId != null) conditions.Add("mission_id = @mission_id");
            if (query.EmployeeId != null) conditions.Add("employee_id = @employee_id");
            if (query.ToolName != null) conditions.Add("tool_name = @tool_name");
            if (query.BelowEmployeeId != null) conditions.Add("employee_id IN (WITH RECURSIVE below(id, tenant_id) AS (SELECT id, tenant_id FROM employees WHERE parent_employee_id = @above UNION SELECT e.id, e.tenant_id FROM below b CROSS JOIN employees e WHERE e.tenant_id = b.tenant_id AND e.parent_employee_id = b.id) SELECT id FROM below)");
            if (query.OpenAtUtc.HasValue) conditions.Add("(expires_utc IS NULL OR expires_utc > @open_at)");
            if (query.ApproverUserId != null && query.ApproverIsAdmin) conditions.Add("(COALESCE(executive_id, employee_id) IS NOT NULL OR user_id = @approver)");
            else if (query.ApproverUserId != null)
                conditions.Add("(user_id = @approver OR lineage_id IN (SELECT lineage_id FROM lineage_people WHERE user_id = @approver)"
                    + " OR COALESCE(executive_id, employee_id) IN (SELECT id FROM employees WHERE owner_user_id = @approver)"
                    + " OR COALESCE(executive_id, employee_id) IN (SELECT employee_id FROM office_members WHERE user_id = @approver AND can_approve = 1))");
            if (query.ExcludeTools.Count > 0) conditions.Add("tool_name NOT IN (" + String.Join(", ", query.ExcludeTools.Select((_, i) => "@tool" + i)) + ")");
            Dictionary<string, string> excluded = new Dictionary<string, string>();
            string? exclusion = ExcludedIds.Condition("id", query.ExcludeIds, (name, value) => excluded[name] = value);
            if (exclusion != null) conditions.Add(exclusion);
            string where = " FROM proposals" + (conditions.Count > 0 ? " WHERE " + String.Join(" AND ", conditions) : "");
            string direction = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
            Action<DbCommand> bind = cmd =>
            {
                if (query.TenantId != null) _Sql.Add(cmd, "@tenant_id", query.TenantId);
                if (query.Status.HasValue) _Sql.Add(cmd, "@status", query.Status.Value.ToString());
                if (query.MissionId != null) _Sql.Add(cmd, "@mission_id", query.MissionId);
                if (query.EmployeeId != null) _Sql.Add(cmd, "@employee_id", query.EmployeeId);
                if (query.ToolName != null) _Sql.Add(cmd, "@tool_name", query.ToolName);
                if (query.BelowEmployeeId != null) _Sql.Add(cmd, "@above", query.BelowEmployeeId);
                if (query.OpenAtUtc.HasValue) _Sql.AddDate(cmd, "@open_at", query.OpenAtUtc);
                if (query.ApproverUserId != null) _Sql.Add(cmd, "@approver", query.ApproverUserId);
                for (int i = 0; i < query.ExcludeTools.Count; i++) _Sql.Add(cmd, "@tool" + i, query.ExcludeTools[i]);
                foreach (KeyValuePair<string, string> id in excluded) _Sql.Add(cmd, id.Key, id.Value);
            };
            return await ReadPageAsync(query, where, direction, bind, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<Dictionary<string, string>> ReadGrantSourcesAsync(string tenantId, string employeeId, IReadOnlyCollection<string> itemIds, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            ArgumentNullException.ThrowIfNull(itemIds);
            Dictionary<string, string> sources = new Dictionary<string, string>(StringComparer.Ordinal);
            List<string> ids = itemIds.Where(id => !String.IsNullOrEmpty(id)).Distinct(StringComparer.Ordinal).ToList();
            if (ids.Count == 0) return sources;
            string names = String.Join(", ", ids.Select((id, index) => "@item_" + index));
            List<KeyValuePair<string, string>> rows = await _Sql.QueryAsync("SELECT granted_item_id, id FROM proposals WHERE tenant_id = @tenant_id AND employee_id = @employee_id AND granted_item_id IN (" + names + ");", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@employee_id", employeeId);
                for (int i = 0; i < ids.Count; i++) _Sql.Add(cmd, "@item_" + i, ids[i]);
            }, reader => new KeyValuePair<string, string>(BlackBoxSqlDialect.ReadString(reader["granted_item_id"]) ?? String.Empty, BlackBoxSqlDialect.ReadString(reader["id"]) ?? String.Empty), token).ConfigureAwait(false);
            foreach (KeyValuePair<string, string> row in rows) sources.TryAdd(row.Key, row.Value);
            return sources;
        }

        /// <inheritdoc />
        public async Task<ProposalTally> CountAnswersAsync(string tenantId, string employeeId, string toolName, CancellationToken token = default)
        {
            const string count = "SELECT COUNT(*) FROM proposals WHERE tenant_id = @tenant_id AND employee_id = @employee_id AND tool_name = @tool_name AND decided_by_user_id IS NOT NULL AND status ";
            Action<DbCommand> bind = cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@employee_id", employeeId);
                _Sql.Add(cmd, "@tool_name", toolName);
            };
            return new ProposalTally
            {
                Approved = await _Sql.ScalarLongAsync(count + "IN ('Approved', 'Executed', 'Failed');", bind, token).ConfigureAwait(false),
                Denied = await _Sql.ScalarLongAsync(count + "= 'Rejected';", bind, token).ConfigureAwait(false)
            };
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Proposal>> EnumeratePageByConversationAsync(string tenantId, string conversationId, ProposalStatusEnum? status, EnumerationQuery query, CancellationToken token = default)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            string where = ConversationWhere(tenantId, conversationId, status);
            query.BindTo(tenantId, conversationId, status);
            return await ReadPageAsync(query, where, query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC", cmd => BindConversation(cmd, tenantId, conversationId, status), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<long> CountByConversationAsync(string tenantId, string conversationId, ProposalStatusEnum? status, CancellationToken token = default)
        {
            return await _Sql.ScalarLongAsync("SELECT COUNT(*)" + ConversationWhere(tenantId, conversationId, status) + ";", cmd => BindConversation(cmd, tenantId, conversationId, status), token).ConfigureAwait(false);
        }

        private async Task<EnumerationResult<Proposal>> ReadPageAsync(PagedQuery query, string where, string direction, Action<DbCommand> bind, CancellationToken token)
        {
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*)" + where + ";", bind, token).ConfigureAwait(false);
            List<Proposal> page = total <= query.Offset ? new List<Proposal>() : await _Sql.QueryAsync("SELECT " + _Columns + where + " ORDER BY created_utc " + direction + ", id " + direction + _Sql.Page(query.Offset, query.Limit) + ";",
                bind, reader => FromReader(reader, false), token).ConfigureAwait(false);
            return EnumerationResult<Proposal>.Create(query, page, total);
        }

        private async Task<bool> MoveAsync(string tenantId, string id, ProposalStatusEnum from, ProposalStatusEnum to, ProposalAnswer answer, CancellationToken token)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return await ExecuteAsync("UPDATE proposals SET status = @to, decided_by_user_id = @decided_by_user_id, decided_client = @decided_client, decided_credential_id = @decided_credential_id, "
                + "decided_by_employee_id = @decided_by_employee_id, decision_reason = @decision_reason, standing_approval_id = @standing_approval_id, decided_utc = @now, last_update_utc = @now WHERE tenant_id = @tenant_id AND id = @id AND status = @from;", cmd =>
                {
                    _Sql.Add(cmd, "@to", to.ToString());
                    _Sql.Add(cmd, "@decided_by_user_id", answer.UserId);
                    _Sql.Add(cmd, "@decided_by_employee_id", answer.EmployeeId);
                    _Sql.Add(cmd, "@decided_client", answer.Client?.ToString());
                    _Sql.Add(cmd, "@decided_credential_id", answer.CredentialId);
                    _Sql.Add(cmd, "@decision_reason", answer.Reason);
                    _Sql.Add(cmd, "@standing_approval_id", answer.StandingApprovalId);
                    _Sql.AddDate(cmd, "@now", DateTime.UtcNow);
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                    _Sql.Add(cmd, "@id", id);
                    _Sql.Add(cmd, "@from", from.ToString());
                }, token).ConfigureAwait(false) == 1;
        }

        private static string ConversationWhere(string tenantId, string conversationId, ProposalStatusEnum? status)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(conversationId)) throw new ArgumentNullException(nameof(conversationId));
            return " FROM proposals WHERE tenant_id = @tenant_id AND conversation_id = @conversation_id" + (status.HasValue ? " AND status = @status" : "");
        }

        private void BindConversation(DbCommand cmd, string tenantId, string conversationId, ProposalStatusEnum? status)
        {
            _Sql.Add(cmd, "@tenant_id", tenantId);
            _Sql.Add(cmd, "@conversation_id", conversationId);
            if (status.HasValue) _Sql.Add(cmd, "@status", status.Value.ToString());
        }

        private async Task<int> ExecuteAsync(string sql, Action<DbCommand> bind, CancellationToken token)
        {
            int changed = 0;
            await _Sql.WriteAsync(async (conn, tx) => changed = await _Sql.ExecuteAsync(conn, tx, sql, bind, token).ConfigureAwait(false), token).ConfigureAwait(false);
            return changed;
        }

        private Proposal FromReader(DbDataReader reader, bool withDiff)
        {
            return new Proposal
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                UserId = BlackBoxSqlDialect.ReadString(reader["user_id"]),
                ConversationId = BlackBoxSqlDialect.ReadString(reader["conversation_id"]) ?? "",
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                TurnId = BlackBoxSqlDialect.ReadString(reader["turn_id"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                MessageId = BlackBoxSqlDialect.ReadString(reader["message_id"]),
                ToolName = BlackBoxSqlDialect.ReadString(reader["tool_name"]) ?? "",
                ArgumentsText = BlackBoxSqlDialect.ReadString(reader["arguments_text"]) ?? "",
                SummaryText = BlackBoxSqlDialect.ReadString(reader["summary_text"]) ?? "",
                Source = BlackBoxSqlDialect.ReadEnum(reader["source"], ProposalSourceEnum.Captain),
                Status = BlackBoxSqlDialect.ReadEnum(reader["status"], ProposalStatusEnum.Pending),
                ResultText = BlackBoxSqlDialect.ReadString(reader["result_text"]),
                ErrorText = BlackBoxSqlDialect.ReadString(reader["error_text"]),
                DecidedByUserId = BlackBoxSqlDialect.ReadString(reader["decided_by_user_id"]),
                DecidedByEmployeeId = BlackBoxSqlDialect.ReadString(reader["decided_by_employee_id"]),
                DecidedUtc = _Sql.ReadDate(reader["decided_utc"]),
                ExecutedUtc = _Sql.ReadDate(reader["executed_utc"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow,
                ExecutiveId = BlackBoxSqlDialect.ReadString(reader["executive_id"]),
                MissionId = BlackBoxSqlDialect.ReadString(reader["mission_id"]),
                Reason = BlackBoxSqlDialect.ReadNullableEnum<AuthorityReasonEnum>(reader["authority_reason"]),
                MissingKind = BlackBoxSqlDialect.ReadNullableEnum<AuthorityKindEnum>(reader["missing_kind"]),
                ReasonText = BlackBoxSqlDialect.ReadString(reader["reason_text"]),
                BasisKind = BlackBoxSqlDialect.ReadNullableEnum<ProposalBasisEnum>(reader["basis_kind"]),
                BasisReference = BlackBoxSqlDialect.ReadString(reader["basis_reference"]),
                BasisValue = BlackBoxSqlDialect.ReadString(reader["basis_value"]),
                ExpiresUtc = _Sql.ReadDate(reader["expires_utc"]),
                DecidedClient = BlackBoxSqlDialect.ReadNullableEnum<CredentialClientEnum>(reader["decided_client"]),
                DecidedCredentialId = BlackBoxSqlDialect.ReadString(reader["decided_credential_id"]),
                DecisionReason = BlackBoxSqlDialect.ReadString(reader["decision_reason"]),
                GrantedItemId = BlackBoxSqlDialect.ReadString(reader["granted_item_id"]),
                StandingApprovalId = BlackBoxSqlDialect.ReadString(reader["standing_approval_id"]),
                OriginKey = BlackBoxSqlDialect.ReadString(reader["origin_key"]),
                FilesChanged = (int)BlackBoxSqlDialect.ReadLong(reader["files_changed"], 0),
                LinesAdded = (int)BlackBoxSqlDialect.ReadLong(reader["lines_added"], 0),
                LinesRemoved = (int)BlackBoxSqlDialect.ReadLong(reader["lines_removed"], 0),
                DiffText = withDiff ? BlackBoxSqlDialect.ReadString(reader["diff_text"]) : null
            };
        }
    }
}
