namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// The data step of migration 168 (AG-1.13). It renames each stored persona.* template to employee.* with its variants
    /// and copies, rewrites the two old placeholders in the text of every template, follows the names wherever one is
    /// stored (personas, employees, project profile overrides, revisions), and writes the template's text into every
    /// revision that has none. A template that already had an employee.* name that is now needed moves aside to
    /// "name.custom", and whatever names it follows. It runs after the move of the personas, works whether or not the
    /// persona tables are still there, and changes nothing when run again.
    /// </summary>
    internal sealed class EmployeeTemplatesDataStep : ISchemaDataStep
    {
        #region Public-Members

        /// <inheritdoc />
        public string Name { get; } = "rename persona prompt templates to employee prompt templates";

        /// <inheritdoc />
        public int Revision { get; } = 1;

        /// <summary>
        /// The templates with a name of 1.x.
        /// </summary>
        internal const string HasOldName = "substr(name, 1, 8) = 'persona.'";

        #endregion

        #region Private-Members

        private const string _OldPrefix = "persona.";
        private const string _NewPrefix = "employee.";
        private static readonly Regex _NameInJson = new Regex("(?<=\"PromptTemplateName\"\\s*:\\s*\")[^\"\\\\]*(?=\")", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task RunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            long before = await context.CountAsync("SELECT COUNT(*) FROM prompt_templates", token).ConfigureAwait(false);

            List<string> old = await context.ReadColumnAsync("SELECT DISTINCT name FROM prompt_templates WHERE " + HasOldName + " ORDER BY name", token).ConfigureAwait(false);
            HashSet<string> taken = new HashSet<string>(await context.ReadColumnAsync("SELECT DISTINCT name FROM prompt_templates", token).ConfigureAwait(false), StringComparer.Ordinal);
            Dictionary<string, string> aside = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string name in old)
            {
                string wanted = Renamed(name);
                if (!taken.Contains(wanted)) continue;
                string free = wanted + ".custom";
                for (int i = 2; taken.Contains(free) || taken.Contains(_OldPrefix + free.Substring(_NewPrefix.Length)); i++) free = wanted + ".custom" + i;
                aside[wanted] = free;
                taken.Add(free);
            }

            foreach (KeyValuePair<string, string> move in aside)
                await ExecuteAsync(context, "UPDATE prompt_templates SET name = @new WHERE name = @old", token, "@new", move.Value, "@old", move.Key).ConfigureAwait(false);

            // The old names are rewritten only after every name in the way has moved, and references in one pass, so a
            // reference to a template that moved aside is never taken for one to the renamed template.
            await context.ExecuteAsync("UPDATE prompt_templates SET name = 'employee.' || substr(name, 9), "
                + "category = CASE WHEN category = 'persona' THEN 'employee' ELSE category END, "
                + "description = CASE WHEN is_built_in = " + True(context) + " THEN REPLACE(REPLACE(REPLACE(description, 'persona.', 'employee.'), ' persona ', ' employee '), ' persona:', ' employee:') ELSE description END "
                + "WHERE " + HasOldName, token).ConfigureAwait(false);
            await context.ExecuteAsync("UPDATE prompt_templates SET category = 'employee' WHERE category = 'persona'", token).ConfigureAwait(false);
            await context.ExecuteAsync("UPDATE prompt_templates SET content = REPLACE(REPLACE(content, '{MissionPersona}', '{MissionEmployee}'), '{PersonaPrompt}', '{EmployeePrompt}') "
                + "WHERE content LIKE '%{MissionPersona}%' OR content LIKE '%{PersonaPrompt}%'", token).ConfigureAwait(false);

            foreach (string table in new[] { "personas", EmployeesSchema.EmployeesTable })
                await RenameReferencesAsync(context, table, aside, token).ConfigureAwait(false);
            await RenameOverridesAsync(context, aside, token).ConfigureAwait(false);
            await FillRevisionsAsync(context, aside, token).ConfigureAwait(false);

            long after = await context.CountAsync("SELECT COUNT(*) FROM prompt_templates", token).ConfigureAwait(false);
            long left = await context.CountAsync("SELECT COUNT(*) FROM prompt_templates WHERE " + HasOldName, token).ConfigureAwait(false);
            if (after != before || left != 0)
                throw new SchemaVerificationException(Name, new[] { "The rename of the prompt templates kept " + after + " of " + before + " templates and left " + left + " with an old name." });
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// The 2.0 name of a template.
        /// </summary>
        /// <param name="name">Name in 1.x.</param>
        /// <returns>The name, with the new prefix when it had the old one.</returns>
        internal static string Renamed(string name)
        {
            return name.StartsWith(_OldPrefix, StringComparison.Ordinal) ? _NewPrefix + name.Substring(_OldPrefix.Length) : name;
        }

        #endregion

        #region Private-Methods

        private static string Renamed(string name, Dictionary<string, string> aside)
        {
            return aside.TryGetValue(name, out string? moved) ? moved : Renamed(name);
        }

        private static string True(SchemaStepContext context)
        {
            return context.Provider == DatabaseTypeEnum.Postgresql ? "TRUE" : "1";
        }

        private static async Task RenameReferencesAsync(SchemaStepContext context, string table, Dictionary<string, string> aside, CancellationToken token)
        {
            if (!(await ColumnsAsync(context, table, token).ConfigureAwait(false)).Contains("prompt_template_name")) return;
            foreach (KeyValuePair<string, string> move in aside)
                await ExecuteAsync(context, "UPDATE " + table + " SET prompt_template_name = @new WHERE prompt_template_name = @old", token, "@new", move.Value, "@old", move.Key).ConfigureAwait(false);

            await context.ExecuteAsync("UPDATE " + table + " SET prompt_template_name = 'employee.' || substr(prompt_template_name, 9) WHERE substr(prompt_template_name, 1, 8) = 'persona.'", token).ConfigureAwait(false);
        }

        // The overrides of a project profile are one JSON column, which the move of the personas may have renamed.
        private static async Task RenameOverridesAsync(SchemaStepContext context, Dictionary<string, string> aside, CancellationToken token)
        {
            foreach (string column in (await ColumnsAsync(context, "project_profiles", token).ConfigureAwait(false)).Where(c => c.EndsWith("_overrides_json", StringComparison.Ordinal)))
            {
                foreach (string id in await context.ReadColumnAsync("SELECT id FROM project_profiles WHERE " + column + " IS NOT NULL", token).ConfigureAwait(false))
                {
                    string json = await ReadAsync(context, "SELECT " + column + " FROM project_profiles WHERE id = @id", id, token).ConfigureAwait(false) ?? String.Empty;
                    string renamed = _NameInJson.Replace(json, match => Renamed(match.Value, aside));
                    if (!String.Equals(json, renamed, StringComparison.Ordinal))
                        await ExecuteAsync(context, "UPDATE project_profiles SET " + column + " = @json WHERE id = @id", token, "@json", renamed, "@id", id).ConfigureAwait(false);
                }
            }
        }

        private static async Task FillRevisionsAsync(SchemaStepContext context, Dictionary<string, string> aside, CancellationToken token)
        {
            Dictionary<string, PromptTemplate?> templates = new Dictionary<string, PromptTemplate?>(StringComparer.Ordinal);
            foreach (string id in await context.ReadColumnAsync("SELECT id FROM employee_revisions WHERE prompt_template_hash IS NULL", token).ConfigureAwait(false))
            {
                string json = await ReadAsync(context, "SELECT definition_json FROM employee_revisions WHERE id = @id", id, token).ConfigureAwait(false) ?? String.Empty;
                EmployeeDefinition definition = EmployeeDefinition.FromJson(json);
                if (definition.PromptTemplateContent == null)
                {
                    definition.PromptTemplateName = Renamed(definition.PromptTemplateName, aside);
                    if (!templates.TryGetValue(definition.PromptTemplateName, out PromptTemplate? template))
                    {
                        template = await ReadTemplateAsync(context, definition.PromptTemplateName, token).ConfigureAwait(false);
                        templates[definition.PromptTemplateName] = template;
                    }

                    string? tenantId = await ReadAsync(context, "SELECT tenant_id FROM employee_revisions WHERE id = @id", id, token).ConfigureAwait(false);
                    string? userId = await ReadAsync(context, "SELECT e.user_id FROM employees e JOIN employee_revisions r ON r.employee_id = e.id WHERE r.id = @id", id, token).ConfigureAwait(false);
                    if (template != null && EmployeeService.MayHold(tenantId, userId, template.TenantId, template.UserId, template.Scope)) definition.PromptTemplateContent = template.Content;
                }

                string? hash = definition.PromptTemplateContent == null ? null : EmployeeDefinition.HashText(definition.PromptTemplateContent);
                await ExecuteAsync(context, "UPDATE employee_revisions SET definition_json = @json, content_hash = @content_hash, prompt_template_hash = @hash WHERE id = @id", token,
                    "@json", definition.ToJson(), "@content_hash", definition.ComputeHash(), "@hash", hash, "@id", id).ConfigureAwait(false);
            }
        }

        private static async Task<PromptTemplate?> ReadTemplateAsync(SchemaStepContext context, string name, CancellationToken token)
        {
            using (DbCommand command = context.CreateCommand("SELECT tenant_id, user_id, scope, content FROM prompt_templates WHERE name = @name"))
            {
                Add(command, "@name", name);
                using (DbDataReader reader = await command.ExecuteReaderAsync(token).ConfigureAwait(false))
                {
                    if (!await reader.ReadAsync(token).ConfigureAwait(false)) return null;
                    PromptTemplate template = new PromptTemplate(name, reader["content"].ToString() ?? String.Empty);
                    template.TenantId = reader["tenant_id"] as string;
                    template.UserId = reader["user_id"] as string;
                    if (Enum.TryParse(reader["scope"] as string, out ScopeEnum scope)) template.Scope = scope;
                    return template;
                }
            }
        }

        private static async Task<HashSet<string>> ColumnsAsync(SchemaStepContext context, string table, CancellationToken token)
        {
            string sql = context.Provider == DatabaseTypeEnum.Postgresql
                ? "SELECT column_name FROM information_schema.columns WHERE table_schema = current_schema() AND table_name = '" + table + "'"
                : "SELECT name FROM pragma_table_info('" + table + "')";
            return new HashSet<string>(await context.ReadColumnAsync(sql, token).ConfigureAwait(false), StringComparer.Ordinal);
        }

        private static async Task<string?> ReadAsync(SchemaStepContext context, string sql, string id, CancellationToken token)
        {
            using (DbCommand command = context.CreateCommand(sql))
            {
                Add(command, "@id", id);
                object? value = await command.ExecuteScalarAsync(token).ConfigureAwait(false);
                return value as string;
            }
        }

        private static async Task ExecuteAsync(SchemaStepContext context, string sql, CancellationToken token, params string?[] parameters)
        {
            using (DbCommand command = context.CreateCommand(sql))
            {
                for (int i = 0; i < parameters.Length; i += 2) Add(command, parameters[i]!, parameters[i + 1]);
                await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
        }

        private static void Add(DbCommand command, string name, string? value)
        {
            DbParameter parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = (object?)value ?? DBNull.Value;
            command.Parameters.Add(parameter);
        }

        #endregion
    }
}
