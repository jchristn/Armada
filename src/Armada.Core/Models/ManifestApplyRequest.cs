namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A manifest to preview or to apply.
    /// </summary>
    public class ManifestApplyRequest
    {
        /// <summary>
        /// The manifest, in YAML or JSON.
        /// </summary>
        public string? Manifest { get; set; } = null;

        /// <summary>
        /// Why, recorded on the apply and on every revision it writes.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// Whether to grant the authority the manifest asks for. Only a signed-in person with an elevation may; otherwise each request is left on the setup checklist.
        /// </summary>
        public bool GrantAuthority { get; set; } = false;

        /// <summary>
        /// Names of the employees to apply, or empty for all of them.
        /// </summary>
        [CollectionBound(OrganizationManifest.MaxEmployees)]
        public List<string> Only { get; set; } = new List<string>();
    }
}
