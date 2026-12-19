namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Localization;

    /// <summary>
    /// Gives a record of ten_system a free name when the tenant default has one of the same name, so that both are kept and
    /// each can still be found by name (part of <see cref="SystemTenantMoveStep"/>). A prompt template that is renamed takes
    /// the employees of ten_system that use it along. Stateless and thread safe.
    /// </summary>
    internal static class SystemTenantNames
    {
        #region Private-Members

        private sealed class NamedTable
        {
            internal string Table { get; }
            internal string Subject { get; }
            internal string Column { get; }
            internal string[] Scope { get; }
            internal Func<string, int, string> Candidate { get; }
            internal int MaxLength { get; }

            internal NamedTable(string table, string subject, string column, string[] scope, Func<string, int, string> candidate, int maxLength = 0)
            {
                Table = table;
                Subject = subject;
                Column = column;
                Scope = scope;
                Candidate = candidate;
                MaxLength = maxLength;
            }
        }

        private static readonly NamedTable[] _Tables = new[]
        {
            new NamedTable("fleets", UpgradeMessages.SubjectFleet, "name", Array.Empty<string>(), Dashed),
            new NamedTable("vessels", UpgradeMessages.SubjectVessel, "name", Array.Empty<string>(), Dashed),
            new NamedTable("captains", UpgradeMessages.SubjectCaptain, "name", Array.Empty<string>(), Dashed),
            new NamedTable("pipelines", UpgradeMessages.SubjectPipeline, "name", Array.Empty<string>(), Spaced),
            new NamedTable("prompt_templates", UpgradeMessages.SubjectPromptTemplate, "name", Array.Empty<string>(), Dotted),
            new NamedTable("playbooks", UpgradeMessages.SubjectPlaybook, "file_name", Array.Empty<string>(), BeforeExtension),
            new NamedTable("runtime_logins", UpgradeMessages.SubjectRuntimeLogin, "name", new[] { "host_key", "runtime" }, Spaced, RuntimeLogin.MaxNameLength)
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Rename what would meet a name of default.
        /// </summary>
        /// <param name="context">Connection, open transaction and provider.</param>
        /// <param name="layout">Tables and columns.</param>
        /// <param name="findings">Where each case is written.</param>
        /// <param name="apply">False to write the findings and rename nothing, as the check before the upgrade does.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Rows renamed, or rows to rename when nothing was applied.</returns>
        internal static async Task<long> RunAsync(SchemaStepContext context, SystemTenantLayout layout, List<UpgradeFinding> findings, bool apply, CancellationToken token)
        {
            long renamed = 0;
            foreach (NamedTable named in _Tables)
            {
                if (!layout.Has(named.Table, "tenant_id") || !layout.Has(named.Table, named.Column) || !named.Scope.All(c => layout.Has(named.Table, c))) continue;
                string same = String.Join("", named.Scope.Select(c => " AND d." + c + " = s." + c));
                List<string[]> clashes = await context.QueryAsync("SELECT s.id, s." + named.Column + String.Join("", named.Scope.Select(c => ", s." + c)) + " FROM " + named.Table + " s "
                    + "WHERE s.tenant_id = " + SystemTenantMoveStep.FromLiteral + " AND EXISTS (SELECT 1 FROM " + named.Table + " d WHERE d.tenant_id = " + SystemTenantMoveStep.ToLiteral
                    + " AND d." + named.Column + " = s." + named.Column + same + ") ORDER BY s." + named.Column,
                    reader => Enumerable.Range(0, 2 + named.Scope.Length).Select(i => Text(reader[i])).ToArray(), token).ConfigureAwait(false);
                foreach (string[] clash in clashes)
                {
                    // Migration 168 renames the templates of 1.x, so the check before the upgrade names them as they will be.
                    if (!apply && named.Table == "prompt_templates") clash[1] = EmployeeTemplatesDataStep.Renamed(clash[1]);
                    string name = clash[1];
                    string free = await FreeNameAsync(context, named, clash, token).ConfigureAwait(false);
                    if (apply)
                    {
                        await context.ExecuteAsync("UPDATE " + named.Table + " SET " + named.Column + " = @name WHERE id = @id", command =>
                        {
                            SchemaStepContext.Add(command, "@name", free);
                            SchemaStepContext.Add(command, "@id", clash[0]);
                        }, token).ConfigureAwait(false);
                    }

                    if (apply && named.Table == "prompt_templates") await FollowTemplateAsync(context, layout, name, free, token).ConfigureAwait(false);
                    renamed++;
                    findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.SystemTenantMoved, UpgradeFindingSeverityEnum.Warning, new ServerMessage(named.Subject, "name", name),
                        new ServerMessage(UpgradeMessages.NameTaken, "name", name, "renamed", free)));
                }
            }

            return renamed;
        }

        /// <summary>
        /// Whether the records of a table get a free name when default has theirs.
        /// </summary>
        /// <param name="table">Table.</param>
        /// <returns>True when they do.</returns>
        internal static bool Renames(string table)
        {
            return _Tables.Any(t => t.Table == table);
        }

        #endregion

        #region Private-Methods

        private static async Task<string> FreeNameAsync(SchemaStepContext context, NamedTable named, string[] clash, CancellationToken token)
        {
            for (int i = 1; ; i++)
            {
                string candidate = named.Candidate(clash[1], i);
                if (named.MaxLength > 0 && candidate.Length > named.MaxLength)
                {
                    string tail = candidate.Substring(clash[1].Length);
                    candidate = clash[1].Substring(0, Math.Max(1, named.MaxLength - tail.Length)) + tail;
                }

                using (DbCommand command = context.CreateCommand("SELECT COUNT(*) FROM " + named.Table + " WHERE " + named.Column + " = @name AND tenant_id IN ("
                    + SystemTenantMoveStep.FromLiteral + ", " + SystemTenantMoveStep.ToLiteral + ")" + String.Join("", named.Scope.Select((c, n) => " AND " + c + " = @scope" + n))))
                {
                    SchemaStepContext.Add(command, "@name", candidate);
                    for (int n = 0; n < named.Scope.Length; n++) SchemaStepContext.Add(command, "@scope" + n, clash[2 + n]);
                    object? value = await command.ExecuteScalarAsync(token).ConfigureAwait(false);
                    if (Convert.ToInt64(value, CultureInfo.InvariantCulture) == 0) return candidate;
                }
            }
        }

        // The employees of ten_system that used the template, their revisions and the overrides of its project profiles.
        private static async Task FollowTemplateAsync(SchemaStepContext context, SystemTenantLayout layout, string from, string to, CancellationToken token)
        {
            string tenant = " AND tenant_id = " + SystemTenantMoveStep.FromLiteral;
            if (layout.Has("employees", "prompt_template_name"))
            {
                await context.ExecuteAsync("UPDATE employees SET prompt_template_name = @to WHERE prompt_template_name = @from" + tenant, command => Bind(command, from, to), token).ConfigureAwait(false);
            }

            if (layout.Has("project_profiles", "employee_overrides_json"))
            {
                // A quoted name is a whole value: a quote inside a text of the JSON is escaped.
                await context.ExecuteAsync("UPDATE project_profiles SET employee_overrides_json = REPLACE(employee_overrides_json, @from, @to) WHERE employee_overrides_json IS NOT NULL" + tenant,
                    command => Bind(command, "\"" + from + "\"", "\"" + to + "\""), token).ConfigureAwait(false);
            }

            if (!layout.Has("employee_revisions", "definition_json")) return;
            List<string[]> revisions = await context.QueryAsync("SELECT id, definition_json FROM employee_revisions WHERE definition_json IS NOT NULL" + tenant,
                reader => new[] { Text(reader[0]), Text(reader[1]) }, token).ConfigureAwait(false);
            foreach (string[] revision in revisions)
            {
                EmployeeDefinition definition = EmployeeDefinition.FromJson(revision[1]);
                if (!String.Equals(definition.PromptTemplateName, from, StringComparison.Ordinal)) continue;
                definition.PromptTemplateName = to;
                await context.ExecuteAsync("UPDATE employee_revisions SET definition_json = @json, content_hash = @hash WHERE id = @id", command =>
                {
                    SchemaStepContext.Add(command, "@json", definition.ToJson());
                    SchemaStepContext.Add(command, "@hash", definition.ComputeHash());
                    SchemaStepContext.Add(command, "@id", revision[0]);
                }, token).ConfigureAwait(false);
            }
        }

        private static void Bind(DbCommand command, string from, string to)
        {
            SchemaStepContext.Add(command, "@from", from);
            SchemaStepContext.Add(command, "@to", to);
        }

        private static string Dashed(string name, int i)
        {
            return name + "-system" + (i == 1 ? "" : i.ToString(CultureInfo.InvariantCulture));
        }

        private static string Spaced(string name, int i)
        {
            return name + (i == 1 ? " (system)" : " (system " + i.ToString(CultureInfo.InvariantCulture) + ")");
        }

        private static string Dotted(string name, int i)
        {
            return name + ".system" + (i == 1 ? "" : i.ToString(CultureInfo.InvariantCulture));
        }

        private static string BeforeExtension(string name, int i)
        {
            int dot = name.LastIndexOf('.');
            return dot <= 0 ? Dashed(name, i) : Dashed(name.Substring(0, dot), i) + name.Substring(dot);
        }

        private static string Text(object value)
        {
            return value == null || value == DBNull.Value ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
        }

        #endregion
    }
}
