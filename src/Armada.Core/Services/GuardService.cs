namespace Armada.Core.Services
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
    using Armada.Core.Settings;

    /// <summary>
    /// The guard settings, limits in force and trips, for a caller (AG-7.10). Only a person changes a limit: a tenant admin for the
    /// tenant, and whoever approves for an executive for its team, which may be stricter than the tenant and never looser.
    /// </summary>
    public sealed class GuardService
    {
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LineageContext _Lineages;
        private readonly LineageService _Visible;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="lineages">Lineages, which hold the guards.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public GuardService(DatabaseDriver database, ArmadaSettings settings, LineageContext lineages)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Lineages = lineages ?? throw new ArgumentNullException(nameof(lineages));
            _Visible = new LineageService(database, lineages);
        }

        /// <summary>
        /// The server's limits and what people set over them in the caller's tenant.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The settings.</returns>
        /// <exception cref="ArgumentNullException">caller is null.</exception>
        public async Task<GuardTable> ReadAsync(AuthContext caller, CancellationToken token = default)
        {
            string tenantId = TenantOf(caller);
            return new GuardTable
            {
                Server = Explain(_Lineages.Guard.Policy.Server()),
                Set = await _Database.GuardLimits.EnumerateAsync(tenantId, null, token).ConfigureAwait(false),
                StricterOnly = _Settings.HostedMode
            };
        }

        /// <summary>
        /// Set a limit.
        /// </summary>
        /// <param name="caller">Caller, a person.</param>
        /// <param name="request">The limit.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The limit as stored.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">The setting is unknown, nothing is set, or the limit is looser than it may be.</exception>
        /// <exception cref="KeyNotFoundException">The employee does not exist.</exception>
        /// <exception cref="PersonOnlyException">A run or a token asks.</exception>
        /// <exception cref="UnauthorizedAccessException">The caller may not set it.</exception>
        public async Task<GuardLimit> SetAsync(AuthContext caller, GuardSetRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            string tenantId = TenantOf(caller);
            GuardSetting setting = Setting(request.Setting);
            if (setting.Name == GuardSettingCatalog.ReviewRounds && request.Enabled == false) throw new ArgumentException("A review always has a number of rounds. Set a Limit for judgeReworkRounds.", nameof(request));
            if (request.Enabled == null && request.Limit == null) throw new ArgumentException("Send Enabled, Limit or both.", nameof(request));
            if (request.Limit < 1 || request.Limit > Int32.MaxValue) throw new ArgumentException("Limit must be 1 to " + Int32.MaxValue + ".", nameof(request));
            if (request.Enabled != null && setting.OnWith != null) throw new ArgumentException(setting.Name + " is on when " + setting.OnWith + " is on. Switch that one.", nameof(request));
            Employee? team = await AuthorizeAsync(caller, tenantId, request.EmployeeId, token).ConfigureAwait(false);

            GuardLimitInForce now = (await _Lineages.Guard.Policy.ReadAsync(tenantId, team?.Id, null, token).ConfigureAwait(false)).Single(l => l.Setting == setting.Name);
            GuardLimit limit = new GuardLimit
            {
                TenantId = tenantId, Scope = team == null ? GuardLimitScopeEnum.Tenant : GuardLimitScopeEnum.Subtree, ScopeId = team?.Id ?? tenantId, Setting = setting.Name,
                Enabled = request.Enabled ?? (setting.OnWith != null || now.Enabled), Limit = request.Limit ?? now.Limit, SetByUserId = caller.UserId, SetUtc = DateTime.UtcNow
            };
            GuardLimitInForce? bound = await BoundAsync(tenantId, team, setting, token).ConfigureAwait(false);
            if (bound != null && GuardPolicy.IsLooser(setting, limit.Enabled, limit.Limit, bound))
                throw new ArgumentException((team == null ? "This server lets a tenant be stricter than it and never looser." : "A team may be stricter than the tenant and the executives above it, and never looser.")
                    + " " + setting.Name + " is " + (setting.HigherIsStricter ? "at least " : "at most ") + bound.Limit + " here.", nameof(request));
            await _Database.GuardLimits.SetAsync(limit, token).ConfigureAwait(false);
            await RecordAsync(caller, limit, setting.Name + " set to " + (limit.Enabled ? limit.Limit.ToString() : "off"), token).ConfigureAwait(false);
            return limit;
        }

        /// <summary>
        /// Remove a limit, so that the one above it applies again.
        /// </summary>
        /// <param name="caller">Caller, a person.</param>
        /// <param name="setting">Name of the setting.</param>
        /// <param name="employeeId">The executive whose team it is for, or null for the tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The limit that applies now.</returns>
        /// <exception cref="ArgumentNullException">caller is null.</exception>
        /// <exception cref="ArgumentException">The setting is unknown.</exception>
        /// <exception cref="KeyNotFoundException">The employee does not exist, or no limit was set.</exception>
        /// <exception cref="PersonOnlyException">A run or a token asks.</exception>
        /// <exception cref="UnauthorizedAccessException">The caller may not change it.</exception>
        public async Task<GuardLimitInForce> ClearAsync(AuthContext caller, string? setting, string? employeeId, CancellationToken token = default)
        {
            string tenantId = TenantOf(caller);
            GuardSetting found = Setting(setting);
            Employee? team = await AuthorizeAsync(caller, tenantId, employeeId, token).ConfigureAwait(false);
            string scopeId = team?.Id ?? tenantId;
            if (!await _Database.GuardLimits.DeleteAsync(scopeId, found.Name, token).ConfigureAwait(false)) throw new KeyNotFoundException("No limit is set for " + found.Name + " here. The default applies.");
            GuardLimitInForce now = (await _Lineages.Guard.Policy.ReadAsync(tenantId, team?.Id, null, token).ConfigureAwait(false)).Single(l => l.Setting == found.Name);
            await RecordAsync(caller, new GuardLimit { TenantId = tenantId, ScopeId = scopeId, Scope = team == null ? GuardLimitScopeEnum.Tenant : GuardLimitScopeEnum.Subtree, Setting = found.Name },
                found.Name + " is back to " + (now.Enabled ? now.Limit.ToString() : "off"), token).ConfigureAwait(false);
            return now;
        }

        /// <summary>
        /// Which limits apply to an employee or a lineage, and how much of each is used. A run that names neither asks about itself.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="guard">One guard, by its name or the name of one of its settings, or null for all.</param>
        /// <param name="employeeId">Employee, or null.</param>
        /// <param name="lineageId">Lineage, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The guards.</returns>
        /// <exception cref="ArgumentNullException">caller is null.</exception>
        /// <exception cref="ArgumentException">No guard has the name.</exception>
        /// <exception cref="KeyNotFoundException">The employee or the lineage does not exist or is not visible.</exception>
        public async Task<GuardsInForce> ExplainAsync(AuthContext caller, string? guard = null, string? employeeId = null, string? lineageId = null, CancellationToken token = default)
        {
            string tenantId = TenantOf(caller);
            GuardEnum? only = String.IsNullOrWhiteSpace(guard) ? null : GuardNamed(guard);
            if (String.IsNullOrWhiteSpace(employeeId) && String.IsNullOrWhiteSpace(lineageId))
            {
                employeeId = caller.EmployeeId;
                lineageId = caller.LineageId;
            }

            Lineage? lineage = null;
            if (!String.IsNullOrWhiteSpace(lineageId))
            {
                lineage = caller.EmployeeId != null && lineageId.Trim() == caller.LineageId
                    ? await _Database.Lineages.ReadAsync(caller.LineageId, token).ConfigureAwait(false)
                    : (await _Visible.ReadAsync(caller, lineageId.Trim(), token).ConfigureAwait(false)).Lineage;
                tenantId = lineage?.TenantId ?? tenantId;
            }

            Employee? employee = String.IsNullOrWhiteSpace(employeeId) ? null : await FindEmployeeAsync(caller, tenantId, employeeId.Trim(), token).ConfigureAwait(false);
            string? about = employee?.Id ?? lineage?.RootEmployeeId;
            List<GuardLimitInForce> limits = await _Lineages.Guard.Policy.ReadAsync(tenantId, about, lineage?.RootLineageId, token).ConfigureAwait(false);
            await new GuardUsageReader(_Database, _Lineages.Guard).FillAsync(limits, tenantId, about, lineage, token).ConfigureAwait(false);
            return new GuardsInForce { EmployeeId = employee?.Id, LineageId = lineage?.Id, Guards = Explain(limits).Where(g => only == null || g.Guard == only).ToList() };
        }

        /// <summary>
        /// One page of the guard trips the caller may see, newest first: an administrator those of the tenant, anyone else those in
        /// lineages that run for them.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Paging.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">caller or query is null.</exception>
        public Task<EnumerationResult<GuardEvent>> EnumerateEventsAsync(AuthContext caller, EnumerationQuery query, GuardEventCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            return _Database.GuardEvents.EnumeratePageAsync(query, ScopedEnumerationFilter.ForScopedEntity(caller), criteria, token);
        }

        private static List<GuardExplanation> Explain(List<GuardLimitInForce> limits)
        {
            return GuardDecisionTable.Rows.Select(rule => new GuardExplanation
            {
                Guard = rule.Guard, Counts = rule.Counts, Action = rule.Action, Escalates = rule.Escalates, TripsAtLimit = rule.TripsAtLimit, Advice = rule.Advice,
                Limits = limits.Where(l => rule.Settings.Contains(l.Setting)).ToList()
            }).ToList();
        }

        private static string TenantOf(AuthContext caller)
        {
            ArgumentNullException.ThrowIfNull(caller);
            return String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
        }

        private static GuardSetting Setting(string? name)
        {
            return GuardSettingCatalog.Find(name) ?? throw new ArgumentException("No guard limit is named " + (String.IsNullOrWhiteSpace(name) ? "(empty)" : name.Trim()) + ". Use one of " + String.Join(", ", GuardSettingCatalog.All.Select(s => s.Name)) + ".", nameof(name));
        }

        private static GuardEnum GuardNamed(string name)
        {
            if (Enum.TryParse(name.Trim(), true, out GuardEnum guard) && Enum.IsDefined(guard)) return guard;
            return GuardSettingCatalog.Find(name)?.Guard ?? throw new ArgumentException("No guard is named " + name.Trim() + ". Use one of " + String.Join(", ", Enum.GetNames<GuardEnum>()) + ".", nameof(name));
        }

        private async Task<Employee> FindEmployeeAsync(AuthContext caller, string tenantId, string idOrName, CancellationToken token)
        {
            return await EmployeeScopeLookup.ReadAsync(_Database, tenantId, idOrName, caller.UserId, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Employee not found: " + idOrName);
        }

        // What a new limit is compared with: the limits above the team, or the server's on a hosted server.
        private async Task<GuardLimitInForce?> BoundAsync(string tenantId, Employee? team, GuardSetting setting, CancellationToken token)
        {
            if (team != null) return (await _Lineages.Guard.Policy.ReadAsync(tenantId, team.ParentEmployeeId, null, token).ConfigureAwait(false)).Single(l => l.Setting == setting.Name);
            return _Settings.HostedMode ? _Lineages.Guard.Policy.Server().Single(l => l.Setting == setting.Name) : null;
        }

        private async Task<Employee?> AuthorizeAsync(AuthContext caller, string tenantId, string? employeeId, CancellationToken token)
        {
            if (!CallerKinds.IsPerson(caller)) throw new PersonOnlyException("Only a person signed in to Armada changes a guard. Ask one.");
            if (String.IsNullOrWhiteSpace(employeeId))
            {
                if (!caller.IsAdmin && !caller.IsTenantAdmin) throw new UnauthorizedAccessException("Only a tenant admin changes the guards of the tenant.");
                return null;
            }

            Employee team = await FindEmployeeAsync(caller, tenantId, employeeId.Trim(), token).ConfigureAwait(false);
            if (team.ParentEmployeeId != null && !team.HasOffice) throw new ArgumentException(team.Name + " is not an executive. Set the limit on the executive above it, for its whole team.", nameof(employeeId));
            if (caller.IsAdmin || caller.IsTenantAdmin || (!String.IsNullOrEmpty(caller.UserId) && team.OwnerUserId == caller.UserId)) return team;
            OfficeMember? member = String.IsNullOrEmpty(caller.UserId) ? null : await _Database.OfficeMembers.ReadAsync(tenantId, team.Id, caller.UserId, token).ConfigureAwait(false);
            if (member?.CanApprove == true) return team;
            throw new UnauthorizedAccessException("Only the owner of " + team.Name + ", a member of its office who may approve, or a tenant admin changes its guards.");
        }

        private async Task RecordAsync(AuthContext caller, GuardLimit limit, string what, CancellationToken token)
        {
            await _Database.Events.CreateAsync(new ArmadaEvent("guard.limit_changed", "Guard limit " + what + (limit.Scope == GuardLimitScopeEnum.Tenant ? " for the tenant" : " for the team of " + limit.ScopeId))
            {
                TenantId = limit.TenantId, UserId = caller.UserId, EntityType = "guard_limit", EntityId = limit.ScopeId + ":" + limit.Setting
            }, token).ConfigureAwait(false);
        }
    }
}
