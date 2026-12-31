namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Counts the captains each captain priority of an employee matches now. The duty decides which captains may do the work,
    /// and the employee holds the priorities and policies. Read-only: it never writes, reserves or launches.
    /// </summary>
    internal sealed class EmployeePriorityPreviewService
    {
        #region Private-Members

        private const string _NoMatchingCaptain = "NoMatchingCaptain";
        private const string _NotConsidered = "NotConsidered";
        private const string _NoIdleCaptain = "NoIdleCaptain";
        private readonly MissionServiceContext _Context;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">State and services shared by the mission services.</param>
        /// <exception cref="ArgumentNullException">Thrown when context is null.</exception>
        internal EmployeePriorityPreviewService(MissionServiceContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Count the captains for each priority.
        /// </summary>
        /// <param name="request">Request. Its TenantId is already the caller's.</param>
        /// <param name="employee">The stored employee the request names, or null.</param>
        /// <param name="userId">Person whose private captains also count, or null for every captain of the tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The preview.</returns>
        /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the priorities or policies are invalid.</exception>
        internal async Task<EmployeePriorityPreview> PreviewAsync(EmployeePriorityPreviewRequest request, Employee? employee, string? userId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            CollectionBounds.Validate(request);
            if (request.Duty.HasValue && !Enum.IsDefined(request.Duty.Value)) throw new ArgumentException("Duty is invalid.", nameof(request));

            DutyEnum duty = request.Duty ?? (employee == null || employee.Duties.Count == 0 ? DutyEnum.Build : StageEmployeeResolver.DutyOfMission(employee.Id, employee));
            Employee effective = new Employee
            {
                // Captains are still restricted by the name of the built-in employee that holds the duty. An employee
                // with no such duty is known to them by its own name.
                Name = DutyCatalog.For(duty).BuiltInEmployeeName ?? employee?.Name ?? duty.ToString(),
                TenantId = request.TenantId,
                DefaultCaptainId = employee?.DefaultCaptainId,
                SelectionStrategy = employee?.SelectionStrategy,
                CaptainPriorities = (request.CaptainPriorities ?? employee?.CaptainPriorities)?.ToList() ?? new List<EmployeeCaptainPriority>(),
                PriorityAvailability = request.PriorityAvailability ?? employee?.PriorityAvailability ?? EmployeePriorityAvailabilityEnum.FallThrough,
                PriorityExhaustion = request.PriorityExhaustion ?? employee?.PriorityExhaustion ?? EmployeePriorityExhaustionEnum.Wait
            };
            string? invalid = EmployeeCaptainPrioritySelector.Validate(effective);
            if (invalid != null) throw new ArgumentException(invalid + ".", nameof(request));

            Mission mission = new Mission("Employee priority preview")
            {
                TenantId = request.TenantId,
                UserId = userId,
                PreviewAnyUser = userId == null,
                EmployeeName = effective.Name,
                VesselId = request.VesselId,
                Tier = request.Tier
            };
            Mission view = mission.AdmissionView();
            CaptainEligibilityContext context = await _Context.MissionCaptainRouter.BuildCaptainEligibilityContextAsync(view, token).ConfigureAwait(false);
            context.Employee = effective;
            context.Routing = CaptainTargetResolver.Resolve(view, null, effective, _Context.Settings.EffectiveUsageSelection.Strategy);

            // A list of priorities takes the place of the default captain, as it does in the router.
            context.DefaultCaptainId = effective.CaptainPriorities.Count > 0 ? null : effective.DefaultCaptainId;

            EmployeePriorityPreview counts = await CountAsync(effective, view, context, token).ConfigureAwait(false);
            return new EmployeePriorityPreview
            {
                EmployeeId = employee?.Id,
                EmployeeName = employee?.Name,
                Duty = duty,
                Unsaved = request.CaptainPriorities != null,
                PriorityAvailability = counts.PriorityAvailability,
                PriorityExhaustion = counts.PriorityExhaustion,
                GeneralFallback = counts.GeneralFallback,
                SelectedIndex = counts.SelectedIndex,
                CaptainCount = counts.CaptainCount,
                EvaluatedUtc = counts.EvaluatedUtc,
                Priorities = counts.Priorities
            };
        }

        #endregion

        #region Private-Methods

        private async Task<EmployeePriorityPreview> CountAsync(Employee effective, Mission view, CaptainEligibilityContext context, CancellationToken token)
        {
            List<Captain> visible = (await _Context.MissionDispatchPass.PassCaptainsAsync(token).ConfigureAwait(false))
                .Where(c => MissionCaptainRouter.CaptainVisibleToMission(c, view)).ToList();
            foreach (Captain captain in visible) captain.MaxConcurrency = ConcurrencyClamp.CaptainLimit(captain.MaxConcurrency, _Context.Settings.Concurrency.MaxCaptainConcurrency);

            EmployeePriorityPreview preview = new EmployeePriorityPreview
            {
                PriorityAvailability = effective.PriorityAvailability,
                PriorityExhaustion = effective.PriorityExhaustion,
                GeneralFallback = EmployeeCaptainPrioritySelector.AllowsGeneralFallback(effective),
                CaptainCount = visible.Count,
                EvaluatedUtc = context.EvaluatedUtc
            };

            for (int index = 0; index < effective.CaptainPriorities.Count; index++)
            {
                token.ThrowIfCancellationRequested();
                EmployeeCaptainPriority priority = effective.CaptainPriorities[index];
                EmployeePriorityMatch row = new EmployeePriorityMatch
                {
                    Index = index,
                    Priority = priority,
                    Considered = index == 0 || effective.PriorityAvailability != EmployeePriorityAvailabilityEnum.WaitForFirstPriority
                };
                List<Captain> matching = visible.Where(c => EmployeeCaptainPrioritySelector.Matches(priority, c)).ToList();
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
    }
}
