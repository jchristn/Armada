namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One built-in employee as Armada ships it: its duty and what it says about itself. Name and prompt template come from
    /// the duty's row in <see cref="DutyCatalog"/>. Immutable.
    /// </summary>
    public sealed class BuiltInEmployee
    {
        /// <summary>
        /// Duty.
        /// </summary>
        public DutyEnum Duty { get; }

        /// <summary>
        /// Name.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Description.
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// Job title, or null for none.
        /// </summary>
        public string? Title { get; init; } = null;

        /// <summary>
        /// Name of its prompt template.
        /// </summary>
        public string PromptTemplateName { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="duty">Duty.</param>
        /// <param name="description">Description.</param>
        /// <exception cref="ArgumentNullException">Thrown when the description is missing.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when no built-in employee holds the duty.</exception>
        public BuiltInEmployee(DutyEnum duty, string description)
        {
            if (String.IsNullOrEmpty(description)) throw new ArgumentNullException(nameof(description));
            Duty = duty;
            Name = DutyCatalog.BuiltInEmployeeName(duty);
            Description = description;
            PromptTemplateName = DutyCatalog.For(duty).PromptTemplateName
                ?? throw new ArgumentOutOfRangeException(nameof(duty), duty, "The duty has no prompt template.");
        }
    }
}
