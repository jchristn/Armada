namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// Says which guard limits are in force (AG-7.10). The server's settings come first. A tenant sets its own over them, and on a
    /// hosted server only stricter ones. The executives above an employee, and the employee itself, can make them stricter and
    /// never looser. A limit that a person gave one lineage when they released its freeze wins for that lineage.
    /// </summary>
    public sealed class GuardPolicy
    {
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="settings">Settings with the server's limits.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public GuardPolicy(DatabaseDriver database, ArmadaSettings settings)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>
        /// The limits in force, as settings.
        /// </summary>
        /// <param name="tenantId">Tenant id, or null for the server's.</param>
        /// <param name="employeeId">The employee they apply to, or null for the tenant.</param>
        /// <param name="rootLineageId">The root of the lineage they apply to, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Settings of their own; changing them changes nothing else.</returns>
        public async Task<GuardSettings> EffectiveAsync(string? tenantId, string? employeeId = null, string? rootLineageId = null, CancellationToken token = default)
        {
            GuardSettings effective = new GuardSettings();
            foreach (GuardLimitInForce limit in await ReadAsync(tenantId, employeeId, rootLineageId, token).ConfigureAwait(false))
            {
                GuardLimitSettings into = GuardSettingCatalog.Read(effective, limit.Setting);
                into.Enabled = limit.Enabled;
                into.Limit = (int)Math.Min(Int32.MaxValue, limit.Limit);
            }

            return effective;
        }

        /// <summary>
        /// The limits in force with where each comes from, in the order of <see cref="GuardSettingCatalog.All"/>.
        /// </summary>
        /// <param name="tenantId">Tenant id, or null for the server's.</param>
        /// <param name="employeeId">The employee they apply to, or null for the tenant.</param>
        /// <param name="rootLineageId">The root of the lineage they apply to, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The limits.</returns>
        public async Task<List<GuardLimitInForce>> ReadAsync(string? tenantId, string? employeeId = null, string? rootLineageId = null, CancellationToken token = default)
        {
            List<GuardLimitInForce> limits = Server();
            if (String.IsNullOrEmpty(tenantId)) return limits;
            List<GuardLimit> set = await _Database.GuardLimits.EnumerateAsync(tenantId, rootLineageId, token).ConfigureAwait(false);
            if (set.Count == 0) return limits;
            List<string> above = new List<string>();
            if (!String.IsNullOrEmpty(employeeId) && set.Any(s => s.Scope == GuardLimitScopeEnum.Subtree))
            {
                above.AddRange((await _Database.Employees.EnumerateChainAsync(tenantId, employeeId, token).ConfigureAwait(false)).Select(e => e.Id));
                if (!above.Contains(employeeId)) above.Add(employeeId);
            }

            foreach (GuardLimit limit in set.Where(s => s.Scope == GuardLimitScopeEnum.Tenant)) Apply(limits, limit, _Settings.HostedMode);
            foreach (GuardLimit limit in set.Where(s => s.Scope == GuardLimitScopeEnum.Subtree && above.Contains(s.ScopeId))) Apply(limits, limit, true);
            foreach (GuardLimit limit in set.Where(s => s.Scope == GuardLimitScopeEnum.Lineage)) Apply(limits, limit, false);
            FollowSwitches(limits);
            return limits;
        }

        /// <summary>
        /// Whether a limit is looser than another: the guard is off where the other is on, or the number lets more through.
        /// </summary>
        /// <param name="setting">The setting.</param>
        /// <param name="enabled">Whether the guard would be on.</param>
        /// <param name="limit">The limit.</param>
        /// <param name="than">The limit to compare with.</param>
        /// <returns>True when it is looser.</returns>
        /// <exception cref="ArgumentNullException">setting or than is null.</exception>
        public static bool IsLooser(GuardSetting setting, bool enabled, long limit, GuardLimitInForce than)
        {
            ArgumentNullException.ThrowIfNull(setting);
            ArgumentNullException.ThrowIfNull(than);
            if (!than.Enabled) return false;
            if (!enabled) return true;
            return setting.HigherIsStricter ? limit < than.Limit : limit > than.Limit;
        }

        /// <summary>
        /// The limits of the server's settings alone.
        /// </summary>
        /// <returns>The limits.</returns>
        public List<GuardLimitInForce> Server()
        {
            List<GuardLimitInForce> limits = GuardSettingCatalog.All.Select(setting =>
            {
                GuardLimitSettings from = setting.Name == GuardSettingCatalog.ReviewRounds ? new GuardLimitSettings(_Settings.JudgeReworkRounds) : GuardSettingCatalog.Read(_Settings.Guards, setting.Name);
                return new GuardLimitInForce { Setting = setting.Name, Unit = setting.Unit, Enabled = from.Enabled, Limit = from.Limit };
            }).ToList();
            FollowSwitches(limits);
            return limits;
        }

        private static void Apply(List<GuardLimitInForce> limits, GuardLimit over, bool stricterOnly)
        {
            GuardSetting? setting = GuardSettingCatalog.Find(over.Setting);
            GuardLimitInForce? now = limits.FirstOrDefault(l => l.Setting == setting?.Name);
            if (setting == null || now == null) return;
            if (stricterOnly && IsLooser(setting, over.Enabled, over.Limit, now)) return;
            if (stricterOnly && !over.Enabled) return;
            now.Enabled = over.Enabled;
            now.Limit = over.Limit;
            now.Source = over.Scope;
            now.SourceId = over.ScopeId;
        }

        private static void FollowSwitches(List<GuardLimitInForce> limits)
        {
            foreach (GuardSetting setting in GuardSettingCatalog.All.Where(s => s.OnWith != null))
            {
                if (!limits.First(l => l.Setting == setting.OnWith).Enabled) limits.First(l => l.Setting == setting.Name).Enabled = false;
            }
        }
    }
}
