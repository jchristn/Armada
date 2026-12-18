namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// What to write to a manifest.
    /// </summary>
    public class ManifestExportRequest
    {
        /// <summary>
        /// Employee id or name whose subtree is written, or null for every employee the caller may see.
        /// </summary>
        public string? RootEmployeeId { get; set; } = null;

        /// <summary>
        /// Name to give the organization in the file.
        /// </summary>
        public string? Name { get; set; } = null;
    }
}
