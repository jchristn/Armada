namespace Armada.Server.Mcp.Tools
{
    using System.Collections.Generic;

    /// <summary>
    /// Arguments of the publishing tools that take a release.
    /// </summary>
    public sealed class PublishingToolArgs
    {
        /// <summary>
        /// Release (rel_).
        /// </summary>
        public string? ReleaseId { get; set; } = null;

        /// <summary>
        /// The vessel of the release (vsl_), which says whose authority is asked for.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Packages to update, or empty for all.
        /// </summary>
        public List<string>? Packages { get; set; } = null;
    }
}
