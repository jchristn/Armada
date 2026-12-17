namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Rendering variant of an employee prompt (docs/MODEL_HETEROGENEITY.md, section 3.2 and Phase 4). Each variant is a
    /// prompt template in the template store: <c>Current</c> is the employee's own template
    /// (<c>employee.&lt;name&gt;</c>), the others add a suffix (<c>employee.&lt;name&gt;.lean</c>,
    /// <c>employee.&lt;name&gt;.compact</c>). Every variant keeps the same completion and signal lines; acceptance
    /// criteria and project rules are delivered outside the employee prompt and are never changed by the variant.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum PromptVariantEnum
    {
        /// <summary>
        /// Today's default employee prompt, unchanged (the default).
        /// </summary>
        [EnumMember(Value = "Current")]
        Current = 0,

        /// <summary>
        /// One demand per line, the output contract repeated at the end, less emphasis wording and boilerplate.
        /// </summary>
        [EnumMember(Value = "Lean")]
        Lean = 1,

        /// <summary>
        /// A shorter tier for readers with a small context.
        /// </summary>
        [EnumMember(Value = "Compact")]
        Compact = 2
    }
}
