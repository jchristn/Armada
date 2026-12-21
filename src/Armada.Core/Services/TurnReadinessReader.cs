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
    using Armada.Core.Settings;

    /// <summary>
    /// Says before a message is sent whether a captain can answer it. It asks <see cref="ExecutiveCaptainRouter"/> for the
    /// captains, as a turn does, and reads what holds each one. Only the dispatcher decides when a turn runs.
    /// </summary>
    public sealed class TurnReadinessReader
    {
        private const int _MaxPeople = 3;
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly Func<IRuntimeLoginRoutingFacts> _Logins;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="logins">Gives the facts about logins that routing reads.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public TurnReadinessReader(DatabaseDriver database, ArmadaSettings settings, Func<IRuntimeLoginRoutingFacts> logins)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logins = logins ?? throw new ArgumentNullException(nameof(logins));
        }

        /// <summary>
        /// Read whether an employee can answer the caller now.
        /// </summary>
        /// <param name="caller">Who would send the message.</param>
        /// <param name="employee">The employee, already checked to be visible to the caller.</param>
        /// <param name="captainId">The captain the conversation names, or null for any.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The readiness.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or employee is null.</exception>
        public async Task<TurnReadiness> ReadAsync(AuthContext caller, Employee employee, string? captainId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(employee);
            Turn turn = new Turn { TenantId = employee.TenantId!, UserId = caller.UserId!, EmployeeId = employee.Id, CaptainId = String.IsNullOrWhiteSpace(captainId) ? null : captainId };
            List<Captain> captains = (await ExecutiveCaptainRouter.ReadCandidatesAsync(_Database, _Settings, turn, token).ConfigureAwait(false))
                .Where(c => c.Active && String.Equals(c.TenantId, employee.TenantId, StringComparison.Ordinal)).ToList();
            TurnReadiness best = new TurnReadiness { State = TurnReadinessEnum.NoCaptain };
            if (captains.Count > 0)
            {
                Dictionary<string, RuntimeLoginRoutingFact> logins = await LoginsAsync(employee.TenantId, captains, token).ConfigureAwait(false);
                foreach (Captain captain in captains)
                {
                    TurnReadiness one = Of(captain, logins, DateTime.UtcNow);
                    // The states are declared from the soonest answer to none.
                    if (one.State < best.State) best = one;
                }
            }

            if (best.State != TurnReadinessEnum.SignedOut && best.State != TurnReadinessEnum.NoCaptain) return best;
            best.CanChange = caller.IsAdmin || caller.IsTenantAdmin;
            if (best.CanChange) return best;
            List<UserMaster> users = await _Database.Users.EnumerateAsync(employee.TenantId!, token).ConfigureAwait(false);
            best.People = users.Where(u => u.Active && (u.IsTenantAdmin || u.IsAdmin)).OrderBy(u => u.Id == employee.OwnerUserId ? 0 : 1).ThenBy(u => u.CreatedUtc)
                .Take(_MaxPeople).Select(u => PersonName.InRecords(u, u.Id)).ToList();
            return best;
        }

        /// <summary>
        /// Read the captains the caller may choose for a conversation with an employee, and whether each can answer now. A
        /// choice goes before the employee's captain routing, so that does not narrow the list.
        /// </summary>
        /// <param name="caller">Who chooses.</param>
        /// <param name="employee">The employee, already checked to be visible to the caller.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The captains, the soonest answer first and then by name.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or employee is null.</exception>
        public async Task<List<CaptainReadiness>> ReadCaptainsAsync(AuthContext caller, Employee employee, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(employee);
            List<Captain> visible = caller.IsAdmin || caller.IsTenantAdmin
                ? await _Database.Captains.EnumerateAsync(employee.TenantId!, token).ConfigureAwait(false)
                : await _Database.Captains.EnumerateAsync(employee.TenantId!, caller.UserId!, token).ConfigureAwait(false);
            List<Captain> captains = visible.Where(c => c.Active && CaptainThreadMcpPlanner.SupportsApprovalGating(c.Runtime)).ToList();
            Dictionary<string, int> turns = await _Database.Turns.CountRunningByCaptainAsync(token).ConfigureAwait(false);
            foreach (Captain captain in captains) captain.ActiveTurnCount = turns.TryGetValue(captain.Id, out int running) ? running : 0;
            Dictionary<string, RuntimeLoginRoutingFact> logins = await LoginsAsync(employee.TenantId, captains, token).ConfigureAwait(false);
            DateTime now = DateTime.UtcNow;
            return captains.Select(captain =>
            {
                TurnReadiness one = Of(captain, logins, now);
                return new CaptainReadiness { CaptainId = captain.Id, CaptainName = captain.Name, State = one.State, UntilUtc = one.UntilUtc };
            }).OrderBy(c => c.State).ThenBy(c => c.CaptainName, StringComparer.OrdinalIgnoreCase).Take(CollectionLimits.MaxConfigItems).ToList();
        }

        private async Task<Dictionary<string, RuntimeLoginRoutingFact>> LoginsAsync(string? tenantId, List<Captain> captains, CancellationToken token)
        {
            List<string> ids = captains.Where(c => !String.IsNullOrEmpty(c.LoginId)).Select(c => c.LoginId!).Distinct(StringComparer.Ordinal).ToList();
            return ids.Count == 0 ? new Dictionary<string, RuntimeLoginRoutingFact>() : await _Logins().ReadAsync(tenantId, ids, token).ConfigureAwait(false);
        }

        private TurnReadiness Of(Captain captain, Dictionary<string, RuntimeLoginRoutingFact> logins, DateTime now)
        {
            RuntimeLoginRoutingFact? login = captain.LoginId != null && logins.TryGetValue(captain.LoginId, out RuntimeLoginRoutingFact? fact) ? fact : null;
            TurnReadiness one = new TurnReadiness { CaptainName = captain.Name };
            string? held = login?.BlockingReason(now);
            if (held == UsageSelectionReasonCodes.LoginSignedOut || held == UsageSelectionReasonCodes.LoginInactive || held == UsageSelectionReasonCodes.HarborLacksRuntimeLogins)
            {
                one.State = TurnReadinessEnum.SignedOut;
            }
            else if (captain.QuarantineUntilUtc > now || held == UsageSelectionReasonCodes.LoginCooldown)
            {
                one.State = TurnReadinessEnum.Paused;
                one.UntilUtc = captain.QuarantineUntilUtc > now ? captain.QuarantineUntilUtc : login!.CooldownUntilUtc;
            }
            else if (held != null || captain.CurrentSessionId != null
                || captain.ActiveMissionCount + captain.ActiveTurnCount >= ConcurrencyClamp.CaptainLimit(captain.MaxConcurrency, _Settings.Concurrency.MaxCaptainConcurrency))
            {
                one.State = TurnReadinessEnum.Busy;
            }

            return one;
        }
    }
}
