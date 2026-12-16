namespace Armada.Core.Models
{
    /// <summary>
    /// One file of a tenant export archive and how many records it holds (1.8.0).
    /// </summary>
    public class TenantExportManifestFile
    {
        /// <summary>File name in the archive.</summary>
        public string Name { get; set; } = "";

        /// <summary>Records in the file.</summary>
        public int Count { get; set; } = 0;
    }
}
