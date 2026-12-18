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
    using Armada.Core.Services.Authority;
    using Armada.Core.Settings;

    /// <summary>
    /// Settles the terms of work that the run of an employee dispatches: the captains it may ever use and whether it may
    /// land. They are decided once, from the authority the employee holds at that moment. Thread safe.
    /// </summary>
    public sealed class DispatchTermsService
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly AuthorityService _Authority;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Settings.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public DispatchTermsService(DatabaseDriver database, ArmadaSettings settings)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Authority = new AuthorityService(database) { LineagePeople = new RecordedLineagePeople(database), Settings = settings };
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a caller is the run of an employee that acts without a person. A conversation asks its person about every
        /// act first, so what it does counts as decided by that person.
        /// </summary>
        /// <param name="caller">Caller, or null for Armada itself.</param>
        /// <returns>True for the run of a mission or a turn.</returns>
        public static bool ActsAlone(AuthContext? caller)
        {
            return CallerKinds.IsRun(caller);
        }

        /// <summary>
        /// Settle the terms of new work.
        /// </summary>
        /// <param name="caller">Caller, or null for Armada itself.</param>
        /// <param name="voyage">Voyage of the work, or null.</param>
        /// <param name="vessel">Vessel, or null when the work names none.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The terms. Work of a person has no limit and no hold.</returns>
        public async Task<DispatchTerms> SettleAsync(AuthContext? caller, Voyage? voyage, Vessel? vessel, CancellationToken token = default)
        {
            DispatchTerms terms = new DispatchTerms();
            if (!ActsAlone(caller)) return terms;
            AuthorityActor actor = await _Authority.ReadActorAsync(caller!, null, token).ConfigureAwait(false);
            terms.RequestedByEmployeeId = actor.Employee?.Id;
            terms.AllowedCaptainSetId = await WriteAllowedSetAsync(actor, token).ConfigureAwait(false);
            terms.LandingHeld = await HoldsLandingAsync(caller!, actor, voyage, vessel, token).ConfigureAwait(false);
            return terms;
        }

        /// <summary>
        /// Refuse a mission that the run of an employee adds to a voyage of another lineage.
        /// </summary>
        /// <param name="caller">Caller, or null for Armada itself.</param>
        /// <param name="lineageId">Lineage of the voyage or mission, or null when it has none.</param>
        /// <param name="what">What it concerns, for the refusal.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="UnauthorizedAccessException">Thrown when the work belongs to another lineage.</exception>
        public async Task RequireOwnLineageAsync(AuthContext? caller, string? lineageId, string what, CancellationToken token = default)
        {
            if (!ActsAlone(caller)) return;
            string? own = caller!.LineageId;
            if (String.IsNullOrEmpty(own) && !String.IsNullOrEmpty(caller.MissionId)) own = (await _Database.Missions.ReadAsync(caller.MissionId, token).ConfigureAwait(false))?.LineageId;
            if (String.IsNullOrEmpty(own) || !String.Equals(own, lineageId, StringComparison.Ordinal))
                throw new UnauthorizedAccessException(what + " belongs to work you did not start. Dispatch your own voyage instead.");
        }

        /// <summary>
        /// Settle a mission again before it restarts. Work that an employee restarts runs under the authority of that employee,
        /// and so does what follows it in the voyage. A captain that a person names lifts the limit of the mission.
        /// </summary>
        /// <param name="caller">Caller, or null for Armada itself.</param>
        /// <param name="mission">Mission that is about to restart.</param>
        /// <param name="requestedCaptainId">Captain that the caller names, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the mission is null.</exception>
        public async Task SettleRestartAsync(AuthContext? caller, Mission mission, string? requestedCaptainId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            if (!ActsAlone(caller))
            {
                if (String.IsNullOrWhiteSpace(requestedCaptainId) || mission.AllowedCaptainSetId == null) return;
                await _Database.DispatchTerms.ClearAllowedSetAsync(mission.Id, token).ConfigureAwait(false);
                mission.AllowedCaptainSetId = null;
                return;
            }

            Voyage? voyage = String.IsNullOrEmpty(mission.VoyageId) ? null : await _Database.Voyages.ReadAsync(mission.VoyageId, token).ConfigureAwait(false);
            Vessel? vessel = String.IsNullOrEmpty(mission.VesselId) ? null : await _Database.Vessels.ReadAsync(mission.VesselId, token).ConfigureAwait(false);
            DispatchTerms terms = await SettleAsync(caller, voyage, vessel, token).ConfigureAwait(false);
            List<Mission> affected = new List<Mission> { mission };
            if (voyage != null) affected.AddRange(Following(mission, await _Database.Missions.EnumerateByVoyageAsync(voyage.Id, token).ConfigureAwait(false)));
            foreach (Mission one in affected) await _Database.DispatchTerms.ApplyToMissionAsync(one.Id, terms, token).ConfigureAwait(false);
            terms.LandingHeld = terms.LandingHeld || mission.LandingHeld;
            terms.AllowedCaptainSetId ??= mission.AllowedCaptainSetId;
            terms.ApplyTo(mission);
        }

        #endregion

        #region Private-Methods

        private async Task<string?> WriteAllowedSetAsync(AuthorityActor actor, CancellationToken token)
        {
            // An employee without the authority to choose names no captain, and its work is routed like any other.
            List<AuthorityItem> items = actor.Items.Where(i => i.Kind == AuthorityKindEnum.ChooseCaptain && i.State == AuthorityItemStateEnum.Active).ToList();
            if (items.Count == 0 || items.Any(i => i.Scopes.All(s => String.Equals(s.Value, AuthorityScope.Any, StringComparison.Ordinal)))) return null;
            List<Captain> captains = await _Database.Captains.EnumerateAsync(actor.TenantId, token).ConfigureAwait(false);
            await CaptainProfileTiers.ApplyAsync(_Database, captains, token).ConfigureAwait(false);
            List<string> allowed = new List<string>();
            foreach (Captain captain in captains)
            {
                AuthorityDemand demand = new AuthorityDemand(AuthorityKindEnum.ChooseCaptain);
                AuthorityNeedsReader.Describe(demand, captain);
                if (items.Any(i => AuthorityKindCatalog.Reaches(i.Scopes, demand))) allowed.Add(captain.Id);
            }

            return await _Database.DispatchTerms.CreateSetAsync(actor.TenantId, allowed, token).ConfigureAwait(false);
        }

        private async Task<bool> HoldsLandingAsync(AuthContext caller, AuthorityActor actor, Voyage? voyage, Vessel? vessel, CancellationToken token)
        {
            List<AuthorityDemand> demands = LandingDemands(EffectiveLanding.Configured(voyage, vessel, _Settings), voyage?.AutoMergePullRequests ?? _Settings.AutoMergePullRequests, vessel);
            return demands.Count > 0 && !await _Authority.HoldsAsync(caller, actor, demands, token).ConfigureAwait(false);
        }

        internal static List<AuthorityDemand> LandingDemands(LandingModeEnum mode, bool mergesPullRequests, Vessel? vessel)
        {
            List<AuthorityDemand> demands = new List<AuthorityDemand>();
            if (mode == LandingModeEnum.None) return demands;
            if (mode == LandingModeEnum.PullRequest) demands.Add(new AuthorityDemand(AuthorityKindEnum.OpenPullRequest));
            if (mode != LandingModeEnum.PullRequest || mergesPullRequests) demands.Add(new AuthorityDemand(AuthorityKindEnum.Land).With(AuthorityScopeKindEnum.LandingMode, mode.ToString()));
            foreach (AuthorityDemand demand in demands) demand.With(AuthorityScopeKindEnum.Vessel, vessel?.Id).With(AuthorityScopeKindEnum.Fleet, vessel?.FleetId);
            return demands;
        }

        // The stages and children of the voyage that run on the result of a mission.
        private static List<Mission> Following(Mission mission, List<Mission> voyageMissions)
        {
            List<Mission> following = new List<Mission>();
            HashSet<string> reached = new HashSet<string>(StringComparer.Ordinal) { mission.Id };
            bool grew = true;
            while (grew)
            {
                grew = false;
                foreach (Mission next in voyageMissions)
                {
                    bool follows = next.DependsOnMissionId != null && reached.Contains(next.DependsOnMissionId) || next.ParentMissionId != null && reached.Contains(next.ParentMissionId);
                    if (!follows || next.Status == MissionStatusEnum.Complete || !reached.Add(next.Id)) continue;
                    following.Add(next);
                    grew = true;
                }
            }

            return following;
        }

        #endregion
    }
}
