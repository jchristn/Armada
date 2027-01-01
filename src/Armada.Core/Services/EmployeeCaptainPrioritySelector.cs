namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Stateless, thread-safe hierarchy matching for already scope-, employee-, tier-, and availability-filtered captains.
    /// </summary>
    public static class EmployeeCaptainPrioritySelector
    {
        // Matches the bounded model and endpoint columns on the server database providers.
        private const int _MatchValueMaximumLength = 1024;

        /// <summary>
        /// Validate an employee's routing.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <returns>What is wrong, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employee is null.</exception>
        public static string? Validate(Employee employee)
        {
            if (employee == null) throw new ArgumentNullException(nameof(employee));
            if (!Enum.IsDefined(employee.PriorityAvailability)) return "PriorityAvailability is invalid";
            if (!Enum.IsDefined(employee.PriorityExhaustion)) return "PriorityExhaustion is invalid";
            if (employee.SelectionStrategy.HasValue && !Enum.IsDefined(employee.SelectionStrategy.Value)) return "SelectionStrategy is invalid";
            return ValidateMatchers(employee.CaptainPriorities, "CaptainPriorities") ?? ValidateMatchers(employee.Ladder, "Ladder");
        }

        /// <summary>
        /// Validate an ordered list of matchers.
        /// </summary>
        /// <param name="matchers">Matchers.</param>
        /// <param name="name">Name of the list, for the message.</param>
        /// <returns>What is wrong with the first invalid one, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when matchers is null.</exception>
        public static string? ValidateMatchers(IReadOnlyList<EmployeeCaptainPriority> matchers, string name)
        {
            ArgumentNullException.ThrowIfNull(matchers);
            for (int index = 0; index < matchers.Count; index++)
            {
                EmployeeCaptainPriority? priority = matchers[index];
                string field = name + "[" + index + "]";
                if (priority == null) return field + " must not be null";
                if (priority.Runtime.HasValue && !Enum.IsDefined(priority.Runtime.Value)) return field + ".Runtime is invalid";
                if (priority.MinimumTier.HasValue && !Enum.IsDefined(priority.MinimumTier.Value)) return field + ".MinimumTier is invalid";
                if (priority.Model?.Length > _MatchValueMaximumLength) return field + ".Model must not exceed 1024 characters";
                if (priority.Endpoint?.Length > _MatchValueMaximumLength) return field + ".Endpoint must not exceed 1024 characters";
                if (priority.Model != null && String.IsNullOrWhiteSpace(priority.Model)) return field + ".Model must not be blank";
                if (priority.Endpoint != null && String.IsNullOrWhiteSpace(priority.Endpoint)) return field + ".Endpoint must not be blank";
                if (priority.CaptainId?.Length > _MatchValueMaximumLength) return field + ".CaptainId must not exceed 1024 characters";
                if (priority.LoginId?.Length > _MatchValueMaximumLength) return field + ".LoginId must not exceed 1024 characters";
                if (priority.CaptainId != null && String.IsNullOrWhiteSpace(priority.CaptainId)) return field + ".CaptainId must not be blank";
                if (priority.LoginId != null && String.IsNullOrWhiteSpace(priority.LoginId)) return field + ".LoginId must not be blank";
                if (priority.Endpoint != null && priority.Runtime != AgentRuntimeEnum.Mux && priority.Runtime != AgentRuntimeEnum.ApiEndpoint) return field + ".Endpoint requires Runtime Mux or ApiEndpoint";
                if (priority.Runtime == null && priority.Model == null && priority.Endpoint == null && priority.MinimumTier == null
                    && priority.CaptainId == null && priority.LoginId == null)
                    return field + " requires at least one matching field";
            }
            return null;
        }

        /// <summary>Whether all supplied matching fields match a captain. Does not check availability or ownership.</summary>
        /// <exception cref="ArgumentNullException">The priority or captain is null.</exception>
        public static bool Matches(EmployeeCaptainPriority priority, Captain captain)
        {
            if (priority == null) throw new ArgumentNullException(nameof(priority));
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (priority.CaptainId != null && !String.Equals(priority.CaptainId, captain.Id, StringComparison.Ordinal)) return false;
            if (priority.LoginId != null && !String.Equals(priority.LoginId, captain.LoginId, StringComparison.Ordinal)) return false;
            if (priority.Runtime.HasValue && priority.Runtime != captain.Runtime) return false;
            if (priority.MinimumTier.HasValue && !CaptainTierSelector.CanHandle(captain, priority.MinimumTier.Value)) return false;
            if (priority.Model != null && !String.Equals(priority.Model, captain.Model, StringComparison.OrdinalIgnoreCase)) return false;
            if (priority.Endpoint != null)
            {
                if (priority.Runtime == AgentRuntimeEnum.ApiEndpoint)
                {
                    if (captain.Runtime != AgentRuntimeEnum.ApiEndpoint || !String.Equals(priority.Endpoint, captain.ModelEndpointId, StringComparison.Ordinal)) return false;
                }
                else
                {
                    if (captain.Runtime != AgentRuntimeEnum.Mux) return false;
                    MuxCaptainOptions? options;
                    try { options = CaptainRuntimeOptions.Deserialize<MuxCaptainOptions>(captain.RuntimeOptionsJson); }
                    catch (JsonException) { return false; }
                    if (!String.Equals(priority.Endpoint, options?.Endpoint, StringComparison.OrdinalIgnoreCase)) return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Select from eligible idle captains in hierarchy order. Within a class, prefer the
        /// fewest occupied slots and stable captain id order. Null means no available match.
        /// </summary>
        /// <exception cref="ArgumentNullException">The employee or eligible captain list is null.</exception>
        public static Captain? Select(Employee employee, IReadOnlyList<Captain> eligibleCaptains)
        {
            if (employee == null) throw new ArgumentNullException(nameof(employee));
            if (eligibleCaptains == null) throw new ArgumentNullException(nameof(eligibleCaptains));
            if (Validate(employee) != null) return null;
            IEnumerable<EmployeeCaptainPriority> priorities = employee.PriorityAvailability == EmployeePriorityAvailabilityEnum.WaitForFirstPriority
                ? employee.CaptainPriorities.Take(1) : employee.CaptainPriorities;
            foreach (EmployeeCaptainPriority priority in priorities)
            {
                Captain? selected = eligibleCaptains.Where(c => c.Active && Matches(priority, c))
                    .OrderBy(c => c.ActiveMissionCount).ThenBy(c => c.Id, StringComparer.Ordinal).FirstOrDefault();
                if (selected != null) return selected;
            }
            return null;
        }

        /// <summary>Whether legacy routing is permitted after priorities produce no available match.</summary>
        /// <exception cref="ArgumentNullException">The employee is null.</exception>
        public static bool AllowsGeneralFallback(Employee employee)
        {
            if (employee == null) throw new ArgumentNullException(nameof(employee));
            return employee.CaptainPriorities.Count == 0 ||
                (Validate(employee) == null && employee.PriorityAvailability == EmployeePriorityAvailabilityEnum.FallThrough &&
                 employee.PriorityExhaustion == EmployeePriorityExhaustionEnum.UseEligibleCaptain);
        }
    }
}
