namespace Armada.Core.Database
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The data step of migration 195 (AG-2.24): a captain's switch becomes its command policy and leaves its options, and a
    /// vessel's switch becomes a rule for every command on that vessel. A second run finds no switch on a captain and adds no
    /// second rule. Stateless and thread safe.
    /// </summary>
    internal sealed class AutoApproveStep : ISchemaDataStep
    {
        private const string _Note = "Created by the upgrade to 2.0 from the auto-approve switch of the vessel.";

        /// <inheritdoc />
        public string Name => "turn auto-approve switches into command policies and rules";

        /// <inheritdoc />
        public int Revision => 1;

        /// <inheritdoc />
        public async Task RunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            AutoApprovePlan plan = await AutoApprovePlan.ReadAsync(context, token).ConfigureAwait(false);
            long policies = 0;
            long rules = 0;
            foreach (AutoApproveCaptain captain in plan.Captains)
            {
                policies += captain.Policy == null ? 0 : 1;
                await context.ExecuteAsync("UPDATE captains SET runtime_options_json = @options" + (captain.Policy == null ? "" : ", cli_permission_policy = @policy") + " WHERE id = @id", command =>
                {
                    SchemaStepContext.Add(command, "@options", captain.OptionsJson);
                    if (captain.Policy != null) SchemaStepContext.Add(command, "@policy", captain.Policy.ToString());
                    SchemaStepContext.Add(command, "@id", captain.CaptainId);
                }, token).ConfigureAwait(false);
            }

            foreach (AutoApproveVessel vessel in plan.Vessels)
            {
                rules += await context.ExecuteAsync("INSERT INTO cli_permission_rules (id, tenant_id, scope, vessel_id, pattern, action, description, created_utc, last_update_utc) "
                    + "SELECT @id, @tenant_id, 'Vessel', @vessel_id, '*', @action, @description, @now, @now "
                    + "WHERE NOT EXISTS (SELECT 1 FROM cli_permission_rules WHERE vessel_id = @vessel_id AND pattern = '*' AND description = @description)", command =>
                {
                    SchemaStepContext.Add(command, "@id", Constants.IdGenerator.GenerateKSortable(Constants.CliPermissionRuleIdPrefix, 24));
                    SchemaStepContext.Add(command, "@tenant_id", vessel.TenantId);
                    SchemaStepContext.Add(command, "@vessel_id", vessel.VesselId);
                    SchemaStepContext.Add(command, "@action", (vessel.Allow ? CliPermissionRuleActionEnum.Allow : CliPermissionRuleActionEnum.Deny).ToString());
                    SchemaStepContext.Add(command, "@description", _Note);
                    context.AddDate(command, "@now", DateTime.UtcNow);
                }, token).ConfigureAwait(false);
            }

            UpgradeReportDetail done = new UpgradeReportDetail { Findings = plan.Findings };
            done.Counts.Add(new UpgradeCount("captains given a command policy", policies));
            done.Counts.Add(new UpgradeCount("vessels given a command rule", rules));
            await UpgradeReportRows.RecordAsync(context, done, token).ConfigureAwait(false);
        }
    }
}
