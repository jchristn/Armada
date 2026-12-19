namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What a caller may say about a new employee. The server sets everything else.
    /// </summary>
    public class EmployeeCreateRequest : EmployeeChangeNote
    {
        #region Public-Members

        /// <summary>
        /// Name, unique in the tenant. Required.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Title.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// Description.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Manager, or null for a root.
        /// </summary>
        public string? ParentEmployeeId { get; set; } = null;

        /// <summary>
        /// Person a root answers to, or null for the caller. Not allowed with a manager.
        /// </summary>
        public string? OwnerUserId { get; set; } = null;

        /// <summary>
        /// Who may see the employee. A caller who is no admin creates a user-specific employee whatever this says.
        /// </summary>
        public ScopeEnum Scope { get; set; } = ScopeEnum.TenantWide;

        /// <summary>
        /// Whether every manager may give it work. Only an admin may set it.
        /// </summary>
        public bool Shared { get; set; } = false;

        /// <summary>
        /// Prompt template, or null for the template of the first duty.
        /// </summary>
        public string? PromptTemplateName { get; set; } = null;

        /// <summary>
        /// Duties. Null or empty gives General.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<DutyEnum>? Duties { get; set; } = null;

        /// <summary>
        /// Preferred captain.
        /// </summary>
        public string? DefaultCaptainId { get; set; } = null;

        /// <summary>
        /// Captain matchers, most wanted first.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<EmployeeCaptainPriority>? CaptainPriorities { get; set; } = null;

        /// <summary>
        /// Captain matchers to move up through when a captain cannot finish, lowest rung first.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<EmployeeCaptainPriority>? Ladder { get; set; } = null;

        /// <summary>
        /// Captain selection strategy, or null for the server setting.
        /// </summary>
        public CaptainSelectionStrategyEnum? SelectionStrategy { get; set; } = null;

        /// <summary>
        /// What happens when a wanted captain is busy.
        /// </summary>
        public EmployeePriorityAvailabilityEnum PriorityAvailability { get; set; } = EmployeePriorityAvailabilityEnum.FallThrough;

        /// <summary>
        /// What happens when no matcher has a captain.
        /// </summary>
        public EmployeePriorityExhaustionEnum PriorityExhaustion { get; set; } = EmployeePriorityExhaustionEnum.Wait;

        /// <summary>
        /// First-response timeout in milliseconds, 1000 to 1800000, or null to inherit.
        /// </summary>
        public int? FirstResponseTimeoutMs { get; set; } = null;

        /// <summary>
        /// Stage budget in minutes, 1 to 1440, or null to inherit.
        /// </summary>
        public int? StageBudgetMinutes { get; set; } = null;

        /// <summary>
        /// What happens when a stage runs over its budget, or null to inherit.
        /// </summary>
        public StageOverrunActionEnum? OverrunAction { get; set; } = null;

        /// <summary>
        /// What an executive sets for its own turns, or null to follow the server.
        /// </summary>
        public ExecutiveTurnSettings? TurnSettings { get; set; } = null;

        /// <summary>
        /// A JSON Schema the input of its work must match, as JSON text, or null.
        /// </summary>
        public string? InputSchema { get; set; } = null;

        /// <summary>
        /// A JSON Schema its submitted results must match, as JSON text, or null.
        /// </summary>
        public string? ResultSchema { get; set; } = null;

        /// <summary>
        /// Checks of its results that need no repository, or null for none.
        /// </summary>
        [CollectionBound(StageOutputCheck.MaxPerEmployee, Reason = "EmployeeResultContract refuses more")]
        public List<StageOutputCheck>? OutputChecks { get; set; } = null;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the employee to create.
        /// </summary>
        /// <returns>The employee.</returns>
        /// <exception cref="ArgumentException">Thrown when the name is missing or a time limit is out of range.</exception>
        public Employee ToEmployee()
        {
            if (String.IsNullOrWhiteSpace(Name)) throw new ArgumentException("Name is required.", nameof(Name));
            Employee employee = new Employee
            {
                Name = Name,
                Title = Title,
                Description = Description,
                ParentEmployeeId = String.IsNullOrEmpty(ParentEmployeeId) ? null : ParentEmployeeId,
                OwnerUserId = String.IsNullOrEmpty(OwnerUserId) ? null : OwnerUserId,
                Scope = Scope,
                Shared = Shared,
                Duties = Duties == null ? new List<DutyEnum>() : new List<DutyEnum>(Duties),
                DefaultCaptainId = String.IsNullOrEmpty(DefaultCaptainId) ? null : DefaultCaptainId,
                CaptainPriorities = CaptainPriorities ?? new List<EmployeeCaptainPriority>(),
                Ladder = Ladder ?? new List<EmployeeCaptainPriority>(),
                SelectionStrategy = SelectionStrategy,
                PriorityAvailability = PriorityAvailability,
                PriorityExhaustion = PriorityExhaustion,
                FirstResponseTimeoutMs = FirstResponseTimeoutMs,
                StageBudgetMinutes = StageBudgetMinutes,
                OverrunAction = OverrunAction,
                TurnSettings = ExecutiveTurnSettings.CopyOf(TurnSettings),
                InputSchema = String.IsNullOrWhiteSpace(InputSchema) ? null : InputSchema,
                ResultSchema = String.IsNullOrWhiteSpace(ResultSchema) ? null : ResultSchema,
                OutputChecks = OutputChecks ?? new List<StageOutputCheck>()
            };
            string? template = String.IsNullOrWhiteSpace(PromptTemplateName) ? TemplateOfFirstDuty(employee.Duties) : PromptTemplateName;
            if (template != null) employee.PromptTemplateName = template;
            return employee;
        }

        #endregion

        #region Private-Methods

        private static string? TemplateOfFirstDuty(List<DutyEnum> duties)
        {
            return duties.Count > 0 && Enum.IsDefined(duties[0]) ? DutyCatalog.For(duties[0]).PromptTemplateName : null;
        }

        #endregion
    }
}
