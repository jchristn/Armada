namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Containment;
    using Armada.Core.Settings;
    using Armada.Server.Responses;

    /// <summary>
    /// The doctor rows about who can approve, who can read the master key, and which executives cannot run (AG-2.37).
    /// </summary>
    internal sealed class AccessChecks
    {
        private const int _MaxNamed = 20;
        private const int _MaxProbed = 10;
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly ContainmentService? _Containment;
        private readonly ToolServerService? _ToolServers;
        private readonly Armada.Core.Services.Publishing.ToolchainService? _Toolchains;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Server settings.</param>
        /// <param name="containment">What separates captains from the Admiral, or null when it is not known.</param>
        /// <param name="toolServers">Probes tool servers, or null to leave that row out.</param>
        /// <param name="toolchains">Knows the tools of each host, or null to leave that row out.</param>
        public AccessChecks(DatabaseDriver database, ArmadaSettings settings, ContainmentService? containment, ToolServerService? toolServers = null, Armada.Core.Services.Publishing.ToolchainService? toolchains = null)
        {
            _ToolServers = toolServers;
            _Toolchains = toolchains;
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Containment = containment;
        }

        /// <summary>
        /// Read the rows the caller may see: all of them for a global admin, those of the tenant for a tenant admin, and for
        /// anyone else the tokens of their own.
        /// </summary>
        /// <param name="caller">Signed-in caller.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The rows.</returns>
        public async Task<List<DoctorCheckResult>> InspectAsync(AuthContext caller, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ContainmentLevelEnum level = _Containment == null ? ContainmentLevelEnum.Unknown : (await _Containment.AssessAsync(caller.TenantId, token).ConfigureAwait(false)).Level;
            List<DoctorCheckResult> rows = new List<DoctorCheckResult> { await ReadTokensAsync(caller, level, token).ConfigureAwait(false) };
            if (caller.IsAdmin || caller.IsTenantAdmin) rows.Add(await ReadRevealersAsync(caller, level, token).ConfigureAwait(false));
            if (caller.IsAdmin) rows.Add(ReadKeyHolders(level));
            if (caller.IsAdmin || caller.IsTenantAdmin) rows.Add(await ReadExecutivesAsync(caller, token).ConfigureAwait(false));
            if (_ToolServers != null && (caller.IsAdmin || caller.IsTenantAdmin)) rows.Add(await ReadToolServersAsync(_ToolServers, caller, token).ConfigureAwait(false));
            if (_Toolchains != null && (caller.IsAdmin || caller.IsTenantAdmin)) rows.Add(await ReadToolchainsAsync(_Toolchains, caller, token).ConfigureAwait(false));
            return rows;
        }

        // A vessel counts once a release of it was recorded: the others publish nothing, and their commands are the readiness check's.
        private async Task<DoctorCheckResult> ReadToolchainsAsync(Armada.Core.Services.Publishing.ToolchainService toolchains, AuthContext caller, CancellationToken token)
        {
            ReleaseQuery query = new ReleaseQuery { TenantId = caller.IsAdmin && !_Settings.HostedMode ? null : caller.TenantId, MaxResults = CollectionLimits.MaxPageSize };
            EnumerationResult<Release> releases = await _Database.Releases.EnumerateAsync(query, token).ConfigureAwait(false);
            List<string> missing = new List<string>();
            foreach (string vesselId in releases.Objects.Select(r => r.VesselId).OfType<string>().Distinct(StringComparer.Ordinal).Take(_MaxNamed))
            {
                Vessel? vessel = await _Database.Vessels.ReadAsync(vesselId, token).ConfigureAwait(false);
                if (vessel != null) missing.AddRange((await toolchains.UnfitHostsAsync(vessel, null, token).ConfigureAwait(false)).Values);
            }

            return new DoctorCheckResult
            {
                Name = DoctorCheckNames.Toolchains,
                Status = missing.Count == 0 ? DoctorCheckStatusEnum.Pass : DoctorCheckStatusEnum.Warn,
                Message = missing.Count == 0 ? "No host that answered lacks a tool that a released vessel's commands name." : Join(missing) + ". A release of the vessel does not run there; install the tool, or see armada toolchain list."
            };
        }

        // Probes the granted servers now, at most a few, so the row says what answers rather than what once did.
        private async Task<DoctorCheckResult> ReadToolServersAsync(ToolServerService toolServers, AuthContext caller, CancellationToken token)
        {
            string? tenant = caller.IsAdmin && !_Settings.HostedMode ? null : caller.TenantId;
            EnumerationResult<ToolServer> page = await toolServers.EnumerateAsync(tenant, new EnumerationQuery { MaxResults = 1000 }, token).ConfigureAwait(false);
            List<ToolServer> granted = new List<ToolServer>();
            foreach (ToolServer server in page.Objects)
            {
                if (granted.Count >= _MaxProbed) break;
                if ((await _Database.EmployeeToolGrants.ListByServerAsync(server.TenantId, server.Id, token).ConfigureAwait(false)).Count > 0) granted.Add(server);
            }

            ToolServerProbeResult[] results = await Task.WhenAll(granted.Select(s => toolServers.ProbeAsync(s, token))).ConfigureAwait(false);
            List<string> silent = new List<string>();
            for (int i = 0; i < results.Length; i++)
            {
                if (results[i].Health == ToolServerHealthEnum.Unhealthy) silent.Add(granted[i].Name + " (" + results[i].Message + ")");
            }

            return new DoctorCheckResult
            {
                Name = DoctorCheckNames.ToolServers,
                Status = silent.Count == 0 ? DoctorCheckStatusEnum.Pass : DoctorCheckStatusEnum.Warn,
                Message = silent.Count > 0 ? "These granted tool servers do not answer: " + Join(silent) + ". Runs start without their tools; see armada toolserver list."
                    : granted.Count == 0 ? "No tool server is granted to an employee." : "All " + granted.Count + " granted tool server(s) answer."
            };
        }

        private async Task<DoctorCheckResult> ReadTokensAsync(AuthContext caller, ContainmentLevelEnum level, CancellationToken token)
        {
            List<string> found = new List<string>();
            DateTime now = DateTime.UtcNow;
            EnumerationQuery query = new EnumerationQuery { MaxResults = CollectionLimits.MaxPageSize };
            while (true)
            {
                EnumerationResult<Credential> page = caller.IsAdmin
                    ? await _Database.Credentials.EnumerateAsync(query, token).ConfigureAwait(false)
                    : caller.IsTenantAdmin
                        ? await _Database.Credentials.EnumerateAsync(caller.TenantId!, query, token).ConfigureAwait(false)
                        : await _Database.Credentials.EnumerateByUserAsync(caller.TenantId!, caller.UserId!, query, token).ConfigureAwait(false);
                foreach (Credential credential in page.Objects.Where(c => c.Active && c.Kind == CredentialKindEnum.Harness && (!c.ExpiresUtc.HasValue || c.ExpiresUtc > now)))
                {
                    List<LentApproval> lent = (await _Database.CredentialApprovals.EnumerateAsync(credential.Id, token).ConfigureAwait(false)).Where(a => !a.ExpiresUtc.HasValue || a.ExpiresUtc > now).ToList();
                    if (lent.Count == 0) continue;
                    DateTime? approved = lent.Max(a => a.LastUsedUtc);
                    found.Add((credential.Name ?? credential.Id) + " (" + credential.Id + ") may answer " + String.Join(", ", lent.Select(a => a.Kind).Distinct())
                        + ", last approved " + When(approved) + ", last used " + When(credential.LastUsedUtc));
                }

                if (!query.MoveNext(page)) break;
            }

            string shared = level == ContainmentLevelEnum.SeparateAccount ? "" : " Captains may share the account these tokens are stored under, and can then approve with them. Run captains under a separate account, or take the approvals back.";
            return new DoctorCheckResult
            {
                Name = DoctorCheckNames.ApprovalTokens,
                Status = found.Count == 0 || shared.Length == 0 ? DoctorCheckStatusEnum.Pass : DoctorCheckStatusEnum.Warn,
                Message = found.Count == 0 ? "No token may approve for its owner, and none may reveal a token." : Join(found) + "." + shared
            };
        }

        private async Task<DoctorCheckResult> ReadRevealersAsync(AuthContext caller, ContainmentLevelEnum level, CancellationToken token)
        {
            string? tenant = caller.IsAdmin && !_Settings.HostedMode ? null : caller.TenantId;
            List<SecretRevealScope> scopes = await _Database.SecretRevealScopes.EnumerateByTenantAsync(tenant, token).ConfigureAwait(false);
            DateTime now = DateTime.UtcNow;
            List<string> found = new List<string>();
            foreach (IGrouping<string, SecretRevealScope> byToken in scopes.GroupBy(s => s.CredentialId))
            {
                Credential? credential = await _Database.Credentials.ReadByIdAsync(byToken.Key, token).ConfigureAwait(false);
                if (credential == null || !credential.Active || (credential.ExpiresUtc.HasValue && credential.ExpiresUtc <= now)) continue;
                List<string> names = new List<string>();
                foreach (SecretRevealScope scope in byToken)
                {
                    Secret? secret = await _Database.VaultSecrets.ReadByIdAsync(scope.SecretId, token).ConfigureAwait(false);
                    names.Add(secret?.Name ?? scope.SecretId);
                }

                found.Add((credential.Name ?? credential.Id) + " (" + credential.Id + ") may reveal " + String.Join(", ", names) + ", last revealed " + When(byToken.Max(s => s.LastRevealedUtc)));
            }

            string shared = level == ContainmentLevelEnum.SeparateAccount ? "" : " Captains may share the account these tokens are stored under, and can then reveal with them. Run captains under a separate account, or take the scopes back.";
            return new DoctorCheckResult
            {
                Name = DoctorCheckNames.RevealTokens,
                Status = found.Count == 0 || shared.Length == 0 ? DoctorCheckStatusEnum.Pass : DoctorCheckStatusEnum.Warn,
                Message = found.Count == 0 ? "No token may reveal a secret." : Join(found) + "." + shared
            };
        }

        private DoctorCheckResult ReadKeyHolders(ContainmentLevelEnum level)
        {
            string path = _Settings.Vault.MasterKeyFile ?? Path.Combine(Path.GetFullPath(_Settings.DataDirectory), "master.key");
            bool file = File.Exists(path);
            bool open = file && IsOpen(path);
            bool captains = level != ContainmentLevelEnum.SeparateAccount;
            string message = "The master key is in " + (file ? path : "the credential store of the account the Admiral runs under") + ". "
                + (open ? "Other accounts of this computer can read the file. Close it with: chmod 600 '" + path.Replace("'", "'\\''", StringComparison.Ordinal) + "'. " : "Only that account and an administrator of the computer can read it. ")
                + (captains ? "Captains that run under that account can read it too." : "Captains run under another account and cannot.");
            if (_Settings.Database.Type != DatabaseTypeEnum.Sqlite && !String.IsNullOrEmpty(_Settings.Database.Password))
            {
                string settings = _Settings.EffectiveSettingsFilePath;
                bool exposed = File.Exists(settings) && IsOpen(settings);
                open |= exposed;
                message += " The database password is in " + settings + (exposed ? ", which other accounts can read." : ", for the same readers.");
            }

            return new DoctorCheckResult { Name = DoctorCheckNames.KeyReaders, Status = open ? DoctorCheckStatusEnum.Warn : DoctorCheckStatusEnum.Pass, Message = message };
        }

        private async Task<DoctorCheckResult> ReadExecutivesAsync(AuthContext caller, CancellationToken token)
        {
            ScopedEnumerationFilter scope = caller.IsAdmin ? new ScopedEnumerationFilter() : ScopedEnumerationFilter.ForTenant(caller.TenantId!);
            List<Employee> executives = (await _Database.Employees.EnumerateAsync(scope, null, token).ConfigureAwait(false))
                .Where(e => e.HasOffice && e.TenantId != Constants.SystemTenantId && e.Status == EmployeeStatusEnum.Active && !String.IsNullOrEmpty(e.TenantId)).OrderBy(e => e.Name, StringComparer.Ordinal).ToList();
            List<Captain> captains = await _Database.Captains.EnumerateAsync(token).ConfigureAwait(false);
            List<Employee> without = executives.Where(e => ExecutiveCaptainReader.Read(e, captains, _Settings).SupportApproval == 0).ToList();
            List<string> stuck = without.Select(e => e.Name).ToList();
            return new DoctorCheckResult
            {
                Name = DoctorCheckNames.ExecutiveCaptains,
                Status = stuck.Count == 0 ? DoctorCheckStatusEnum.Pass : DoctorCheckStatusEnum.Warn,
                Message = stuck.Count == 0
                    ? "Every executive has a captain that can hold an act for approval"
                    : "No captain of these executives can hold an act for approval, so they cannot answer: " + Join(stuck) + ". Add a captain on one of these runtimes: " + String.Join(", ", ExecutiveCaptainReader.SupportedRuntimes()) + "."
                        + (without.Any(e => ExecutiveCaptainRouter.IsLimitedByServerSetting(e, _Settings)) ? " The server setting \"" + ExecutiveCaptainRouter.ServerSettingName + "\" limits the choice to the captains it lists." : "")
            };
        }

        private static bool IsOpen(string path)
        {
            // A container has no other accounts, and a mounted file keeps the mode its mount gave it.
            if (OperatingSystem.IsWindows() || HostIdentityReader.Current.InContainer) return false;
            const UnixFileMode others = UnixFileMode.GroupRead | UnixFileMode.OtherRead | UnixFileMode.GroupWrite | UnixFileMode.OtherWrite;
            return (File.GetUnixFileMode(path) & others) != 0;
        }

        private static string When(DateTime? at)
        {
            return at.HasValue ? at.Value.ToString("yyyy-MM-dd HH:mm") + " UTC" : "never";
        }

        private static string Join(List<string> items)
        {
            return String.Join("; ", items.Take(_MaxNamed)) + (items.Count > _MaxNamed ? "; and " + (items.Count - _MaxNamed) + " more" : "");
        }
    }
}
