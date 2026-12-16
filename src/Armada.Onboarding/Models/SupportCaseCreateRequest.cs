namespace Armada.Onboarding.Models
{
    using Armada.Onboarding.Enums;

    /// <summary>
    /// Open a support case.
    /// </summary>
    public class SupportCaseCreateRequest
    {
        /// <summary>
        /// Category.
        /// </summary>
        public SupportCaseCategoryEnum Category { get; set; } = SupportCaseCategoryEnum.Other;

        /// <summary>
        /// Subject.
        /// </summary>
        public string? Subject { get; set; } = null;

        /// <summary>
        /// Description (the first message).
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Attach diagnostics.
        /// </summary>
        public bool IncludeDiagnostics { get; set; } = false;
    }
}
