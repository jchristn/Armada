namespace Armada.Core.Models
{
    /// <summary>
    /// Paging for stored gate reports (POST /api/v1/reliability/gate-reports/enumerate).
    /// </summary>
    public class GateReportQuery : PagedQuery
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        public GateReportQuery() : base(10, 100)
        {
        }
    }
}
