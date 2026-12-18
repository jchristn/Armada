namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Server.Responses;

    /// <summary>
    /// The doctor's line on Armada entries in a profile that a captain's launch cannot be kept away from. It sees the profiles on
    /// the Admiral's own host; <c>armada doctor</c> looks at the profile of the machine it runs on, and a Harbor refuses the
    /// launch itself.
    /// </summary>
    internal sealed class HarnessEntryCheck
    {
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="settings">Settings.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public HarnessEntryCheck(DatabaseDriver database, ArmadaSettings settings)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>
        /// Inspect the profiles of the Antigravity captains.
        /// </summary>
        /// <param name="tenantId">Tenant to inspect, or null for all.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One line.</returns>
        public async Task<DoctorCheckResult> InspectAsync(string? tenantId, CancellationToken token = default)
        {
            List<Captain> captains = tenantId == null
                ? await _Database.Captains.EnumerateAsync(token).ConfigureAwait(false)
                : await _Database.Captains.EnumerateAsync(tenantId, token).ConfigureAwait(false);

            // The profile directory of each captain; the empty string is the host's own profile.
            SortedDictionary<string, List<string>> profiles = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (Captain captain in captains.Where(c => c.Runtime == AgentRuntimeEnum.Antigravity))
            {
                RuntimeLogin? login = String.IsNullOrWhiteSpace(captain.LoginId) ? null : await _Database.RuntimeLogins.ReadAsync(captain.LoginId, token).ConfigureAwait(false);
                if (login != null && !String.IsNullOrWhiteSpace(login.HarborId)) continue;
                string directory = login == null || login.Mode == RuntimeLoginModeEnum.HostDefault ? String.Empty : login.ConfigDirectory ?? String.Empty;
                if (!profiles.TryGetValue(directory, out List<string>? names)) profiles[directory] = names = new List<string>();
                names.Add(captain.Name);
            }

            List<string> problems = new List<string>();
            foreach (KeyValuePair<string, List<string>> profile in profiles)
            {
                string? directory = profile.Key.Length == 0 ? null : profile.Key;
                List<string> entries = AntigravityProfileEntries.Find(directory, _Settings.McpPort, ArmadaMcpConfigBuilder.ClientHostFor(_Settings.Rest.Hostname));
                if (entries.Count > 0) problems.Add("Captain " + String.Join(", ", profile.Value) + ": " + AntigravityProfileEntries.Describe(directory, entries));
            }

            return new DoctorCheckResult
            {
                Name = AntigravityProfileEntries.CheckName,
                Status = problems.Count == 0 ? DoctorCheckStatusEnum.Pass : DoctorCheckStatusEnum.Fail,
                Message = problems.Count == 0 ? "No captain is kept from starting by an Armada entry in its profile" : String.Join(" ", problems)
            };
        }
    }
}
