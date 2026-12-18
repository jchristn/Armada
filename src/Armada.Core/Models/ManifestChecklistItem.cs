namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One thing a person still has to do before the organization of a manifest can work, in the order to do them.
    /// </summary>
    public class ManifestChecklistItem
    {
        /// <summary>
        /// Position, counted from 1.
        /// </summary>
        public int Order { get; set; } = 0;

        /// <summary>
        /// What is missing.
        /// </summary>
        public ManifestChecklistKindEnum Kind { get; set; } = ManifestChecklistKindEnum.Captain;

        /// <summary>
        /// What to do, in plain words.
        /// </summary>
        public string Text { get; set; } = "";

        /// <summary>
        /// Names of the employees that need it.
        /// </summary>
        [CollectionBound(OrganizationManifest.MaxEmployees)]
        public List<string> Employees { get; set; } = new List<string>();

        /// <summary>
        /// A command that does it, or null.
        /// </summary>
        public string? Command { get; set; } = null;
    }
}
