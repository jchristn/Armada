namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A tool that publishing relies on, as one host reports it (AG-8.17).
    /// </summary>
    public class HostToolchain
    {
        /// <summary>
        /// Tenant of the Harbor, or null for the Admiral's own host.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// The Harbor (hbr_), or admiral.
        /// </summary>
        public string HostId { get; set; } = "";

        /// <summary>
        /// Name of the host.
        /// </summary>
        public string HostName { get; set; } = "";

        /// <summary>
        /// Name of the tool, such as dotnet or docker buildx.
        /// </summary>
        public string Tool { get; set; } = "";

        /// <summary>
        /// Whether the host has it.
        /// </summary>
        public bool Available { get; set; } = false;

        /// <summary>
        /// The version it reports, or null.
        /// </summary>
        public string? Version { get; set; } = null;

        /// <summary>
        /// Why the probe found none, or null.
        /// </summary>
        public string? Message { get; set; } = null;

        /// <summary>
        /// When the host was asked.
        /// </summary>
        public DateTime ProbedUtc { get; set; } = DateTime.UtcNow;
    }
}
