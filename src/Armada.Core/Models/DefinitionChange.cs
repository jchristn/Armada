namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One field of an employee's definition that a change sets: its value before and after, as text.
    /// </summary>
    public class DefinitionChange
    {
        /// <summary>
        /// Name of the field, as in EmployeeDefinition.
        /// </summary>
        public string Field { get; set; } = "";

        /// <summary>
        /// Retune class the field belongs to, or null for a field no class covers.
        /// </summary>
        public RetuneClassEnum? Class { get; set; } = null;

        /// <summary>
        /// Value before, or null when it was not set.
        /// </summary>
        public string? Before { get; set; } = null;

        /// <summary>
        /// Value after, or null when it is cleared.
        /// </summary>
        public string? After { get; set; } = null;
    }
}
