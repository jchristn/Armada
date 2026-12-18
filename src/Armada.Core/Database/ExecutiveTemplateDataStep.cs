namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Renames the prompt template ask.system to executive.system, with its text as it is, in the templates, the employees,
    /// their revisions and the overrides of project profiles. A template that has the new name already keeps its text under executive.system.custom.
    /// </summary>
    internal sealed class ExecutiveTemplateDataStep : ISchemaDataStep
    {
        #region Public-Members

        /// <inheritdoc />
        public string Name { get; } = "rename the ask.system prompt template to executive.system";

        /// <inheritdoc />
        public int Revision { get; } = 1;

        #endregion

        #region Private-Members

        private const string _Old = "ask.system";
        private const string _New = "executive.system";

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task RunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            List<string> names = await context.ReadColumnAsync("SELECT DISTINCT name FROM prompt_templates", token).ConfigureAwait(false);
            string? aside = null;
            if (names.Contains(_Old) && names.Contains(_New))
            {
                aside = _New + ".custom";
                for (int i = 2; names.Contains(aside); i++) aside = _New + ".custom" + i;
            }

            // What stands in the way moves first, so that nothing written for it is taken for the renamed template.
            if (aside != null) await RenameAsync(context, _New, aside, token).ConfigureAwait(false);
            await RenameAsync(context, _Old, _New, token).ConfigureAwait(false);
            await context.ExecuteAsync("UPDATE prompt_templates SET category = 'executive', description = 'System prompt of every executive turn.' WHERE name = '" + _New + "' AND category = 'ask'", token).ConfigureAwait(false);

            long left = await context.CountAsync("SELECT (SELECT COUNT(*) FROM prompt_templates WHERE name = '" + _Old + "') + (SELECT COUNT(*) FROM employees WHERE prompt_template_name = '" + _Old + "')", token).ConfigureAwait(false);
            if (left != 0) throw new SchemaVerificationException(Name, new[] { left + " row(s) still name " + _Old + "." });
        }

        #endregion

        #region Private-Methods

        private static async Task RenameAsync(SchemaStepContext context, string from, string to, CancellationToken token)
        {
            foreach (string update in new[] { "UPDATE prompt_templates SET name = @to WHERE name = @from", "UPDATE employees SET prompt_template_name = @to WHERE prompt_template_name = @from" })
            {
                await context.ExecuteAsync(update, cmd =>
                {
                    SchemaStepContext.Add(cmd, "@from", from);
                    SchemaStepContext.Add(cmd, "@to", to);
                }, token).ConfigureAwait(false);
            }

            // A quoted name is a whole value: a quote inside a text of the JSON is escaped.
            await context.ExecuteAsync("UPDATE project_profiles SET employee_overrides_json = REPLACE(employee_overrides_json, @quotedFrom, @quotedTo) WHERE employee_overrides_json IS NOT NULL", cmd =>
            {
                SchemaStepContext.Add(cmd, "@quotedFrom", "\"" + from + "\"");
                SchemaStepContext.Add(cmd, "@quotedTo", "\"" + to + "\"");
            }, token).ConfigureAwait(false);

            List<string[]> revisions = await context.QueryAsync("SELECT id, definition_json FROM employee_revisions WHERE definition_json LIKE '%" + from + "%'",
                reader => new[] { Convert.ToString(reader[0])!, Convert.ToString(reader[1])! }, token).ConfigureAwait(false);
            foreach (string[] revision in revisions)
            {
                EmployeeDefinition definition = EmployeeDefinition.FromJson(revision[1]);
                if (!String.Equals(definition.PromptTemplateName, from, StringComparison.Ordinal)) continue;
                definition.PromptTemplateName = to;
                await context.ExecuteAsync("UPDATE employee_revisions SET definition_json = @json, content_hash = @hash WHERE id = @id", cmd =>
                {
                    SchemaStepContext.Add(cmd, "@json", definition.ToJson());
                    SchemaStepContext.Add(cmd, "@hash", definition.ComputeHash());
                    SchemaStepContext.Add(cmd, "@id", revision[0]);
                }, token).ConfigureAwait(false);
            }
        }

        #endregion
    }
}
