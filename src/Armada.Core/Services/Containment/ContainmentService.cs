namespace Armada.Core.Services.Containment
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Localization;
    using Armada.Core.Settings;

    /// <summary>
    /// Works out the containment level from facts the Admiral can check, says it beside a grant and reports it to
    /// <c>armada doctor</c> (AG-2.10). Armada advises; it refuses nothing because of a level. See docs/CONTAINMENT.md.
    /// </summary>
    public sealed class ContainmentService
    {
        #region Public-Members

        /// <summary>
        /// Where the Admiral runs. Tests set it.
        /// </summary>
        public HostIdentity Admiral { get; set; } = HostIdentityReader.Current;

        #endregion

        #region Private-Members

        private const int _MaxNamed = 10;
        private const string _OtherTenant = "(another tenant)";
        private static readonly AuthorityKindEnum[] _Wide = { AuthorityKindEnum.Land, AuthorityKindEnum.Hire, AuthorityKindEnum.Retire, AuthorityKindEnum.Publish, AuthorityKindEnum.ActForTeam, AuthorityKindEnum.SetStandingOrders };
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly Func<List<ContainmentHarbor>> _Harbors;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="harbors">Reads the connected Harbors.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ContainmentService(DatabaseDriver database, ArmadaSettings settings, Func<List<ContainmentHarbor>> harbors)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Harbors = harbors ?? throw new ArgumentNullException(nameof(harbors));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The level in use. Every captain of the installation counts, because one that reads the Admiral's data reads that of
        /// every tenant. What belongs to another tenant than the reader's is not named.
        /// </summary>
        /// <param name="tenantId">Tenant of the reader, or null for a global admin.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The level and what it protects.</returns>
        public async Task<ContainmentStatement> AssessAsync(string? tenantId, CancellationToken token = default)
        {
            return ContainmentRules.Decide(await ReadFactsAsync(tenantId, token).ConfigureAwait(false));
        }

        /// <summary>
        /// The level in use beside a set of authority items, with advice when one of them should wait for a separate account.
        /// </summary>
        /// <param name="tenantId">Tenant of the reader, or null for a global admin.</param>
        /// <param name="items">Items that are held or about to be granted.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The level, what it protects and the advice.</returns>
        /// <exception cref="ArgumentNullException">Thrown when items is null.</exception>
        public async Task<ContainmentStatement> AssessGrantAsync(string? tenantId, List<AuthorityItem> items, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(items);
            ContainmentStatement statement = await AssessAsync(tenantId, token).ConfigureAwait(false);
            if (statement.Level == ContainmentLevelEnum.SeparateAccount) return statement;
            List<Vessel> guarded = items.Any(i => i.Kind == AuthorityKindEnum.Land) ? await ReadProtectedVesselsAsync(token).ConfigureAwait(false) : new List<Vessel>();
            if (!items.Any(i => ShouldWait(i, guarded))) return statement;
            statement.Recommendation = ServerMessages.ContainmentRecommendation;
            statement.RecommendationKey = ServerMessages.ContainmentRecommendation;
            return statement;
        }

        /// <summary>
        /// The lines <c>armada doctor</c> shows: the level, the employees whose authority should wait for a separate account, and
        /// those with wide authority whose runs share a Harbor with other employees' unrestricted captains.
        /// </summary>
        /// <param name="tenantId">Tenant of the reader, or null for a global admin.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The lines, the level first.</returns>
        public async Task<List<ContainmentFinding>> InspectAsync(string? tenantId, CancellationToken token = default)
        {
            ContainmentFacts facts = await ReadFactsAsync(tenantId, token).ConfigureAwait(false);
            ContainmentStatement statement = ContainmentRules.Decide(facts);
            List<ContainmentFinding> findings = new List<ContainmentFinding>();
            string message = "Level: " + Name(statement.Level) + ". " + statement.Reason + " " + statement.Protects;
            if (facts.OpenPaths.Count > 0)
                message += tenantId == null
                    ? " Other accounts of this computer can read " + String.Join(", ", facts.OpenPaths) + ". Close it with: chmod -R go-rwx " + String.Join(" ", facts.OpenPaths.Select(Quote))
                    : " Other accounts of the Admiral's computer can read its data. A global admin sees here what to close.";

            // The level is a choice and no fault. Files that are open to everyone, and a level nobody can tell, are worth a look.
            bool warn = facts.OpenPaths.Count > 0 || statement.Level == ContainmentLevelEnum.Unknown;
            findings.Add(new ContainmentFinding(ContainmentFinding.LevelCheck, warn ? DoctorCheckStatusEnum.Warn : DoctorCheckStatusEnum.Pass, message));

            ScopedEnumerationFilter scope = tenantId == null ? new ScopedEnumerationFilter() : ScopedEnumerationFilter.ForTenant(tenantId);
            List<Employee> employees = (await _Database.Employees.EnumerateAsync(scope, null, token).ConfigureAwait(false))
                .Where(e => e.Status == EmployeeStatusEnum.Active && e.RuntimeKind == EmployeeRuntimeKindEnum.Local).OrderBy(e => e.Name, StringComparer.Ordinal).ToList();
            List<Vessel> guarded = await ReadProtectedVesselsAsync(token).ConfigureAwait(false);
            List<Captain> captains = (await _Database.Captains.EnumerateAsync(token).ConfigureAwait(false)).Where(c => c.Active).ToList();
            List<string> waiting = new List<string>();
            List<string> sharing = new List<string>();
            foreach (Employee employee in employees.Where(e => !String.IsNullOrEmpty(e.TenantId)))
            {
                List<AuthorityItem> items = await _Database.AuthorityItems.EnumerateHeldAsync(employee.TenantId!, employee.Id, token).ConfigureAwait(false);
                items = items.Where(i => i.RevokedUtc == null && (i.ExpiresUtc == null || i.ExpiresUtc > DateTime.UtcNow)).ToList();
                List<AuthorityKindEnum> wait = items.Where(i => ShouldWait(i, guarded)).Select(i => i.Kind).Distinct().ToList();
                if (wait.Count > 0) waiting.Add(employee.Name + " (" + String.Join(", ", wait) + ")");
                List<AuthorityKindEnum> wide = items.Select(i => i.Kind).Where(k => _Wide.Contains(k)).Distinct().ToList();
                if (wide.Count > 0) sharing.AddRange(FindShared(employee, wide, employees, captains, facts.Harbors));
            }

            if (statement.Level != ContainmentLevelEnum.SeparateAccount && waiting.Count > 0)
                findings.Add(new ContainmentFinding(ContainmentFinding.RecommendationCheck, DoctorCheckStatusEnum.Warn, "Run captains under a separate account before an employee publishes, lands on a protected branch or reads outside text unattended. These may now: "
                    + List(waiting) + ". The recipe is in docs/CONTAINMENT.md."));
            if (sharing.Count > 0)
                findings.Add(new ContainmentFinding(ContainmentFinding.SharedHarborCheck, DoctorCheckStatusEnum.Warn, "Runs on one Harbor can read each other's tokens. " + List(sharing)
                    + ". Give that employee a Harbor of its own, as docs/CONTAINMENT.md describes."));
            await InspectSecretsAsync(findings, tenantId, token).ConfigureAwait(false);
            return findings;
        }

        private async Task InspectSecretsAsync(List<ContainmentFinding> findings, string? tenantId, CancellationToken token)
        {
            List<string> exposed = new List<string>();
            foreach (SecretGrant grant in await _Database.SecretGrants.ListOpenAsync(tenantId, token).ConfigureAwait(false))
            {
                if (grant.DeliveryMode == SecretDeliveryModeEnum.Brokered) continue;
                Secret? secret = await _Database.VaultSecrets.ReadAsync(grant.TenantId, grant.SecretId, token).ConfigureAwait(false);
                if (secret == null) continue;
                string? harborId = secret.HarborId ?? grant.HarborId;
                Harbor? harbor = harborId == null ? null : await _Database.Harbors.ReadAsync(harborId, token).ConfigureAwait(false);
                List<string> readers = await FindReadersAsync(grant, harbor, token).ConfigureAwait(false);
                if (readers.Count == 0) continue;
                string line = secret.Name + " on " + (harbor == null ? "the Admiral's computer" : "Harbor " + harbor.Name) + " beside " + String.Join(", ", readers.Take(3)) + (readers.Count > 3 ? " and " + (readers.Count - 3) + " more" : "");
                if (!exposed.Contains(line)) exposed.Add(line);
            }

            if (exposed.Count > 0)
                findings.Add(new ContainmentFinding(ContainmentFinding.SecretHostCheck, DoctorCheckStatusEnum.Warn, "Granted secrets are used where captains of other employees run any command, which could read a value while a run has it: "
                    + List(exposed) + ". Keep such a secret on a publishing Harbor, as docs/CONTAINMENT.md describes."));
        }

        /// <summary>
        /// Whether a tenant has a captain that runs every command in a mission without asking.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it has one.</returns>
        public async Task<bool> HasUnrestrictedCaptainAsync(string? tenantId, CancellationToken token = default)
        {
            return (await _Database.Captains.EnumerateAsync(token).ConfigureAwait(false)).Any(c => c.Active && c.TenantId == tenantId && RunsAnything(c));
        }

        /// <summary>
        /// Say what protects a granted secret (AG-8.8). Separate host takes a secret that a publishing Harbor on another computer
        /// holds, and no captain of another employee that runs any command there.
        /// </summary>
        /// <param name="grant">The grant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The statement.</returns>
        /// <exception cref="ArgumentNullException">Thrown when grant is null.</exception>
        public async Task<ContainmentStatement> AssessSecretAsync(SecretGrant grant, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(grant);
            ContainmentFacts facts = await ReadFactsAsync(grant.TenantId, token).ConfigureAwait(false);
            ContainmentStatement statement = ContainmentRules.Decide(facts);
            Secret? secret = await _Database.VaultSecrets.ReadAsync(grant.TenantId, grant.SecretId, token).ConfigureAwait(false);
            Harbor? harbor = secret?.HarborId == null ? null : await _Database.Harbors.ReadAsync(secret.HarborId, token).ConfigureAwait(false);
            if (statement.Level == ContainmentLevelEnum.SeparateAccount && harbor != null && harbor.PublishingHost
                && ContainmentRules.IsOnAnotherComputer(facts, harbor.Id) && (await FindReadersAsync(grant, harbor, token).ConfigureAwait(false)).Count == 0)
                return ContainmentRules.SeparateHost(harbor.Name);
            statement.Recommendation = ServerMessages.ContainmentSecretRecommendation;
            statement.RecommendationKey = ServerMessages.ContainmentSecretRecommendation;
            return statement;
        }

        /// <summary>
        /// Add to the preview of a grant what a person should know about the host that holds the value.
        /// </summary>
        /// <param name="preview">Preview.</param>
        /// <param name="grant">The grant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task WarnAboutSecretAsync(SecretGrantPreview preview, SecretGrant grant, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(preview);
            ArgumentNullException.ThrowIfNull(grant);
            Secret? secret = await _Database.VaultSecrets.ReadAsync(grant.TenantId, grant.SecretId, token).ConfigureAwait(false);
            string? harborId = secret?.HarborId ?? grant.HarborId;
            Harbor? harbor = harborId == null ? null : await _Database.Harbors.ReadAsync(harborId, token).ConfigureAwait(false);
            List<string> readers = await FindReadersAsync(grant, harbor, token).ConfigureAwait(false);
            if (secret?.HarborId == null && harbor != null) Warn(preview, new ServerMessage(ServerMessages.ContainmentSecretSent, "host", harbor.Name));
            if (readers.Count > 0) Warn(preview, new ServerMessage(ServerMessages.ContainmentSecretShared, "host", harbor == null ? "the Admiral's computer" : "Harbor " + harbor.Name, "captains", String.Join(", ", readers.Take(_MaxNamed))));
        }

        #endregion

        #region Private-Methods

        private static void Warn(SecretGrantPreview preview, ServerMessage message)
        {
            preview.Warnings.Add(message.Text);
            preview.WarningKeys.Add(message.Key);
        }

        // Captains of other employees that run any command they like where the value is used: on that Harbor, or on the Admiral's
        // computer when no Harbor is named.
        private async Task<List<string>> FindReadersAsync(SecretGrant grant, Harbor? harbor, CancellationToken token)
        {
            List<Captain> captains = (await _Database.Captains.EnumerateAsync(token).ConfigureAwait(false)).Where(c => c.Active && c.TenantId == grant.TenantId).ToList();
            List<Employee> employees = (await _Database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(grant.TenantId), null, token).ConfigureAwait(false))
                .Where(e => e.Status == EmployeeStatusEnum.Active && e.RuntimeKind == EmployeeRuntimeKindEnum.Local && e.Id != grant.EmployeeId).ToList();
            List<Captain> others = employees.SelectMany(e => CaptainsOf(e, captains)).Distinct().Where(RunsAnything).ToList();
            if (harbor == null)
            {
                if (_Settings.HostedMode || _Settings.RequireHarborForLaunch) return new List<string>();
                return others.Where(c => c.LaunchHarborId == null).Select(c => c.Name).Distinct(StringComparer.Ordinal).OrderBy(n => n, StringComparer.Ordinal).ToList();
            }

            // Work reaches a publishing host only when its captain's login lives there or the work is placed there for its secret.
            ContainmentHarbor place = new ContainmentHarbor { Id = harbor.Id, TenantId = harbor.TenantId, Name = harbor.Name };
            return others.Where(c => harbor.PublishingHost ? !String.IsNullOrEmpty(c.LoginId) && c.LaunchHarborId == harbor.Id : RunsOn(c, place)).Select(c => c.Name).Distinct(StringComparer.Ordinal).OrderBy(n => n, StringComparer.Ordinal).ToList();
        }

        private static string Name(ContainmentLevelEnum level)
        {
            return level == ContainmentLevelEnum.SharedAccount ? "Shared account" : level == ContainmentLevelEnum.SeparateAccount ? "Separate account" : level == ContainmentLevelEnum.SeparateHost ? "Separate host" : "unknown";
        }

        private static string Quote(string path)
        {
            return "'" + path.Replace("'", "'\\''", StringComparison.Ordinal) + "'";
        }

        private static string List(List<string> items)
        {
            return String.Join("; ", items.Take(_MaxNamed)) + (items.Count > _MaxNamed ? " and " + (items.Count - _MaxNamed) + " more" : "");
        }

        private async Task<ContainmentFacts> ReadFactsAsync(string? tenantId, CancellationToken token)
        {
            ContainmentFacts facts = new ContainmentFacts
            {
                Admiral = Admiral,
                Hosted = _Settings.HostedMode,
                HarborRequired = _Settings.RequireHarborForLaunch,
                DataChecked = AdmiralDataAccess.CanCheck,
                OpenPaths = AdmiralDataAccess.FindOpen(_Settings),
                Harbors = _Harbors()
            };
            foreach (ContainmentHarbor harbor in facts.Harbors) harbor.Name = NameFor(tenantId, harbor.TenantId, harbor.Name);

            List<Captain> inProcess = (await _Database.Captains.EnumerateAsync(token).ConfigureAwait(false)).Where(c => c.Active && c.Runtime == AgentRuntimeEnum.ApiEndpoint).ToList();
            if (inProcess.Count > 0)
            {
                HashSet<string> remote = (await _Database.ModelEndpoints.EnumerateAsync(token).ConfigureAwait(false)).Where(e => e.InferenceOptions.RequireHarbor).Select(e => e.Id).ToHashSet(StringComparer.Ordinal);
                Captain? captain = inProcess.Where(c => c.ModelEndpointId == null || !remote.Contains(c.ModelEndpointId)).OrderByDescending(c => c.TenantId == tenantId).FirstOrDefault();
                if (captain != null) facts.CaptainInAdmiral = NameFor(tenantId, captain.TenantId, captain.Name);
            }

            if (!_Settings.HostedMode)
            {
                Vessel? vessel = (await _Database.Vessels.EnumerateAsync(token).ConfigureAwait(false)).Where(v => v.Active && VesselHostResolver.HasAdmiralWorkingDirectory(v)).OrderByDescending(v => v.TenantId == tenantId).FirstOrDefault();
                if (vessel != null) facts.VesselOnAdmiral = NameFor(tenantId, vessel.TenantId, vessel.Name);
            }

            return facts;
        }

        private static string NameFor(string? readerTenantId, string? ownerTenantId, string name)
        {
            return readerTenantId == null || ownerTenantId == null || readerTenantId == ownerTenantId ? name : _OtherTenant;
        }

        private async Task<List<Vessel>> ReadProtectedVesselsAsync(CancellationToken token)
        {
            return (await _Database.Vessels.EnumerateAsync(token).ConfigureAwait(false)).Where(v => v.Active && v.ProtectedBranchPatterns.Count > 0).ToList();
        }

        // AG-0.30: publishing, landing on a protected branch, and standing orders, which may read outside text unattended.
        private static bool ShouldWait(AuthorityItem item, List<Vessel> guarded)
        {
            if (item.Kind == AuthorityKindEnum.Publish || item.Kind == AuthorityKindEnum.SetStandingOrders) return true;
            return item.Kind == AuthorityKindEnum.Land && guarded.Any(v => (item.TenantId == null || v.TenantId == item.TenantId) && Reaches(item, v));
        }

        private static bool Reaches(AuthorityItem item, Vessel vessel)
        {
            AuthorityDemand demand = new AuthorityDemand(AuthorityKindEnum.Land).With(AuthorityScopeKindEnum.Vessel, vessel.Id);
            if (vessel.FleetId != null) demand.With(AuthorityScopeKindEnum.Fleet, vessel.FleetId);
            return AuthorityKindCatalog.Reaches(item.Scopes.Where(s => s.Kind == AuthorityScopeKindEnum.Vessel || s.Kind == AuthorityScopeKindEnum.Fleet).ToList(), demand);
        }

        private List<string> FindShared(Employee holder, List<AuthorityKindEnum> wide, List<Employee> employees, List<Captain> captains, List<ContainmentHarbor> harbors)
        {
            List<string> shared = new List<string>();
            List<Captain> own = CaptainsOf(holder, captains);
            List<Captain> others = employees.Where(e => e.Id != holder.Id && e.TenantId == holder.TenantId).SelectMany(e => CaptainsOf(e, captains)).Distinct().Where(RunsAnything).ToList();
            foreach (ContainmentHarbor harbor in harbors)
            {
                if (!own.Any(c => RunsOn(c, harbor))) continue;
                List<string> names = others.Where(c => RunsOn(c, harbor)).Select(c => c.Name).Distinct(StringComparer.Ordinal).OrderBy(n => n, StringComparer.Ordinal).ToList();
                if (names.Count == 0) continue;
                shared.Add(holder.Name + " (" + String.Join(", ", wide) + ") may run on Harbor " + harbor.Name + " beside captains other employees use with every command allowed: " + String.Join(", ", names.Take(3)) + (names.Count > 3 ? " and " + (names.Count - 3) + " more" : ""));
            }

            return shared;
        }

        // Priorities that wait keep an employee to the captains they match. Anything else may reach every captain its duties allow.
        private static List<Captain> CaptainsOf(Employee employee, List<Captain> captains)
        {
            List<Captain> allowed = captains.Where(c => c.TenantId == employee.TenantId && (c.AllowedDuties.Count == 0 || employee.Duties.Count == 0 || c.AllowedDuties.Any(employee.Duties.Contains))).ToList();
            if (employee.CaptainPriorities.Count == 0 || employee.PriorityExhaustion != EmployeePriorityExhaustionEnum.Wait) return allowed;
            return allowed.Where(c => employee.CaptainPriorities.Any(p => EmployeeCaptainPrioritySelector.Matches(p, c))).ToList();
        }

        // A captain with a runtime login runs on the host of that login and nowhere else. Any other may be sent to every Harbor.
        private static bool RunsOn(Captain captain, ContainmentHarbor harbor)
        {
            if (harbor.TenantId != null && captain.TenantId != null && harbor.TenantId != captain.TenantId) return false;
            return String.IsNullOrEmpty(captain.LoginId) || captain.LaunchHarborId == harbor.Id;
        }

        private bool RunsAnything(Captain captain)
        {
            return CliPermissionPolicyResolver.ResolveForMission(_Settings, captain, null, true, true, true).Requested == CliPermissionPolicyEnum.Bypass;
        }

        #endregion
    }
}
