namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// The manifest.json of a tenant export archive (1.8.0).
    /// </summary>
    public class TenantExportManifest
    {
        /// <summary>Tenant id.</summary>
        public string TenantId { get; set; } = "";

        /// <summary>Export id.</summary>
        public string ExportId { get; set; } = "";

        /// <summary>Armada version that wrote it.</summary>
        public string ArmadaVersion { get; set; } = "";

        /// <summary>When it was written, in UTC.</summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>Files in the archive with their record counts.</summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "One entry per exported entity type (about 12)")]
        public List<TenantExportManifestFile> Files { get; set; } = new List<TenantExportManifestFile>();
    }
}
