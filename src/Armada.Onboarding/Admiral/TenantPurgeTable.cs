namespace Armada.Onboarding.Admiral
{
    /// <summary>
    /// Rows purged from one table.
    /// </summary>
    public class TenantPurgeTable
    {
        /// <summary>
        /// Table.
        /// </summary>
        public string Table { get; set; } = "";

        /// <summary>
        /// Rows.
        /// </summary>
        public long Rows { get; set; } = 0;
    }
}
