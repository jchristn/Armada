namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A line between two subtrees in a manifest, so that their employees may contact each other.
    /// </summary>
    public class ManifestTeamConnection
    {
        /// <summary>
        /// Names of the two employees at the top of the subtrees.
        /// </summary>
        [CollectionBound(2)]
        public List<string> Between { get; set; } = new List<string>();

        /// <summary>
        /// Why the line exists.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
