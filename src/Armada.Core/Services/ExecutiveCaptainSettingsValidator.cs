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
    /// Checks the server setting for the captains of conversations (<see cref="ExecutiveSettings.CaptainPriorities"/>) before it
    /// is saved, and says when nobody matches it.
    /// </summary>
    public static class ExecutiveCaptainSettingsValidator
    {
        #region Private-Members

        private const string _Field = "Executives.CaptainPriorities";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Say why a list may not be saved.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="wanted">The list to save.</param>
        /// <param name="saved">The list in use. An entry it holds already is not refused because its captain or login was deleted since.</param>
        /// <param name="hosted">Whether tenants share this Admiral. Entries may then not name a captain or login, which belong to one tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The reason, or null when the list may be saved.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static async Task<string?> ValidateAsync(DatabaseDriver database, IReadOnlyList<EmployeeCaptainPriority> wanted, IReadOnlyList<EmployeeCaptainPriority> saved, bool hosted, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(wanted);
            ArgumentNullException.ThrowIfNull(saved);
            string? invalid = EmployeeCaptainPrioritySelector.ValidateMatchers(wanted, _Field);
            if (invalid != null) return invalid + ".";
            for (int index = 0; index < wanted.Count; index++)
            {
                EmployeeCaptainPriority entry = wanted[index];
                string field = _Field + "[" + index + "]";
                if (hosted && (entry.CaptainId != null || entry.LoginId != null))
                    return field + " names a captain or a login. Those belong to one tenant, and this setting applies to every tenant. Name a runtime or a model.";
                if (hosted && entry.Runtime == null && entry.Model == null)
                    return field + " must name a runtime or a model, because this Admiral serves several tenants.";
                if (entry.CaptainId != null && !saved.Any(s => s?.CaptainId == entry.CaptainId) && await database.Captains.ReadAsync(entry.CaptainId, token).ConfigureAwait(false) == null)
                    return field + ".CaptainId names captain " + entry.CaptainId + ", which does not exist.";
                if (entry.LoginId != null && !saved.Any(s => s?.LoginId == entry.LoginId) && await database.RuntimeLogins.ReadAsync(entry.LoginId, token).ConfigureAwait(false) == null)
                    return field + ".LoginId names login " + entry.LoginId + ", which does not exist.";
            }

            return null;
        }

        /// <summary>
        /// Say that conversations wait because the setting lists no captain that is there.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The warning, or null when there is nothing to warn about.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static async Task<string?> FindWarningAsync(DatabaseDriver database, ArmadaSettings settings, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(settings);
            if (!ExecutiveCaptainRouter.IsLimitedByServerSetting(null, settings)) return null;
            List<Captain> captains = await database.Captains.EnumerateAsync(token).ConfigureAwait(false);
            if (captains.Any(c => c.Active && CaptainThreadMcpPlanner.SupportsApprovalGating(c.Runtime) && ExecutiveCaptainRouter.IsListedByServerSetting(settings, c))) return null;
            return "No active captain that can answer conversations matches \"" + ExecutiveCaptainRouter.ServerSettingName
                + "\", so conversations and disputes wait until one does. Add a captain that matches, or change the list.";
        }

        #endregion
    }
}
