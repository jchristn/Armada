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
    using Armada.Core.Models;

    /// <summary>
    /// Agent Card overrides, the same SQL for both providers. A list is stored one entry per line.
    /// </summary>
    internal sealed class AgentCardOverrideMethods : IAgentCardOverrideMethods
    {
        private const string _Description = "Description";
        private const string _DocumentationUrl = "DocumentationUrl";
        private const string _IconUrl = "IconUrl";
        private const string _ProviderOrganization = "ProviderOrganization";
        private const string _ProviderUrl = "ProviderUrl";
        private const string _DefaultInputModes = "DefaultInputModes";
        private const string _DefaultOutputModes = "DefaultOutputModes";

        private readonly BlackBoxSqlDialect _Sql;

        internal AgentCardOverrideMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<AgentCardOverrides> ReadAsync(string employeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            AgentCardOverrides overrides = new AgentCardOverrides();
            await _Sql.QueryAsync("SELECT field, value FROM " + AgentCardSchema.FieldsTable + " WHERE employee_id = @employee_id;", cmd => _Sql.Add(cmd, "@employee_id", employeeId), reader =>
            {
                string? value = BlackBoxSqlDialect.ReadString(reader["value"]);
                switch (reader["field"].ToString())
                {
                    case _Description: overrides.Description = value; break;
                    case _DocumentationUrl: overrides.DocumentationUrl = value; break;
                    case _IconUrl: overrides.IconUrl = value; break;
                    case _ProviderOrganization: overrides.ProviderOrganization = value; break;
                    case _ProviderUrl: overrides.ProviderUrl = value; break;
                    case _DefaultInputModes: overrides.DefaultInputModes = Lines(value); break;
                    case _DefaultOutputModes: overrides.DefaultOutputModes = Lines(value); break;
                }

                return true;
            }, token).ConfigureAwait(false);

            overrides.Skills = await _Sql.QueryAsync("SELECT * FROM " + AgentCardSchema.SkillsTable + " WHERE employee_id = @employee_id ORDER BY position, skill_key;", cmd => _Sql.Add(cmd, "@employee_id", employeeId), reader => new AgentCardSkillOverride
            {
                Id = reader["skill_key"].ToString()!,
                Name = BlackBoxSqlDialect.ReadString(reader["name"]),
                Description = BlackBoxSqlDialect.ReadString(reader["description"]),
                Tags = Lines(BlackBoxSqlDialect.ReadString(reader["tags"])),
                Examples = Lines(BlackBoxSqlDialect.ReadString(reader["examples"])),
                Hidden = BlackBoxSqlDialect.ReadBool(reader["hidden"], false)
            }, token).ConfigureAwait(false);
            return overrides;
        }

        /// <inheritdoc />
        public async Task WriteAsync(string tenantId, string employeeId, AgentCardOverrides overrides, string? userId, string? byEmployeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            ArgumentNullException.ThrowIfNull(overrides);
            DateTime now = DateTime.UtcNow;
            Dictionary<string, string?> fields = new Dictionary<string, string?>
            {
                [_Description] = overrides.Description,
                [_DocumentationUrl] = overrides.DocumentationUrl,
                [_IconUrl] = overrides.IconUrl,
                [_ProviderOrganization] = overrides.ProviderOrganization,
                [_ProviderUrl] = overrides.ProviderUrl,
                [_DefaultInputModes] = Join(overrides.DefaultInputModes),
                [_DefaultOutputModes] = Join(overrides.DefaultOutputModes)
            };

            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                foreach (string table in new[] { AgentCardSchema.FieldsTable, AgentCardSchema.SkillsTable })
                    await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + table + " WHERE employee_id = @employee_id;", cmd => _Sql.Add(cmd, "@employee_id", employeeId), token).ConfigureAwait(false);
                foreach (KeyValuePair<string, string?> field in fields.Where(f => f.Value != null))
                {
                    await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + AgentCardSchema.FieldsTable + " (employee_id, field, tenant_id, value, updated_by_user_id, updated_by_employee_id, last_update_utc) "
                        + "VALUES (@employee_id, @field, @tenant_id, @value, @user_id, @by_employee_id, @now);", cmd =>
                    {
                        _Sql.Add(cmd, "@employee_id", employeeId);
                        _Sql.Add(cmd, "@field", field.Key);
                        _Sql.Add(cmd, "@tenant_id", tenantId);
                        _Sql.Add(cmd, "@value", field.Value);
                        _Sql.Add(cmd, "@user_id", userId);
                        _Sql.Add(cmd, "@by_employee_id", byEmployeeId);
                        _Sql.AddDate(cmd, "@now", now);
                    }, token).ConfigureAwait(false);
                }

                int position = 0;
                foreach (AgentCardSkillOverride skill in overrides.Skills)
                {
                    int at = position++;
                    await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + AgentCardSchema.SkillsTable + " (employee_id, skill_key, tenant_id, position, name, description, tags, examples, hidden, updated_by_user_id, updated_by_employee_id, last_update_utc) "
                        + "VALUES (@employee_id, @skill_key, @tenant_id, @position, @name, @description, @tags, @examples, @hidden, @user_id, @by_employee_id, @now);", cmd =>
                    {
                        _Sql.Add(cmd, "@employee_id", employeeId);
                        _Sql.Add(cmd, "@skill_key", skill.Id);
                        _Sql.Add(cmd, "@tenant_id", tenantId);
                        _Sql.Add(cmd, "@position", at);
                        _Sql.Add(cmd, "@name", skill.Name);
                        _Sql.Add(cmd, "@description", skill.Description);
                        _Sql.Add(cmd, "@tags", Join(skill.Tags));
                        _Sql.Add(cmd, "@examples", Join(skill.Examples));
                        _Sql.Add(cmd, "@hidden", skill.Hidden ? 1 : 0);
                        _Sql.Add(cmd, "@user_id", userId);
                        _Sql.Add(cmd, "@by_employee_id", byEmployeeId);
                        _Sql.AddDate(cmd, "@now", now);
                    }, token).ConfigureAwait(false);
                }
            }, token).ConfigureAwait(false);
        }

        private static string? Join(List<string>? values)
        {
            return values == null ? null : String.Join("\n", values.Select(v => v.Replace('\n', ' ').Replace('\r', ' ').Trim()));
        }

        private static List<string>? Lines(string? value)
        {
            if (value == null) return null;
            return value.Length == 0 ? new List<string>() : value.Split('\n').ToList();
        }
    }
}
