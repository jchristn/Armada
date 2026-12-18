namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What applying a manifest would do. Nothing is written.
    /// </summary>
    public class ManifestPlan
    {
        /// <summary>
        /// Whether the manifest validates. When not, Errors says why and Steps is empty.
        /// </summary>
        public bool Valid { get; set; } = false;

        /// <summary>
        /// Format version the file declares.
        /// </summary>
        public string? ApiVersion { get; set; } = null;

        /// <summary>
        /// Name of the organization in the file.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Why it does not validate, each with its line.
        /// </summary>
        [CollectionBound(OrganizationManifest.MaxSteps, Reason = "At most a few errors for each field of a manifest of at most 1,000 employees")]
        public List<ManifestValidationError> Errors { get; set; } = new List<ManifestValidationError>();

        /// <summary>
        /// Steps in the order an apply runs them: hires (managers first), changes, moves, retirements, grants.
        /// </summary>
        [CollectionBound(OrganizationManifest.MaxSteps, Reason = "At most 1,000 employees, each with a few steps and at most 32 authority asks, and 1,000 team connections")]
        public List<ManifestStep> Steps { get; set; } = new List<ManifestStep>();

        /// <summary>
        /// What a person still has to provide after the apply, in order.
        /// </summary>
        [CollectionBound(OrganizationManifest.MaxSteps, Reason = "At most 1,000 employees, each with a few steps and at most 32 authority asks, and 1,000 team connections")]
        public List<ManifestChecklistItem> Checklist { get; set; } = new List<ManifestChecklistItem>();

        /// <summary>
        /// Whether an apply would grant authority, which takes a signed-in person with an elevation.
        /// </summary>
        public bool WidensAuthority { get; set; } = false;
    }
}
