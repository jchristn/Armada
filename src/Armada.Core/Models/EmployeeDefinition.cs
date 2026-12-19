namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// The versioned part of an employee, as a revision stores it: instructions, duties, routing and time limits. The name,
    /// the title, the place in the tree, the scope and the status are not part of it, so a rollback never renames or moves
    /// anyone. The content hash is taken over the JSON form, which leaves nulls out: a property added later must be nullable,
    /// with null for "not set", or the hash of every stored definition changes.
    /// </summary>
    public class EmployeeDefinition
    {
        #region Public-Members

        /// <summary>
        /// What the employee does.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Name of the prompt template that holds the instructions.
        /// </summary>
        public string PromptTemplateName { get; set; } = "";

        /// <summary>
        /// Text of the prompt template when the revision was written. Null when no stored template had the name, or when
        /// the template is private to someone else. A template is shared by every employee that names it, so this is a
        /// record: <see cref="ApplyTo"/> cannot bring it back.
        /// </summary>
        public string? PromptTemplateContent { get; set; } = null;

        /// <summary>
        /// Duties, each once, in the order <see cref="DutyEnum"/> declares them.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<DutyEnum> Duties { get; set; } = new List<DutyEnum>();

        /// <summary>
        /// Preferred captain.
        /// </summary>
        public string? DefaultCaptainId { get; set; } = null;

        /// <summary>
        /// Ordered captain classes.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<EmployeeCaptainPriority> CaptainPriorities { get; set; } = new List<EmployeeCaptainPriority>();

        /// <summary>
        /// Ordered ladder rungs.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<EmployeeCaptainPriority> Ladder { get; set; } = new List<EmployeeCaptainPriority>();

        /// <summary>
        /// Selection strategy.
        /// </summary>
        public CaptainSelectionStrategyEnum? SelectionStrategy { get; set; } = null;

        /// <summary>
        /// What to do when a captain class is unavailable.
        /// </summary>
        public EmployeePriorityAvailabilityEnum PriorityAvailability { get; set; } = EmployeePriorityAvailabilityEnum.FallThrough;

        /// <summary>
        /// What to do when every captain class is exhausted.
        /// </summary>
        public EmployeePriorityExhaustionEnum PriorityExhaustion { get; set; } = EmployeePriorityExhaustionEnum.Wait;

        /// <summary>
        /// First-response timeout in milliseconds.
        /// </summary>
        public int? FirstResponseTimeoutMs { get; set; } = null;

        /// <summary>
        /// Stage budget in minutes.
        /// </summary>
        public int? StageBudgetMinutes { get; set; } = null;

        /// <summary>
        /// What to do when a stage exceeds its budget.
        /// </summary>
        public StageOverrunActionEnum? OverrunAction { get; set; } = null;

        /// <summary>
        /// What an executive sets for its own turns.
        /// </summary>
        public ExecutiveTurnSettings? TurnSettings { get; set; } = null;

        /// <summary>
        /// A JSON Schema of its input, or null.
        /// </summary>
        public string? InputSchema { get; set; } = null;

        /// <summary>
        /// A JSON Schema of its result, or null.
        /// </summary>
        public string? ResultSchema { get; set; } = null;

        /// <summary>
        /// Checks of its results, or null for none.
        /// </summary>
        [CollectionBound(StageOutputCheck.MaxPerEmployee, Reason = "EmployeeResultContract refuses more")]
        public List<StageOutputCheck>? OutputChecks { get; set; } = null;

        #endregion

        #region Private-Members

        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Take the definition of an employee.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="promptTemplateContent">Text of its prompt template, or null when there is none to hold.</param>
        /// <returns>The definition.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employee is null.</exception>
        public static EmployeeDefinition From(Employee employee, string? promptTemplateContent = null)
        {
            if (employee == null) throw new ArgumentNullException(nameof(employee));
            return new EmployeeDefinition
            {
                // The database reads an empty string back as null, so both must hash alike.
                Description = String.IsNullOrEmpty(employee.Description) ? null : employee.Description,
                PromptTemplateName = employee.PromptTemplateName,
                PromptTemplateContent = promptTemplateContent,
                Duties = employee.Duties.Distinct().OrderBy(d => d).ToList(),
                DefaultCaptainId = String.IsNullOrEmpty(employee.DefaultCaptainId) ? null : employee.DefaultCaptainId,
                CaptainPriorities = Copy(employee.CaptainPriorities),
                Ladder = Copy(employee.Ladder),
                SelectionStrategy = employee.SelectionStrategy,
                PriorityAvailability = employee.PriorityAvailability,
                PriorityExhaustion = employee.PriorityExhaustion,
                FirstResponseTimeoutMs = employee.FirstResponseTimeoutMs,
                StageBudgetMinutes = employee.StageBudgetMinutes,
                OverrunAction = employee.OverrunAction,
                TurnSettings = ExecutiveTurnSettings.CopyOf(employee.TurnSettings),
                InputSchema = String.IsNullOrWhiteSpace(employee.InputSchema) ? null : employee.InputSchema,
                ResultSchema = String.IsNullOrWhiteSpace(employee.ResultSchema) ? null : employee.ResultSchema,
                OutputChecks = employee.OutputChecks.Count == 0 ? null : employee.OutputChecks.Select(c => new StageOutputCheck { Kind = c.Kind, Limit = c.Limit }).ToList()
            };
        }

        /// <summary>
        /// Put the definition on an employee and leave everything else on it alone.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <exception cref="ArgumentNullException">Thrown when employee is null.</exception>
        public void ApplyTo(Employee employee)
        {
            if (employee == null) throw new ArgumentNullException(nameof(employee));
            employee.Description = Description;
            employee.PromptTemplateName = PromptTemplateName;
            employee.Duties = new List<DutyEnum>(Duties);
            employee.DefaultCaptainId = DefaultCaptainId;
            employee.CaptainPriorities = Copy(CaptainPriorities);
            employee.Ladder = Copy(Ladder);
            employee.SelectionStrategy = SelectionStrategy;
            employee.PriorityAvailability = PriorityAvailability;
            employee.PriorityExhaustion = PriorityExhaustion;
            employee.FirstResponseTimeoutMs = FirstResponseTimeoutMs;
            employee.StageBudgetMinutes = StageBudgetMinutes;
            employee.OverrunAction = OverrunAction;
            employee.TurnSettings = ExecutiveTurnSettings.CopyOf(TurnSettings);
            employee.InputSchema = InputSchema;
            employee.ResultSchema = ResultSchema;
            employee.OutputChecks = OutputChecks == null ? new List<StageOutputCheck>() : OutputChecks.Select(c => new StageOutputCheck { Kind = c.Kind, Limit = c.Limit }).ToList();
        }

        /// <summary>
        /// The JSON form that a revision stores and the content hash covers.
        /// </summary>
        /// <returns>JSON.</returns>
        public string ToJson()
        {
            return JsonSerializer.Serialize(this, _Json);
        }

        /// <summary>
        /// Read the stored JSON form.
        /// </summary>
        /// <param name="json">JSON.</param>
        /// <returns>The definition.</returns>
        /// <exception cref="ArgumentNullException">Thrown when json is null or empty.</exception>
        /// <exception cref="JsonException">Thrown when json is not a definition.</exception>
        public static EmployeeDefinition FromJson(string json)
        {
            if (String.IsNullOrEmpty(json)) throw new ArgumentNullException(nameof(json));
            return JsonSerializer.Deserialize<EmployeeDefinition>(json, _Json) ?? throw new JsonException("The stored employee definition is null.");
        }

        /// <summary>
        /// SHA-256 of <see cref="ToJson"/>, in lower case hexadecimal.
        /// </summary>
        /// <returns>The hash.</returns>
        public string ComputeHash()
        {
            return HashText(ToJson());
        }

        /// <summary>
        /// Lower case SHA-256 of a text.
        /// </summary>
        /// <param name="text">Text.</param>
        /// <returns>The hash in hexadecimal.</returns>
        /// <exception cref="ArgumentNullException">Thrown when text is null.</exception>
        public static string HashText(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
        }

        #endregion

        #region Private-Methods

        private static List<EmployeeCaptainPriority> Copy(List<EmployeeCaptainPriority> matchers)
        {
            return matchers.Select(m => new EmployeeCaptainPriority
            {
                CaptainId = m.CaptainId,
                LoginId = m.LoginId,
                Runtime = m.Runtime,
                Model = m.Model,
                Endpoint = m.Endpoint,
                MinimumTier = m.MinimumTier
            }).ToList();
        }

        #endregion
    }
}
