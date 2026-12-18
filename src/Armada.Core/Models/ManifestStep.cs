namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One step of a manifest apply, or of its preview.
    /// </summary>
    public class ManifestStep
    {
        /// <summary>
        /// Position, counted from 1.
        /// </summary>
        public int Order { get; set; } = 0;

        /// <summary>
        /// What it does.
        /// </summary>
        public ManifestStepKindEnum Kind { get; set; } = ManifestStepKindEnum.Create;

        /// <summary>
        /// Employee it concerns.
        /// </summary>
        public string EmployeeName { get; set; } = "";

        /// <summary>
        /// Its id, or null when it is not hired yet.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Line of the employee in the manifest.
        /// </summary>
        public int Line { get; set; } = 0;

        /// <summary>
        /// What changes.
        /// </summary>
        [CollectionBound(64, Reason = "One per field of an employee a step changes")]
        public List<ManifestFieldChange> Changes { get; set; } = new List<ManifestFieldChange>();

        /// <summary>
        /// What became of it.
        /// </summary>
        public ManifestStepOutcomeEnum Outcome { get; set; } = ManifestStepOutcomeEnum.Planned;

        /// <summary>
        /// Why it was refused, failed or waits, or null.
        /// </summary>
        public string? Message { get; set; } = null;

        /// <summary>
        /// How a revert undoes it, once it ran.
        /// </summary>
        public ManifestInverse? Inverse { get; set; } = null;
    }
}
