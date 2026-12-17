namespace Armada.Core.Database
{
    using System;
    using System.Data.Common;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The data step of migration 163 (AG-1.5). Migration 145 turned the Mux config directories of 1.5.0 into runtime
    /// logins; 1.6.0 to 1.8.0 still accepted the option, so this does the same for captains written since: it reuses or
    /// creates the login of the captain's tenant, host and directory, binds the captain and takes the option out. A second run
    /// finds nothing. Stateless and thread safe.
    /// </summary>
    internal sealed class MuxDirectoryStep : ISchemaDataStep
    {
        private const string _Note = "Created by the upgrade to 2.0 from the Mux config directory option of its captains.";
        private const string _OfCaptain = "runtime = 'Mux' AND mode = 'ConfigDirectory' AND host_key = @host_key AND config_directory = @config_directory AND COALESCE(tenant_id, '') = @tenant_key";

        /// <inheritdoc />
        public string Name => "turn Mux config directories into runtime logins";

        /// <inheritdoc />
        public int Revision => 1;

        /// <inheritdoc />
        public async Task RunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            MuxDirectoryPlan plan = await MuxDirectoryPlan.ReadAsync(context, token).ConfigureAwait(false);
            long created = 0;
            long bound = 0;
            foreach (MuxDirectoryBinding captain in plan.Captains)
            {
                if (captain.Directory != null)
                {
                    created += await CreateLoginAsync(context, captain, token).ConfigureAwait(false);
                    bound += await context.ExecuteAsync("UPDATE captains SET login_id = (SELECT MIN(id) FROM runtime_logins WHERE " + _OfCaptain + ") WHERE id = @captain_id", command =>
                    {
                        BindLogin(command, captain);
                        SchemaStepContext.Add(command, "@captain_id", captain.CaptainId);
                    }, token).ConfigureAwait(false);
                }

                await context.ExecuteAsync("UPDATE captains SET runtime_options_json = @options WHERE id = @captain_id", command =>
                {
                    SchemaStepContext.Add(command, "@options", captain.OptionsJson);
                    SchemaStepContext.Add(command, "@captain_id", captain.CaptainId);
                }, token).ConfigureAwait(false);
            }

            UpgradeReportDetail done = new UpgradeReportDetail { Findings = plan.Findings };
            done.Counts.Add(new UpgradeCount("Mux logins created", created));
            done.Counts.Add(new UpgradeCount("Mux captains bound to a login", bound));
            done.Counts.Add(new UpgradeCount("captains freed of the configDirectory option", plan.Captains.Count));
            await UpgradeReportRows.RecordAsync(context, done, token).ConfigureAwait(false);
        }

        private static async Task<int> CreateLoginAsync(SchemaStepContext context, MuxDirectoryBinding captain, CancellationToken token)
        {
            string no = context.Provider == DatabaseTypeEnum.Postgresql ? "FALSE" : "0";
            string yes = context.Provider == DatabaseTypeEnum.Postgresql ? "TRUE" : "1";
            string directory = captain.Directory!;
            return await context.ExecuteAsync("INSERT INTO runtime_logins (id, tenant_id, user_id, name, runtime, harbor_id, host_key, host_platform, mode, config_directory, has_api_key, "
                + "status, renewal_failure_streak, notes, active, created_utc, last_update_utc) "
                + "SELECT @id, @tenant_id, NULL, @name, 'Mux', @harbor_id, @host_key, 'Unknown', 'ConfigDirectory', @config_directory, " + no + ", "
                + "'Unverified', 0, @notes, " + yes + ", @now, @now WHERE NOT EXISTS (SELECT 1 FROM runtime_logins WHERE " + _OfCaptain + ")", command =>
            {
                BindLogin(command, captain);
                SchemaStepContext.Add(command, "@id", Constants.IdGenerator.GenerateKSortable(Constants.RuntimeLoginIdPrefix, 24));
                SchemaStepContext.Add(command, "@tenant_id", captain.TenantId);
                SchemaStepContext.Add(command, "@harbor_id", captain.HarborId);
                SchemaStepContext.Add(command, "@name", "Mux " + directory.Substring(Math.Max(0, directory.Length - 51)) + " " + Guid.NewGuid().ToString("N").Substring(0, 8));
                SchemaStepContext.Add(command, "@notes", _Note);
                context.AddDate(command, "@now", DateTime.UtcNow);
            }, token).ConfigureAwait(false);
        }

        private static void BindLogin(DbCommand command, MuxDirectoryBinding captain)
        {
            SchemaStepContext.Add(command, "@host_key", captain.HarborId ?? "");
            SchemaStepContext.Add(command, "@config_directory", captain.Directory);
            SchemaStepContext.Add(command, "@tenant_key", captain.TenantId ?? "");
        }
    }
}
