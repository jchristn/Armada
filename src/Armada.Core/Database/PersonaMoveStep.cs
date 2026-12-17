namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The data step of migration 162 (AG-1.5). It turns every persona into an employee with the same name, scope, prompt and
    /// routing and its first revision, writes the employee id wherever a row names a persona, gives every pipeline stage its
    /// duty, turns a captain's allowed personas into duties, and keys project profile overrides by employee and duty. The
    /// persona tables stay as they are for the closing phase to drop. An employee it makes has no manager and is not shared:
    /// the seeding of built-in employees places it (AG-1.8). It then checks its own result and records it in the upgrade
    /// report. A tenant that had no built-in personas of its own gets the built-in employees too, see
    /// <see cref="LegacyPersonaIndex"/>. It does nothing once the persona table is gone, and a second run changes nothing. Stateless and thread safe.
    /// </summary>
    internal sealed class PersonaMoveStep : ISchemaDataStep
    {
        private const string _Reason = "How this employee was set up as a persona in 1.x, kept by the upgrade to 2.0.";

        /// <inheritdoc />
        public string Name => "move personas to employees";

        /// <inheritdoc />
        public int Revision => 1;

        /// <inheritdoc />
        public async Task RunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            PersonaMovePlan? plan = await PersonaMovePlan.ReadAsync(context, token).ConfigureAwait(false);
            if (plan == null) return;
            UpgradeReportDetail done = new UpgradeReportDetail { Findings = plan.Findings };
            long priorities = 0;
            long rungs = 0;
            long copies = 0;
            foreach (LegacyPersona persona in plan.Personas.Personas.Where(p => !p.Stored))
            {
                await InsertAsync(context, persona, token).ConfigureAwait(false);
                persona.Stored = true;
                if (persona.Copied)
                {
                    copies++;
                    continue;
                }

                priorities += persona.Employee.CaptainPriorities.Count;
                rungs += persona.Employee.Ladder.Count;
                done.Employees.Add(new UpgradeMovedEmployee
                {
                    PersonaId = persona.PersonaId,
                    PersonaName = persona.Name,
                    EmployeeId = persona.Employee.Id,
                    EmployeeName = persona.Employee.Name,
                    TenantId = persona.Employee.TenantId,
                    Duty = persona.Employee.Duties[0],
                    Status = persona.Employee.Status
                });
            }

            done.Counts.Add(new UpgradeCount("built-in employees added to other tenants", copies));
            done.Counts.Add(new UpgradeCount("captain priorities moved", priorities));
            done.Counts.Add(new UpgradeCount("ladder rungs moved", rungs));
            foreach (KeyValuePair<LegacyPersonaReference, List<LegacyNameUse>> table in plan.Uses)
            {
                long filled = 0;
                foreach (LegacyNameUse use in table.Value)
                {
                    LegacyPersona? persona = plan.Personas.Resolve(use.TenantId, use.Name, out bool _);
                    if (persona != null) filled += await table.Key.FillAsync(context, use, persona.Employee.Id, token).ConfigureAwait(false);
                }

                done.Counts.Add(new UpgradeCount(table.Key.Table + " given an employee", filled));
            }

            done.Counts.Add(new UpgradeCount("pipeline stages given a duty", await FillStageDutiesAsync(context, token).ConfigureAwait(false)));
            done.Counts.Add(new UpgradeCount("captain duties written", await FillCaptainDutiesAsync(context, plan.Captains, token).ConfigureAwait(false)));
            foreach (ProfileOverridePlan profile in plan.Profiles) await profile.ApplyAsync(context, token).ConfigureAwait(false);
            done.Counts.Add(new UpgradeCount("project profile overrides keyed by employee", plan.Profiles.Sum(p => p.Keyed)));

            await RequireAsync(context, PersonaMoveVerification.Instance, token).ConfigureAwait(false);
            await RequireAsync(context, CaptainDutiesVerification.Instance, token).ConfigureAwait(false);
            await UpgradeReportRows.RecordAsync(context, done, token).ConfigureAwait(false);
        }

        private static async Task RequireAsync(SchemaStepContext context, ISchemaVerification verification, CancellationToken token)
        {
            List<string> mismatches = await verification.VerifyAsync(context, token).ConfigureAwait(false);
            if (mismatches.Count > 0) throw new SchemaVerificationException(verification.Name, mismatches);
        }

        private static async Task InsertAsync(SchemaStepContext context, LegacyPersona persona, CancellationToken token)
        {
            Employee employee = persona.Employee;
            EmployeeRevision revision = new EmployeeRevision(employee, EmployeeRevisionOriginEnum.Upgrade);

            string definition = persona.Copied
                ? "NULL, 'TenantWide', @name, p.description, NULL, @status, 0, 0, @is_built_in, 'Local', 'None', @revision_id, p.prompt_template_name, NULL, '" + employee.PriorityAvailability + "', '" + employee.PriorityExhaustion + "', NULL, NULL, NULL, NULL"
                : "p.user_id, p.scope, @name, p.description, p.user_id, @status, 0, 0, @is_built_in, 'Local', 'None', @revision_id, p.prompt_template_name, p.default_captain_id, p.priority_availability, p.priority_exhaustion, "
                    + "p.selection_strategy, p.first_response_timeout_ms, p.stage_budget_minutes, p.overrun_action";

            // Copied by SQL, so that text and times reach the new row exactly as they were stored.
            await context.ExecuteAsync("INSERT INTO employees (id, tenant_id, user_id, scope, name, description, created_by_user_id, status, shared, has_office, is_built_in, runtime_kind, exposure, "
                + "current_revision_id, prompt_template_name, default_captain_id, priority_availability, priority_exhaustion, selection_strategy, first_response_timeout_ms, stage_budget_minutes, "
                + "overrun_action, change_number, created_utc, last_update_utc) "
                + "SELECT @id, @tenant_id, " + definition + ", 0, p.created_utc, p.last_update_utc FROM personas p WHERE p.id = @persona_id", (DbCommand command) =>
            {
                SchemaStepContext.Add(command, "@id", employee.Id);
                SchemaStepContext.Add(command, "@tenant_id", employee.TenantId);
                SchemaStepContext.Add(command, "@name", employee.Name);
                SchemaStepContext.Add(command, "@status", employee.Status.ToString());
                SchemaStepContext.Add(command, "@is_built_in", employee.IsBuiltIn ? 1 : 0);
                SchemaStepContext.Add(command, "@revision_id", revision.Id);
                SchemaStepContext.Add(command, "@persona_id", persona.PersonaId);
            }, token).ConfigureAwait(false);
            foreach (DutyEnum duty in employee.Duties)
            {
                await context.ExecuteAsync("INSERT INTO employee_duties (employee_id, duty, tenant_id) VALUES (@employee_id, @duty, @tenant_id)", (DbCommand command) =>
                {
                    BindOwner(command, persona);
                    SchemaStepContext.Add(command, "@duty", duty.ToString());
                }, token).ConfigureAwait(false);
            }

            if (!persona.Copied)
            {
                await CopyMatchersAsync(context, persona, "persona_captain_priorities", EmployeesSchema.PrioritiesTable, "priority_order", token).ConfigureAwait(false);
                await CopyMatchersAsync(context, persona, "persona_escalation_rungs", EmployeesSchema.RungsTable, "rung_order", token).ConfigureAwait(false);
            }

            await context.ExecuteAsync("INSERT INTO employee_revisions (id, tenant_id, employee_id, revision_number, state, origin, reason, definition_json, content_hash, created_utc) "
                + "VALUES (@id, @tenant_id, @employee_id, 1, @state, @origin, @reason, @definition_json, @content_hash, @created_utc)", (DbCommand command) =>
            {
                BindOwner(command, persona);
                SchemaStepContext.Add(command, "@id", revision.Id);
                SchemaStepContext.Add(command, "@state", revision.State.ToString());
                SchemaStepContext.Add(command, "@origin", revision.Origin.ToString());
                SchemaStepContext.Add(command, "@reason", _Reason);
                SchemaStepContext.Add(command, "@definition_json", revision.Definition.ToJson());
                SchemaStepContext.Add(command, "@content_hash", revision.ContentHash);
                context.AddDate(command, "@created_utc", revision.CreatedUtc);
            }, token).ConfigureAwait(false);
        }

        private static async Task CopyMatchersAsync(SchemaStepContext context, LegacyPersona persona, string source, string target, string orderColumn, CancellationToken token)
        {
            await context.ExecuteAsync("INSERT INTO " + target + " (employee_id, " + orderColumn + ", tenant_id, runtime, model, endpoint, minimum_tier, captain_id, login_id) "
                + "SELECT @employee_id, " + orderColumn + ", @tenant_id, runtime, model, endpoint, minimum_tier, captain_id, login_id FROM " + source + " WHERE persona_id = @persona_id", (DbCommand command) =>
            {
                BindOwner(command, persona);
                SchemaStepContext.Add(command, "@persona_id", persona.PersonaId);
            }, token).ConfigureAwait(false);
        }

        private static void BindOwner(DbCommand command, LegacyPersona persona)
        {
            SchemaStepContext.Add(command, "@employee_id", persona.Employee.Id);
            SchemaStepContext.Add(command, "@tenant_id", persona.Employee.TenantId);
        }

        private static async Task<long> FillStageDutiesAsync(SchemaStepContext context, CancellationToken token)
        {
            string? column = await LegacyPersonaReference.Stages.NameColumnAsync(context, token).ConfigureAwait(false);
            if (column == null) return 0;
            long filled = 0;
            foreach (string name in await context.ReadColumnAsync("SELECT DISTINCT " + column + " FROM pipeline_stages WHERE duty IS NULL", token).ConfigureAwait(false))
            {
                filled += await context.ExecuteAsync("UPDATE pipeline_stages SET duty = @duty WHERE duty IS NULL AND " + column + " = @name", (DbCommand command) =>
                {
                    SchemaStepContext.Add(command, "@duty", LegacyPersonaDuties.DutyFor(name).ToString());
                    SchemaStepContext.Add(command, "@name", name);
                }, token).ConfigureAwait(false);
            }

            return filled;
        }

        private static async Task<long> FillCaptainDutiesAsync(SchemaStepContext context, List<CaptainDutyPlan> captains, CancellationToken token)
        {
            long written = 0;
            foreach (CaptainDutyPlan captain in captains)
            {
                foreach (DutyEnum duty in captain.Duties)
                {
                    written += await context.ExecuteAsync("INSERT INTO captain_allowed_duties (captain_id, duty, tenant_id) VALUES (@captain_id, @duty, @tenant_id) ON CONFLICT (captain_id, duty) DO NOTHING", (DbCommand command) =>
                    {
                        SchemaStepContext.Add(command, "@captain_id", captain.CaptainId);
                        SchemaStepContext.Add(command, "@duty", duty.ToString());
                        SchemaStepContext.Add(command, "@tenant_id", captain.TenantId);
                    }, token).ConfigureAwait(false);
                }
            }

            return written;
        }
    }
}
