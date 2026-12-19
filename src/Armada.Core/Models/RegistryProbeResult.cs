namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What a registry answered about one version of a package (AG-8.9).
    /// </summary>
    public class RegistryProbeResult
    {
        /// <summary>
        /// The registry.
        /// </summary>
        public string RegistryId { get; set; } = "";

        /// <summary>
        /// The package.
        /// </summary>
        public string Package { get; set; } = "";

        /// <summary>
        /// The version.
        /// </summary>
        public string Version { get; set; } = "";

        /// <summary>
        /// The answer.
        /// </summary>
        public RegistryVersionStateEnum State { get; set; } = RegistryVersionStateEnum.Unreachable;

        /// <summary>
        /// Digest of the version, or null when the registry reports none or holds several files.
        /// </summary>
        public string? Digest { get; set; } = null;

        /// <summary>
        /// The files or platforms of the version, for a kind that has several.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems)]
        public List<RegistryFile> Files { get; set; } = new List<RegistryFile>();

        /// <summary>
        /// Whether the registry knows the package at all. Null when it did not say. False means this would be its first release.
        /// </summary>
        public bool? PackageExists { get; set; } = null;

        /// <summary>
        /// Whether the registry says that it removed this version, where a removed version never returns.
        /// </summary>
        public bool RemovedForever { get; set; } = false;

        /// <summary>
        /// Whether the answer needed the key.
        /// </summary>
        public bool UsedCredential { get; set; } = false;

        /// <summary>
        /// What the answer means, for a person.
        /// </summary>
        public string Message { get; set; } = "";

        /// <summary>
        /// When the registry was asked.
        /// </summary>
        public DateTime CheckedUtc { get; set; } = DateTime.UtcNow;
    }
}
