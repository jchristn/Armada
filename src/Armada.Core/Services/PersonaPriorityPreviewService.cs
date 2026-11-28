namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// "Matches now" per persona captain priority (UX1-24, UX1-M17). Counts, for each row, the captains in scope it
    /// matches, those that pass the router's own eligibility predicate (the one admission uses) and those with a free slot
    /// within the dispatcher's capacity limits. Read-only: it never writes, reserves or launches.
    /// </summary>
    internal sealed class PersonaPriorityPreviewService
    {
        #region Private-Members

        private const string _NoMatchingCaptain = "NoMatchingCaptain";
        private const string _NotConsidered = "NotConsidered";
        private const string _NoIdleCaptain = "NoIdleCaptain";
        private readonly MissionServiceContext _Context;
        private readonly ArmadaSettings _Settings;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">State and services shared by the mission services.</param>
        /// <exception cref="ArgumentNullException">The context is null.</exception>
        internal PersonaPriorityPreviewService(MissionServiceContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Settings = context.Settings;
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Evaluate every priority row of the persona (or the unsaved list) against the captains in scope now.
        /// </summary>
        /// <param name="request">Persona, optional unsaved priorities and scope.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The preview.</returns>
        /// <exception cref="ArgumentNullException">The request is null.</exception>
        /// <exception cref="ArgumentException">The priorities or policies are invalid.</exception>
        internal async Task<PersonaPriorityPreview> PreviewAsync(PersonaPriorityPreviewRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.CaptainPriorities != null && request.CaptainPriorities.Count > CollectionLimits.MaxConfigItems)
                throw new ArgumentException("CaptainPriorities must have at most " + CollectionLimits.MaxConfigItems + " entries.", nameof(request));

            Mission mission = new Mission("Persona priority preview");
            mission.TenantId = request.TenantId;
            mission.UserId = request.UserId;
            mission.PreviewAnyUser = request.UserId == null;
            mission.Persona = request.Persona;
            mission.VesselId = request.VesselId;
            mission.Tier = request.Tier;
            Mission view = mission.AdmissionView();
            await _Context.MissionCaptainRouter.ResolvePreferredCaptainAsync(view, token, persist: false).ConfigureAwait(false);
            CaptainEligibilityContext context = await _Context.MissionCaptainRouter.BuildCaptainEligibilityContextAsync(view, token).ConfigureAwait(false);
            Persona? saved = await _Context.MissionDispatchPass.PassPersonaAsync(view.TenantId, context.RoutingPersona, view.UserId, token).ConfigureAwait(false);

            Persona effective = Effective(saved, context.RoutingPersona, request);
            string? invalid = PersonaCaptainPrioritySelector.Validate(effective);
            if (invalid != null) throw new ArgumentException(invalid + ".", nameof(request));
            context.Persona = effective;
            // A nonempty hierarchy supersedes the legacy default captain, exactly as the router reads it.
            if (effective.CaptainPriorities.Count > 0) context.DefaultCaptainId = null;
            else if (request.CaptainPriorities != null) context.DefaultCaptainId = saved?.DefaultCaptainId;

            List<Captain> visible = (await _Context.MissionDispatchPass.PassCaptainsAsync(token).ConfigureAwait(false))
                .Where(c => MissionCaptainRouter.CaptainVisibleToMission(c, view)).ToList();
            foreach (Captain captain in visible) captain.MaxConcurrency = ConcurrencyClamp.CaptainLimit(captain.MaxConcurrency, _Settings.Concurrency.MaxCaptainConcurrency);

            PersonaPriorityPreview preview = new PersonaPriorityPreview
            {
                Persona = context.RoutingPersona,
                PersonaFound = saved != null,
                Unsaved = request.CaptainPriorities != null,
                PriorityAvailability = effective.PriorityAvailability,
                PriorityExhaustion = effective.PriorityExhaustion,
                GeneralFallback = PersonaCaptainPrioritySelector.AllowsGeneralFallback(effective),
                CaptainCount = visible.Count,
                EvaluatedUtc = context.EvaluatedUtc
            };

            for (int index = 0; index < effective.CaptainPriorities.Count; index++)
            {
                token.ThrowIfCancellationRequested();
                PersonaCaptainPriority priority = effective.CaptainPriorities[index];
                PersonaPriorityMatch row = new PersonaPriorityMatch
                {
                    Index = index,
                    Priority = priority,
                    Considered = index == 0 || effective.PriorityAvailability != PersonaPriorityAvailabilityEnum.WaitForFirstPriority
                };
                List<Captain> matching = visible.Where(c => PersonaCaptainPrioritySelector.Matches(priority, c)).ToList();
                Dictionary<string, int> failures = new Dictionary<string, int>(StringComparer.Ordinal);
                List<Captain> eligible = new List<Captain>();
                foreach (Captain captain in matching)
                {
                    CaptainEligibilityFailure? failure = MissionCaptainRouter.EvaluateCaptainIneligibility(captain, view, context);
                    if (failure == null) eligible.Add(captain);
                    else failures[failure.Code] = failures.GetValueOrDefault(failure.Code) + 1;
                }

                Dictionary<string, MissionAssignmentBlocker> exclusions = new Dictionary<string, MissionAssignmentBlocker>(StringComparer.Ordinal);
                List<Captain> open = eligible.Where(c => c.HasMissionCapacity).ToList();
                List<Captain> free = await _Context.MissionLauncher.ApplyCapacityLimitsAsync(open, view, token, exclusions).ConfigureAwait(false);
                row.MatchCount = matching.Count;
                row.EligibleCount = row.Considered ? eligible.Count : 0;
                row.FreeCount = row.Considered ? free.Count : 0;
                if (!row.Considered) row.ReasonCode = _NotConsidered;
                else if (matching.Count == 0) row.ReasonCode = _NoMatchingCaptain;
                else if (eligible.Count == 0) row.ReasonCode = failures.OrderByDescending(f => f.Value).ThenBy(f => f.Key, StringComparer.Ordinal).First().Key;
                else if (free.Count == 0) row.ReasonCode = exclusions.Count > 0 ? exclusions.Values.First().Reason.ToString() : _NoIdleCaptain;
                if (preview.SelectedIndex == null && row.FreeCount > 0) preview.SelectedIndex = index;
                preview.Priorities.Add(row);
            }

            return preview;
        }

        #endregion

        #region Private-Methods

        private static Persona Effective(Persona? saved, string name, PersonaPriorityPreviewRequest request)
        {
            Persona effective = new Persona();
            effective.Name = saved?.Name ?? name;
            effective.TenantId = saved?.TenantId;
            effective.UserId = saved?.UserId;
            effective.Active = saved?.Active ?? true;
            effective.DefaultCaptainId = saved?.DefaultCaptainId;
            effective.SelectionStrategy = saved?.SelectionStrategy;
            effective.EscalationLadder = saved != null ? new List<PersonaCaptainPriority>(saved.EscalationLadder) : new List<PersonaCaptainPriority>();
            effective.CaptainPriorities = request.CaptainPriorities != null
                ? new List<PersonaCaptainPriority>(request.CaptainPriorities)
                : saved != null ? new List<PersonaCaptainPriority>(saved.CaptainPriorities) : new List<PersonaCaptainPriority>();
            effective.PriorityAvailability = request.PriorityAvailability ?? saved?.PriorityAvailability ?? PersonaPriorityAvailabilityEnum.FallThrough;
            effective.PriorityExhaustion = request.PriorityExhaustion ?? saved?.PriorityExhaustion ?? PersonaPriorityExhaustionEnum.Wait;
            return effective;
        }

        #endregion
    }
}
