namespace Armada.PerfSeed
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;

    /// <summary>
    /// Seeds runtime logins at scale for the performance baseline: one perf Harbor that never connects, the requested
    /// number of logins on it (Claude Code, Codex, Gemini and Antigravity in turn, every fifth one an API-key login), and
    /// every captain bound to a login round robin with its runtime set to the login's. The logins are records with
    /// observed fields only; no directory, token or key file is written, and the Admiral's scheduled verification records
    /// them as Unreachable because their Harbor is not connected, so no host CLI is ever probed.
    /// </summary>
    public static class PerfLoginSeeder
    {
        #region Public-Methods

        /// <summary>
        /// Seed <paramref name="count"/> logins and bind <paramref name="captains"/> to them.
        /// </summary>
        /// <param name="db">Database driver.</param>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="userId">Owner.</param>
        /// <param name="captains">Captains to bind; each is updated in place in the list.</param>
        /// <param name="count">Number of logins, at least 1.</param>
        /// <param name="now">Reference time.</param>
        /// <returns>Id of the first login, which has bound captains.</returns>
        /// <exception cref="ArgumentNullException">Thrown when a required argument is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="count"/> is less than 1.</exception>
        public static async Task<string> SeedAsync(DatabaseDriver db, string tenantId, string userId, List<Captain> captains, int count, DateTime now)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (String.IsNullOrWhiteSpace(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrWhiteSpace(userId)) throw new ArgumentNullException(nameof(userId));
            if (captains == null) throw new ArgumentNullException(nameof(captains));
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count), "At least one login is needed.");

            Harbor harbor = new Harbor();
            harbor.TenantId = tenantId;
            harbor.UserId = userId;
            harbor.Name = "perf-harbor";
            harbor.ConnectionStatus = HarborConnectionStatusEnum.Disconnected;
            harbor.OsPlatform = "Linux";
            harbor.Capabilities = new List<HarborCapability> { new HarborCapability { Name = HarborCapabilityFlags.RuntimeLogins, Available = true } };
            harbor = await db.Harbors.CreateAsync(harbor).ConfigureAwait(false);

            AgentRuntimeEnum[] runtimes = new AgentRuntimeEnum[] { AgentRuntimeEnum.ClaudeCode, AgentRuntimeEnum.Codex, AgentRuntimeEnum.Gemini, AgentRuntimeEnum.Antigravity };
            RuntimeLoginStatusEnum[] statuses = new RuntimeLoginStatusEnum[] { RuntimeLoginStatusEnum.SignedIn, RuntimeLoginStatusEnum.SignedIn, RuntimeLoginStatusEnum.SignedIn, RuntimeLoginStatusEnum.Expired, RuntimeLoginStatusEnum.SignedOut };
            List<RuntimeLogin> logins = new List<RuntimeLogin>();
            for (int i = 0; i < count; i++)
            {
                RuntimeLogin login = new RuntimeLogin();
                login.TenantId = tenantId;
                login.UserId = userId;
                login.Name = "perf-login-" + i.ToString("D3");
                login.Runtime = runtimes[i % runtimes.Length];
                login.HarborId = harbor.Id;
                login.HostPlatform = HostPlatformEnum.Linux;
                login.Mode = i % 5 == 4 ? RuntimeLoginModeEnum.ApiKey : RuntimeLoginModeEnum.ConfigDirectory;
                login.ConfigDirectory = "~/.armada/logins/" + login.Id;
                login.Status = statuses[(i + i / 5) % statuses.Length];
                login.AccountEmail = login.Mode == RuntimeLoginModeEnum.ApiKey ? null : "perf-" + i.ToString("D3") + "@example.com";
                login.HasApiKey = login.Mode == RuntimeLoginModeEnum.ApiKey;
                login.ApiKeyPreview = login.HasApiKey ? "pf" + (i % 100).ToString("D2") : null;
                login.LastVerifiedUtc = now.AddMinutes(-(i % 60));
                login.CreatedUtc = now.AddDays(-(i % 30));
                logins.Add(await db.RuntimeLogins.CreateAsync(login).ConfigureAwait(false));
            }

            for (int i = 0; i < captains.Count; i++)
            {
                RuntimeLogin login = logins[i % logins.Count];
                Captain captain = captains[i];
                captain.Runtime = login.Runtime;
                captain.LoginId = login.Id;
                captain.UsageCaptureHarborId = harbor.Id;
                captains[i] = await db.Captains.UpdateAsync(captain).ConfigureAwait(false);
            }

            return logins[0].Id;
        }

        #endregion
    }
}
