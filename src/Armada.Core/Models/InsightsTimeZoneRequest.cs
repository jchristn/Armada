namespace Armada.Core.Models
{
    /// <summary>
    /// The time zone in which a tenant counts its days.
    /// </summary>
    public class InsightsTimeZoneRequest
    {
        /// <summary>IANA name such as "America/Los_Angeles", or "UTC".</summary>
        public string TimeZone { get; set; } = "";
    }
}
