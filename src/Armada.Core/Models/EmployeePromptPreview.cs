namespace Armada.Core.Models
{
    /// <summary>
    /// A before/after view of an employee's prompt for a project profile: the base (built-in) prompt and
    /// the effective prompt after the profile's employee override is applied. Feeds the dashboard's live
    /// employee diff editor.
    /// </summary>
    public class EmployeePromptPreview
    {
        /// <summary>
        /// The employee name previewed (e.g. "Architect").
        /// </summary>
        public string EmployeeName { get; set; } = string.Empty;

        /// <summary>
        /// The base prompt-template name for the employee.
        /// </summary>
        public string BaseTemplateName { get; set; } = string.Empty;

        /// <summary>
        /// The prompt-template name in effect after the override (equals the base when not overridden).
        /// </summary>
        public string EffectiveTemplateName { get; set; } = string.Empty;

        /// <summary>
        /// The rendered base employee prompt.
        /// </summary>
        public string BasePrompt { get; set; } = string.Empty;

        /// <summary>
        /// The rendered effective employee prompt (with override template and appended instructions).
        /// </summary>
        public string EffectivePrompt { get; set; } = string.Empty;

        /// <summary>
        /// Additional per-project instructions appended by the override, if any.
        /// </summary>
        public string? AdditionalInstructions { get; set; } = null;

        /// <summary>
        /// Whether an enabled override was applied for this employee.
        /// </summary>
        public bool IsOverridden { get; set; } = false;
    }
}
