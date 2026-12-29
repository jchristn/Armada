namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Models;
    using Armada.Core.Services.Ask;

    /// <summary>
    /// Folders of conversations on both providers. Thread safe.
    /// </summary>
    internal sealed class ConversationFolderMethods : IConversationFolderMethods
    {
        private const string _Owned = "tenant_id = @tenant_id AND user_id = @user_id";
        private const int _IdsPerQuery = 200;
        private readonly BlackBoxSqlDialect _Sql;

        internal ConversationFolderMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<ConversationFolder> CreateAsync(ConversationFolder folder, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(folder);
            Action<DbCommand> owner = Owner(folder.TenantId!, folder.UserId!);
            string employeeId = String.IsNullOrEmpty(folder.EmployeeId) ? throw new ArgumentException("EmployeeId is required.", nameof(folder)) : folder.EmployeeId;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await LockAsync(conn, tx, folder.TenantId!, folder.UserId!, employeeId, token).ConfigureAwait(false);
                ConversationFolderTree tree = await ReadTreeAsync(conn, tx, owner, employeeId, token).ConfigureAwait(false);
                ConversationFolder? parent = RequireParent(tree, folder.ParentFolderId);
                if (tree.Ordered.Count >= ConversationFolder.MaxFolders)
                    throw new ConversationFolderRefusedException(ConversationFolderRefusedException.TooManyCode, "You can have " + ConversationFolder.MaxFolders + " folders with one executive.");
                tree.RequireDepth(parent, 1);

                folder.ParentFolderId = parent?.Id;
                folder.Depth = (parent?.Depth ?? 0) + 1;
                folder.Position = 0;
                folder.LastUpdateUtc = DateTime.UtcNow;
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO conversation_folders (id, tenant_id, user_id, employee_id, parent_folder_id, name, position, collapsed, created_utc, last_update_utc) "
                    + "VALUES (@id, @tenant_id, @user_id, @employee_id, @parent, @name, 0, @collapsed, @created, @updated);", cmd =>
                    {
                        owner(cmd);
                        _Sql.Add(cmd, "@id", folder.Id);
                        _Sql.Add(cmd, "@employee_id", employeeId);
                        _Sql.Add(cmd, "@parent", folder.ParentFolderId);
                        _Sql.Add(cmd, "@name", folder.Name);
                        _Sql.Add(cmd, "@collapsed", folder.Collapsed ? 1 : 0);
                        _Sql.AddDate(cmd, "@created", folder.CreatedUtc);
                        _Sql.AddDate(cmd, "@updated", folder.LastUpdateUtc);
                    }, token).ConfigureAwait(false);
                await NumberAsync(conn, tx, new List<ConversationFolder> { folder }.Concat(tree.Children(employeeId, parent?.Id)), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return folder;
        }

        /// <inheritdoc />
        public async Task<ConversationFolder?> ReadAsync(string tenantId, string userId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) return null;
            Action<DbCommand> owner = Owner(tenantId, userId);
            return (await _Sql.QueryAsync("SELECT * FROM conversation_folders WHERE " + _Owned + " AND id = @id;", cmd =>
            {
                owner(cmd);
                _Sql.Add(cmd, "@id", id);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<List<ConversationFolder>> EnumerateAsync(string tenantId, string userId, string? employeeId, CancellationToken token = default)
        {
            Action<DbCommand> owner = Owner(tenantId, userId);
            bool one = !String.IsNullOrEmpty(employeeId);
            Action<DbCommand> bind = cmd =>
            {
                owner(cmd);
                if (one) _Sql.Add(cmd, "@employee_id", employeeId);
            };
            string where = " WHERE " + _Owned + (one ? " AND employee_id = @employee_id" : "");
            ConversationFolderTree tree = new ConversationFolderTree(await _Sql.QueryAsync("SELECT * FROM conversation_folders" + where + ";", bind, FromReader, token).ConfigureAwait(false));
            if (tree.Ordered.Count == 0) return new List<ConversationFolder>();
            string open = "archived = " + _Sql.False;
            tree.ApplyCounts(await _Sql.QueryAsync("SELECT folder_id, SUM(CASE WHEN " + open + " THEN 1 ELSE 0 END) AS conversations, SUM(CASE WHEN " + open + " THEN unread_count ELSE 0 END) AS unread, "
                + "SUM(CASE WHEN " + open + " THEN 0 ELSE 1 END) AS archived_count, SUM(CASE WHEN pinned = " + _Sql.True + " THEN 1 ELSE 0 END) AS pinned_count FROM conversations" + where + " AND folder_id IS NOT NULL GROUP BY folder_id;",
                bind, reader => new ConversationFolderCount
                {
                    FolderId = reader["folder_id"].ToString()!,
                    Conversations = Number(reader["conversations"]),
                    Unread = Number(reader["unread"]),
                    Archived = Number(reader["archived_count"]),
                    Pinned = Number(reader["pinned_count"])
                }, token).ConfigureAwait(false));
            return tree.Ordered.ToList();
        }

        /// <inheritdoc />
        public Task<bool> UpdateAsync(string tenantId, string userId, string id, ConversationFolderUpdateRequest change, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(change);
            return ChangeAsync(tenantId, userId, id, async (DbConnection conn, DbTransaction tx, ConversationFolderTree tree, ConversationFolder folder) =>
            {
                ConversationFolder? parent = change.ParentFolderId == null ? tree.Find(folder.ParentFolderId) : RequireParent(tree, change.ParentFolderId);
                bool newParent = !String.Equals(parent?.Id, folder.ParentFolderId, StringComparison.Ordinal);
                List<ConversationFolder> siblings = tree.Children(folder.EmployeeId, parent?.Id).Where(f => !ReferenceEquals(f, folder)).ToList();
                bool places = newParent || change.BeforeFolderId != null;
                int at = change.BeforeFolderId == null ? 0 : siblings.Count;
                if (newParent) tree.RequireMove(folder, parent);
                if (!String.IsNullOrEmpty(change.BeforeFolderId))
                {
                    at = siblings.FindIndex(f => String.Equals(f.Id, change.BeforeFolderId, StringComparison.Ordinal));
                    if (at < 0) throw new ArgumentException("BeforeFolderId must name another folder with the same parent.");
                }

                await _Sql.ExecuteAsync(conn, tx, "UPDATE conversation_folders SET name = @name, collapsed = @collapsed, parent_folder_id = @parent, last_update_utc = @now WHERE id = @id;", cmd =>
                {
                    _Sql.Add(cmd, "@name", change.Name ?? folder.Name);
                    _Sql.Add(cmd, "@collapsed", (change.Collapsed ?? folder.Collapsed) ? 1 : 0);
                    _Sql.Add(cmd, "@parent", parent?.Id);
                    _Sql.AddDate(cmd, "@now", DateTime.UtcNow);
                    _Sql.Add(cmd, "@id", folder.Id);
                }, token).ConfigureAwait(false);
                if (!places) return true;
                siblings.Insert(at, folder);
                await NumberAsync(conn, tx, siblings, token).ConfigureAwait(false);
                return true;
            }, token);
        }

        /// <inheritdoc />
        public Task<bool> DissolveAsync(string tenantId, string userId, string id, CancellationToken token = default)
        {
            Action<DbCommand> owner = Owner(tenantId, userId);
            return ChangeAsync(tenantId, userId, id, async (DbConnection conn, DbTransaction tx, ConversationFolderTree tree, ConversationFolder folder) =>
            {
                ConversationFolder? parent = tree.Find(folder.ParentFolderId);
                Action<DbCommand> bind = cmd =>
                {
                    owner(cmd);
                    _Sql.Add(cmd, "@from", folder.Id);
                    _Sql.Add(cmd, "@to", parent?.Id);
                };
                if (parent == null)
                {
                    await _Sql.ExecuteAsync(conn, tx, "UPDATE conversations SET folder_id = @to, folder_position = 0 WHERE " + _Owned + " AND folder_id = @from;", bind, token).ConfigureAwait(false);
                }
                else
                {
                    List<string> moving = await ConversationIdsAsync(conn, tx, owner, folder.Id, token).ConfigureAwait(false);
                    await PlaceAsync(conn, tx, owner, parent, moving, null, token).ConfigureAwait(false);
                }

                // The subfolders take the place of the folder among its siblings.
                List<ConversationFolder> children = tree.Children(folder.EmployeeId, folder.Id).ToList();
                List<ConversationFolder> siblings = tree.Children(folder.EmployeeId, parent?.Id).ToList();
                int at = siblings.IndexOf(folder);
                siblings.RemoveAt(at);
                siblings.InsertRange(at, children);
                await _Sql.ExecuteAsync(conn, tx, "UPDATE conversation_folders SET parent_folder_id = @to WHERE " + _Owned + " AND parent_folder_id = @from;", bind, token).ConfigureAwait(false);
                await NumberAsync(conn, tx, siblings, token).ConfigureAwait(false);
                return await _Sql.ExecuteAsync(conn, tx, "DELETE FROM conversation_folders WHERE " + _Owned + " AND id = @from;", cmd =>
                {
                    owner(cmd);
                    _Sql.Add(cmd, "@from", folder.Id);
                }, token).ConfigureAwait(false) > 0;
            }, token);
        }

        /// <inheritdoc />
        public Task<bool> DeleteEmptyAsync(string tenantId, string userId, string id, CancellationToken token = default)
        {
            Action<DbCommand> owner = Owner(tenantId, userId);
            return ChangeAsync(tenantId, userId, id, async (DbConnection conn, DbTransaction tx, ConversationFolderTree tree, ConversationFolder folder) =>
            {
                if (tree.Children(folder.EmployeeId, folder.Id).Count > 0) return false;
                return await _Sql.ExecuteAsync(conn, tx, "DELETE FROM conversation_folders WHERE " + _Owned + " AND id = @id "
                    + "AND NOT EXISTS (SELECT 1 FROM conversations t WHERE t.tenant_id = @tenant_id AND t.user_id = @user_id AND t.folder_id = @id);", cmd =>
                    {
                        owner(cmd);
                        _Sql.Add(cmd, "@id", folder.Id);
                    }, token).ConfigureAwait(false) > 0;
            }, token);
        }

        /// <inheritdoc />
        public async Task<List<string>> EnumerateConversationIdsAsync(string tenantId, string userId, string id, CancellationToken token = default)
        {
            using (DbConnection conn = _Sql.CreateConnection())
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                return await ConversationIdsAsync(conn, null, Owner(tenantId, userId), id, token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task<List<string>> MoveConversationsAsync(string tenantId, string userId, IReadOnlyList<string> conversationIds, string? folderId, string? beforeConversationId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(conversationIds);
            Action<DbCommand> owner = Owner(tenantId, userId);
            List<string> ids = conversationIds.Distinct(StringComparer.Ordinal).ToList();
            List<string> employees = new List<string>();
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                Dictionary<string, string> executives = await ReadExecutivesAsync(conn, tx, owner, ids, token).ConfigureAwait(false);
                string? missing = ids.FirstOrDefault(i => !executives.ContainsKey(i));
                if (missing != null) throw new KeyNotFoundException("Conversation not found: " + missing);
                employees = executives.Values.Distinct(StringComparer.Ordinal).OrderBy(e => e, StringComparer.Ordinal).ToList();
                if (String.IsNullOrEmpty(folderId))
                {
                    // Always in the same order, so that two moves that touch several executives cannot wait for each other.
                    foreach (string employee in employees) await LockAsync(conn, tx, tenantId, userId, employee, token).ConfigureAwait(false);
                    foreach (string id in ids) await FileAsync(conn, tx, owner, id, null, 0, token).ConfigureAwait(false);
                    return;
                }

                ConversationFolder? folder = await ReadOneAsync(conn, tx, owner, folderId, token).ConfigureAwait(false);
                if (folder == null) throw new KeyNotFoundException("Folder not found: " + folderId);
                await LockAsync(conn, tx, tenantId, userId, folder.EmployeeId!, token).ConfigureAwait(false);
                // It may have been deleted while this waited for its turn.
                if (await ReadOneAsync(conn, tx, owner, folderId, token).ConfigureAwait(false) == null) throw new KeyNotFoundException("Folder not found: " + folderId);
                string? stranger = ids.FirstOrDefault(i => !String.Equals(executives[i], folder.EmployeeId, StringComparison.Ordinal));
                if (stranger != null) throw new ArgumentException("Conversation " + stranger + " is with another executive than the folder.");
                await PlaceAsync(conn, tx, owner, folder, ids, beforeConversationId, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return employees;
        }

        // Runs a change of one folder alone among all changes to the folders of its owner with its executive.
        private async Task<bool> ChangeAsync(string tenantId, string userId, string id, Func<DbConnection, DbTransaction, ConversationFolderTree, ConversationFolder, Task<bool>> change, CancellationToken token)
        {
            Action<DbCommand> owner = Owner(tenantId, userId);
            bool changed = false;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                ConversationFolder? known = await ReadOneAsync(conn, tx, owner, id, token).ConfigureAwait(false);
                if (known == null) return;
                await LockAsync(conn, tx, tenantId, userId, known.EmployeeId!, token).ConfigureAwait(false);
                ConversationFolderTree tree = await ReadTreeAsync(conn, tx, owner, known.EmployeeId!, token).ConfigureAwait(false);
                ConversationFolder? folder = tree.Find(id);
                changed = folder != null && await change(conn, tx, tree, folder).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed;
        }

        // SQLite runs one write at a time already.
        private async Task LockAsync(DbConnection conn, DbTransaction tx, string tenantId, string userId, string employeeId, CancellationToken token)
        {
            if (_Sql.Provider != "Postgresql") return;
            await _Sql.ExecuteAsync(conn, tx, "SELECT pg_advisory_xact_lock(hashtextextended(@key, 0));",
                cmd => _Sql.Add(cmd, "@key", "armada.conversation-folders." + tenantId + "." + userId + "." + employeeId), token).ConfigureAwait(false);
        }

        private static ConversationFolder? RequireParent(ConversationFolderTree tree, string? parentId)
        {
            if (String.IsNullOrEmpty(parentId)) return null;
            return tree.Find(parentId) ?? throw new KeyNotFoundException("Folder not found: " + parentId);
        }

        private async Task<ConversationFolderTree> ReadTreeAsync(DbConnection conn, DbTransaction tx, Action<DbCommand> owner, string employeeId, CancellationToken token)
        {
            return new ConversationFolderTree(await _Sql.QueryAsync(conn, tx, "SELECT * FROM conversation_folders WHERE " + _Owned + " AND employee_id = @employee_id;", cmd =>
            {
                owner(cmd);
                _Sql.Add(cmd, "@employee_id", employeeId);
            }, FromReader, token).ConfigureAwait(false));
        }

        private async Task<ConversationFolder?> ReadOneAsync(DbConnection conn, DbTransaction tx, Action<DbCommand> owner, string id, CancellationToken token)
        {
            return (await _Sql.QueryAsync(conn, tx, "SELECT * FROM conversation_folders WHERE " + _Owned + " AND id = @id;", cmd =>
            {
                owner(cmd);
                _Sql.Add(cmd, "@id", id);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        private async Task NumberAsync(DbConnection conn, DbTransaction tx, IEnumerable<ConversationFolder> siblings, CancellationToken token)
        {
            int position = 0;
            foreach (ConversationFolder folder in siblings)
            {
                int place = position++;
                if (folder.Position == place) continue;
                folder.Position = place;
                await _Sql.ExecuteAsync(conn, tx, "UPDATE conversation_folders SET position = @position WHERE id = @id;", cmd =>
                {
                    _Sql.Add(cmd, "@position", place);
                    _Sql.Add(cmd, "@id", folder.Id);
                }, token).ConfigureAwait(false);
            }
        }

        private Task<List<string>> ConversationIdsAsync(DbConnection conn, DbTransaction? tx, Action<DbCommand> owner, string folderId, CancellationToken token)
        {
            return _Sql.QueryAsync(conn, tx, "SELECT id FROM conversations WHERE " + _Owned + " AND folder_id = @folder_id ORDER BY folder_position, id DESC;", cmd =>
            {
                owner(cmd);
                _Sql.Add(cmd, "@folder_id", folderId);
            }, reader => reader["id"].ToString()!, token);
        }

        private async Task<Dictionary<string, string>> ReadExecutivesAsync(DbConnection conn, DbTransaction tx, Action<DbCommand> owner, List<string> ids, CancellationToken token)
        {
            Dictionary<string, string> executives = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string[] chunk in ids.Chunk(_IdsPerQuery))
            {
                string names = String.Join(", ", Enumerable.Range(0, chunk.Length).Select(i => "@id" + i.ToString(CultureInfo.InvariantCulture)));
                List<Conversation> rows = await _Sql.QueryAsync(conn, tx, "SELECT id, employee_id FROM conversations WHERE " + _Owned + " AND id IN (" + names + ");", cmd =>
                {
                    owner(cmd);
                    for (int i = 0; i < chunk.Length; i++) _Sql.Add(cmd, "@id" + i.ToString(CultureInfo.InvariantCulture), chunk[i]);
                }, reader => new Conversation { Id = reader["id"].ToString()!, EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]) }, token).ConfigureAwait(false);
                foreach (Conversation row in rows) executives[row.Id] = row.EmployeeId ?? String.Empty;
            }

            return executives;
        }

        // Shifts the conversations from the place on, then writes the moved ones. Gaps in the numbers are harmless.
        private async Task PlaceAsync(DbConnection conn, DbTransaction tx, Action<DbCommand> owner, ConversationFolder folder, List<string> ids, string? beforeConversationId, CancellationToken token)
        {
            List<string> stay = (await ConversationIdsAsync(conn, tx, owner, folder.Id, token).ConfigureAwait(false)).Except(ids, StringComparer.Ordinal).ToList();
            if (stay.Count + ids.Count > ConversationFolder.MaxConversations)
                throw new ConversationFolderRefusedException(ConversationFolderRefusedException.FullCode, "A folder can hold " + ConversationFolder.MaxConversations + " conversations.");
            Action<DbCommand> bind = cmd =>
            {
                owner(cmd);
                _Sql.Add(cmd, "@folder_id", folder.Id);
            };
            string inFolder = " FROM conversations WHERE " + _Owned + " AND folder_id = @folder_id";
            int at;
            if (beforeConversationId == null)
            {
                at = 0;
            }
            else if (beforeConversationId.Length == 0)
            {
                at = (int)await _Sql.ScalarLongAsync(conn, tx, "SELECT COALESCE(MAX(folder_position), -1) + 1" + inFolder + ";", bind, token).ConfigureAwait(false);
            }
            else
            {
                if (!stay.Contains(beforeConversationId, StringComparer.Ordinal)) throw new ArgumentException("BeforeConversationId must name another conversation in the folder.");
                at = (int)await _Sql.ScalarLongAsync(conn, tx, "SELECT folder_position" + inFolder + " AND id = @before;", cmd =>
                {
                    bind(cmd);
                    _Sql.Add(cmd, "@before", beforeConversationId);
                }, token).ConfigureAwait(false);
            }

            await _Sql.ExecuteAsync(conn, tx, "UPDATE conversations SET folder_position = folder_position + @count WHERE " + _Owned + " AND folder_id = @folder_id AND folder_position >= @at;", cmd =>
            {
                bind(cmd);
                _Sql.Add(cmd, "@count", ids.Count);
                _Sql.Add(cmd, "@at", at);
            }, token).ConfigureAwait(false);
            for (int i = 0; i < ids.Count; i++) await FileAsync(conn, tx, owner, ids[i], folder.Id, at + i, token).ConfigureAwait(false);
        }

        private Task<int> FileAsync(DbConnection conn, DbTransaction tx, Action<DbCommand> owner, string conversationId, string? folderId, int position, CancellationToken token)
        {
            return _Sql.ExecuteAsync(conn, tx, "UPDATE conversations SET folder_id = @folder_id, folder_position = @position WHERE " + _Owned + " AND id = @id;", cmd =>
            {
                owner(cmd);
                _Sql.Add(cmd, "@folder_id", folderId);
                _Sql.Add(cmd, "@position", position);
                _Sql.Add(cmd, "@id", conversationId);
            }, token);
        }

        private Action<DbCommand> Owner(string tenantId, string userId)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            return cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@user_id", userId);
            };
        }

        private static int Number(object? value)
        {
            return (int)Math.Min(Int32.MaxValue, BlackBoxSqlDialect.ReadLong(value, 0));
        }

        private ConversationFolder FromReader(DbDataReader reader)
        {
            return new ConversationFolder
            {
                Id = reader["id"].ToString()!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                UserId = BlackBoxSqlDialect.ReadString(reader["user_id"]),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                ParentFolderId = BlackBoxSqlDialect.ReadString(reader["parent_folder_id"]),
                Name = reader["name"].ToString()!,
                Position = Number(reader["position"]),
                Collapsed = BlackBoxSqlDialect.ReadBool(reader["collapsed"], false),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
