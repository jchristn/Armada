namespace Armada.Core.Database.Postgresql.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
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
    /// PostgreSQL implementation of conversation persistence.
    /// </summary>
    public class ConversationMethods : IConversationMethods
    {
        #region Private-Members

        private static readonly string _Insert = @"INSERT INTO conversations
            (id, tenant_id, user_id, employee_id, vessel_id, objective_id, shared, title, captain_id, cli_permission_policy, harbor_id, working_directory, dock_id, selected_playbooks_json, summary_text, summary_utc, pinned, archived, last_message_utc, message_count, unread_count, created_utc, last_update_utc)
            VALUES
            (@id, @tenant_id, @user_id, @employee_id, @vessel_id, @objective_id, @shared, @title, @captain_id, @cli_permission_policy, @harbor_id, @working_directory, @dock_id, @selected_playbooks_json, @summary_text, @summary_utc, @pinned, @archived, @last_message_utc, @message_count, @unread_count, @created_utc, @last_update_utc);";

        // Leaves the folder and the place out: the row was read earlier, and a move made in between must stand.
        private static readonly string _Update = @"UPDATE conversations SET
            title = @title, vessel_id = @vessel_id, objective_id = @objective_id, shared = @shared, captain_id = @captain_id, harbor_id = @harbor_id, working_directory = @working_directory, dock_id = @dock_id, selected_playbooks_json = @selected_playbooks_json,
            summary_text = @summary_text, summary_utc = @summary_utc,
            pinned = @pinned, archived = @archived, last_update_utc = @last_update_utc
            WHERE tenant_id = @tenant_id AND id = @id;";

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
        public ConversationMethods(PostgresqlDatabaseDriver driver, DatabaseSettings settings, LoggingModule logging)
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
        public async Task<Conversation> CreateAsync(Conversation conversation, CancellationToken token = default)
        {
            if (conversation == null) throw new ArgumentNullException(nameof(conversation));
            if (String.IsNullOrEmpty(conversation.TenantId)) throw new ArgumentException("TenantId is required.", nameof(conversation));
            if (String.IsNullOrEmpty(conversation.UserId)) throw new ArgumentException("UserId is required.", nameof(conversation));

            conversation.LastUpdateUtc = DateTime.UtcNow;
            await PostgresqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (NpgsqlConnection conn, NpgsqlTransaction tx) =>
            {
                await PostgresqlCommandHelper.ExecuteAsync(conn, tx, _Insert, cmd => Bind(cmd, conversation), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return conversation;
        }

        /// <inheritdoc />
        public async Task<Conversation?> ReadAsync(string tenantId, string userId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            List<Conversation> rows = await PostgresqlCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM conversations WHERE tenant_id = @tenant_id AND user_id = @user_id AND id = @id;",
                cmd =>
                {
                    PostgresqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    PostgresqlCommandHelper.Add(cmd, "@user_id", userId);
                    PostgresqlCommandHelper.Add(cmd, "@id", id);
                }, FromReader, token).ConfigureAwait(false);
            return rows.FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<Conversation?> ReadByIdAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            List<Conversation> rows = await PostgresqlCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM conversations WHERE id = @id;",
                cmd => PostgresqlCommandHelper.Add(cmd, "@id", id), FromReader, token).ConfigureAwait(false);
            return rows.FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<List<Conversation>> EnumerateInactiveAsync(DateTime inactiveBeforeUtc, bool includeArchived, int maxResults, CancellationToken token = default)
        {
            if (maxResults < 1) maxResults = 1;
            if (maxResults > 1000) maxResults = 1000;

            return await PostgresqlCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM conversations WHERE pinned = @pinned" + (includeArchived ? "" : " AND archived = @archived") + " AND COALESCE(last_message_utc, created_utc) < @cutoff ORDER BY COALESCE(last_message_utc, created_utc) ASC LIMIT " + maxResults + ";",
                cmd =>
                {
                    PostgresqlCommandHelper.Add(cmd, "@pinned", false);
                    if (!includeArchived) PostgresqlCommandHelper.Add(cmd, "@archived", false);
                    PostgresqlCommandHelper.AddDate(cmd, "@cutoff", inactiveBeforeUtc);
                }, FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<Conversation>> EnumerateIdleDocksAsync(DateTime idleBeforeUtc, int maxResults, CancellationToken token = default)
        {
            if (maxResults < 1) maxResults = 1;
            if (maxResults > 1000) maxResults = 1000;

            return await PostgresqlCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM conversations WHERE dock_id IS NOT NULL AND (archived = @archived OR COALESCE(last_message_utc, created_utc) < @cutoff) ORDER BY COALESCE(last_message_utc, created_utc) ASC LIMIT " + maxResults + ";",
                cmd =>
                {
                    PostgresqlCommandHelper.Add(cmd, "@archived", true);
                    PostgresqlCommandHelper.AddDate(cmd, "@cutoff", idleBeforeUtc);
                }, FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> ArchiveIfInactiveAsync(string id, DateTime inactiveBeforeUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            int updated = 0;
            await PostgresqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (NpgsqlConnection conn, NpgsqlTransaction tx) =>
            {
                updated = await PostgresqlCommandHelper.ExecuteAsync(conn, tx,
                    "UPDATE conversations SET archived = @archived, last_update_utc = @now WHERE id = @id AND pinned = @pinned AND archived = @open AND COALESCE(last_message_utc, created_utc) < @cutoff;",
                    cmd =>
                    {
                        PostgresqlCommandHelper.Add(cmd, "@archived", true);
                        PostgresqlCommandHelper.AddDate(cmd, "@now", DateTime.UtcNow);
                        PostgresqlCommandHelper.Add(cmd, "@id", id);
                        PostgresqlCommandHelper.Add(cmd, "@pinned", false);
                        PostgresqlCommandHelper.Add(cmd, "@open", false);
                        PostgresqlCommandHelper.AddDate(cmd, "@cutoff", inactiveBeforeUtc);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return updated > 0;
        }

        /// <inheritdoc />
        public async Task<bool> UpdateCliPermissionPolicyAsync(string tenantId, string id, CliPermissionPolicyEnum? policy, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            int updated = 0;
            await PostgresqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (NpgsqlConnection conn, NpgsqlTransaction tx) =>
            {
                updated = await PostgresqlCommandHelper.ExecuteAsync(conn, tx,
                    "UPDATE conversations SET cli_permission_policy = @policy, last_update_utc = @now WHERE tenant_id = @tenant_id AND id = @id;",
                    cmd =>
                    {
                        PostgresqlCommandHelper.Add(cmd, "@policy", policy?.ToString());
                        PostgresqlCommandHelper.AddDate(cmd, "@now", DateTime.UtcNow);
                        PostgresqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                        PostgresqlCommandHelper.Add(cmd, "@id", id);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return updated > 0;
        }

        /// <inheritdoc />
        public async Task<Conversation> UpdateAsync(Conversation conversation, CancellationToken token = default)
        {
            if (conversation == null) throw new ArgumentNullException(nameof(conversation));
            if (String.IsNullOrEmpty(conversation.TenantId)) throw new ArgumentException("TenantId is required.", nameof(conversation));

            conversation.LastUpdateUtc = DateTime.UtcNow;
            await PostgresqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (NpgsqlConnection conn, NpgsqlTransaction tx) =>
            {
                await PostgresqlCommandHelper.ExecuteAsync(conn, tx, _Update, cmd =>
                {
                    PostgresqlCommandHelper.Add(cmd, "@title", conversation.Title);
                    PostgresqlCommandHelper.Add(cmd, "@vessel_id", conversation.VesselId);
                    PostgresqlCommandHelper.Add(cmd, "@objective_id", conversation.ObjectiveId);
                    PostgresqlCommandHelper.Add(cmd, "@shared", conversation.Shared ? 1 : 0);
                    PostgresqlCommandHelper.Add(cmd, "@captain_id", conversation.CaptainId);
                    PostgresqlCommandHelper.Add(cmd, "@harbor_id", conversation.HarborId);
                    PostgresqlCommandHelper.Add(cmd, "@working_directory", conversation.WorkingDirectory);
                    PostgresqlCommandHelper.Add(cmd, "@dock_id", conversation.DockId);
                    PostgresqlCommandHelper.Add(cmd, "@selected_playbooks_json", ConversationPlaybooks.Serialize(conversation.SelectedPlaybooks));
                    PostgresqlCommandHelper.Add(cmd, "@summary_text", conversation.SummaryText);
                    PostgresqlCommandHelper.AddDate(cmd, "@summary_utc", conversation.SummaryUtc);
                    PostgresqlCommandHelper.Add(cmd, "@pinned", conversation.Pinned);
                    PostgresqlCommandHelper.Add(cmd, "@archived", conversation.Archived);
                    PostgresqlCommandHelper.AddDate(cmd, "@last_update_utc", conversation.LastUpdateUtc);
                    PostgresqlCommandHelper.Add(cmd, "@tenant_id", conversation.TenantId);
                    PostgresqlCommandHelper.Add(cmd, "@id", conversation.Id);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);

            Conversation? stored = await ReadByIdAsync(conversation.Id, token).ConfigureAwait(false);
            return stored ?? conversation;
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Conversation>> EnumerateAsync(string tenantId, string userId, ConversationEnumerateRequest request, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            if (request == null) request = new ConversationEnumerateRequest();
            request.BindTo(tenantId, userId);

            List<string> conditions = new List<string> { "tenant_id = @tenant_id" };
            conditions.Add(request.SharedWithMe
                ? "user_id <> @user_id AND shared = 1 AND (EXISTS (SELECT 1 FROM office_members m WHERE m.employee_id = conversations.employee_id AND m.user_id = @user_id)"
                    + " OR EXISTS (SELECT 1 FROM employees e WHERE e.id = conversations.employee_id AND e.owner_user_id = @user_id))"
                : "user_id = @user_id");
            if (!String.IsNullOrEmpty(request.EmployeeId)) conditions.Add("employee_id = @employee_id");
            if (!String.IsNullOrEmpty(request.VesselId)) conditions.Add("vessel_id = @vessel_id");
            if (!String.IsNullOrEmpty(request.ObjectiveId)) conditions.Add("objective_id = @objective_id");
            if (!request.IncludeArchived) conditions.Add("archived = @archived");
            // A conversation whose folder no longer exists counts as outside folders, so that it is never lost from the list.
            if (request.Unfiled) conditions.Add("(folder_id IS NULL OR NOT EXISTS (SELECT 1 FROM conversation_folders f WHERE f.id = conversations.folder_id))");
            bool inFolder = !String.IsNullOrEmpty(request.FolderId);
            if (inFolder) conditions.Add("folder_id = @folder_id");
            string? search = String.IsNullOrWhiteSpace(request.Search) ? null : "%" + request.Search.Trim().ToLowerInvariant() + "%";
            if (search != null) conditions.Add("LOWER(title) LIKE @search");

            Action<NpgsqlCommand> bind = cmd =>
            {
                PostgresqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                PostgresqlCommandHelper.Add(cmd, "@user_id", userId);
                if (!String.IsNullOrEmpty(request.EmployeeId)) PostgresqlCommandHelper.Add(cmd, "@employee_id", request.EmployeeId);
                if (!String.IsNullOrEmpty(request.VesselId)) PostgresqlCommandHelper.Add(cmd, "@vessel_id", request.VesselId);
                if (!String.IsNullOrEmpty(request.ObjectiveId)) PostgresqlCommandHelper.Add(cmd, "@objective_id", request.ObjectiveId);
                if (!request.IncludeArchived) PostgresqlCommandHelper.Add(cmd, "@archived", false);
                if (inFolder) PostgresqlCommandHelper.Add(cmd, "@folder_id", request.FolderId);
                if (search != null) PostgresqlCommandHelper.Add(cmd, "@search", search);
            };

            string where = " WHERE " + String.Join(" AND ", conditions);

            using (NpgsqlConnection conn = new NpgsqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                long total = await PostgresqlCommandHelper.CountAsync(conn, "SELECT COUNT(*) FROM conversations" + where + ";", bind, token).ConfigureAwait(false);
                List<Conversation> rows = await PostgresqlCommandHelper.QueryAsync(conn,
                    "SELECT * FROM conversations" + where + " ORDER BY " + (inFolder ? "folder_position, id DESC" : "pinned DESC, COALESCE(last_message_utc, created_utc) DESC, id DESC") + PostgresqlCommandHelper.Page(request.Offset, request.Limit) + ";",
                    bind, FromReader, token).ConfigureAwait(false);

                return EnumerationResult<Conversation>.Create(request, rows, total);
            }
        }

        /// <inheritdoc />
        public async Task<bool> DeleteAsync(string tenantId, string userId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            int deleted = 0;
            await PostgresqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (NpgsqlConnection conn, NpgsqlTransaction tx) =>
            {
                object? owner = await PostgresqlCommandHelper.ScalarAsync(conn, tx,
                    "SELECT id FROM conversations WHERE tenant_id = @tenant_id AND user_id = @user_id AND id = @id;",
                    cmd =>
                    {
                        PostgresqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                        PostgresqlCommandHelper.Add(cmd, "@user_id", userId);
                        PostgresqlCommandHelper.Add(cmd, "@id", id);
                    }, token).ConfigureAwait(false);
                if (owner == null) return;

                Action<NpgsqlCommand> bindThread = cmd =>
                {
                    PostgresqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    PostgresqlCommandHelper.Add(cmd, "@conversation_id", id);
                };
                // The conversation's CLI tool permission requests go with it (their cards are its messages).
                await PostgresqlCommandHelper.ExecuteAsync(conn, tx, "DELETE FROM cli_permission_requests WHERE tenant_id = @tenant_id AND conversation_id = @conversation_id;", bindThread, token).ConfigureAwait(false);
                await PostgresqlCommandHelper.ExecuteAsync(conn, tx, "DELETE FROM conversation_question_sets WHERE tenant_id = @tenant_id AND conversation_id = @conversation_id;", bindThread, token).ConfigureAwait(false);
                await PostgresqlCommandHelper.ExecuteAsync(conn, tx, "DELETE FROM conversation_tool_calls WHERE tenant_id = @tenant_id AND conversation_id = @conversation_id;", bindThread, token).ConfigureAwait(false);
                // A mission still waits for the answer to its proposal, so that one outlives the conversation.
                await PostgresqlCommandHelper.ExecuteAsync(conn, tx, "UPDATE proposals SET conversation_id = NULL, message_id = NULL WHERE mission_id IS NOT NULL AND tenant_id = @tenant_id AND conversation_id = @conversation_id;", bindThread, token).ConfigureAwait(false);
                await PostgresqlCommandHelper.ExecuteAsync(conn, tx, "DELETE FROM proposals WHERE tenant_id = @tenant_id AND conversation_id = @conversation_id;", bindThread, token).ConfigureAwait(false);
                await PostgresqlCommandHelper.ExecuteAsync(conn, tx, "DELETE FROM tracked_work WHERE tenant_id = @tenant_id AND conversation_id = @conversation_id;", bindThread, token).ConfigureAwait(false);
                await PostgresqlCommandHelper.ExecuteAsync(conn, tx, "DELETE FROM conversation_messages WHERE tenant_id = @tenant_id AND conversation_id = @conversation_id;", bindThread, token).ConfigureAwait(false);
                deleted = await PostgresqlCommandHelper.ExecuteAsync(conn, tx, "DELETE FROM conversations WHERE tenant_id = @tenant_id AND id = @conversation_id;", bindThread, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted > 0;
        }

        /// <inheritdoc />
        public async Task<bool> MarkReadAsync(string tenantId, string userId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            int updated = 0;
            await PostgresqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (NpgsqlConnection conn, NpgsqlTransaction tx) =>
            {
                updated = await PostgresqlCommandHelper.ExecuteAsync(conn, tx,
                    "UPDATE conversations SET unread_count = 0 WHERE tenant_id = @tenant_id AND user_id = @user_id AND id = @id;",
                    cmd =>
                    {
                        PostgresqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                        PostgresqlCommandHelper.Add(cmd, "@user_id", userId);
                        PostgresqlCommandHelper.Add(cmd, "@id", id);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return updated > 0;
        }

        /// <inheritdoc />
        public async Task<bool> MarkUnreadAsync(string tenantId, string userId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            int updated = 0;
            await PostgresqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (NpgsqlConnection conn, NpgsqlTransaction tx) =>
            {
                updated = await PostgresqlCommandHelper.ExecuteAsync(conn, tx,
                    "UPDATE conversations SET unread_count = CASE WHEN unread_count > 0 THEN unread_count ELSE 1 END WHERE tenant_id = @tenant_id AND user_id = @user_id AND id = @id;",
                    cmd =>
                    {
                        PostgresqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                        PostgresqlCommandHelper.Add(cmd, "@user_id", userId);
                        PostgresqlCommandHelper.Add(cmd, "@id", id);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return updated > 0;
        }

        /// <inheritdoc />
        public async Task<int> AssignExecutiveAsync(string tenantId, string employeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));

            int updated = 0;
            await PostgresqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (NpgsqlConnection conn, NpgsqlTransaction tx) =>
            {
                updated = await PostgresqlCommandHelper.ExecuteAsync(conn, tx,
                    "UPDATE conversations SET employee_id = @employee_id WHERE tenant_id = @tenant_id AND employee_id IS NULL;",
                    cmd =>
                    {
                        PostgresqlCommandHelper.Add(cmd, "@employee_id", employeeId);
                        PostgresqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return updated;
        }

        /// <inheritdoc />
        public async Task<bool> IncrementUnreadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            int updated = 0;
            await PostgresqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (NpgsqlConnection conn, NpgsqlTransaction tx) =>
            {
                updated = await PostgresqlCommandHelper.ExecuteAsync(conn, tx,
                    "UPDATE conversations SET unread_count = unread_count + 1 WHERE tenant_id = @tenant_id AND id = @id;",
                    cmd =>
                    {
                        PostgresqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                        PostgresqlCommandHelper.Add(cmd, "@id", id);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return updated > 0;
        }

        #endregion

        #region Private-Methods

        private static void Bind(NpgsqlCommand cmd, Conversation conversation)
        {
            PostgresqlCommandHelper.Add(cmd, "@id", conversation.Id);
            PostgresqlCommandHelper.Add(cmd, "@tenant_id", conversation.TenantId);
            PostgresqlCommandHelper.Add(cmd, "@user_id", conversation.UserId);
            PostgresqlCommandHelper.Add(cmd, "@employee_id", conversation.EmployeeId);
            PostgresqlCommandHelper.Add(cmd, "@vessel_id", conversation.VesselId);
            PostgresqlCommandHelper.Add(cmd, "@objective_id", conversation.ObjectiveId);
            PostgresqlCommandHelper.Add(cmd, "@shared", conversation.Shared ? 1 : 0);
            PostgresqlCommandHelper.Add(cmd, "@title", conversation.Title);
            PostgresqlCommandHelper.Add(cmd, "@captain_id", conversation.CaptainId);
            PostgresqlCommandHelper.Add(cmd, "@cli_permission_policy", conversation.CliPermissionPolicy?.ToString());
            PostgresqlCommandHelper.Add(cmd, "@harbor_id", conversation.HarborId);
            PostgresqlCommandHelper.Add(cmd, "@working_directory", conversation.WorkingDirectory);
            PostgresqlCommandHelper.Add(cmd, "@dock_id", conversation.DockId);
            PostgresqlCommandHelper.Add(cmd, "@selected_playbooks_json", ConversationPlaybooks.Serialize(conversation.SelectedPlaybooks));
            PostgresqlCommandHelper.Add(cmd, "@summary_text", conversation.SummaryText);
            PostgresqlCommandHelper.AddDate(cmd, "@summary_utc", conversation.SummaryUtc);
            PostgresqlCommandHelper.Add(cmd, "@pinned", conversation.Pinned);
            PostgresqlCommandHelper.Add(cmd, "@archived", conversation.Archived);
            PostgresqlCommandHelper.AddDate(cmd, "@last_message_utc", conversation.LastMessageUtc);
            PostgresqlCommandHelper.Add(cmd, "@message_count", conversation.MessageCount);
            PostgresqlCommandHelper.Add(cmd, "@unread_count", conversation.UnreadCount);
            PostgresqlCommandHelper.AddDate(cmd, "@created_utc", conversation.CreatedUtc);
            PostgresqlCommandHelper.AddDate(cmd, "@last_update_utc", conversation.LastUpdateUtc);
        }

        private static Conversation FromReader(NpgsqlDataReader reader)
        {
            Conversation conversation = new Conversation();
            conversation.Id = reader["id"].ToString()!;
            conversation.TenantId = PostgresqlCommandHelper.ReadString(reader["tenant_id"]);
            conversation.UserId = PostgresqlCommandHelper.ReadString(reader["user_id"]);
            conversation.EmployeeId = PostgresqlCommandHelper.ReadString(reader["employee_id"]);
            conversation.FolderId = PostgresqlCommandHelper.ReadString(reader["folder_id"]);
            conversation.FolderPosition = Convert.ToInt32(reader["folder_position"]);
            conversation.VesselId = PostgresqlCommandHelper.ReadString(reader["vessel_id"]);
            conversation.ObjectiveId = PostgresqlCommandHelper.ReadString(reader["objective_id"]);
            conversation.Shared = PostgresqlCommandHelper.ReadInt(reader["shared"], 0) != 0;
            conversation.Title = reader["title"].ToString()!;
            conversation.CaptainId = PostgresqlCommandHelper.ReadString(reader["captain_id"]);
            string? cliPolicy = PostgresqlCommandHelper.ReadString(reader["cli_permission_policy"]);
            conversation.CliPermissionPolicy = cliPolicy != null && Enum.TryParse<CliPermissionPolicyEnum>(cliPolicy, true, out CliPermissionPolicyEnum parsedPolicy) ? parsedPolicy : (CliPermissionPolicyEnum?)null;
            conversation.HarborId = PostgresqlCommandHelper.ReadString(reader["harbor_id"]);
            conversation.WorkingDirectory = PostgresqlCommandHelper.ReadString(reader["working_directory"]);
            conversation.DockId = PostgresqlCommandHelper.ReadString(reader["dock_id"]);
            conversation.SelectedPlaybooks = ConversationPlaybooks.Deserialize(PostgresqlCommandHelper.ReadString(reader["selected_playbooks_json"]), conversation.Id);
            conversation.SummaryText = PostgresqlCommandHelper.ReadString(reader["summary_text"]);
            conversation.SummaryUtc = PostgresqlCommandHelper.ReadNullableDate(reader["summary_utc"]);
            conversation.Pinned = PostgresqlCommandHelper.ReadBool(reader["pinned"], false);
            conversation.Archived = PostgresqlCommandHelper.ReadBool(reader["archived"], false);
            conversation.LastMessageUtc = PostgresqlCommandHelper.ReadNullableDate(reader["last_message_utc"]);
            conversation.MessageCount = PostgresqlCommandHelper.ReadInt(reader["message_count"], 0);
            conversation.UnreadCount = PostgresqlCommandHelper.ReadInt(reader["unread_count"], 0);
            conversation.CreatedUtc = PostgresqlCommandHelper.ReadDate(reader["created_utc"]);
            conversation.LastUpdateUtc = PostgresqlCommandHelper.ReadDate(reader["last_update_utc"]);
            return conversation;
        }

        #endregion
    }
}
