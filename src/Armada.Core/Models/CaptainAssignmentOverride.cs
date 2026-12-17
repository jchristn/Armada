namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A per-employee captain override selected at dispatch time. Binds a pipeline step (identified by its
    /// employee name) to a preferred captain and a fallback capability tier. When the preferred captain is
    /// idle, dispatch assigns it; when it is busy, dispatch falls back to an idle captain at or above
    /// <see cref="FallbackTier"/>. Applies to every mission of the employee in the voyage, including fan-out
    /// missions produced by an Architect stage.
    /// </summary>
    public class CaptainAssignmentOverride
    {
        #region Public-Members

        /// <summary>
        /// Employee name the override applies to (for example "Worker", "Architect", "Judge",
        /// "Test Engineer"). Required and non-empty.
        /// </summary>
        public string EmployeeName
        {
            get => _Employee;
            set
            {
                if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(EmployeeName));
                _Employee = value;
            }
        }

        /// <summary>
        /// Identifier of that employee (emp_), or null when the name matches none.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Preferred captain identifier (cpt_ prefix), or null to leave the employee on normal routing while
        /// still supplying a <see cref="FallbackTier"/>.
        /// </summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>
        /// Runtime login (rlg_ prefix): the employee's missions go to any captain bound to this login. Null when the
        /// assignment names a captain or a runtime. At most one of <see cref="CaptainId"/>, <see cref="LoginId"/> and
        /// <see cref="Runtime"/> is set.
        /// </summary>
        public string? LoginId
        {
            get => _LoginId;
            set => _LoginId = String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        /// <summary>
        /// Runtime: the employee's missions go to any captain of this runtime (optionally narrowed by <see cref="Model"/>).
        /// Null when the assignment names a captain or a login.
        /// </summary>
        public AgentRuntimeEnum? Runtime { get; set; } = null;

        /// <summary>Optional exact model (case-insensitive) narrowing a <see cref="Runtime"/> assignment.</summary>
        public string? Model
        {
            get => _Model;
            set => _Model = String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        /// <summary>
        /// Selection strategy for the employee's missions in this voyage, for example
        /// <see cref="CaptainSelectionStrategyEnum.MostRemainingAllowance"/> ("lowest usage"). Null uses the stage,
        /// employee or server setting.
        /// </summary>
        public CaptainSelectionStrategyEnum? Strategy { get; set; } = null;

        /// <summary>
        /// Fallback capability tier used when the preferred captain is busy. Null means the preferred
        /// captain's own tier is used as the fallback (resolved at dispatch), or normal routing when no
        /// preferred captain is set.
        /// </summary>
        public CaptainTierEnum? FallbackTier { get; set; } = null;

        /// <summary>When a captain is selected, wait for it instead of using fallback or automatic tier-up. Defaults false.</summary>
        public bool StrictCaptain { get; set; } = false;

        /// <summary>
        /// Employee prompt variant for the employee's missions in this voyage, or null to use the assigned captain's
        /// setting (<see cref="CaptainPromptOptions.PromptVariant"/>, default <see cref="PromptVariantEnum.Current"/>).
        /// Fixture battery runs set it per run to compare variants.
        /// </summary>
        public PromptVariantEnum? PromptVariant { get; set; } = null;

        #endregion

        #region Private-Members

        private string _Employee = "Worker";
        private string? _LoginId = null;
        private string? _Model = null;

        #endregion

        #region Public-Methods

        /// <summary>
        /// The login or runtime target this assignment names, or null when it names a captain (legacy routing through
        /// the requested captain) or only a fallback tier or strategy.
        /// </summary>
        /// <returns>The target, or null.</returns>
        public CaptainTarget? ToTarget()
        {
            if (LoginId != null)
                return new CaptainTarget { Kind = CaptainTargetKindEnum.Login, LoginId = LoginId, Strategy = Strategy, Strict = StrictCaptain };
            if (Runtime != null)
                return new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = Runtime, Model = Model, Strategy = Strategy, Strict = StrictCaptain };
            return null;
        }

        /// <summary>
        /// Validate the matcher fields. Returns a field-specific error, or null when valid.
        /// </summary>
        /// <returns>An error message, or null.</returns>
        public string? Validate()
        {
            int kinds = (String.IsNullOrEmpty(CaptainId) ? 0 : 1) + (LoginId == null ? 0 : 1) + (Runtime == null ? 0 : 1);
            if (kinds > 1) return "Captain assignment for " + EmployeeName + " sets more than one of CaptainId, LoginId and Runtime";
            if (Model != null && Runtime == null) return "Captain assignment for " + EmployeeName + " sets Model without Runtime";
            if (Runtime.HasValue && !Enum.IsDefined(Runtime.Value)) return "Captain assignment for " + EmployeeName + " has an invalid Runtime";
            if (Strategy.HasValue && !Enum.IsDefined(Strategy.Value)) return "Captain assignment for " + EmployeeName + " has an invalid Strategy";
            return null;
        }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with defaults.
        /// </summary>
        public CaptainAssignmentOverride()
        {
        }

        /// <summary>
        /// Instantiate with an employee, preferred captain, and fallback tier.
        /// </summary>
        /// <param name="employee">Employee name the override applies to.</param>
        /// <param name="captainId">Preferred captain identifier, or null.</param>
        /// <param name="fallbackTier">Fallback capability tier, or null.</param>
        public CaptainAssignmentOverride(string employee, string? captainId, CaptainTierEnum? fallbackTier)
        {
            EmployeeName = employee;
            CaptainId = captainId;
            FallbackTier = fallbackTier;
        }

        #endregion
    }
}
