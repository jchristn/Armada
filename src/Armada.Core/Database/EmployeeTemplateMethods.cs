namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Employee template persistence, the same SQL for both providers.
    /// </summary>
    internal sealed class EmployeeTemplateMethods : IEmployeeTemplateMethods
    {
        private const string _Columns = "id, tenant_id, name, title, description, category, duties, planned_duties, instructions, prompt_template_name, suggested_skills_json, suggested_envelope, "
            + "suggested_routing_json, reports_to, source, library_name, created_by_user_id, created_utc, last_update_utc";

        private readonly BlackBoxSqlDialect _Sql;

        internal EmployeeTemplateMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<EmployeeTemplate> CreateAsync(EmployeeTemplate template, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(template);
            if (String.IsNullOrEmpty(template.TenantId)) throw new ArgumentNullException(nameof(template), "The template has no tenant id.");
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO employee_templates (" + _Columns + ") VALUES (@id, @tenant_id, @name, @title, @description, @category, @duties, "
                + "@planned_duties, @instructions, @prompt_template_name, @suggested_skills_json, @suggested_envelope, @suggested_routing_json, @reports_to, @source, @library_name, @created_by_user_id, @created_utc, @last_update_utc);",
                cmd => Bind(cmd, template), token), token).ConfigureAwait(false);
            return template;
        }

        /// <inheritdoc />
        public async Task<EmployeeTemplate?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) return null;
            return (await _Sql.QueryAsync("SELECT " + _Columns + " FROM employee_templates WHERE tenant_id = @tenant_id AND id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@id", id);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<EmployeeTemplate?> ReadByNameAsync(string tenantId, string name, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(name)) return null;
            return (await _Sql.QueryAsync("SELECT " + _Columns + " FROM employee_templates WHERE tenant_id = @tenant_id AND LOWER(name) = @name;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@name", name.Trim().ToLowerInvariant());
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public Task<List<EmployeeTemplate>> EnumerateAsync(string tenantId, int offset, int limit, EmployeeTemplateSourceEnum? source, bool newestFirst, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            string order = newestFirst ? " ORDER BY created_utc DESC, id DESC" : " ORDER BY created_utc, id";
            return _Sql.QueryAsync("SELECT " + _Columns + " FROM employee_templates WHERE tenant_id = @tenant_id" + (source.HasValue ? " AND source = @source" : "") + order + _Sql.Page(Math.Max(0, offset), Math.Max(0, limit)) + ";", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                if (source.HasValue) _Sql.Add(cmd, "@source", source.Value.ToString());
            }, FromReader, token);
        }

        /// <inheritdoc />
        public Task<long> CountAsync(string tenantId, EmployeeTemplateSourceEnum? source, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return _Sql.ScalarLongAsync("SELECT COUNT(*) FROM employee_templates WHERE tenant_id = @tenant_id" + (source.HasValue ? " AND source = @source" : "") + ";", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                if (source.HasValue) _Sql.Add(cmd, "@source", source.Value.ToString());
            }, token);
        }

        /// <inheritdoc />
        public async Task<HashSet<string>> ReadLibraryNamesAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            List<string> names = await _Sql.QueryAsync("SELECT library_name FROM employee_templates WHERE tenant_id = @tenant_id AND library_name IS NOT NULL;",
                cmd => _Sql.Add(cmd, "@tenant_id", tenantId), reader => reader["library_name"].ToString() ?? "", token).ConfigureAwait(false);
            return new HashSet<string>(names.Where(n => n.Length > 0), StringComparer.OrdinalIgnoreCase);
        }

        /// <inheritdoc />
        public async Task<bool> UpdateAsync(EmployeeTemplate template, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(template);
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE employee_templates SET name = @name, title = @title, description = @description, category = @category, duties = @duties, "
                    + "planned_duties = @planned_duties, instructions = @instructions, prompt_template_name = @prompt_template_name, suggested_skills_json = @suggested_skills_json, "
                    + "suggested_envelope = @suggested_envelope, suggested_routing_json = @suggested_routing_json, reports_to = @reports_to, last_update_utc = @last_update_utc "
                    + "WHERE tenant_id = @tenant_id AND id = @id;", cmd => Bind(cmd, template), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed > 0;
        }

        /// <inheritdoc />
        public async Task<bool> DeleteAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) return false;
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM employee_templates WHERE tenant_id = @tenant_id AND id = @id;", cmd =>
                {
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                    _Sql.Add(cmd, "@id", id);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed > 0;
        }

        /// <inheritdoc />
        public Task<long> CountHiresSinceAsync(string tenantId, string employeeId, DateTime sinceUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            return _Sql.ScalarLongAsync("SELECT COUNT(*) FROM employees WHERE tenant_id = @tenant_id AND created_by_employee_id = @employee_id AND created_utc >= @since;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@employee_id", employeeId);
                _Sql.AddDate(cmd, "@since", sinceUtc);
            }, token);
        }

        private void Bind(DbCommand cmd, EmployeeTemplate template)
        {
            _Sql.Add(cmd, "@id", template.Id);
            _Sql.Add(cmd, "@tenant_id", template.TenantId);
            _Sql.Add(cmd, "@name", template.Name);
            _Sql.Add(cmd, "@title", template.Title);
            _Sql.Add(cmd, "@description", template.Description);
            _Sql.Add(cmd, "@category", template.Category);
            _Sql.Add(cmd, "@duties", String.Join(",", template.Duties.Select(d => d.ToString())));
            _Sql.Add(cmd, "@planned_duties", template.PlannedDuties.Count == 0 ? null : String.Join(",", template.PlannedDuties));
            _Sql.Add(cmd, "@instructions", template.Instructions);
            _Sql.Add(cmd, "@prompt_template_name", template.PromptTemplateName);
            _Sql.Add(cmd, "@suggested_skills_json", template.SuggestedSkills.Count == 0 ? null : JsonSerializer.Serialize(template.SuggestedSkills));
            _Sql.Add(cmd, "@suggested_envelope", template.SuggestedEnvelope);
            _Sql.Add(cmd, "@suggested_routing_json", template.SuggestedRouting.Count == 0 ? null : JsonSerializer.Serialize(template.SuggestedRouting));
            _Sql.Add(cmd, "@reports_to", template.ReportsTo);
            _Sql.Add(cmd, "@source", template.Source.ToString());
            _Sql.Add(cmd, "@library_name", template.LibraryName);
            _Sql.Add(cmd, "@created_by_user_id", template.CreatedByUserId);
            _Sql.AddDate(cmd, "@created_utc", template.CreatedUtc);
            _Sql.AddDate(cmd, "@last_update_utc", template.LastUpdateUtc);
        }

        private EmployeeTemplate FromReader(DbDataReader reader)
        {
            return new EmployeeTemplate
            {
                Id = reader["id"].ToString()!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                Name = reader["name"].ToString() ?? "",
                Title = reader["title"].ToString() ?? "",
                Description = BlackBoxSqlDialect.ReadString(reader["description"]),
                Category = BlackBoxSqlDialect.ReadString(reader["category"]),
                Duties = Split(BlackBoxSqlDialect.ReadString(reader["duties"])).Select(d => Enum.TryParse(d, true, out DutyEnum duty) ? (DutyEnum?)duty : null).Where(d => d.HasValue).Select(d => d!.Value).ToList(),
                PlannedDuties = Split(BlackBoxSqlDialect.ReadString(reader["planned_duties"])),
                Instructions = BlackBoxSqlDialect.ReadString(reader["instructions"]),
                PromptTemplateName = BlackBoxSqlDialect.ReadString(reader["prompt_template_name"]),
                SuggestedSkills = ReadJson<List<string>>(reader["suggested_skills_json"]) ?? new List<string>(),
                SuggestedEnvelope = BlackBoxSqlDialect.ReadString(reader["suggested_envelope"]),
                SuggestedRouting = ReadJson<List<EmployeeCaptainPriority>>(reader["suggested_routing_json"]) ?? new List<EmployeeCaptainPriority>(),
                ReportsTo = BlackBoxSqlDialect.ReadString(reader["reports_to"]),
                Source = BlackBoxSqlDialect.ReadEnum(reader["source"], EmployeeTemplateSourceEnum.Custom),
                LibraryName = BlackBoxSqlDialect.ReadString(reader["library_name"]),
                CreatedByUserId = BlackBoxSqlDialect.ReadString(reader["created_by_user_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow
            };
        }

        private static List<string> Split(string? text)
        {
            return String.IsNullOrEmpty(text) ? new List<string>() : text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        }

        private static T? ReadJson<T>(object? value) where T : class
        {
            string? text = BlackBoxSqlDialect.ReadString(value);
            if (String.IsNullOrEmpty(text)) return null;
            try
            {
                return JsonSerializer.Deserialize<T>(text);
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
