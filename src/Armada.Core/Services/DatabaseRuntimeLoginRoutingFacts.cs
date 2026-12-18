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
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// What routing needs to know about runtime logins, read from the database: each login's status and active flag, the
    /// missions running across every captain bound to it (summed captain mission slots), its
    /// <see cref="RuntimeLogin.MaxConcurrentMissions"/>, the latest provider cooldown on any account its captains belong
    /// to, and for an API-key login the tokens its captains spent in the last <see cref="ApiKeyWindowHours"/>. A login
    /// that is missing or in another tenant reports as inactive, so its captains are held rather than run as the host
    /// default. Thread safe.
    /// </summary>
    public sealed class DatabaseRuntimeLoginRoutingFacts : IRuntimeLoginRoutingFacts
    {
        #region Public-Members

        /// <summary>
        /// Hours of token use counted for an API-key login's spend when no <see cref="ApiKeyWindowHoursSource"/> is set.
        /// Default 5, clamped to 1..168.
        /// </summary>
        public int ApiKeyWindowHours
        {
            get => _ApiKeyWindowHours;
            set => _ApiKeyWindowHours = value < 1 ? 1 : (value > 168 ? 168 : value);
        }

        /// <summary>
        /// Reads the live spend window on every call (the Admiral passes <c>UsageSelection.ApiKeyWindowHours</c>), so a
        /// settings change applies to the next admission. Null uses <see cref="ApiKeyWindowHours"/>. Values outside 1..168
        /// are clamped.
        /// </summary>
        public Func<int>? ApiKeyWindowHoursSource { get; set; } = null;

        /// <summary>
        /// Whether a Harbor supports runtime logins: true or false for a connected Harbor (whether it advertises the
        /// <c>runtime-logins</c> capability), null when it is not connected or unknown. Null (the default) treats every
        /// Harbor as unknown, so no login is held for its Harbor's capabilities.
        /// </summary>
        public Func<string, bool?>? HarborSupportsRuntimeLogins { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private int _ApiKeyWindowHours = 5;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">database is null.</exception>
        public DatabaseRuntimeLoginRoutingFacts(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read the facts of several logins in one tenant.
        /// </summary>
        /// <param name="tenantId">Tenant of the routed mission, or null for an untenanted deployment.</param>
        /// <param name="loginIds">Logins to read.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Facts keyed by login id; every requested id has an entry.</returns>
        /// <exception cref="ArgumentNullException">loginIds is null.</exception>
        public async Task<Dictionary<string, RuntimeLoginRoutingFact>> ReadAsync(string? tenantId, IReadOnlyCollection<string> loginIds, CancellationToken token = default)
        {
            if (loginIds == null) throw new ArgumentNullException(nameof(loginIds));
            Dictionary<string, RuntimeLoginRoutingFact> facts = new Dictionary<string, RuntimeLoginRoutingFact>(StringComparer.Ordinal);
            DateTime now = DateTime.UtcNow;
            Dictionary<string, int> turns = await _Database.Turns.CountRunningByCaptainAsync(token).ConfigureAwait(false);
            foreach (string loginId in loginIds.Where(id => !String.IsNullOrWhiteSpace(id)).Distinct(StringComparer.Ordinal))
            {
                token.ThrowIfCancellationRequested();
                RuntimeLogin? login = String.IsNullOrEmpty(tenantId)
                    ? await _Database.RuntimeLogins.ReadAsync(loginId, token).ConfigureAwait(false)
                    : await _Database.RuntimeLogins.ReadAsync(tenantId!, loginId, token).ConfigureAwait(false);
                if (login == null || (String.IsNullOrEmpty(tenantId) && !String.IsNullOrEmpty(login.TenantId)))
                {
                    facts[loginId] = new RuntimeLoginRoutingFact { LoginId = loginId, Exists = false, Active = false, Status = RuntimeLoginStatusEnum.Error };
                    continue;
                }

                List<Captain> captains = await _Database.Captains.EnumerateByLoginAsync(login.TenantId, login.Id, token).ConfigureAwait(false);
                RuntimeLoginRoutingFact fact = new RuntimeLoginRoutingFact
                {
                    LoginId = login.Id,
                    Name = login.Name,
                    Status = login.Status,
                    Active = login.Active,
                    MaxConcurrentMissions = login.MaxConcurrentMissions,
                    ActiveMissionCount = captains.Sum(c => Math.Max(c.ActiveMissionCount, c.ActiveMissionIds.Count) + (turns.TryGetValue(c.Id, out int running) ? running : 0)),
                    IsApiKey = login.Mode == RuntimeLoginModeEnum.ApiKey,
                    HarborId = login.HarborId
                };

                // A connected Harbor without the runtime-logins capability cannot launch a login that needs its own directory
                // or key; a host default login runs there exactly as in 1.5.0.
                if (!String.IsNullOrEmpty(login.HarborId) && login.Mode != RuntimeLoginModeEnum.HostDefault && HarborSupportsRuntimeLogins != null)
                    fact.HarborLacksRuntimeLogins = HarborSupportsRuntimeLogins(login.HarborId!) == false;

                if (!String.IsNullOrEmpty(login.TenantId) && captains.Count > 0)
                {
                    List<UsageSelectionAccountEvidence> evidence = await _Database.CaptainSelections.ReadAccountEvidenceAsync(login.TenantId!, captains.Select(c => c.Id).ToList(), token).ConfigureAwait(false);
                    DateTime? cooldown = evidence.Where(e => e.CooldownUntilUtc.HasValue && e.CooldownUntilUtc.Value > now).Select(e => e.CooldownUntilUtc).Max();
                    fact.CooldownUntilUtc = cooldown;
                }

                if (fact.IsApiKey) fact.ApiKeyTokensInWindow = await ApiKeySpendAsync(login, captains, now, token).ConfigureAwait(false);
                facts[loginId] = fact;
            }

            return facts;
        }

        #endregion

        #region Private-Methods

        private async Task<long> ApiKeySpendAsync(RuntimeLogin login, List<Captain> captains, DateTime now, CancellationToken token)
        {
            long total = 0;
            int hours = ApiKeyWindowHoursSource == null ? _ApiKeyWindowHours : Math.Clamp(ApiKeyWindowHoursSource(), 1, 168);
            DateTime from = now.AddHours(-hours);
            foreach (Captain captain in captains)
            {
                TokenUsageQuery query = new TokenUsageQuery { TenantId = login.TenantId, CaptainId = captain.Id, FromUtc = from, ToUtc = now };
                List<TokenUsageRecord> records = await _Database.TokenUsage.EnumerateForSummaryAsync(query, token).ConfigureAwait(false);
                total += records.Sum(r => r.TotalTokens);
            }
            return total;
        }

        #endregion
    }
}
