namespace Armada.Core.Database
{
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// The second data step of migration 195 (AG-11.9): a Deny rule on an Armada tool that 2.0 renamed moves to the new
    /// name, with its scope, tenant and creator, so that the upgrade never allows what a person forbade. An Allow rule stays
    /// as it is. A second run finds no rule to move. Stateless and thread safe.
    /// </summary>
    internal sealed class CommandRuleCarryStep : ISchemaDataStep
    {
        /// <inheritdoc />
        public string Name => "carry deny rules to the renamed Armada tools";

        /// <inheritdoc />
        public int Revision => 1;

        /// <inheritdoc />
        public async Task RunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            CommandRuleCarryPlan plan = await CommandRuleCarryPlan.ReadAsync(context, token).ConfigureAwait(false);
            foreach (CommandRuleCarry carry in plan.Carried)
            {
                // The copies first: they read the row before it changes.
                foreach (string pattern in carry.Patterns.Skip(1))
                {
                    await context.ExecuteAsync("INSERT INTO cli_permission_rules (id, tenant_id, scope, vessel_id, captain_id, employee_id, pattern, action, description, created_by_user_id, created_utc, last_update_utc) "
                        + "SELECT @new_id, tenant_id, scope, vessel_id, captain_id, employee_id, @pattern, action, description, created_by_user_id, created_utc, @now FROM cli_permission_rules WHERE id = @id", command =>
                    {
                        SchemaStepContext.Add(command, "@new_id", Constants.IdGenerator.GenerateKSortable(Constants.CliPermissionRuleIdPrefix, 24));
                        SchemaStepContext.Add(command, "@pattern", pattern);
                        SchemaStepContext.Add(command, "@id", carry.RuleId);
                        context.AddDate(command, "@now", DateTime.UtcNow);
                    }, token).ConfigureAwait(false);
                }

                await context.ExecuteAsync("UPDATE cli_permission_rules SET pattern = @pattern, last_update_utc = @now WHERE id = @id", command =>
                {
                    SchemaStepContext.Add(command, "@pattern", carry.Patterns[0]);
                    SchemaStepContext.Add(command, "@id", carry.RuleId);
                    context.AddDate(command, "@now", DateTime.UtcNow);
                }, token).ConfigureAwait(false);
            }

            UpgradeReportDetail done = new UpgradeReportDetail { Findings = plan.Findings };
            done.Counts.Add(new UpgradeCount("deny rules carried to a renamed tool", plan.Carried.Count));
            await UpgradeReportRows.RecordAsync(context, done, token).ConfigureAwait(false);
        }
    }
}
