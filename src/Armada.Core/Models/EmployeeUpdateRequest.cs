namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A change to an employee, with the reason for it. A null member leaves the stored value alone. Where null is itself a
    /// value, the matching Present flag says that the caller sent it.
    /// </summary>
    public class EmployeeUpdateRequest : EmployeeChangeNote
    {
        /// <summary>
        /// New name. A built-in employee keeps its name.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// New title. An empty string clears it.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// New description. An empty string clears it.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// New manager. Null with <see cref="ParentEmployeeIdPresent"/>, or an empty string, makes the employee a root.
        /// </summary>
        public string? ParentEmployeeId { get; set; } = null;

        /// <summary>
        /// Whether the caller sent <see cref="ParentEmployeeId"/>.
        /// </summary>
        [JsonIgnore]
        public bool ParentEmployeeIdPresent { get; set; } = false;

        /// <summary>
        /// The person a root employee answers to. Refused for an employee with a manager.
        /// </summary>
        public string? OwnerUserId { get; set; } = null;

        /// <summary>
        /// New scope. Applied for admins only.
        /// </summary>
        public ScopeEnum? Scope { get; set; } = null;

        /// <summary>
        /// Whether other organizations may give the employee work. Only an admin sets it.
        /// </summary>
        public bool? Shared { get; set; } = null;

        /// <summary>
        /// New prompt template.
        /// </summary>
        public string? PromptTemplateName { get; set; } = null;

        /// <summary>
        /// New duties. At least one.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<DutyEnum>? Duties { get; set; } = null;

        /// <summary>
        /// New default captain. An empty string clears it.
        /// </summary>
        public string? DefaultCaptainId { get; set; } = null;

        /// <summary>
        /// Whether the caller sent <see cref="DefaultCaptainId"/>.
        /// </summary>
        [JsonIgnore]
        public bool DefaultCaptainIdPresent { get; set; } = false;

        /// <summary>
        /// New captain priorities. An empty list returns to the default captain.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<EmployeeCaptainPriority>? CaptainPriorities { get; set; } = null;

        /// <summary>
        /// New ladder. An empty list clears it.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<EmployeeCaptainPriority>? Ladder { get; set; } = null;

        /// <summary>
        /// New selection strategy.
        /// </summary>
        public CaptainSelectionStrategyEnum? SelectionStrategy { get; set; } = null;

        /// <summary>
        /// Whether the caller sent <see cref="SelectionStrategy"/>.
        /// </summary>
        [JsonIgnore]
        public bool SelectionStrategyPresent { get; set; } = false;

        /// <summary>
        /// New availability policy.
        /// </summary>
        public EmployeePriorityAvailabilityEnum? PriorityAvailability { get; set; } = null;

        /// <summary>
        /// New exhaustion policy.
        /// </summary>
        public EmployeePriorityExhaustionEnum? PriorityExhaustion { get; set; } = null;

        /// <summary>
        /// New first-response timeout in milliseconds.
        /// </summary>
        public int? FirstResponseTimeoutMs { get; set; } = null;

        /// <summary>
        /// Whether the caller sent <see cref="FirstResponseTimeoutMs"/>.
        /// </summary>
        [JsonIgnore]
        public bool FirstResponseTimeoutMsPresent { get; set; } = false;

        /// <summary>
        /// New stage budget in minutes.
        /// </summary>
        public int? StageBudgetMinutes { get; set; } = null;

        /// <summary>
        /// Whether the caller sent <see cref="StageBudgetMinutes"/>.
        /// </summary>
        [JsonIgnore]
        public bool StageBudgetMinutesPresent { get; set; } = false;

        /// <summary>
        /// New overrun action.
        /// </summary>
        public StageOverrunActionEnum? OverrunAction { get; set; } = null;

        /// <summary>
        /// Whether the caller sent <see cref="OverrunAction"/>.
        /// </summary>
        [JsonIgnore]
        public bool OverrunActionPresent { get; set; } = false;

        /// <summary>
        /// New settings for the employee's turns as an executive. They replace the ones it has.
        /// </summary>
        public ExecutiveTurnSettings? TurnSettings { get; set; } = null;

        /// <summary>
        /// Whether the caller sent <see cref="TurnSettings"/>.
        /// </summary>
        [JsonIgnore]
        public bool TurnSettingsPresent { get; set; } = false;

        /// <summary>
        /// A new JSON Schema of its input, as JSON text. An empty string removes it; null keeps it.
        /// </summary>
        public string? InputSchema { get; set; } = null;

        /// <summary>
        /// A new JSON Schema of its results, as JSON text. An empty string removes it; null keeps it.
        /// </summary>
        public string? ResultSchema { get; set; } = null;

        /// <summary>
        /// New checks of its results. An empty list removes them; null keeps them.
        /// </summary>
        [CollectionBound(StageOutputCheck.MaxPerEmployee, Reason = "EmployeeResultContract refuses more")]
        public List<StageOutputCheck>? OutputChecks { get; set; } = null;
    }
}
