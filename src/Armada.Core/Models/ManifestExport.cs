namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// An organization written as a manifest.
    /// </summary>
    public class ManifestExport
    {
        /// <summary>
        /// Format version of the text.
        /// </summary>
        public string ApiVersion { get; set; } = OrganizationManifest.CurrentApiVersion;

        /// <summary>
        /// The manifest, in YAML.
        /// </summary>
        public string Text { get; set; } = "";

        /// <summary>
        /// Employees written.
        /// </summary>
        public int EmployeeCount { get; set; } = 0;

        /// <summary>
        /// What the file leaves out, and why.
        /// </summary>
        [CollectionBound(OrganizationManifest.MaxSteps, Reason = "At most a few notes for each of at most 1,000 employees written")]
        public List<string> Notes { get; set; } = new List<string>();
    }
}
