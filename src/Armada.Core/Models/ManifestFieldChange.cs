namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// One field a manifest step changes.
    /// </summary>
    public class ManifestFieldChange
    {
        /// <summary>
        /// Field, as the manifest names it.
        /// </summary>
        public string Field { get; set; } = "";

        /// <summary>
        /// Value now, or null.
        /// </summary>
        public string? Before { get; set; } = null;

        /// <summary>
        /// Value after the apply, or null.
        /// </summary>
        public string? After { get; set; } = null;
    }
}
