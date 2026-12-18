namespace Armada.Core.Database.Postgresql.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Npgsql;
    using Armada.Core.Database;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// PostgreSQL implementation of CLI permission request persistence.
    /// </summary>
    public class CliPermissionRequestMethods : ICliPermissionRequestMethods
    {
        #region Private-Members

        private static readonly string _Insert = @"INSERT INTO cli_permission_requests
            (id, tenant_id, user_id, captain_id, mission_id, voyage_id, vessel_id, conversation_id, message_id, runtime, tool_name, input_text, summary_text, suggested_rule, status, decision_source, rule_id, decided_by_user_id, decision_message, expires_utc, decided_utc, created_utc, last_update_utc, timeout_decision, employee_id, executive_id, input_key, parked_utc, applied_utc)
            VALUES
            (@id, @tenant_id, @user_id, @captain_id, @mission_id, @voyage_id, @vessel_id, @conversation_id, @message_id, @runtime, @tool_name, @input_text, @summary_text, @suggested_rule, @status, @decision_source, @rule_id, @decided_by_user_id, @decision_message, @expires_utc, @decided_utc, @created_utc, @last_update_utc, @timeout_decision, @employee_id, @executive_id, @input_key, @parked_utc, @applied_utc);";

        private readonly string _ConnectionString;
        private readonly SemaphoreSlim? _WriteLock;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">PostgreSQL database driver.</param>
        /// <param name="settings">Database settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when any argument is null.</exception>
        public CliPermissionRequestMethods(PostgresqlDatabaseDriver driver, DatabaseSettings settings, LoggingModule logging)
        {
            if (driver == null) throw new ArgumentNullException(nameof(driver));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (logging == null) throw new ArgumentNullException(nameof(logging));
            _ConnectionString = driver.ConnectionString;
            _WriteLock = null;
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<CliPermissionRequest> CreateAsync(CliPermissionRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            request.LastUpdateUtc = DateTime.UtcNow;
            await PostgresqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (NpgsqlConnection conn, NpgsqlTransaction tx) =>
            {
                await PostgresqlCommandHelper.ExecuteAsync(conn, tx, _Insert, cmd => Bind(cmd, request), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return request;
        }

        /// <inheritdoc />
        public async Task<CliPermissionRequest?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            List<CliPermissionRequest> rows = await PostgresqlCommandHelper.QueryAsync(_ConnectionString,
                CliPermissionApproverSql.Select + " WHERE id = @id;",
                cmd => PostgresqlCommandHelper.Add(cmd, "@id", id), FromReader, token).ConfigureAwait(false);
            return rows.FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task UpdateMessageAsync(string id, string? messageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            await PostgresqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (NpgsqlConnection conn, NpgsqlTransaction tx) =>
            {
                await PostgresqlCommandHelper.ExecuteAsync(conn, tx,
                    "UPDATE cli_permission_requests SET message_id = @message_id, last_update_utc = @now WHERE id = @id;",
                    cmd =>
                    {
                        PostgresqlCommandHelper.Add(cmd, "@message_id", messageId);
                        PostgresqlCommandHelper.AddDate(cmd, "@now", DateTime.UtcNow);
                        PostgresqlCommandHelper.Add(cmd, "@id", id);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> TryDecideAsync(string id, CliPermissionRequestStatusEnum status, CliPermissionDecisionSourceEnum source, string? ruleId, string? decidedByUserId, string? message, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            if (status == CliPermissionRequestStatusEnum.Pending) throw new ArgumentException("A decision cannot set Pending.", nameof(status));

            int updated = 0;
            DateTime now = DateTime.UtcNow;
            await PostgresqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (NpgsqlConnection conn, NpgsqlTransaction tx) =>
            {
                updated = await PostgresqlCommandHelper.ExecuteAsync(conn, tx,
                    "UPDATE cli_permission_requests SET status = @status, decision_source = @source, rule_id = @rule_id, decided_by_user_id = @decided_by_user_id, decision_message = @message, decided_utc = @now, last_update_utc = @now WHERE id = @id AND status = @pending;",
                    cmd =>
                    {
                        PostgresqlCommandHelper.Add(cmd, "@status", status.ToString());
                        PostgresqlCommandHelper.Add(cmd, "@source", source.ToString());
                        PostgresqlCommandHelper.Add(cmd, "@rule_id", ruleId);
                        PostgresqlCommandHelper.Add(cmd, "@decided_by_user_id", decidedByUserId);
                        PostgresqlCommandHelper.Add(cmd, "@message", message);
                        PostgresqlCommandHelper.AddDate(cmd, "@now", now);
                        PostgresqlCommandHelper.Add(cmd, "@id", id);
                        PostgresqlCommandHelper.Add(cmd, "@pending", CliPermissionRequestStatusEnum.Pending.ToString());
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return updated == 1;
        }

        /// <inheritdoc />
        public async Task<List<CliPermissionRequest>> EnumerateAsync(CliPermissionRequestQuery query, CancellationToken token = default)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            StringBuilder sql = new StringBuilder(CliPermissionApproverSql.Select + " WHERE 1 = 1");
            if (query.TenantId != null) sql.Append(" AND tenant_id = @tenant_id");
            if (query.UserId != null) sql.Append(" AND " + CliPermissionApproverSql.VisibleToUser);
            if (query.Status.HasValue) sql.Append(" AND status = @status");
            if (query.MissionId != null) sql.Append(" AND mission_id = @mission_id");
            if (query.ConversationId != null) sql.Append(" AND conversation_id = @conversation_id");
            if (query.CaptainId != null) sql.Append(" AND captain_id = @captain_id");
            if (query.VesselId != null) sql.Append(" AND vessel_id = @vessel_id");
            sql.Append(" ORDER BY created_utc DESC, id DESC LIMIT " + query.Limit + ";");

            return await PostgresqlCommandHelper.QueryAsync(_ConnectionString, sql.ToString(), cmd =>
            {
                if (query.TenantId != null) PostgresqlCommandHelper.Add(cmd, "@tenant_id", query.TenantId);
                if (query.UserId != null) PostgresqlCommandHelper.Add(cmd, "@user_id", query.UserId);
                if (query.Status.HasValue) PostgresqlCommandHelper.Add(cmd, "@status", query.Status.Value.ToString());
                if (query.MissionId != null) PostgresqlCommandHelper.Add(cmd, "@mission_id", query.MissionId);
                if (query.ConversationId != null) PostgresqlCommandHelper.Add(cmd, "@conversation_id", query.ConversationId);
                if (query.CaptainId != null) PostgresqlCommandHelper.Add(cmd, "@captain_id", query.CaptainId);
                if (query.VesselId != null) PostgresqlCommandHelper.Add(cmd, "@vessel_id", query.VesselId);
            }, FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<CliPermissionRequest>> EnumeratePageAsync(CliPermissionRequestQuery query, CancellationToken token = default)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            StringBuilder where = new StringBuilder(" WHERE 1 = 1");
            if (query.TenantId != null) where.Append(" AND tenant_id = @tenant_id");
            if (query.UserId != null) where.Append(" AND " + CliPermissionApproverSql.VisibleToUser);
            if (query.Status.HasValue) where.Append(" AND status = @status");
            if (query.MissionId != null) where.Append(" AND mission_id = @mission_id");
            if (query.ConversationId != null) where.Append(" AND conversation_id = @conversation_id");
            if (query.CaptainId != null) where.Append(" AND captain_id = @captain_id");
            if (query.VesselId != null) where.Append(" AND vessel_id = @vessel_id");
            Action<NpgsqlCommand> bind = cmd =>
            {
                if (query.TenantId != null) PostgresqlCommandHelper.Add(cmd, "@tenant_id", query.TenantId);
                if (query.UserId != null) PostgresqlCommandHelper.Add(cmd, "@user_id", query.UserId);
                if (query.Status.HasValue) PostgresqlCommandHelper.Add(cmd, "@status", query.Status.Value.ToString());
                if (query.MissionId != null) PostgresqlCommandHelper.Add(cmd, "@mission_id", query.MissionId);
                if (query.ConversationId != null) PostgresqlCommandHelper.Add(cmd, "@conversation_id", query.ConversationId);
                if (query.CaptainId != null) PostgresqlCommandHelper.Add(cmd, "@captain_id", query.CaptainId);
                if (query.VesselId != null) PostgresqlCommandHelper.Add(cmd, "@vessel_id", query.VesselId);
            };

            using (NpgsqlConnection conn = new NpgsqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                long total = await PostgresqlCommandHelper.CountAsync(conn, "SELECT COUNT(*) FROM cli_permission_requests" + where + ";", bind, token).ConfigureAwait(false);
                List<CliPermissionRequest> rows = await PostgresqlCommandHelper.QueryAsync(conn,
                    CliPermissionApproverSql.Select + where + " ORDER BY created_utc DESC, id DESC" + PostgresqlCommandHelper.Page(query.Offset, query.Limit) + ";",
                    bind, FromReader, token).ConfigureAwait(false);

                return EnumerationResult<CliPermissionRequest>.Create(query, rows, total);
            }
        }

        /// <inheritdoc />
        public Task<bool> TryParkAsync(string id, CancellationToken token = default)
        {
            return TouchAsync(id, "parked_utc = @now", "status = 'Pending' AND parked_utc IS NULL", token);
        }

        /// <inheritdoc />
        public Task<bool> TryApplyAsync(string id, CancellationToken token = default)
        {
            return TouchAsync(id, "applied_utc = @now", "status <> 'Pending' AND applied_utc IS NULL", token);
        }

        /// <inheritdoc />
        public async Task<CliPermissionRequest?> ReadParkedDecisionAsync(string? missionId, string? threadId, string inputKey, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(inputKey)) throw new ArgumentNullException(nameof(inputKey));
            if (String.IsNullOrEmpty(missionId) && String.IsNullOrEmpty(threadId)) return null;
            string run = String.IsNullOrEmpty(missionId) ? "conversation_id" : "mission_id";
            List<CliPermissionRequest> rows = await PostgresqlCommandHelper.QueryAsync(_ConnectionString,
                CliPermissionApproverSql.Select + " WHERE " + run + " = @run_id AND input_key = @input_key AND parked_utc IS NOT NULL AND decision_source = 'Approver' "
                    + "AND (status = 'Denied' OR (status = 'Allowed' AND applied_utc IS NULL)) ORDER BY decided_utc DESC, id DESC LIMIT 1;",
                cmd =>
                {
                    PostgresqlCommandHelper.Add(cmd, "@run_id", String.IsNullOrEmpty(missionId) ? threadId : missionId);
                    PostgresqlCommandHelper.Add(cmd, "@input_key", inputKey);
                }, FromReader, token).ConfigureAwait(false);
            return rows.FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<int> DeleteFinishedBeforeAsync(DateTime cutoffUtc, CancellationToken token = default)
        {
            int deleted = 0;
            await PostgresqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (NpgsqlConnection conn, NpgsqlTransaction tx) =>
            {
                deleted = await PostgresqlCommandHelper.ExecuteAsync(conn, tx,
                    "DELETE FROM cli_permission_requests WHERE status <> @pending AND (decided_utc < @cutoff OR (decided_utc IS NULL AND created_utc < @cutoff));",
                    cmd =>
                    {
                        PostgresqlCommandHelper.Add(cmd, "@pending", CliPermissionRequestStatusEnum.Pending.ToString());
                        PostgresqlCommandHelper.AddDate(cmd, "@cutoff", cutoffUtc);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted;
        }

        #endregion

        #region Private-Methods

        private async Task<bool> TouchAsync(string id, string assignment, string condition, CancellationToken token)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            int updated = 0;
            await PostgresqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (NpgsqlConnection conn, NpgsqlTransaction tx) =>
            {
                updated = await PostgresqlCommandHelper.ExecuteAsync(conn, tx, "UPDATE cli_permission_requests SET " + assignment + ", last_update_utc = @now WHERE id = @id AND " + condition + ";", cmd =>
                {
                    PostgresqlCommandHelper.AddDate(cmd, "@now", DateTime.UtcNow);
                    PostgresqlCommandHelper.Add(cmd, "@id", id);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return updated == 1;
        }

        private static void Bind(NpgsqlCommand cmd, CliPermissionRequest request)
        {
            PostgresqlCommandHelper.Add(cmd, "@id", request.Id);
            PostgresqlCommandHelper.Add(cmd, "@tenant_id", request.TenantId);
            PostgresqlCommandHelper.Add(cmd, "@user_id", request.UserId);
            PostgresqlCommandHelper.Add(cmd, "@captain_id", request.CaptainId);
            PostgresqlCommandHelper.Add(cmd, "@mission_id", request.MissionId);
            PostgresqlCommandHelper.Add(cmd, "@voyage_id", request.VoyageId);
            PostgresqlCommandHelper.Add(cmd, "@vessel_id", request.VesselId);
            PostgresqlCommandHelper.Add(cmd, "@conversation_id", request.ConversationId);
            PostgresqlCommandHelper.Add(cmd, "@message_id", request.MessageId);
            PostgresqlCommandHelper.Add(cmd, "@runtime", request.Runtime.ToString());
            PostgresqlCommandHelper.Add(cmd, "@tool_name", request.ToolName);
            PostgresqlCommandHelper.Add(cmd, "@timeout_decision", (request.TimeoutDecision ?? ApprovalTimeoutDecisionEnum.Deny).ToString());
            PostgresqlCommandHelper.Add(cmd, "@employee_id", request.EmployeeId);
            PostgresqlCommandHelper.Add(cmd, "@executive_id", request.ExecutiveId);
            PostgresqlCommandHelper.Add(cmd, "@input_key", request.InputKey);
            PostgresqlCommandHelper.AddDate(cmd, "@parked_utc", request.ParkedUtc);
            PostgresqlCommandHelper.AddDate(cmd, "@applied_utc", request.AppliedUtc);
            PostgresqlCommandHelper.Add(cmd, "@input_text", request.InputText);
            PostgresqlCommandHelper.Add(cmd, "@summary_text", request.SummaryText);
            PostgresqlCommandHelper.Add(cmd, "@suggested_rule", request.SuggestedRule);
            PostgresqlCommandHelper.Add(cmd, "@status", request.Status.ToString());
            PostgresqlCommandHelper.Add(cmd, "@decision_source", request.DecisionSource?.ToString());
            PostgresqlCommandHelper.Add(cmd, "@rule_id", request.RuleId);
            PostgresqlCommandHelper.Add(cmd, "@decided_by_user_id", request.DecidedByUserId);
            PostgresqlCommandHelper.Add(cmd, "@decision_message", request.DecisionMessage);
            PostgresqlCommandHelper.AddDate(cmd, "@expires_utc", request.ExpiresUtc);
            PostgresqlCommandHelper.AddDate(cmd, "@decided_utc", request.DecidedUtc);
            PostgresqlCommandHelper.AddDate(cmd, "@created_utc", request.CreatedUtc);
            PostgresqlCommandHelper.AddDate(cmd, "@last_update_utc", request.LastUpdateUtc);
        }

        private static CliPermissionRequest FromReader(NpgsqlDataReader reader)
        {
            CliPermissionRequest request = new CliPermissionRequest();
            request.Id = reader["id"].ToString()!;
            // A stored Deny means no answer of its own: the request is parked.
            if (PostgresqlCommandHelper.ReadEnum(reader["timeout_decision"], ApprovalTimeoutDecisionEnum.Deny) == ApprovalTimeoutDecisionEnum.Approve) request.TimeoutDecision = ApprovalTimeoutDecisionEnum.Approve;
            request.EmployeeId = PostgresqlCommandHelper.ReadString(reader["employee_id"]);
            request.ExecutiveId = PostgresqlCommandHelper.ReadString(reader["executive_id"]);
            request.InputKey = PostgresqlCommandHelper.ReadString(reader["input_key"]);
            request.ParkedUtc = PostgresqlCommandHelper.ReadNullableDate(reader["parked_utc"]);
            request.AppliedUtc = PostgresqlCommandHelper.ReadNullableDate(reader["applied_utc"]);
            string? approver = PostgresqlCommandHelper.ReadString(reader["approver_user_id"]);
            if (approver != null) request.ApproverUserIds.Add(approver);
            request.TenantId = PostgresqlCommandHelper.ReadString(reader["tenant_id"]);
            request.UserId = PostgresqlCommandHelper.ReadString(reader["user_id"]);
            request.CaptainId = PostgresqlCommandHelper.ReadString(reader["captain_id"]);
            request.MissionId = PostgresqlCommandHelper.ReadString(reader["mission_id"]);
            request.VoyageId = PostgresqlCommandHelper.ReadString(reader["voyage_id"]);
            request.VesselId = PostgresqlCommandHelper.ReadString(reader["vessel_id"]);
            request.ConversationId = PostgresqlCommandHelper.ReadString(reader["conversation_id"]);
            request.MessageId = PostgresqlCommandHelper.ReadString(reader["message_id"]);
            request.Runtime = PostgresqlCommandHelper.ReadEnum(reader["runtime"], AgentRuntimeEnum.ClaudeCode);
            request.ToolName = reader["tool_name"]?.ToString() ?? String.Empty;
            request.InputText = reader["input_text"]?.ToString() ?? "{}";
            request.SummaryText = reader["summary_text"]?.ToString() ?? String.Empty;
            request.SuggestedRule = PostgresqlCommandHelper.ReadString(reader["suggested_rule"]);
            request.Status = PostgresqlCommandHelper.ReadEnum(reader["status"], CliPermissionRequestStatusEnum.Pending);
            string? source = PostgresqlCommandHelper.ReadString(reader["decision_source"]);
            request.DecisionSource = source != null && Enum.TryParse<CliPermissionDecisionSourceEnum>(source, true, out CliPermissionDecisionSourceEnum parsed) ? parsed : (CliPermissionDecisionSourceEnum?)null;
            request.RuleId = PostgresqlCommandHelper.ReadString(reader["rule_id"]);
            request.DecidedByUserId = PostgresqlCommandHelper.ReadString(reader["decided_by_user_id"]);
            request.DecisionMessage = PostgresqlCommandHelper.ReadString(reader["decision_message"]);
            request.ExpiresUtc = PostgresqlCommandHelper.ReadDate(reader["expires_utc"]);
            request.DecidedUtc = PostgresqlCommandHelper.ReadNullableDate(reader["decided_utc"]);
            request.CreatedUtc = PostgresqlCommandHelper.ReadDate(reader["created_utc"]);
            request.LastUpdateUtc = PostgresqlCommandHelper.ReadDate(reader["last_update_utc"]);
            return request;
        }

        #endregion
    }
}
