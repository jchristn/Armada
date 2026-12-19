namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;
    using Armada.Core.Settings;

    /// <summary>
    /// What must hold before a key is delivered or a package is pushed (AG-8.12). The launch of a Publish stage and the
    /// <c>publish_package</c> tool ask the same question, so brokered delivery has no shorter way.
    /// </summary>
    public sealed class ReleasePreconditions
    {
        #region Public-Members

        /// <summary>
        /// The grants.
        /// </summary>
        public IReleaseKeys? Keys { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly AuthorityService _Authority;
        private readonly RegistryService _Registries;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="authority">Authority.</param>
        /// <param name="registries">Registries.</param>
        public ReleasePreconditions(DatabaseDriver database, ArmadaSettings settings, AuthorityService authority, RegistryService registries)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Authority = authority ?? throw new ArgumentNullException(nameof(authority));
            _Registries = registries ?? throw new ArgumentNullException(nameof(registries));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Check everything one push to one registry needs.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="registry">The registry.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Every condition and whether it holds.</returns>
        public async Task<List<ReleaseConditionResult>> CheckAsync(ReleaseRun run, PackageRegistry registry, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            ArgumentNullException.ThrowIfNull(registry);
            List<ReleaseConditionResult> results = await CheckStandingAsync(run, registry, token).ConfigureAwait(false);
            List<ReleasePackage> packages = run.Packages.Where(p => p.RegistryId == registry.Id).ToList();

            Add(results, ReleaseConditionEnum.NotDryRun, registry, !run.DryRun, "This release publishes.", "This release is a dry run and pushes nothing.");
            bool approved = !String.IsNullOrEmpty(run.ApprovedVersion) && !String.IsNullOrEmpty(run.ApprovedByUserId);
            Add(results, ReleaseConditionEnum.ApprovedVersion, registry, approved, "A person approved " + run.ApprovedVersion + ".", "No person approved a version for this release.");
            bool verified = !String.IsNullOrEmpty(run.ReleaseCommit) && String.Equals(run.ReleaseCommit, run.VerifiedCommit, StringComparison.Ordinal);
            Add(results, ReleaseConditionEnum.VerifyPass, registry, verified, "The commit " + Short(run.ReleaseCommit) + " passed Verify.", "Verify has not passed the commit " + Short(run.ReleaseCommit) + ".");
            string? hashes = await HashProblemAsync(run, packages, token).ConfigureAwait(false);
            Add(results, ReleaseConditionEnum.ArtifactHashes, registry, hashes == null, "The artifacts are the ones that were verified.", hashes);

            List<PublishIntent> intents = await _Database.PublishIntents.EnumerateByReleaseAsync(run.ReleaseId, token).ConfigureAwait(false);
            string? unclaimed = packages.Select(p => p.PublishIntentId).Distinct().Select(id => intents.FirstOrDefault(i => i.Id == id)).Any(i => i == null || i.ClaimKey == null || i.State == PublishIntentStateEnum.Burned)
                ? "The release does not hold a publish intent for every package." : null;
            Add(results, ReleaseConditionEnum.PublishIntent, registry, packages.Count > 0 && unclaimed == null, "The release holds the publish intents.", unclaimed ?? "The release built nothing for this registry.");
            return results;
        }

        /// <summary>
        /// Check what can be known before a release starts: the authority, the employees, the registry and its grant. The preview
        /// shows these.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="registry">The registry.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Every condition and whether it holds.</returns>
        public async Task<List<ReleaseConditionResult>> CheckStandingAsync(ReleaseRun run, PackageRegistry registry, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            ArgumentNullException.ThrowIfNull(registry);
            List<ReleaseConditionResult> results = new List<ReleaseConditionResult>();
            string? employee = await EmployeeProblemAsync(run, token).ConfigureAwait(false);
            Add(results, ReleaseConditionEnum.SeparateEmployees, registry, employee == null, "Who verifies does not publish.", employee);
            if (run.EmployeeId == null)
            {
                // Who publishes is the one thing to settle first: without an employee there is no authority and no grant to judge.
                string? registryAlone = await RegistryProblemAsync(registry, token).ConfigureAwait(false);
                Add(results, ReleaseConditionEnum.RegistryUsable, registry, registryAlone == null, registry.Name + " can be used.", registryAlone);
                return results;
            }

            bool mayPublish = await HoldsPublishAsync(run, registry, token).ConfigureAwait(false);
            Add(results, ReleaseConditionEnum.PublishAuthority, registry, mayPublish, "The employee holds Publish for " + registry.Name + " and this vessel.",
                await NameAsync(run.EmployeeId, token).ConfigureAwait(false) + " does not hold Publish for registry " + registry.Name + " and this vessel. A person grants it on the employee's Authority page.");
            string? usable = await RegistryProblemAsync(registry, token).ConfigureAwait(false);
            Add(results, ReleaseConditionEnum.RegistryUsable, registry, usable == null, registry.Name + " can be used.", usable);
            ReleaseKeyGrant? found = registry.SecretId == null || Keys == null ? null : await Keys.FindGrantAsync(run, registry, run.EmployeeId, token).ConfigureAwait(false);
            // An expired key is the registry's problem, named above. Granting it again would not help.
            string? grant = registry.SecretId == null || found?.KeyExpired == true && usable != null ? null : Keys == null ? "This Admiral delivers no secrets." : found?.Problem;
            Add(results, ReleaseConditionEnum.RegistryGrant, registry, grant == null, registry.SecretId == null ? registry.Name + " takes a push without a key." : "A secret grant of the employee reaches " + registry.Name + ".", grant);
            return results;
        }

        /// <summary>
        /// Refuse a workflow that may not be started for a release: the person's approval, another employee's Verify, and Publish for
        /// each registry and the vessel. The workflow has its own key, so no grant is needed.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="registries">Where the workflow publishes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ReleaseBlockedException">Thrown when a condition does not hold.</exception>
        public async Task RequireWorkflowAsync(ReleaseRun run, List<PackageRegistry> registries, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            ArgumentNullException.ThrowIfNull(registries);
            string? problem = await EmployeeProblemAsync(run, token).ConfigureAwait(false);
            ReleaseConditionEnum condition = ReleaseConditionEnum.SeparateEmployees;
            if (problem == null && (run.DryRun || String.IsNullOrEmpty(run.ApprovedVersion) || String.IsNullOrEmpty(run.ApprovedByUserId)))
            {
                condition = ReleaseConditionEnum.ApprovedVersion;
                problem = "No person approved a version for this release.";
            }

            if (problem == null && (String.IsNullOrEmpty(run.ReleaseCommit) || !String.Equals(run.ReleaseCommit, run.VerifiedCommit, StringComparison.Ordinal)))
            {
                condition = ReleaseConditionEnum.VerifyPass;
                problem = "Verify has not passed the commit " + Short(run.ReleaseCommit) + ".";
            }

            foreach (PackageRegistry? registry in registries.Count == 0 ? new List<PackageRegistry?> { null } : registries.Select(r => (PackageRegistry?)r).ToList())
            {
                if (problem != null || await HoldsPublishAsync(run, registry, token).ConfigureAwait(false)) continue;
                condition = ReleaseConditionEnum.PublishAuthority;
                problem = await NameAsync(run.EmployeeId, token).ConfigureAwait(false) + " does not hold Publish for " + (registry == null ? "this vessel" : "registry " + registry.Name + " and this vessel") + ". A person grants it on the employee's Authority page.";
            }

            if (problem == null) return;
            PublishTelemetry.Blocked(condition);
            throw new ReleaseBlockedException(condition, problem);
        }

        /// <summary>
        /// Stop when a condition does not hold.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="registry">The registry.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        /// <exception cref="ReleaseBlockedException">Thrown with the first condition that does not hold.</exception>
        public async Task RequireAsync(ReleaseRun run, PackageRegistry registry, CancellationToken token = default)
        {
            ReleaseConditionResult? broken = (await CheckAsync(run, registry, token).ConfigureAwait(false)).FirstOrDefault(r => !r.Holds);
            if (broken == null) return;
            PublishTelemetry.Blocked(broken.Condition);
            throw new ReleaseBlockedException(broken.Condition, broken.Message);
        }

        #endregion

        #region Private-Methods

        private static void Add(List<ReleaseConditionResult> results, ReleaseConditionEnum condition, PackageRegistry registry, bool holds, string yes, string? no)
        {
            results.Add(new ReleaseConditionResult { Condition = condition, RegistryId = registry.Id, Holds = holds, Message = holds ? yes : no ?? "It does not hold." });
        }

        private static string Short(string? commit)
        {
            return commit == null ? "(none)" : commit.Length > 12 ? commit.Substring(0, 12) : commit;
        }

        private async Task<bool> HoldsPublishAsync(ReleaseRun run, PackageRegistry? registry, CancellationToken token)
        {
            AuthContext context = new AuthContext { IsAuthenticated = true, TenantId = run.TenantId, EmployeeId = run.EmployeeId, LineageId = run.LineageId };
            AuthorityActor actor = await _Authority.ReadActorAsync(context, null, token).ConfigureAwait(false);
            if (actor.Employee == null) return false;
            AuthorityDemand demand = new AuthorityDemand(AuthorityKindEnum.Publish).With(AuthorityScopeKindEnum.Vessel, run.VesselId);
            if (registry != null) demand = demand.With(AuthorityScopeKindEnum.Registry, registry.Id);
            return await _Authority.HoldsAsync(context, actor, new List<AuthorityDemand> { demand }, token).ConfigureAwait(false);
        }

        private async Task<string> NameAsync(string? employeeId, CancellationToken token)
        {
            return employeeId == null ? "No employee" : (await _Database.Employees.ReadAsync(employeeId, token).ConfigureAwait(false))?.Name ?? employeeId;
        }

        private async Task<string?> EmployeeProblemAsync(ReleaseRun run, CancellationToken token)
        {
            if (run.EmployeeId == null) return "No employee holds the Release duty, or several do. Hire one, or name the employee that publishes.";
            if (run.VerifierEmployeeId == null) return "No other employee holds the Judge duty, so nobody can verify what " + await NameAsync(run.EmployeeId, token).ConfigureAwait(false) + " publishes.";
            if (run.VerifierEmployeeId == run.EmployeeId) return "The employee that publishes also verified.";
            Employee? publisher = await _Database.Employees.ReadAsync(run.EmployeeId, token).ConfigureAwait(false);
            if (publisher == null || publisher.TenantId != run.TenantId) return "Employee " + run.EmployeeId + " is gone.";
            return publisher.Duties.Contains(DutyEnum.Release) ? null : "Employee " + publisher.Name + " does not hold the Release duty.";
        }

        private async Task<string?> RegistryProblemAsync(PackageRegistry registry, CancellationToken token)
        {
            if (!registry.Enabled) return registry.Name + " is turned off.";
            string? address = await RegistryHttp.ProblemAsync(_Settings, registry.Url, token).ConfigureAwait(false);
            if (address == null && !String.IsNullOrWhiteSpace(registry.PublishUrl)) address = await RegistryHttp.ProblemAsync(_Settings, registry.PublishUrl, token).ConfigureAwait(false);
            if (address != null) return address;
            RegistryKeyStatus? key = await _Registries.StatusAsync(registry, token).ConfigureAwait(false);
            if (key == null) return null;
            if (key.SecretName == null) return "The secret that holds the key of " + registry.Name + " is gone.";
            if (key.Window == RegistryKeyWindowEnum.Expired) return "The key of " + registry.Name + " (" + key.SecretName + ") has expired. Replace its value in the vault; its grants stay.";
            return key.State == RegistryKeyStateEnum.Suspect ? registry.Name + " refused its key (" + key.SecretName + ") the last time. Replace its value in the vault; its grants stay." : null;
        }

        // The hash on the release is what the Judge passed. The stored file is what would be pushed.
        private async Task<string?> HashProblemAsync(ReleaseRun run, List<ReleasePackage> packages, CancellationToken token)
        {
            foreach (ReleasePackage package in packages)
            {
                if (!package.Verified || package.Sha256 == null || package.ArtifactId == null) return package.FileName + " was not verified.";
                Artifact? artifact = await _Database.Artifacts.ReadAsync(run.TenantId, package.ArtifactId, token).ConfigureAwait(false);
                if (artifact == null) return "The stored file " + package.FileName + " is gone.";
                if (!String.Equals(artifact.Sha256, package.Sha256, StringComparison.Ordinal)) return "The stored file " + package.FileName + " is not the one that was verified.";
            }

            return null;
        }

        #endregion
    }
}
