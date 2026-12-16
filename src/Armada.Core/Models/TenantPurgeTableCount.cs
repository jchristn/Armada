namespace Armada.Core.Models
{
    /// <summary>
    /// Rows a tenant purge deleted from one table (1.8.0).
    /// </summary>
    public class TenantPurgeTableCount
    {
        /// <summary>
        /// Table name.
        /// </summary>
        public string Table { get; set; } = "";

        /// <summary>
        /// Rows deleted.
        /// </summary>
        public long Rows { get; set; } = 0;
    }
}
