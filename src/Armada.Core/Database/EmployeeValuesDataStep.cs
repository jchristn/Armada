namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;

    /// <summary>
    /// The data step of migration 165 (AG-1.9). It rewrites <see cref="Renames"/> and fills the duty of every row that names
    /// an employee and has none. Stateless and thread safe. A second run changes nothing.
    /// </summary>
    internal sealed class EmployeeValuesDataStep : ISchemaDataStep
    {
        #region Public-Members

        /// <inheritdoc />
        public string Name { get; } = "rewrite stored persona and captain escalation values";

        /// <inheritdoc />
        public int Revision { get; } = 1;

        /// <summary>
        /// Every stored value that changes its name.
        /// </summary>
        internal static readonly IReadOnlyList<StoredValueRename> Renames = new List<StoredValueRename>
        {
            new StoredValueRename("missions", "captain_target_source", "Persona", "Employee"),
            new StoredValueRename("missions", "stage_overrun_action", "RerouteThenEscalate", "RerouteThenTierUp"),
            new StoredValueRename("missions", "notes_json", "\"Kind\":\"Escalation\"", "\"Kind\":\"TierUp\"", true),
            new StoredValueRename("captain_selection_decisions", "target_source", "Persona", "Employee"),
            new StoredValueRename("captain_selection_decisions", "strategy_source", "Persona", "Employee"),
            new StoredValueRename("stage_outcomes", "disposition", "Escalated", "TieredUp"),
            new StoredValueRename("stage_outcomes", "stage_check_reason", "ReviewPersona", "ReviewEmployee"),
            new StoredValueRename("model_alerts", "rule", "EscalationsInARow", "TierUpsInARow"),
            new StoredValueRename("model_alerts", "actions_json", "\"RemoveFromPersona\"", "\"RemoveFromEmployee\"", true),
            new StoredValueRename("pipeline_stages", "overrun_action", "RerouteThenEscalate", "RerouteThenTierUp"),
            new StoredValueRename("employees", "overrun_action", "RerouteThenEscalate", "RerouteThenTierUp"),
            new StoredValueRename("captains", "overrun_action", "RerouteThenEscalate", "RerouteThenTierUp"),
            new StoredValueRename("push_devices", "categories", "MissionEscalated", "MissionTieredUp", true)
        };

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task RunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            foreach (StoredValueRename rename in Renames)
            {
                string set = rename.Within ? "REPLACE(" + rename.Column + ", @before, @after)" : "@after";
                string where = rename.Within ? rename.Column + " LIKE @like" : rename.Column + " = @before";
                await context.ExecuteAsync("UPDATE " + rename.Table + " SET " + rename.Column + " = " + set + " WHERE " + where, command =>
                {
                    SchemaStepContext.Add(command, "@before", rename.Before);
                    SchemaStepContext.Add(command, "@after", rename.After);
                    if (rename.Within) SchemaStepContext.Add(command, "@like", "%" + rename.Before + "%");
                }, token).ConfigureAwait(false);
            }

            foreach (string table in EmployeeNamesSchema.DutyTables)
            {
                List<string> names = await context.ReadColumnAsync("SELECT DISTINCT employee_name FROM " + table + " WHERE duty IS NULL AND employee_name IS NOT NULL", token).ConfigureAwait(false);
                foreach (string name in names.Where(n => !String.IsNullOrWhiteSpace(n)))
                {
                    DutyEnum duty = LegacyPersonaDuties.DutyFor(name);
                    await context.ExecuteAsync("UPDATE " + table + " SET duty = @duty WHERE duty IS NULL AND employee_name = @name", command =>
                    {
                        SchemaStepContext.Add(command, "@duty", duty.ToString());
                        SchemaStepContext.Add(command, "@name", name);
                    }, token).ConfigureAwait(false);
                }
            }
        }

        #endregion
    }
}
