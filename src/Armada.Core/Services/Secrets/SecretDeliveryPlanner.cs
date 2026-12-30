namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// Decides which granted secrets a process is handed (AG-8.5). Every rule is here: the runs that get none, the scope of
    /// the grant, the chain of managers behind one that was passed down, the host, and what a check declares. A rule that cannot
    /// be read counts as broken, so the secret stays away. Thread safe.
    /// </summary>
    public sealed class SecretDeliveryPlanner : ISecretDeliveryPlanner
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly SecretGrantChain _Chain;
        private readonly IReleaseSecretGate? _Release;

        #endregion

        #region Public-Members

        /// <summary>
        /// Whether the Admiral is hosted. It then hands out no value that it keeps itself.
        /// </summary>
        public bool Hosted { get; set; } = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="release">What the release pipeline requires of a run that publishes, or null when there is none: a grant that names a registry then gives nothing.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public SecretDeliveryPlanner(DatabaseDriver database, IReleaseSecretGate? release = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Chain = new SecretGrantChain(database);
            _Release = release;
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<SecretDeliveryPlan> PlanAsync(SecretRun run, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            SecretDeliveryPlan plan = new SecretDeliveryPlan { Run = run };
            Employee? employee = run.EmployeeId == null ? null : await _Database.Employees.ReadAsync(run.TenantId, run.EmployeeId, token).ConfigureAwait(false);
            foreach (SecretGrant grant in await ReadGrantsAsync(run, token).ConfigureAwait(false))
                await JudgeAsync(plan, grant, employee, false, token).ConfigureAwait(false);
            return plan;
        }

        /// <inheritdoc />
        public async Task<SecretDeliveryPlan> PlanSecretAsync(SecretRun run, string secretId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            if (String.IsNullOrEmpty(secretId)) throw new ArgumentNullException(nameof(secretId));
            SecretDeliveryPlan plan = new SecretDeliveryPlan { Run = run };
            Employee? employee = run.EmployeeId == null ? null : await _Database.Employees.ReadAsync(run.TenantId, run.EmployeeId, token).ConfigureAwait(false);
            foreach (SecretGrant grant in (await ReadGrantsAsync(run, token).ConfigureAwait(false)).Where(g => g.SecretId == secretId))
            {
                // One grant that passes is enough, and two that name the same variable do not stand in each other's way.
                if (plan.Deliveries.Count > 0) break;
                await JudgeAsync(plan, grant, employee, false, token).ConfigureAwait(false);
            }

            return plan;
        }

        /// <inheritdoc />
        public async Task<SecretHostRequirement> PlaceAsync(SecretRun run, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            SecretHostRequirement requirement = new SecretHostRequirement();
            SecretDeliveryPlan plan = new SecretDeliveryPlan { Run = run };
            Employee? employee = run.EmployeeId == null ? null : await _Database.Employees.ReadAsync(run.TenantId, run.EmployeeId, token).ConfigureAwait(false);
            List<string> hosts = new List<string>();
            foreach (SecretGrant grant in await ReadGrantsAsync(run, token).ConfigureAwait(false))
            {
                int before = plan.Deliveries.Count;
                Secret? secret = await JudgeAsync(plan, grant, employee, true, token).ConfigureAwait(false);
                if (secret == null || plan.Deliveries.Count == before) continue;
                requirement.ReceivesSecret = true;
                string? host = secret.HarborId ?? grant.HarborId;
                if (host != null && !hosts.Contains(host, StringComparer.Ordinal)) hosts.Add(host);
            }

            requirement.HarborId = hosts.FirstOrDefault();
            if (hosts.Count > 1) requirement.Conflict = "Its granted secrets live on different Harbors (" + String.Join(", ", hosts) + "), and one run has one host. It is placed on the first.";
            return requirement;
        }

        /// <summary>
        /// Judge one run by a grant that is not stored yet. The host does not count, because the run may still be placed.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="grant">The draft.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Null when the run would receive the secret, else why not.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        internal async Task<SecretWithheld?> JudgeDraftAsync(SecretRun run, SecretGrant grant, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            ArgumentNullException.ThrowIfNull(grant);
            SecretDeliveryPlan plan = new SecretDeliveryPlan { Run = run };
            Employee? employee = run.EmployeeId == null ? null : await _Database.Employees.ReadAsync(run.TenantId, run.EmployeeId, token).ConfigureAwait(false);
            await JudgeAsync(plan, grant, employee, true, token).ConfigureAwait(false);
            return plan.Withheld.FirstOrDefault();
        }

        #endregion

        #region Private-Methods

        private async Task<List<SecretGrant>> ReadGrantsAsync(SecretRun run, CancellationToken token)
        {
            if (String.IsNullOrEmpty(run.TenantId)) return new List<SecretGrant>();

            // A profile's grant is for the checks people start. A stage's check gets what the employee of the stage holds.
            if (run.Kind == SecretRunKindEnum.CheckRun && run.StartedByPerson)
                return run.WorkflowProfileId == null ? new List<SecretGrant>() : await _Database.SecretGrants.ListByWorkflowProfileAsync(run.TenantId, run.WorkflowProfileId, token).ConfigureAwait(false);
            if (run.EmployeeId == null) return new List<SecretGrant>();
            List<SecretGrant> grants = await _Database.SecretGrants.ListByEmployeeAsync(run.TenantId, run.EmployeeId, token).ConfigureAwait(false);
            return run.Kind == SecretRunKindEnum.CheckRun ? grants.Where(g => g.GranteeKind == SecretGranteeKindEnum.Employee).ToList() : grants;
        }

        // Adds the grant to the plan's deliveries, its brokered ones or the withheld ones. Returns the secret when it passed.
        private async Task<Secret?> JudgeAsync(SecretDeliveryPlan plan, SecretGrant grant, Employee? employee, bool anyHost, CancellationToken token)
        {
            SecretRun run = plan.Run;
            Secret? secret = await _Database.VaultSecrets.ReadAsync(run.TenantId, grant.SecretId, token).ConfigureAwait(false);
            string name = secret?.Name ?? grant.SecretName ?? grant.SecretId;
            SecretWithheld? refused = RefuseRun(run) ?? RefuseEmployee(grant, employee) ?? await RefuseGrantAsync(grant, token).ConfigureAwait(false) ?? RefuseSecret(secret, Hosted)
                ?? RefuseOnDemand(run, grant) ?? RefuseScope(run, grant) ?? RefusePublish(run, grant) ?? (secret == null ? null : RefuseCheck(run, secret)) ?? (secret == null || anyHost ? null : RefuseHost(run, grant, secret));
            if (refused == null && grant.Scopes.Any(s => s.Kind == SecretGrantScopeKindEnum.Registry)) refused = await RefuseRegistryAsync(run, grant, token).ConfigureAwait(false);
            if (refused == null && secret != null)
            {
                SecretDelivery delivery = new SecretDelivery
                {
                    GrantId = grant.Id,
                    SecretName = secret.Name,
                    Reference = secret.ToReference(),
                    Mode = grant.DeliveryMode,
                    VariableName = grant.VariableName,
                    FileName = grant.DeliveryMode == SecretDeliveryModeEnum.File ? grant.FileName ?? secret.Name : null,
                    ToolServerId = grant.ToolServerId,
                    FromAdmiral = secret.HarborId == null
                };
                if (grant.DeliveryMode == SecretDeliveryModeEnum.Brokered)
                {
                    plan.Brokered.Add(delivery);
                    refused = Withhold(SecretWithheldEnum.Brokered, "The value stays with Armada. A tool uses it for the run.");
                }
                else if (grant.GranteeKind == SecretGranteeKindEnum.ToolServer)
                {
                    refused = await AddToolServerAsync(plan, delivery, token).ConfigureAwait(false);
                }
                else if (plan.Deliveries.Any(d => d.ToolServerId == null && (!run.OnDemand || d.FromAdmiral == delivery.FromAdmiral) && String.Equals(d.VariableName, delivery.VariableName, StringComparison.OrdinalIgnoreCase)))
                {
                    refused = Withhold(SecretWithheldEnum.VariableTaken, "Another grant already gives the run " + delivery.VariableName + ".");
                }
                else
                {
                    plan.Deliveries.Add(delivery);
                }
            }

            if (refused == null) return secret;
            refused.GrantId = grant.Id;
            refused.SecretId = grant.SecretId;
            refused.SecretName = name;
            plan.Withheld.Add(refused);
            return null;
        }

        private static SecretWithheld? RefuseRun(SecretRun run)
        {
            if (run.Kind == SecretRunKindEnum.Turn && !run.StartedByPerson) return Withhold(SecretWithheldEnum.Turn, run.NotByPerson ?? "No signed-in person started this turn, so it receives no secrets. Ask the person to write in the conversation.");
            if (run.Shadow) return Withhold(SecretWithheldEnum.ShadowRun, "A shadow run only reads, so it receives no secrets.");
            if (run.Kind == SecretRunKindEnum.CheckRun && run.CommandOverridden) return Withhold(SecretWithheldEnum.CommandOverride, "A check started with a command override receives no secrets. Run the profile's own command.");
            return null;
        }

        private static SecretWithheld? RefuseEmployee(SecretGrant grant, Employee? employee)
        {
            if (grant.GranteeKind == SecretGranteeKindEnum.WorkflowProfile) return null;
            if (employee == null || employee.Id != grant.EmployeeId) return Withhold(SecretWithheldEnum.NoEmployee, "The run works for no employee of this tenant.");
            if (employee.RuntimeKind != EmployeeRuntimeKindEnum.Local) return Withhold(SecretWithheldEnum.RemoteEmployee, employee.Name + " runs outside Armada. A remote employee never receives a secret.");
            if (employee.Status != EmployeeStatusEnum.Active) return Withhold(SecretWithheldEnum.EmployeeInactive, employee.Name + " is " + employee.Status.ToString().ToLowerInvariant() + ".");
            return null;
        }

        private async Task<SecretWithheld?> RefuseGrantAsync(SecretGrant grant, CancellationToken token)
        {
            SecretGrantStateEnum state = await _Chain.ReadStateAsync(grant, DateTime.UtcNow, token).ConfigureAwait(false);
            switch (state)
            {
                case SecretGrantStateEnum.Active: return null;
                case SecretGrantStateEnum.Expired: return Withhold(SecretWithheldEnum.GrantEnded, "The grant has expired.");
                case SecretGrantStateEnum.Revoked: return Withhold(SecretWithheldEnum.GrantEnded, "The grant was revoked.");
                default: return Withhold(SecretWithheldEnum.GrantEnded, "The grant it was passed down from no longer gives it.");
            }
        }

        private static SecretWithheld? RefuseSecret(Secret? secret, bool hosted)
        {
            if (secret == null) return Withhold(SecretWithheldEnum.Unavailable, "The secret no longer exists.");
            if (!SecretKinds.IsGrantable(secret.Kind)) return Withhold(SecretWithheldEnum.Unavailable, "Armada uses this kind of secret itself and never hands it to a process.");
            if (!SecretPlacementPolicy.MayDeliver(secret, hosted)) return Withhold(SecretWithheldEnum.Unavailable, "This Admiral is hosted, so it hands out no value that it keeps itself. Keep the secret on a Harbor.");
            if (secret.ExpiresUtc.HasValue && secret.ExpiresUtc.Value <= DateTime.UtcNow) return Withhold(SecretWithheldEnum.SecretExpired, "The secret expired at " + secret.ExpiresUtc.Value.ToUniversalTime().ToString("u") + ".");
            return null;
        }

        // What Armada hands to a tool server or a Publish stage is not the run's own to read.
        private static SecretWithheld? RefuseOnDemand(SecretRun run, SecretGrant grant)
        {
            if (!run.OnDemand) return null;
            if (grant.GranteeKind == SecretGranteeKindEnum.ToolServer) return Withhold(SecretWithheldEnum.NotDeclared, "The grant is for a tool server, which receives the value itself. An admin can grant the secret to the employee in the vault.");
            if (grant.Scopes.Any(s => s.Kind == SecretGrantScopeKindEnum.Registry)) return Withhold(SecretWithheldEnum.WrongRegistry, "The grant is for publishing to a registry, so only the Publish stage of a release receives the value.");
            return null;
        }

        private static SecretWithheld? RefuseScope(SecretRun run, SecretGrant grant)
        {
            List<string> vessels = ValuesOf(grant, SecretGrantScopeKindEnum.Vessel);
            if (!vessels.Contains(SecretGrantScope.Any) && (run.VesselId == null || !vessels.Contains(run.VesselId)))
                return Withhold(SecretWithheldEnum.WrongVessel, run.Kind == SecretRunKindEnum.Turn ? "The grant covers named vessels only, and a conversation has none. An admin can grant the secret for every vessel (*) in the vault." : "The grant does not cover this vessel.");
            List<string> duties = ValuesOf(grant, SecretGrantScopeKindEnum.Duty);
            if (duties.Count > 0 && (run.Duty == null || !duties.Contains(run.Duty.Value.ToString(), StringComparer.OrdinalIgnoreCase)))
                return Withhold(SecretWithheldEnum.WrongDuty, "The grant covers the duties " + String.Join(", ", duties) + " and not " + (run.Duty?.ToString() ?? "a run without a duty") + ".");
            return null;
        }

        // A Publish stage gets the key of its registry. Nothing else the employee holds goes along, its tool servers' secrets included (AG-8.12).
        private static SecretWithheld? RefusePublish(SecretRun run, SecretGrant grant)
        {
            if (run.RegistryId == null || grant.Scopes.Any(s => s.Kind == SecretGrantScopeKindEnum.Registry)) return null;
            return Withhold(SecretWithheldEnum.WrongRegistry, "A Publish stage is handed the key of its registry and nothing else. The grant does not name the registry.");
        }

        private static SecretWithheld? RefuseCheck(SecretRun run, Secret secret)
        {
            if (run.Kind != SecretRunKindEnum.CheckRun) return null;
            return run.Declared.Any(r => SecretGrantChain.Names(r, secret)) ? null : Withhold(SecretWithheldEnum.NotDeclared, "The workflow profile does not declare this secret among its inputs.");
        }

        private static SecretWithheld? RefuseHost(SecretRun run, SecretGrant grant, Secret secret)
        {
            if (secret.HarborId != null)
                return secret.HarborId == run.HarborId ? null : Withhold(SecretWithheldEnum.WrongHost, "The value lives on Harbor " + secret.HarborId + " and is used there only.");
            if (run.HarborId == null || run.HarborId == grant.HarborId) return null;
            return Withhold(SecretWithheldEnum.WrongHost, "The Admiral holds the value, and the grant does not let it be sent to Harbor " + run.HarborId + ".");
        }

        private async Task<SecretWithheld?> RefuseRegistryAsync(SecretRun run, SecretGrant grant, CancellationToken token)
        {
            if (run.RegistryId == null || !ValuesOf(grant, SecretGrantScopeKindEnum.Registry).Contains(run.RegistryId))
                return Withhold(SecretWithheldEnum.WrongRegistry, "The run does not publish to a registry of the grant.");
            string? blocked = _Release == null ? "This Admiral has no release pipeline." : await _Release.RefuseAsync(run, grant, token).ConfigureAwait(false);
            return blocked == null ? null : Withhold(SecretWithheldEnum.ReleaseBlocked, blocked);
        }

        // A tool server names the variables and headers that hold the secret, so one grant can fill several.
        private async Task<SecretWithheld?> AddToolServerAsync(SecretDeliveryPlan plan, SecretDelivery delivery, CancellationToken token)
        {
            SecretRun run = plan.Run;
            ToolServer? server = delivery.ToolServerId == null ? null : await _Database.ToolServers.ReadAsync(run.TenantId, delivery.ToolServerId, token).ConfigureAwait(false);
            List<EmployeeToolGrant> held = run.EmployeeId == null ? new List<EmployeeToolGrant>() : await _Database.EmployeeToolGrants.ListByEmployeeAsync(run.TenantId, run.EmployeeId, token).ConfigureAwait(false);
            if (server == null || !held.Any(g => g.ToolServerId == server.Id)) return Withhold(SecretWithheldEnum.GrantEnded, "The employee no longer holds the tool server.");
            int before = plan.Deliveries.Count;
            foreach (bool header in new[] { false, true })
            {
                foreach (ToolServerSecretReference reference in (header ? server.Headers : server.Environment).Where(r => r.Secret == delivery.Reference.SecretId || r.Secret == delivery.SecretName))
                {
                    plan.Deliveries.Add(new SecretDelivery
                    {
                        GrantId = delivery.GrantId, SecretName = delivery.SecretName, Reference = delivery.Reference, Mode = SecretDeliveryModeEnum.EnvironmentVariable, VariableName = reference.Name,
                        ToolServerId = server.Id, IsHeader = header, FromAdmiral = delivery.FromAdmiral
                    });
                }
            }

            return plan.Deliveries.Count > before ? null : Withhold(SecretWithheldEnum.NotDeclared, server.Name + " names no variable or header for this secret.");
        }

        private static List<string> ValuesOf(SecretGrant grant, SecretGrantScopeKindEnum kind)
        {
            return grant.Scopes.Where(s => s.Kind == kind).Select(s => s.Value).ToList();
        }

        private static SecretWithheld Withhold(SecretWithheldEnum reason, string message)
        {
            return new SecretWithheld { Reason = reason, Message = message };
        }

        #endregion
    }
}
